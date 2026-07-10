namespace Gpt56Explorer.Core.Models;

/// <summary>
/// Declared model capabilities loaded from configuration.
/// </summary>
public sealed record ModelCapabilities(
  bool TextInput,
  bool ImageInput,
  bool StructuredOutput,
  bool DirectFunctionTools,
  bool ProgrammaticToolCalling,
  bool MultiAgentBeta,
  IReadOnlyList<string> ReasoningEfforts,
  IReadOnlyList<string> ReasoningModes);
