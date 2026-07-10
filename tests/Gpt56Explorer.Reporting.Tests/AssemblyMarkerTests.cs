namespace Gpt56Explorer.Reporting.Tests;

public sealed class AssemblyMarkerTests
{
  [Fact]
  public void ReportingMarkerIsAvailable()
  {
    Assert.Equal("Gpt56Explorer.Reporting", typeof(Gpt56Explorer.Reporting.AssemblyMarker).Namespace);
  }
}
