using Gpt56Explorer.Core.Models;
using Gpt56Explorer.Core.Pricing;
using YamlDotNet.RepresentationModel;

namespace Gpt56Explorer.Cli.ConfigLoading;

internal static class ModelConfigLoader
{
  public static IReadOnlyList<ModelProfile> LoadModels(string path)
  {
    YamlMappingNode root = LoadMapping(path);
    YamlSequenceNode models = GetSequence(root, "models");
    List<ModelProfile> profiles = [];

    foreach (YamlMappingNode model in models.Children.OfType<YamlMappingNode>())
    {
      YamlMappingNode limits = GetMapping(model, "limits");
      YamlMappingNode capabilities = GetMapping(model, "capabilities");
      profiles.Add(new ModelProfile(
        Key: GetString(model, "key"),
        Provider: GetString(model, "provider"),
        ModelId: GetString(model, "model_id"),
        DisplayName: GetString(model, "display_name"),
        Enabled: GetBool(model, "enabled", defaultValue: true),
        Limits: new ModelLimits(
          ContextTokens: GetInt(limits, "context_tokens"),
          MaximumOutputTokens: GetInt(limits, "maximum_output_tokens")),
        Capabilities: new ModelCapabilities(
          TextInput: GetBool(capabilities, "text_input"),
          ImageInput: GetBool(capabilities, "image_input"),
          StructuredOutput: GetBool(capabilities, "structured_output"),
          DirectFunctionTools: GetBool(capabilities, "direct_function_tools"),
          ProgrammaticToolCalling: GetBool(capabilities, "programmatic_tool_calling"),
          MultiAgentBeta: GetBool(capabilities, "multi_agent_beta"),
          ReasoningEfforts: GetStringList(capabilities, "reasoning_efforts"),
          ReasoningModes: GetStringList(capabilities, "reasoning_modes"))));
    }

    return profiles.OrderBy(static profile => profile.Key, StringComparer.Ordinal).ToArray();
  }

  public static IReadOnlyList<PricingSnapshot> LoadPricing(string path)
  {
    YamlMappingNode root = LoadMapping(path);
    YamlSequenceNode snapshots = GetSequence(root, "pricing_snapshots");
    List<PricingSnapshot> result = [];

    foreach (YamlMappingNode snapshot in snapshots.Children.OfType<YamlMappingNode>())
    {
      YamlMappingNode models = GetMapping(snapshot, "models");
      Dictionary<string, ModelPrice> prices = new(StringComparer.Ordinal);
      foreach ((YamlNode key, YamlNode value) in models.Children)
      {
        string modelId = ((YamlScalarNode)key).Value ?? string.Empty;
        YamlMappingNode price = (YamlMappingNode)value;
        prices[modelId] = new ModelPrice(
          ModelId: modelId,
          InputPerMillion: GetDecimal(price, "input_per_million"),
          CachedInputPerMillion: GetDecimal(price, "cached_input_per_million"),
          CacheWriteMultiplier: GetDecimal(price, "cache_write_multiplier"),
          OutputPerMillion: GetDecimal(price, "output_per_million"));
      }

      result.Add(new PricingSnapshot(
        Id: GetString(snapshot, "id"),
        Provider: GetString(snapshot, "provider"),
        Currency: GetString(snapshot, "currency"),
        EffectiveFrom: DateOnly.Parse(GetString(snapshot, "effective_from"), System.Globalization.CultureInfo.InvariantCulture),
        Source: GetString(snapshot, "source"),
        Models: prices));
    }

    return result.OrderBy(static snapshot => snapshot.Id, StringComparer.Ordinal).ToArray();
  }

  private static YamlMappingNode LoadMapping(string path)
  {
    using StreamReader reader = File.OpenText(path);
    YamlStream yaml = new();
    yaml.Load(reader);
    return (YamlMappingNode)yaml.Documents[0].RootNode;
  }

  private static YamlMappingNode GetMapping(YamlMappingNode node, string key)
  {
    return (YamlMappingNode)node.Children[new YamlScalarNode(key)];
  }

  private static YamlSequenceNode GetSequence(YamlMappingNode node, string key)
  {
    return (YamlSequenceNode)node.Children[new YamlScalarNode(key)];
  }

  private static string GetString(YamlMappingNode node, string key)
  {
    return ((YamlScalarNode)node.Children[new YamlScalarNode(key)]).Value ?? string.Empty;
  }

  private static int GetInt(YamlMappingNode node, string key)
  {
    return int.Parse(GetString(node, key), System.Globalization.CultureInfo.InvariantCulture);
  }

  private static decimal GetDecimal(YamlMappingNode node, string key)
  {
    return decimal.Parse(GetString(node, key), System.Globalization.CultureInfo.InvariantCulture);
  }

  private static bool GetBool(YamlMappingNode node, string key, bool defaultValue = false)
  {
    if (!node.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? value))
    {
      return defaultValue;
    }

    return bool.Parse(((YamlScalarNode)value).Value ?? bool.FalseString);
  }

  private static string[] GetStringList(YamlMappingNode node, string key)
  {
    if (!node.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? value))
    {
      return [];
    }

    return ((YamlSequenceNode)value).Children
      .OfType<YamlScalarNode>()
      .Select(static item => item.Value ?? string.Empty)
      .Where(static item => item.Length > 0)
      .ToArray();
  }
}
