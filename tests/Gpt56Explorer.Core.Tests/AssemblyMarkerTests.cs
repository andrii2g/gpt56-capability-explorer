namespace Gpt56Explorer.Core.Tests;

public sealed class AssemblyMarkerTests
{
  [Fact]
  public void CoreMarkerIsAvailable()
  {
    Assert.Equal("Gpt56Explorer.Core", typeof(Gpt56Explorer.Core.AssemblyMarker).Namespace);
  }
}
