namespace Gpt56Explorer.Core.Pricing;

/// <summary>
/// Token price snapshot for one API model ID.
/// </summary>
public sealed record ModelPrice(
  string ModelId,
  decimal InputPerMillion,
  decimal CachedInputPerMillion,
  decimal CacheWriteMultiplier,
  decimal OutputPerMillion);
