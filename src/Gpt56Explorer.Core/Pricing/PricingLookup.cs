namespace Gpt56Explorer.Core.Pricing;

/// <summary>
/// Looks up model prices in a dated snapshot.
/// </summary>
public static class PricingLookup
{
  /// <summary>
  /// Returns a price for the requested model ID when present.
  /// </summary>
  public static bool TryGetPrice(PricingSnapshot snapshot, string modelId, out ModelPrice price)
  {
    return snapshot.Models.TryGetValue(modelId, out price!);
  }
}
