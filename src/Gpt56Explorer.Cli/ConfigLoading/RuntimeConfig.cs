namespace Gpt56Explorer.Cli.ConfigLoading;

internal sealed record RuntimeConfig(
  string? BaseUrl,
  string? ProjectId,
  string? OrganizationId,
  string? ApiKey);

internal static class RuntimeConfigResolver
{
  public static RuntimeConfig Resolve(
    RuntimeConfig defaults,
    RuntimeConfig user,
    RuntimeConfig repository,
    RuntimeConfig environment,
    RuntimeConfig cli)
  {
    return new RuntimeConfig(
      BaseUrl: First(cli.BaseUrl, environment.BaseUrl, repository.BaseUrl, user.BaseUrl, defaults.BaseUrl),
      ProjectId: First(cli.ProjectId, environment.ProjectId, repository.ProjectId, user.ProjectId, defaults.ProjectId),
      OrganizationId: First(cli.OrganizationId, environment.OrganizationId, repository.OrganizationId, user.OrganizationId, defaults.OrganizationId),
      ApiKey: First(cli.ApiKey, environment.ApiKey, repository.ApiKey, user.ApiKey, defaults.ApiKey));
  }

  public static RuntimeConfig FromEnvironment()
  {
    return new RuntimeConfig(
      BaseUrl: Environment.GetEnvironmentVariable("OPENAI_BASE_URL"),
      ProjectId: Environment.GetEnvironmentVariable("OPENAI_PROJECT_ID"),
      OrganizationId: Environment.GetEnvironmentVariable("OPENAI_ORGANIZATION_ID"),
      ApiKey: Environment.GetEnvironmentVariable("OPENAI_API_KEY"));
  }

  private static string? First(params string?[] values)
  {
    return values.FirstOrDefault(static value => !string.IsNullOrWhiteSpace(value));
  }
}
