param([string]$DataDir = "$PSScriptRoot\assets")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$showcaseSources = @((Join-Path $PSScriptRoot 'SpaceNatureSprites.cs'),(Join-Path $PSScriptRoot 'ObjectSprites.cs'))
Add-Type -ReferencedAssemblies System.Drawing -Path $showcaseSources
[ShowcaseSprites]::Make($DataDir)
