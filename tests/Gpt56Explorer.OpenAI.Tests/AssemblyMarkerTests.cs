namespace Gpt56Explorer.OpenAI.Tests;

public sealed class AssemblyMarkerTests
{
  [Fact]
  public void OpenAIMarkerIsAvailable()
  {
    Assert.Equal("Gpt56Explorer.OpenAI", typeof(Gpt56Explorer.OpenAI.AssemblyMarker).Namespace);
  }
}
