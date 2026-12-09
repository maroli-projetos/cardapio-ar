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

## Site publicado (GitHub Pages, desde 08/12/2026)
- Completo: https://maroli-projetos.github.io/cardapio-ar/lincoln/site/
- Só os mais pedidos (`destaques.html`): https://maroli-projetos.github.io/cardapio-ar/lincoln/site/destaques.html
- O repositório ficou PÚBLICO para o Pages funcionar de graça.
- Todo push na branch `main` atualiza o site sozinho em ~2 minutos.

## Estado do cardápio (09/12/2026)
- Todos os hambúrgueres e smash usam o mesmo modelo feito por foto: `lanche-3dgs` (o do Franklin Roosevelt).
- Bebidas, cervejas, doces e molhos são clicáveis e têm foto (`lincoln/site/fotos/`, recortadas de prints do Anota AI).
- O Anota AI bloqueia acesso automático (erro 403): fotos/preços novos só por print da usuária.
- Camarão empanado (500 g e 1 kg com fritas) entrou só com foto, sem 3D. Salada Caesar em promoção: R$ 32.
- Sucos Kapo ainda sem foto.

## Pendências (em 09/12/2026)
- Testar a AR em Android e iPhone.
- Confirmar com o restaurante as divergências em relação ao cardápio deles.
