using Gpt56Explorer.Core.Diagnostics;

namespace Gpt56Explorer.Core.Models;

/// <summary>
/// Validates requested model execution settings against a profile.
/// </summary>
public static class ModelCompatibility
{
  /// <summary>
  /// Returns compatibility diagnostics for a requested effort and mode.
  /// </summary>
  public static IReadOnlyList<ExplorerDiagnostic> Validate(ModelProfile profile, string reasoningEffort, string reasoningMode)
  {
    List<ExplorerDiagnostic> diagnostics = [];
    if (!profile.Enabled)
    {
      diagnostics.Add(Error("MODEL001", $"Model profile '{profile.Key}' is disabled."));
    }

    if (!profile.Capabilities.ReasoningEfforts.Contains(reasoningEffort, StringComparer.Ordinal))
    {
      diagnostics.Add(Error("MODEL002", $"Model '{profile.Key}' does not support reasoning effort '{reasoningEffort}'."));
    }

    if (!profile.Capabilities.ReasoningModes.Contains(reasoningMode, StringComparer.Ordinal))
    {
      diagnostics.Add(Error("MODEL003", $"Model '{profile.Key}' does not support reasoning mode '{reasoningMode}'."));
    }

    return diagnostics;
  }

  private static ExplorerDiagnostic Error(string code, string message)
  {
    return new ExplorerDiagnostic(code, DiagnosticSeverity.Error, message, null, null, null, "$");
  }
}
