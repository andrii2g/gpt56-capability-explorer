#!/usr/bin/env bash
set -euo pipefail

rid="${1:-linux-x64}"
dotnet publish src/Gpt56Explorer.Cli/Gpt56Explorer.Cli.csproj -c Release -r "$rid" --self-contained true -p:PublishAot=true
