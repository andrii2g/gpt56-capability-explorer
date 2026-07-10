namespace Gpt56Explorer.Core.Pricing;

/// <summary>
/// Estimated token cost in USD.
/// </summary>
public sealed record CostEstimate(
  decimal RegularInputCostUsd,
  decimal CachedReadCostUsd,
  decimal CacheWriteCostUsd,
  decimal OutputCostUsd)
{
  /// <summary>
  /// Total estimated cost in USD.
  /// </summary>
  public decimal TotalUsd => RegularInputCostUsd + CachedReadCostUsd + CacheWriteCostUsd + OutputCostUsd;
}
