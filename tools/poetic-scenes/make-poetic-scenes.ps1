param([string]$DataDir = "$PSScriptRoot\assets")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$poeticSources = @((Join-Path $PSScriptRoot 'SkyWaterSprites.cs'), (Join-Path $PSScriptRoot 'BotanicalSprites.cs'), (Join-Path $PSScriptRoot 'ObjectSprites.cs'))
Add-Type -ReferencedAssemblies System.Drawing -Path $poeticSources
[PoeticSprites]::Make($DataDir)
