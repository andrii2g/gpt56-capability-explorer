namespace Gpt56Explorer.Core.Models;

/// <summary>
/// Configured model profile.
/// </summary>
public sealed record ModelProfile(
  string Key,
  string Provider,
  string ModelId,
  string DisplayName,
  bool Enabled,
  ModelLimits Limits,
  ModelCapabilities Capabilities);
