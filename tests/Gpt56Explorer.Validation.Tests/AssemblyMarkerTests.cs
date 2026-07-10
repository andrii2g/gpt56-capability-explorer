namespace Gpt56Explorer.Validation.Tests;

public sealed class AssemblyMarkerTests
{
  [Fact]
  public void ValidationMarkerIsAvailable()
  {
    Assert.Equal("Gpt56Explorer.Validation", typeof(Gpt56Explorer.Validation.AssemblyMarker).Namespace);
  }
}
