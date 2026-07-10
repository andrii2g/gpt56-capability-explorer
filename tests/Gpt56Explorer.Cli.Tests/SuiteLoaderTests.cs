using Gpt56Explorer.Cli.SuiteLoading;
using Gpt56Explorer.Core.Suites;

namespace Gpt56Explorer.Cli.Tests;

public sealed class SuiteLoaderTests
{
  [Fact]
  public void ValidSuitesLoadInDeterministicOrder()
  {
    using TemporarySuiteRoot root = new();
    root.Write("b/suite.yaml", """
      schema_version: 1
      id: beta-suite
      title: Beta Suite
      """);
    root.Write("a/suite.yaml", """
      schema_version: 1
      id: alpha-suite
      title: Alpha Suite
      experiments:
        - schema_version: 1
          id: alpha-experiment
          title: Alpha Experiment
      """);

    SuiteLoadResult result = CreateLoader().Load(root.Path);

    Assert.True(result.IsValid);
    Assert.Equal(["alpha-suite", "beta-suite"], result.Suites.Select(static suite => suite.Id));
  }

  [Fact]
  public void DuplicateExperimentIdsAreRejected()
  {
    using TemporarySuiteRoot root = new();
    root.Write("suite.yaml", """
      schema_version: 1
      id: duplicate-suite
      title: Duplicate Suite
      experiments:
        - schema_version: 1
          id: repeated
          title: First
        - schema_version: 1
          id: repeated
          title: Second
      """);

    SuiteLoadResult result = CreateLoader().Load(root.Path);

    Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "SUITE021");
  }

  [Fact]
  public void MissingReferencesAreRejected()
  {
    using TemporarySuiteRoot root = new();
    root.Write("suite.yaml", """
      schema_version: 1
      id: missing-reference
      title: Missing Reference
      referenced_files:
        - fixtures/missing.json
      """);

    SuiteLoadResult result = CreateLoader().Load(root.Path);

    Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "SUITE019");
  }

  [Fact]
  public void PathTraversalReferencesAreRejected()
  {
    using TemporarySuiteRoot root = new();
    root.Write("suite.yaml", """
      schema_version: 1
      id: traversal-reference
      title: Traversal Reference
      referenced_files:
        - ../outside.json
      """);

    SuiteLoadResult result = CreateLoader().Load(root.Path);

    Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "SUITE018");
  }

  [Fact]
  public void OversizedYamlIsRejected()
  {
    using TemporarySuiteRoot root = new();
    root.Write("suite.yaml", "schema_version: 1\nid: oversized\ntitle: " + new string('a', 270_000));

    SuiteLoadResult result = CreateLoader().Load(root.Path);

    Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "SUITE002");
  }

  [Fact]
  public void DeepYamlIsRejected()
  {
    using TemporarySuiteRoot root = new();
    string nested = string.Join("\n", Enumerable.Range(0, 40).Select(depth => $"{new string(' ', depth * 2)}level{depth}:"));
    root.Write("suite.yaml", nested);

    SuiteLoadResult result = CreateLoader().Load(root.Path);

    Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code is "SUITE005" or "SUITE010");
  }

  [Fact]
  public void YamlAliasesAreRejected()
  {
    using TemporarySuiteRoot root = new();
    root.Write("suite.yaml", """
      schema_version: 1
      id: alias-suite
      title: &title Alias Suite
      referenced_files:
        - *title
      """);

    SuiteLoadResult result = CreateLoader().Load(root.Path);

    Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "SUITE006");
  }

  private static SuiteLoader CreateLoader()
  {
    return new SuiteLoader(FindRepositoryRoot());
  }

  private static string FindRepositoryRoot()
  {
    DirectoryInfo? current = new(AppContext.BaseDirectory);
    while (current is not null)
    {
      if (File.Exists(System.IO.Path.Combine(current.FullName, "Gpt56CapabilityExplorer.slnx")))
      {
        return current.FullName;
      }

      current = current.Parent;
    }

    throw new DirectoryNotFoundException("Could not find repository root.");
  }

  private sealed class TemporarySuiteRoot : IDisposable
  {
    public TemporarySuiteRoot()
    {
      Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gpt56-suite-tests", Guid.NewGuid().ToString("N"));
      Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Write(string relativePath, string contents)
    {
      string fullPath = System.IO.Path.Combine(Path, relativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));
      Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath) ?? Path);
      File.WriteAllText(fullPath, contents.Replace("\r\n", "\n"), System.Text.Encoding.UTF8);
    }

    public void Dispose()
    {
      Directory.Delete(Path, recursive: true);
    }
  }
}
