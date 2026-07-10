namespace Gpt56Explorer.Core.Suites;

/// <summary>
/// Minimal immutable suite definition loaded during WP-010.
/// </summary>
public sealed record SuiteDefinition(
  string Id,
  string Title,
  string SourceFile,
  IReadOnlyList<ExperimentDefinition> Experiments,
  IReadOnlyList<string> ReferencedFiles);
