namespace Gpt56Explorer.Core.Suites;

/// <summary>
/// Minimal immutable experiment definition loaded during WP-010.
/// </summary>
public sealed record ExperimentDefinition(
  string Id,
  string Title,
  string SourceFile,
  IReadOnlyList<string> ReferencedFiles);
