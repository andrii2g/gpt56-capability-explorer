using System.CommandLine;
using System.CommandLine.Parsing;
using System.Text.Json;
using System.Text.Json.Serialization;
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

return rootCommand.Parse(args).Invoke();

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
internal sealed partial class SpikeJsonContext : JsonSerializerContext;
