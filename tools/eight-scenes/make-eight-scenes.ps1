param([string]$DataDir = "$PSScriptRoot\assets")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$sceneSources = @((Join-Path $PSScriptRoot 'SpriteFactory.cs'), (Join-Path $PSScriptRoot 'NatureSprites.cs'))
Add-Type -ReferencedAssemblies System.Drawing -Path $sceneSources
[ScenesSprites]::Make($DataDir)
