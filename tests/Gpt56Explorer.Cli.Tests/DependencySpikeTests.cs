namespace Gpt56Explorer.Cli.Tests;

public sealed class DependencySpikeTests
{
  [Fact]
  public void SpikeExercisesRequiredDependencies()
  {
    SpikeResult result = DependencySpike.Run("wp-000");

    Assert.True(result.YamlParsed);
    Assert.True(result.JsonSchemaValid);
    Assert.Equal(56, result.SqliteValue);
    Assert.Equal("wp-000", result.CommandLineName);
    Assert.True(result.SourceGeneratedJson);
  }
}
