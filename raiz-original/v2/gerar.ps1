param([string]$Out)
$ErrorActionPreference = 'Stop'
$src = Get-Content -Raw -Path (Join-Path $PSScriptRoot 'Pratos.cs')
Add-Type -TypeDefinition $src -Language CSharp -ReferencedAssemblies System.Drawing
New-Item -ItemType Directory -Force $Out | Out-Null
[Cardapio2.Pratos]::Burger($Out)
[Cardapio2.Pratos]::Picanha($Out)
[Cardapio2.Pratos]::Pizza($Out)
[Cardapio2.Pratos]::Acai($Out)
[Cardapio2.Pratos]::Cheesecake($Out)
[Cardapio2.Pratos]::Caipirinha($Out)
[Cardapio2.Pratos]::Cappuccino($Out)
Get-ChildItem $Out | Select-Object Name, Length | Format-Table -AutoSize
