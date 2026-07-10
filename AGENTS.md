# AGENTS.md

## Scope

Implement work packages in order. `PLAN.md` is an ignored local working plan and
must not be committed. Tracked project guidance belongs in this file, `README.md`,
and the documentation under `docs/`.

## Commands

```bash
python3 scripts/verify-text-files.py
dotnet restore --locked-mode
dotnet build Gpt56CapabilityExplorer.slnx -c Release --no-restore
dotnet test Gpt56CapabilityExplorer.slnx -c Release --no-build
dotnet publish src/Gpt56Explorer.Cli/Gpt56Explorer.Cli.csproj -c Release -r win-x64 --self-contained true -p:PublishAot=true
```

## Boundaries

- `Core` has no infrastructure dependencies.
- `Cli` is the composition root.
- Infrastructure projects reference `Core` only unless the architecture docs are
  updated.
- Do not add live API tests to normal local verification.
- Do not store API keys, bearer tokens, or unredacted authorization headers.
- Keep repository-authored text files UTF-8 without BOM and LF.
