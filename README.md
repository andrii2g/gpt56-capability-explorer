# gpt56-capability-explorer

A reproducible .NET CLI benchmark harness for GPT-5.6 capability experiments.

This repository is in early bootstrap. WP-000 establishes the solution layout,
Native AOT dependency spike, CI skeleton, and project governance files. The CLI
currently exposes:

```bash
dotnet run --project src/Gpt56Explorer.Cli -- version
dotnet run --project src/Gpt56Explorer.Cli -- spike --name wp-000
```

Live OpenAI execution is not implemented yet and normal tests must not require
an API key.
