# Contributing

This project accepts deterministic experiments, validators, reports, and
documentation improvements. Normal tests must run offline and must not require
an OpenAI API key.

Before submitting changes, run:

```bash
python3 scripts/verify-text-files.py
dotnet restore --locked-mode
dotnet build Gpt56CapabilityExplorer.slnx -c Release --no-restore
dotnet test Gpt56CapabilityExplorer.slnx -c Release --no-build
```
