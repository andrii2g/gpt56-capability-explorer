# gpt56-capability-explorer

A reproducible .NET CLI benchmark harness for GPT-5.6 capability experiments.

This repository is in early bootstrap. WP-000 establishes the solution layout,
Native AOT dependency spike, and project governance files. GitHub Actions are
intentionally not used. The CLI currently exposes:

```bash
dotnet run --project src/Gpt56Explorer.Cli -- version
dotnet run --project src/Gpt56Explorer.Cli -- spike --name wp-000
dotnet run --project src/Gpt56Explorer.Cli -- suite validate --all
dotnet run --project src/Gpt56Explorer.Cli -- model list
dotnet run --project src/Gpt56Explorer.Cli -- model validate --key gpt56-sol --reasoning-effort max --reasoning-mode pro
```

Live OpenAI execution is not implemented yet and normal tests must not require
an API key.

## Configuration

Model profiles are tracked in `configuration/models.yaml`; dated provider prices
are tracked in `configuration/pricing.yaml`. Effective runtime settings use this
precedence order, from strongest to weakest:

1. CLI options.
2. Environment variables.
3. Repository configuration.
4. User configuration.
5. Built-in defaults.

`model validate` prints only secret-safe environment state. It reports
`OPENAI_API_KEY` as `present` or `absent` and never echoes the key value.
