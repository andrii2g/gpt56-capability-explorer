using Gpt56Explorer.Cli.ConfigLoading;
using Gpt56Explorer.Core.Models;
using Gpt56Explorer.Core.Pricing;

namespace Gpt56Explorer.Cli.Tests;

public sealed class ModelConfigLoaderTests
{
  [Fact]
  public void SeedModelsLoadInDeterministicOrder()
  {
    IReadOnlyList<ModelProfile> models = ModelConfigLoader.LoadModels(Path.Combine(FindRepositoryRoot(), "configuration", "models.yaml"));

    Assert.Equal(["gpt55", "gpt56-luna", "gpt56-sol", "gpt56-terra"], models.Select(static model => model.Key));
    Assert.Contains(models, static model => model.Key == "gpt56-sol" && model.Capabilities.ReasoningEfforts.Contains("max", StringComparer.Ordinal));
  }

  [Fact]
  public void SeedPricingLoadsLatestSnapshot()
  {
    IReadOnlyList<PricingSnapshot> snapshots = ModelConfigLoader.LoadPricing(Path.Combine(FindRepositoryRoot(), "configuration", "pricing.yaml"));

    PricingSnapshot snapshot = Assert.Single(snapshots);
    Assert.Equal("openai-2026-07-09", snapshot.Id);
    Assert.True(PricingLookup.TryGetPrice(snapshot, "gpt-5.6-sol", out ModelPrice? price));
    Assert.Equal(32m, price.OutputPerMillion);
  }

  [Fact]
  public void SafeEnvironmentDoesNotRenderApiKeyValue()
  {
    string? previous = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
    try
    {
      Environment.SetEnvironmentVariable("OPENAI_API_KEY", "sk-test-secret");

      string rendered = string.Join("\n", SafeEnvironmentRenderer.Render());

      Assert.Contains("OPENAI_API_KEY=present", rendered, StringComparison.Ordinal);
      Assert.DoesNotContain("sk-test-secret", rendered, StringComparison.Ordinal);
    }
    finally
    {
      Environment.SetEnvironmentVariable("OPENAI_API_KEY", previous);
    }
  }

  [Fact]
  public void RuntimeConfigUsesDocumentedPrecedence()
  {
    RuntimeConfig resolved = RuntimeConfigResolver.Resolve(
      defaults: new RuntimeConfig("default-url", "default-project", "default-org", "default-key"),
      user: new RuntimeConfig("user-url", "user-project", "user-org", "user-key"),
      repository: new RuntimeConfig("repo-url", "repo-project", "repo-org", "repo-key"),
      environment: new RuntimeConfig("env-url", "env-project", "env-org", "env-key"),
      cli: new RuntimeConfig("cli-url", null, string.Empty, null));

    Assert.Equal("cli-url", resolved.BaseUrl);
    Assert.Equal("env-project", resolved.ProjectId);
    Assert.Equal("env-org", resolved.OrganizationId);
    Assert.Equal("env-key", resolved.ApiKey);
  }

  private static string FindRepositoryRoot()
  {
    DirectoryInfo? current = new(AppContext.BaseDirectory);
    while (current is not null)
    {
      if (File.Exists(System.IO.Path.Combine(current.FullName, "Gpt56CapabilityExplorer.slnx")))
      {
        return current.FullName;
      }

      current = current.Parent;
    }

    throw new DirectoryNotFoundException("Could not find repository root.");
  }
}
