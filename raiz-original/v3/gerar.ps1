param([string]$Out)
$ErrorActionPreference = 'Stop'
$base = Get-Content -Raw -Encoding UTF8 -Path (Join-Path $PSScriptRoot '..\v2\Pratos.cs')
$deg = Get-Content -Raw -Encoding UTF8 -Path (Join-Path $PSScriptRoot 'Degustacao.cs')
Add-Type -TypeDefinition ($base + "`n" + $deg) -Language CSharp -ReferencedAssemblies System.Drawing
New-Item -ItemType Directory -Force $Out | Out-Null
[Cardapio2.Degustacao]::Ostra($Out)
[Cardapio2.Degustacao]::Pirarucu($Out)
[Cardapio2.Degustacao]::Vieira($Out)
[Cardapio2.Degustacao]::Robalo($Out)
[Cardapio2.Degustacao]::Wagyu($Out)
[Cardapio2.Degustacao]::Cambuci($Out)
[Cardapio2.Degustacao]::Cacau($Out)
Get-ChildItem "$Out\*.glb" | ForEach-Object { Copy-Item $_.FullName ($_.FullName + '.wasm') -Force }
