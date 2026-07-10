namespace Gpt56Explorer.Storage.Tests;

public sealed class AssemblyMarkerTests
{
  [Fact]
  public void StorageMarkerIsAvailable()
  {
    Assert.Equal("Gpt56Explorer.Storage", typeof(Gpt56Explorer.Storage.AssemblyMarker).Namespace);
  }
}
