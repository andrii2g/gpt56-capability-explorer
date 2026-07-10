namespace Gpt56Explorer.Core.Pricing;

/// <summary>
/// Calculates estimated token cost from a dated pricing snapshot.
/// </summary>
public static class CostEstimator
{
  /// <summary>
  /// Estimates cost for one model usage payload.
  /// </summary>
  public static CostEstimate Estimate(ModelPrice price, TokenUsage usage)
  {
    long regularInputTokens = Math.Max(usage.InputTokens - usage.CachedInputTokens - usage.CacheWriteTokens, 0);
    decimal inputRate = price.InputPerMillion / 1_000_000m;
    decimal cachedRate = price.CachedInputPerMillion / 1_000_000m;
    decimal outputRate = price.OutputPerMillion / 1_000_000m;

    return new CostEstimate(
      RegularInputCostUsd: regularInputTokens * inputRate,
      CachedReadCostUsd: usage.CachedInputTokens * cachedRate,
      CacheWriteCostUsd: usage.CacheWriteTokens * inputRate * price.CacheWriteMultiplier,
      OutputCostUsd: usage.OutputTokens * outputRate);
  }

  /// <summary>
  /// Converts USD to integer micro-USD using deterministic midpoint handling.
  /// </summary>
  public static long ToMicroUsd(decimal usd)
  {
    return checked((long)Math.Round(usd * 1_000_000m, MidpointRounding.AwayFromZero));
  }
}
