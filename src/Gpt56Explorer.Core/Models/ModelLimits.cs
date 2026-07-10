namespace Gpt56Explorer.Core.Models;

/// <summary>
/// Token limits declared for a model profile.
/// </summary>
public sealed record ModelLimits(int ContextTokens, int MaximumOutputTokens);
