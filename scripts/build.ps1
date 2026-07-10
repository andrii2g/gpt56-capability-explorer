Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

dotnet restore --locked-mode
dotnet build Gpt56CapabilityExplorer.slnx -c Release --no-restore
dotnet test Gpt56CapabilityExplorer.slnx -c Release --no-build
