using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Gpt56Explorer.Core.Diagnostics;
using Gpt56Explorer.Core.Suites;
using Json.Schema;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Gpt56Explorer.Cli.SuiteLoading;

internal sealed partial class SuiteLoader
{
  private const int MaximumYamlBytes = 262_144;
  private const int MaximumDepth = 32;
  private const int MaximumStringLength = 8_192;
  private const int MaximumCollectionItems = 10_000;

  private readonly JsonSchema _suiteSchema;
  private readonly JsonSchema _experimentSchema;

  public SuiteLoader(string repositoryRoot)
  {
    string schemasRoot = Path.Combine(repositoryRoot, "schemas");
    _suiteSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(schemasRoot, "suite.schema.json")));
    _experimentSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(schemasRoot, "experiment.schema.json")));
  }

  public SuiteLoadResult Load(string suiteRoot)
  {
    string approvedRoot = Path.GetFullPath(suiteRoot);
    List<ExplorerDiagnostic> diagnostics = [];
    List<SuiteDefinition> suites = [];
    List<ExperimentDefinition> standaloneExperiments = [];

    if (!Directory.Exists(approvedRoot))
    {
      diagnostics.Add(Error("SUITE001", $"Suite root does not exist: {approvedRoot}", approvedRoot, null, "$"));
      return new SuiteLoadResult(suites, standaloneExperiments, diagnostics);
    }

    foreach (string path in Directory.EnumerateFiles(approvedRoot, "*.yaml", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
    {
      if (Path.GetFileName(path).Equals("suite.yaml", StringComparison.Ordinal))
      {
        SuiteDefinition? suite = LoadSuite(path, approvedRoot, diagnostics);
        if (suite is not null)
        {
          suites.Add(suite);
        }
      }
      else if (path.EndsWith(".experiment.yaml", StringComparison.Ordinal))
      {
        ExperimentDefinition? experiment = LoadExperiment(path, approvedRoot, diagnostics);
        if (experiment is not null)
        {
          standaloneExperiments.Add(experiment);
        }
      }
    }

    ValidateDuplicateIds(suites, standaloneExperiments, diagnostics);
    return new SuiteLoadResult(suites, standaloneExperiments, diagnostics);
  }

  private SuiteDefinition? LoadSuite(string path, string approvedRoot, List<ExplorerDiagnostic> diagnostics)
  {
    YamlMappingNode? root = LoadRootMapping(path, diagnostics);
    if (root is null)
    {
      return null;
    }

    JsonNode json = ConvertToJson(root, path, "$", diagnostics);
    if (!ValidateSchema(_suiteSchema, json, path, "$", diagnostics))
    {
      return null;
    }

    int version = GetRequiredInt(root, "schema_version", path, "$.schema_version", diagnostics);
    string id = GetRequiredString(root, "id", path, "$.id", diagnostics);
    string title = GetRequiredString(root, "title", path, "$.title", diagnostics);

    ValidateSchemaVersion(version, path, diagnostics);
    ValidateId(id, path, "$.id", diagnostics);

    List<string> referencedFiles = GetStringList(root, "referenced_files", path, "$.referenced_files", diagnostics);
    ValidateReferencedFiles(referencedFiles, path, approvedRoot, diagnostics);

    List<ExperimentDefinition> experiments = [];
    if (root.Children.TryGetValue(new YamlScalarNode("experiments"), out YamlNode? experimentsNode) &&
        experimentsNode is YamlSequenceNode sequence)
    {
      int index = 0;
      foreach (YamlNode item in sequence.Children)
      {
        if (item is not YamlMappingNode experimentNode)
        {
          diagnostics.Add(Error("SUITE011", "Embedded experiment must be a mapping.", path, item.Start, $"$.experiments[{index}]"));
          index++;
          continue;
        }

        ExperimentDefinition? experiment = MapExperiment(experimentNode, path, approvedRoot, $"$.experiments[{index}]", diagnostics);
        if (experiment is not null)
        {
          experiments.Add(experiment);
        }

        index++;
      }
    }

    return diagnostics.Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error && diagnostic.File == path)
      ? null
      : new SuiteDefinition(id, title, path, experiments, referencedFiles);
  }

  private ExperimentDefinition? LoadExperiment(string path, string approvedRoot, List<ExplorerDiagnostic> diagnostics)
  {
    YamlMappingNode? root = LoadRootMapping(path, diagnostics);
    return root is null ? null : MapExperiment(root, path, approvedRoot, "$", diagnostics);
  }

  private ExperimentDefinition? MapExperiment(
    YamlMappingNode root,
    string path,
    string approvedRoot,
    string jsonPath,
    List<ExplorerDiagnostic> diagnostics)
  {
    JsonNode json = ConvertToJson(root, path, jsonPath, diagnostics);
    if (!ValidateSchema(_experimentSchema, json, path, jsonPath, diagnostics))
    {
      return null;
    }

    int version = GetRequiredInt(root, "schema_version", path, $"{jsonPath}.schema_version", diagnostics);
    string id = GetRequiredString(root, "id", path, $"{jsonPath}.id", diagnostics);
    string title = GetRequiredString(root, "title", path, $"{jsonPath}.title", diagnostics);

    ValidateSchemaVersion(version, path, diagnostics);
    ValidateId(id, path, $"{jsonPath}.id", diagnostics);

    List<string> referencedFiles = GetStringList(root, "referenced_files", path, $"{jsonPath}.referenced_files", diagnostics);
    ValidateReferencedFiles(referencedFiles, path, approvedRoot, diagnostics);

    return new ExperimentDefinition(id, title, path, referencedFiles);
  }

  private static YamlMappingNode? LoadRootMapping(string path, List<ExplorerDiagnostic> diagnostics)
  {
    FileInfo file = new(path);
    if (file.Length > MaximumYamlBytes)
    {
      diagnostics.Add(Error("SUITE002", $"YAML file exceeds {MaximumYamlBytes} bytes.", path, null, "$"));
      return null;
    }

    try
    {
      string yamlText = File.ReadAllText(path);
      if (AliasTokenRegex().IsMatch(yamlText))
      {
        diagnostics.Add(Error("SUITE006", "YAML aliases and anchors are not supported.", path, null, "$"));
        return null;
      }

      using StringReader reader = new(yamlText);
      YamlStream yaml = new();
      yaml.Load(reader);

      if (yaml.Documents.Count != 1 || yaml.Documents[0].RootNode is not YamlMappingNode root)
      {
        diagnostics.Add(Error("SUITE003", "YAML file must contain one mapping document.", path, null, "$"));
        return null;
      }

      QuotaState state = new();
      CheckQuotas(root, path, "$", 0, state, diagnostics);
      return diagnostics.Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error && diagnostic.File == path)
        ? null
        : root;
    }
    catch (YamlException exception)
    {
      diagnostics.Add(Error("SUITE004", exception.Message, path, exception.Start, "$"));
      return null;
    }
  }

  private static void CheckQuotas(
    YamlNode node,
    string file,
    string jsonPath,
    int depth,
    QuotaState state,
    List<ExplorerDiagnostic> diagnostics)
  {
    if (depth > MaximumDepth)
    {
      diagnostics.Add(Error("SUITE005", $"YAML nesting exceeds {MaximumDepth}.", file, node.Start, jsonPath));
      return;
    }

    switch (node)
    {
      case { } when node.GetType().Name.Equals("YamlAliasNode", StringComparison.Ordinal):
        state.Aliases++;
        diagnostics.Add(Error("SUITE006", "YAML aliases are not supported.", file, node.Start, jsonPath));
        break;
      case YamlScalarNode scalar:
        if ((scalar.Value?.Length ?? 0) > MaximumStringLength)
        {
          diagnostics.Add(Error("SUITE007", $"YAML scalar exceeds {MaximumStringLength} characters.", file, node.Start, jsonPath));
        }

        break;
      case YamlSequenceNode sequence:
        state.CollectionItems += sequence.Children.Count;
        if (state.CollectionItems > MaximumCollectionItems)
        {
          diagnostics.Add(Error("SUITE008", $"YAML collections exceed {MaximumCollectionItems} items.", file, node.Start, jsonPath));
          return;
        }

        for (int index = 0; index < sequence.Children.Count; index++)
        {
          CheckQuotas(sequence.Children[index], file, $"{jsonPath}[{index}]", depth + 1, state, diagnostics);
        }

        break;
      case YamlMappingNode mapping:
        state.CollectionItems += mapping.Children.Count;
        if (state.CollectionItems > MaximumCollectionItems)
        {
          diagnostics.Add(Error("SUITE008", $"YAML collections exceed {MaximumCollectionItems} items.", file, node.Start, jsonPath));
          return;
        }

        foreach ((YamlNode key, YamlNode value) in mapping.Children)
        {
          string keyName = key is YamlScalarNode scalarKey ? scalarKey.Value ?? "<null>" : "<complex>";
          CheckQuotas(value, file, $"{jsonPath}.{keyName}", depth + 1, state, diagnostics);
        }

        break;
    }
  }

  private static JsonNode ConvertToJson(YamlNode node, string file, string jsonPath, List<ExplorerDiagnostic> diagnostics)
  {
    return node switch
    {
      YamlScalarNode scalar => ConvertScalar(scalar),
      YamlSequenceNode sequence => ConvertSequence(sequence, file, jsonPath, diagnostics),
      YamlMappingNode mapping => ConvertMapping(mapping, file, jsonPath, diagnostics),
      _ => JsonValue.Create(string.Empty)
    };
  }

  private static JsonValue ConvertScalar(YamlScalarNode scalar)
  {
    if (int.TryParse(scalar.Value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int number))
    {
      return JsonValue.Create(number);
    }

    if (bool.TryParse(scalar.Value, out bool boolean))
    {
      return JsonValue.Create(boolean);
    }

    return JsonValue.Create(scalar.Value ?? string.Empty);
  }

  private static JsonArray ConvertSequence(YamlSequenceNode sequence, string file, string jsonPath, List<ExplorerDiagnostic> diagnostics)
  {
    JsonArray array = [];
    for (int index = 0; index < sequence.Children.Count; index++)
    {
      array.Add(ConvertToJson(sequence.Children[index], file, $"{jsonPath}[{index}]", diagnostics));
    }

    return array;
  }

  private static JsonObject ConvertMapping(YamlMappingNode mapping, string file, string jsonPath, List<ExplorerDiagnostic> diagnostics)
  {
    JsonObject obj = [];
    foreach ((YamlNode key, YamlNode value) in mapping.Children)
    {
      if (key is not YamlScalarNode scalarKey || string.IsNullOrWhiteSpace(scalarKey.Value))
      {
        diagnostics.Add(Error("SUITE009", "YAML mapping keys must be non-empty scalars.", file, key.Start, jsonPath));
        continue;
      }

      obj[scalarKey.Value] = ConvertToJson(value, file, $"{jsonPath}.{scalarKey.Value}", diagnostics);
    }

    return obj;
  }

  private static bool ValidateSchema(
    JsonSchema schema,
    JsonNode node,
    string path,
    string jsonPath,
    List<ExplorerDiagnostic> diagnostics)
  {
    using JsonDocument document = JsonDocument.Parse(node.ToJsonString());
    EvaluationResults results = schema.Evaluate(document.RootElement);
    if (results.IsValid)
    {
      return true;
    }

    diagnostics.Add(Error("SUITE010", "YAML document does not match its JSON Schema.", path, null, jsonPath));
    return false;
  }

  private static int GetRequiredInt(
    YamlMappingNode root,
    string key,
    string file,
    string jsonPath,
    List<ExplorerDiagnostic> diagnostics)
  {
    string value = GetRequiredString(root, key, file, jsonPath, diagnostics);
    if (int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int result))
    {
      return result;
    }

    diagnostics.Add(Error("SUITE012", $"Required field '{key}' must be an integer.", file, root.Start, jsonPath));
    return 0;
  }

  private static string GetRequiredString(
    YamlMappingNode root,
    string key,
    string file,
    string jsonPath,
    List<ExplorerDiagnostic> diagnostics)
  {
    if (root.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? value) &&
        value is YamlScalarNode scalar &&
        !string.IsNullOrWhiteSpace(scalar.Value))
    {
      return scalar.Value;
    }

    diagnostics.Add(Error("SUITE013", $"Required field '{key}' is missing or empty.", file, root.Start, jsonPath));
    return string.Empty;
  }

  private static List<string> GetStringList(
    YamlMappingNode root,
    string key,
    string file,
    string jsonPath,
    List<ExplorerDiagnostic> diagnostics)
  {
    List<string> values = [];
    if (!root.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? node))
    {
      return values;
    }

    if (node is not YamlSequenceNode sequence)
    {
      diagnostics.Add(Error("SUITE014", $"Field '{key}' must be a sequence.", file, node.Start, jsonPath));
      return values;
    }

    int index = 0;
    foreach (YamlNode item in sequence.Children)
    {
      if (item is YamlScalarNode scalar && !string.IsNullOrWhiteSpace(scalar.Value))
      {
        values.Add(scalar.Value);
      }
      else
      {
        diagnostics.Add(Error("SUITE015", $"Field '{key}' entries must be non-empty strings.", file, item.Start, $"{jsonPath}[{index}]"));
      }

      index++;
    }

    return values;
  }

  private static void ValidateSchemaVersion(int version, string file, List<ExplorerDiagnostic> diagnostics)
  {
    if (version != 1)
    {
      diagnostics.Add(Error("SUITE016", $"Unsupported schema_version '{version}'.", file, null, "$.schema_version"));
    }
  }

  private static void ValidateId(string id, string file, string jsonPath, List<ExplorerDiagnostic> diagnostics)
  {
    if (!IdRegex().IsMatch(id))
    {
      diagnostics.Add(Error("SUITE017", $"ID '{id}' must be lowercase kebab-case.", file, null, jsonPath));
    }
  }

  private static void ValidateReferencedFiles(
    IEnumerable<string> relativePaths,
    string declaringFile,
    string approvedRoot,
    List<ExplorerDiagnostic> diagnostics)
  {
    string declaringDirectory = Path.GetDirectoryName(declaringFile) ?? approvedRoot;
    string root = Path.GetFullPath(approvedRoot);

    foreach (string relativePath in relativePaths)
    {
      string fullPath = Path.GetFullPath(Path.Combine(declaringDirectory, relativePath));
      if (!IsWithinRoot(fullPath, root))
      {
        diagnostics.Add(Error("SUITE018", $"Referenced file escapes the approved suite root: {relativePath}", declaringFile, null, "$.referenced_files"));
        continue;
      }

      if (!File.Exists(fullPath))
      {
        diagnostics.Add(Error("SUITE019", $"Referenced file does not exist: {relativePath}", declaringFile, null, "$.referenced_files"));
      }
    }
  }

  private static void ValidateDuplicateIds(
    IReadOnlyList<SuiteDefinition> suites,
    IReadOnlyList<ExperimentDefinition> standaloneExperiments,
    List<ExplorerDiagnostic> diagnostics)
  {
    foreach (IGrouping<string, SuiteDefinition> group in suites.GroupBy(static suite => suite.Id, StringComparer.Ordinal))
    {
      if (group.Count() > 1)
      {
        diagnostics.Add(Error("SUITE020", $"Duplicate suite ID: {group.Key}", group.First().SourceFile, null, "$.id"));
      }
    }

    IEnumerable<ExperimentDefinition> experiments = suites.SelectMany(static suite => suite.Experiments).Concat(standaloneExperiments);
    foreach (IGrouping<string, ExperimentDefinition> group in experiments.GroupBy(static experiment => experiment.Id, StringComparer.Ordinal))
    {
      if (group.Count() > 1)
      {
        diagnostics.Add(Error("SUITE021", $"Duplicate experiment ID: {group.Key}", group.First().SourceFile, null, "$.id"));
      }
    }
  }

  private static bool IsWithinRoot(string candidate, string root)
  {
    string normalizedRoot = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
    return candidate.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase);
  }

  private static ExplorerDiagnostic Error(string code, string message, string? file, Mark? mark, string path)
  {
    return new ExplorerDiagnostic(code, DiagnosticSeverity.Error, message, file, (int?)mark?.Line, (int?)mark?.Column, path);
  }

  private sealed class QuotaState
  {
    public int Aliases { get; set; }

    public int CollectionItems { get; set; }
  }

  [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
  private static partial Regex IdRegex();

  [GeneratedRegex(@"(^|\s)[&*][A-Za-z0-9_-]+", RegexOptions.CultureInvariant)]
  private static partial Regex AliasTokenRegex();
}
