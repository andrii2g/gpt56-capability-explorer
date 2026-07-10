namespace Gpt56Explorer.EndToEnd.Tests;

public sealed class SolutionSmokeTests
{
  [Fact]
  public void CliVersionReporterReturnsProductName()
  {
    Assert.StartsWith("gpt56-explorer", VersionReporter.GetVersionLine(), StringComparison.Ordinal);
  }
}
