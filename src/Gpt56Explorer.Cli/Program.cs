using System.CommandLine;
using System.CommandLine.Parsing;
using System.Text.Json;
using System.Text.Json.Serialization;
using Gpt56Explorer.Cli.SuiteLoading;
using Gpt56Explorer.Core.Diagnostics;
using Gpt56Explorer.Core.Suites;
using Json.Schema;
using Microsoft.Data.Sqlite;
using SQLitePCL;
using YamlDotNet.RepresentationModel;

RootCommand rootCommand = new("Reproducible benchmark harness for GPT-5.6 capability experiments.");

Command versionCommand = new("version", "Print version and runtime information.");
versionCommand.SetAction(parseResult =>
{
  parseResult.InvocationConfiguration.Output.WriteLine(VersionReporter.GetVersionLine());
});
rootCommand.Subcommands.Add(versionCommand);

Option<string> nameOption = new("--name")
{
  Description = "Name to pass through the dependency spike.",
  DefaultValueFactory = _ => "codex"
};

Command spikeCommand = new("spike", "Run the WP-000 Native AOT dependency spike.");
spikeCommand.Options.Add(nameOption);
spikeCommand.SetAction(parseResult =>
{
  string name = parseResult.GetValue(nameOption) ?? "codex";
  SpikeResult result = DependencySpike.Run(name);
  parseResult.InvocationConfiguration.Output.WriteLine(
    JsonSerializer.Serialize(result, SpikeJsonContext.Default.SpikeResult));
});
rootCommand.Subcommands.Add(spikeCommand);
rootCommand.Subcommands.Add(CreateSuiteCommand());

return rootCommand.Parse(args).Invoke();

static Command CreateSuiteCommand()
{
  Command suiteCommand = new("suite", "Inspect and validate local experiment suites.");
  Option<string> rootOption = new("--root")
  {
    Description = "Suite root directory.",
    DefaultValueFactory = _ => "suites"
  };

  Command listCommand = new("list", "List loaded suites.");
  listCommand.Options.Add(rootOption);
  listCommand.SetAction(parseResult =>
  {
    SuiteLoadResult result = LoadSuites(parseResult.GetValue(rootOption) ?? "suites");
    foreach (SuiteDefinition suite in result.Suites)
    {
      parseResult.InvocationConfiguration.Output.WriteLine($"{suite.Id}\t{suite.Title}\t{suite.Experiments.Count}");
    }

    WriteDiagnostics(parseResult, result.Diagnostics);
    return result.IsValid ? 0 : 2;
  });

  Option<string> idOption = new("--id")
  {
    Description = "Suite ID to show."
  };
  idOption.Required = true;

  Command showCommand = new("show", "Show one loaded suite.");
  showCommand.Options.Add(rootOption);
  showCommand.Options.Add(idOption);
  showCommand.SetAction(parseResult =>
  {
    SuiteLoadResult result = LoadSuites(parseResult.GetValue(rootOption) ?? "suites");
    string id = parseResult.GetValue(idOption) ?? string.Empty;
    SuiteDefinition? suite = result.Suites.FirstOrDefault(candidate => candidate.Id.Equals(id, StringComparison.Ordinal));
    if (suite is null)
    {
      parseResult.InvocationConfiguration.Error.WriteLine($"SUITE022: Suite not found: {id}");
      return 2;
    }

    parseResult.InvocationConfiguration.Output.WriteLine(JsonSerializer.Serialize(suite, SpikeJsonContext.Default.SuiteDefinition));
    WriteDiagnostics(parseResult, result.Diagnostics);
    return result.IsValid ? 0 : 2;
  });

  Option<bool> allOption = new("--all")
  {
    Description = "Validate all discovered suites.",
    DefaultValueFactory = _ => false
  };

  Command validateCommand = new("validate", "Validate loaded suites.");
  validateCommand.Options.Add(rootOption);
  validateCommand.Options.Add(allOption);
  validateCommand.SetAction(parseResult =>
  {
    SuiteLoadResult result = LoadSuites(parseResult.GetValue(rootOption) ?? "suites");
    WriteDiagnostics(parseResult, result.Diagnostics);
    parseResult.InvocationConfiguration.Output.WriteLine(result.IsValid
      ? $"Valid: {result.Suites.Count} suites, {result.Suites.Sum(static suite => suite.Experiments.Count) + result.StandaloneExperiments.Count} experiments"
      : "Invalid suites");
    return result.IsValid ? 0 : 2;
  });

  suiteCommand.Subcommands.Add(listCommand);
  suiteCommand.Subcommands.Add(showCommand);
  suiteCommand.Subcommands.Add(validateCommand);
  return suiteCommand;
}

