using Gpt56Explorer.Core.Pricing;

namespace Gpt56Explorer.Core.Tests;

public sealed class CostEstimatorTests
{
  [Fact]
  public void EstimatesUncachedCachedCacheWriteAndOutputCost()
  {
    ModelPrice price = new(
      ModelId: "gpt-5.6-sol",
      InputPerMillion: 8m,
      CachedInputPerMillion: 2m,
      CacheWriteMultiplier: 1.25m,
      OutputPerMillion: 32m);
    TokenUsage usage = new(
      InputTokens: 1_000_000,
      CachedInputTokens: 100_000,
      CacheWriteTokens: 200_000,
      OutputTokens: 50_000);

    CostEstimate estimate = CostEstimator.Estimate(price, usage);

    Assert.Equal(5.6m, estimate.RegularInputCostUsd);
    Assert.Equal(0.2m, estimate.CachedReadCostUsd);
    Assert.Equal(2.0m, estimate.CacheWriteCostUsd);
    Assert.Equal(1.6m, estimate.OutputCostUsd);
    Assert.Equal(9.4m, estimate.TotalUsd);
  }

  [Fact]
  public void ConvertsUsdToMicroUsdDeterministically()
  {
    Assert.Equal(1_234_568, CostEstimator.ToMicroUsd(1.2345675m));
  }

  [Fact]
  public void ReportsMissingPrice()
  {
    PricingSnapshot snapshot = new(
      Id: "test",
      Provider: "openai",
      Currency: "USD",
      EffectiveFrom: new DateOnly(2026, 7, 9),
      Source: "test",
      Models: new Dictionary<string, ModelPrice>(StringComparer.Ordinal));

    Assert.False(PricingLookup.TryGetPrice(snapshot, "missing-model", out _));
  }
}
