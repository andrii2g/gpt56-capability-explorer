namespace Gpt56Explorer.Core.Pricing;

/// <summary>
/// Token usage details used for estimated-cost calculation.
/// </summary>
public sealed record TokenUsage(
  long InputTokens,
  long CachedInputTokens,
  long CacheWriteTokens,
  long OutputTokens);
