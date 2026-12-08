param([string]$Out = (Join-Path $PSScriptRoot '..\site\modelos'), [string]$Only = '')
$ErrorActionPreference = 'Stop'
$base = Get-Content -Raw -Encoding UTF8 -Path (Join-Path $PSScriptRoot 'Base.cs')
$lin = Get-Content -Raw -Encoding UTF8 -Path (Join-Path $PSScriptRoot 'Lincoln.cs')
Add-Type -TypeDefinition ($base + "`n" + $lin) -Language CSharp -ReferencedAssemblies System.Drawing
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
$res = [Cardapio2.Lincoln]::Gerar($Out, $Only)
$res
if ($Only -eq '') { $res | Set-Content -Encoding UTF8 (Join-Path $PSScriptRoot 'medidas.txt') }
