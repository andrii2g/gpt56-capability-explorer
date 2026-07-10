namespace Gpt56Explorer.Cli.ConfigLoading;

internal static class SafeEnvironmentRenderer
{
  public static IReadOnlyList<string> Render()
  {
    return
    [
      $"OPENAI_API_KEY={Presence("OPENAI_API_KEY")}",
      $"OPENAI_BASE_URL={SafeValue("OPENAI_BASE_URL")}",
      $"OPENAI_PROJECT_ID={Presence("OPENAI_PROJECT_ID")}",
      $"OPENAI_ORGANIZATION_ID={Presence("OPENAI_ORGANIZATION_ID")}"
    ];
  }

  private static string Presence(string name)
  {
    return string.IsNullOrEmpty(Environment.GetEnvironmentVariable(name)) ? "absent" : "present";
  }

  private static string SafeValue(string name)
  {
    string? value = Environment.GetEnvironmentVariable(name);
    return string.IsNullOrWhiteSpace(value) ? "default" : value;
  }
}
