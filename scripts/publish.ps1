Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$rid = if ($args.Count -gt 0) { $args[0] } else { "win-x64" }
dotnet publish src/Gpt56Explorer.Cli/Gpt56Explorer.Cli.csproj -c Release -r $rid --self-contained true -p:PublishAot=true
