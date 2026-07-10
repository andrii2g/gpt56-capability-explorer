namespace Gpt56Explorer.Core.Diagnostics;

/// <summary>
/// Stable diagnostic emitted by validation and loading operations.
/// </summary>
public sealed record ExplorerDiagnostic(
  string Code,
  DiagnosticSeverity Severity,
  string Message,
  string? File,
  int? Line,
  int? Column,
  string Path);
