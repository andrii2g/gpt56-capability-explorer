using Gpt56Explorer.Core.Diagnostics;
using Gpt56Explorer.Core.Models;

namespace Gpt56Explorer.Core.Tests;

public sealed class ModelCompatibilityTests
{
  [Fact]
  public void RejectsDisabledModelUnsupportedEffortAndUnsupportedMode()
  {
    ModelProfile profile = new(
      Key: "gpt55",
      Provider: "openai",
      ModelId: "gpt-5.5",
      DisplayName: "GPT-5.5",
      Enabled: false,
      Limits: new ModelLimits(1_000_000, 128_000),
      Capabilities: new ModelCapabilities(
        TextInput: true,
        ImageInput: false,
        StructuredOutput: true,
        DirectFunctionTools: true,
        ProgrammaticToolCalling: false,
        MultiAgentBeta: false,
        ReasoningEfforts: ["none", "low", "medium"],
        ReasoningModes: ["standard"]));

    IReadOnlyList<ExplorerDiagnostic> diagnostics = ModelCompatibility.Validate(profile, "max", "pro");

    Assert.Contains(diagnostics, static diagnostic => diagnostic.Code == "MODEL001");
    Assert.Contains(diagnostics, static diagnostic => diagnostic.Code == "MODEL002");
    Assert.Contains(diagnostics, static diagnostic => diagnostic.Code == "MODEL003");
  }

  [Fact]
  public void AcceptsEnabledSupportedEffortAndMode()
  {
    ModelProfile profile = new(
      Key: "gpt56-sol",
      Provider: "openai",
      ModelId: "gpt-5.6-sol",
      DisplayName: "GPT-5.6 Sol",
      Enabled: true,
      Limits: new ModelLimits(1_050_000, 128_000),
      Capabilities: new ModelCapabilities(
        TextInput: true,
        ImageInput: true,
        StructuredOutput: true,
        DirectFunctionTools: true,
        ProgrammaticToolCalling: true,
        MultiAgentBeta: true,
        ReasoningEfforts: ["none", "low", "medium", "high", "xhigh", "max"],
        ReasoningModes: ["standard", "pro"]));

    Assert.Empty(ModelCompatibility.Validate(profile, "max", "pro"));
  }
}
