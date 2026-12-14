# Cardápio AR — instruções para o Claude

Cardápios digitais com os pratos em 3D, em tamanho real, com realidade aumentada
(model-viewer). Repositório: `maroli-projetos/cardapio-ar` (público, por causa do GitHub Pages).

## Como falar com a usuária
- Sempre em português, respostas CURTAS e diretas.
- Quando ela precisar fazer algo: passo a passo numerado, uma ação por passo,
  dizendo exatamente onde clicar e como saber que deu certo.
- Nunca deixar arquivos só em pasta temporária: tudo fica dentro deste projeto.

## Estrutura
- `raiz-original/` — protótipo RAIZ (primeiro cardápio, versões v2 e v3).
- `lincoln/` — cardápio real do Lincoln Bar e Cozinha – Filial Vieira
  (cardápio original deles fica no Anota AI).
  - `lincoln/gerador/` — gerador C# dos 47 modelos 3D (`Base.cs`, `Lincoln.cs`, `gerar.ps1`).
  - `lincoln/site/` — o site do cardápio (`index.html`, `dados.js`, `modelos/`, `capas/`).
  - `lincoln/fotos-3d/` — scripts Node para tratar modelos feitos por foto.
  - `lincoln/servidor.mjs` — servidor local na porta 8766.
- `ferramentas/` — utilitários.

Para um restaurante novo: criar `<restaurante>/` reaproveitando `lincoln/gerador/Base.cs`
e o construtor de hambúrguer por camadas.

## Fora do GitHub (grandes demais, só no PC original)
- `lincoln/fotos-3d/original-3dgs.glb` (155 MB)
- `ferramentas/cloudflared.exe` (baixar de novo do site da Cloudflare se precisar)
- `lincoln/fotos-3d/novos/01-original.glb` (216 MB) e os escaneamentos brutos do KIRI em `Downloads\ARQ COMIDAS` (6 GB). Só servem para limpar de novo do zero; os 15 já limpos (`novos/NN-limpo.glb`) estão no GitHub.

## Abrir em outro computador
1. Instalar Git e Node.js. 2. `git clone https://github.com/maroli-projetos/cardapio-ar.git` em `C:\Users\<usuário>\projetos\`. 3. Em `lincoln/fotos-3d`: `npm install`. 4. Servidor local: `node lincoln/servidor.mjs` (porta 8766).

## Site publicado (GitHub Pages, desde 08/12/2026)
- Completo: https://maroli-projetos.github.io/cardapio-ar/lincoln/site/
- Só os mais pedidos (`destaques.html`): https://maroli-projetos.github.io/cardapio-ar/lincoln/site/destaques.html
- O repositório ficou PÚBLICO para o Pages funcionar de graça.
- Todo push na branch `main` atualiza o site sozinho em ~2 minutos.

## Estado do cardápio (13/12/2026)
- O site tem SÓ os 9 hambúrgueres feitos por foto (modelos/foto-NN.glb + .usdz + mini/). Modelos, capas, fotos de bebidas/doces e páginas de teste antigos foram apagados do site (continuam no histórico do git).
- Regra: pão de cima = 11,5 cm de um lado ao outro, na parte mais larga; o resto acompanha (ver lincoln/LEIA-ME.md, medir-pao.mjs e escalar.mjs).

## Pendências (em 09/12/2026)
- Testar a AR em Android e iPhone.
- Confirmar com o restaurante as divergências em relação ao cardápio deles.
