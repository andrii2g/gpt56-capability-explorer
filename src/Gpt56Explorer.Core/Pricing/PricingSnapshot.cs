namespace Gpt56Explorer.Core.Pricing;

/// <summary>
/// Dated provider pricing snapshot.
/// </summary>
public sealed record PricingSnapshot(
  string Id,
  string Provider,
  string Currency,
  DateOnly EffectiveFrom,
  string Source,
  IReadOnlyDictionary<string, ModelPrice> Models);
