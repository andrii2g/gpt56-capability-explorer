using Gpt56Explorer.Core.Diagnostics;

namespace Gpt56Explorer.Core.Suites;

/// <summary>
/// Result of deterministic suite loading.
/// </summary>
public sealed record SuiteLoadResult(
  IReadOnlyList<SuiteDefinition> Suites,
  IReadOnlyList<ExperimentDefinition> StandaloneExperiments,
  IReadOnlyList<ExplorerDiagnostic> Diagnostics)
{
  /// <summary>
  /// Indicates whether no error diagnostics were emitted.
  /// </summary>
  public bool IsValid => Diagnostics.All(static diagnostic => diagnostic.Severity != DiagnosticSeverity.Error);
}