static SuiteLoadResult LoadSuites(string root)
{
  string repositoryRoot = FindRepositoryRoot(AppContext.BaseDirectory);
  SuiteLoader loader = new(repositoryRoot);
  string suiteRoot = Path.GetFullPath(Path.Combine(repositoryRoot, root));
  return loader.Load(suiteRoot);
}

static string FindRepositoryRoot(string startDirectory)
{
  DirectoryInfo? current = new(startDirectory);
  while (current is not null)
  {
    if (File.Exists(Path.Combine(current.FullName, "Gpt56CapabilityExplorer.slnx")) &&
        Directory.Exists(Path.Combine(current.FullName, "schemas")))
    {
      return current.FullName;
    }

    current = current.Parent;
  }

  return Directory.GetCurrentDirectory();
}

static void WriteDiagnostics(ParseResult parseResult, IReadOnlyList<ExplorerDiagnostic> diagnostics)
{
  foreach (ExplorerDiagnostic diagnostic in diagnostics.OrderBy(static item => item.File, StringComparer.Ordinal).ThenBy(static item => item.Path, StringComparer.Ordinal))
  {
    string location = diagnostic.File is null ? string.Empty : $"{diagnostic.File}:{diagnostic.Line ?? 0}:{diagnostic.Column ?? 0}: ";
    parseResult.InvocationConfiguration.Error.WriteLine($"{location}{diagnostic.Code}: {diagnostic.Message} ({diagnostic.Path})");
  }
}

internal static class VersionReporter
{
  public static string GetVersionLine()
  {
    Version? version = typeof(VersionReporter).Assembly.GetName().Version;
    string productVersion = version is null ? "0.1.0" : version.ToString(3);
    return $"gpt56-explorer {productVersion} ({System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier})";
  }
}

internal static class DependencySpike
{
  public static SpikeResult Run(string name)
  {
    string yamlName = ReadNameFromYaml(name);
    bool jsonSchemaValid = ValidateJsonSchema(yamlName);
    int sqliteValue = QuerySqlite();
    string serialized = JsonSerializer.Serialize(
      new SpikePayload(yamlName, sqliteValue),
      SpikeJsonContext.Default.SpikePayload);

    return new SpikeResult(
      YamlParsed: yamlName == name,
      JsonSchemaValid: jsonSchemaValid,
      SqliteValue: sqliteValue,
      CommandLineName: name,
      SourceGeneratedJson: serialized.Contains(yamlName, StringComparison.Ordinal));
  }

  private static string ReadNameFromYaml(string name)
  {
    YamlStream yaml = new();
    yaml.Load(new StringReader($"name: {name}"));

    YamlMappingNode mapping = (YamlMappingNode)yaml.Documents[0].RootNode;
    YamlScalarNode key = new("name");
    YamlScalarNode value = (YamlScalarNode)mapping.Children[key];
    return value.Value ?? string.Empty;
  }

  private static bool ValidateJsonSchema(string name)
  {
    JsonSchema schema = JsonSchema.FromText("""
      {
        "type": "object",
        "required": ["Name"],
        "properties": {
          "Name": { "type": "string", "minLength": 1 }
        }
      }
      """);

    JsonDocument document = JsonDocument.Parse(
      JsonSerializer.Serialize(new SpikeName(name), SpikeJsonContext.Default.SpikeName));
    EvaluationResults results = schema.Evaluate(document.RootElement);
    return results.IsValid;
  }

  private static int QuerySqlite()
  {
    Batteries_V2.Init();
    using SqliteConnection connection = new("Data Source=:memory:");
    connection.Open();

    using SqliteCommand create = connection.CreateCommand();
    create.CommandText = "CREATE TABLE spike(value INTEGER NOT NULL); INSERT INTO spike(value) VALUES (56);";
    create.ExecuteNonQuery();

    using SqliteCommand query = connection.CreateCommand();
    query.CommandText = "SELECT value FROM spike;";
    object? value = query.ExecuteScalar();
    return Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);
  }
}

internal sealed record SpikeName(string Name);

internal sealed record SpikePayload(string Name, int Value);

internal sealed record SpikeResult(
  bool YamlParsed,
  bool JsonSchemaValid,
  int SqliteValue,
  string CommandLineName,
  bool SourceGeneratedJson);

[JsonSerializable(typeof(SpikeName))]
[JsonSerializable(typeof(SpikePayload))]
[JsonSerializable(typeof(SpikeResult))]
[JsonSerializable(typeof(SuiteDefinition))]
[JsonSerializable(typeof(ExperimentDefinition))]
internal sealed partial class SpikeJsonContext : JsonSerializerContext;
