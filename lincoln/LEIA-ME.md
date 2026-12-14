# Cardápio 3D — Lincoln Bar e Cozinha (Filial Vieira)

Cardápio digital com realidade aumentada: cada lanche e porção em 3D, no tamanho real.
Feito na mesma linha do projeto RAIZ (`..\raiz-original`).

## Pastas

- `site\` — o site pronto para publicar
  - `index.html` — a página do cardápio
  - `dados.js` — **todos os pratos, preços e descrições** (para mudar preço, edite aqui)
  - `modelos\` — os 47 pratos em 3D (`.glb`)
  - `capas\` — as fotos de capa de cada prato
  - `medidas.json` — diâmetro e altura reais de cada prato
  - `capas.html` — página de apoio que gera as capas (só funciona com o servidor local)
- `gerador\` — o código que monta os pratos em 3D
- `servidor.mjs` — servidor local para testar

## Testar no computador

1. Abra o PowerShell.
2. Rode: `node C:\Users\Camila\projetos\cardapio-ar\lincoln\servidor.mjs`
3. Abra no navegador: http://localhost:8766

## Refazer os pratos 3D (depois de mudar o gerador)

1. `powershell -File C:\Users\Camila\projetos\cardapio-ar\lincoln\gerador\gerar.ps1`
2. `node C:\Users\Camila\projetos\cardapio-ar\lincoln\gerador\medidas.mjs`
3. Com o servidor ligado, abra http://localhost:8766/capas.html e espere aparecer "pronto 47".

## Pratos feitos a partir de fotos (Polycam)

1. No Polycam (poly.cam): Create → "Object from photos or video", até 150 fotos (plano grátis).
2. Baixar em **GLTF** (é grátis; vem um `.glb`).
3. `node fotos-3d\limpar.mjs <baixado.glb> site\modelos\<id>.glb 11.5`
   - tira a mesa, centraliza, põe no chão e acerta a escala pelo diâmetro do pão (11,5 cm; mude o número se o pão for de outro tamanho);
   - fecha o fundo e a lateral de baixo da tábua com a cor da madeira (`tampa.mjs`; precisa de `npm install` uma vez em `fotos-3d\`);
   - grava com as cores exatas da foto (luz da própria foto), que fica mais real.
4. Em `site\medidas.json`, crie a entrada do prato com `"foto": true` (copie a de `lanche-foto`).
5. `node fotos-3d\centro.mjs <id>` — marca onde está o lanche, para a capa sair enquadrada igual às outras.
6. Com o servidor ligado, abra http://localhost:8766/capas.html?m=<id> e espere "pronto 1".
7. Em `site\dados.js`, troque o `modelo:` do item para `<id>`.
8. `node fotos-3d\para-ar.mjs site\modelos\<id>.glb site\modelos\<id>.glb` — **obrigatório**: sem isso o iPhone abre a câmera com a mesa vazia (ele ignora material "unlit" e malha sem normais).
9. Gerar também o `site\modelos\<id>.usdz` (arquivo do iPhone) com o USDZExporter do three.js, a partir do .glb com a foto como cor base, e pôr o `<id>` na lista `COM_USDZ` do `index.html` e do `destaques.html`. Depois aumente `VER` nesses arquivos.

## Tamanho real dos hambúrgueres (pão de cima = 11,5 cm)

Todo hambúrguer tem o pão de cima com **11,5 cm** de um lado ao outro, na parte mais larga; o resto (altura, tábua) acompanha na mesma proporção.
Depois de limpar um modelo novo, confira e acerte:

1. `node fotos-3d\medir-pao.mjs site\modelos\<id>.glb <x> <z>` (x e z = `alvo` do medidas.json) — mostra o diâmetro do pão em cm.
2. Se não der 11,5: `node fotos-3d\escalar.mjs site\modelos\<id>.glb site\modelos\<id>.glb <11,5 ÷ medida>` (use ponto: ex. 0.925).
3. Refaça a versão leve (`mini.mjs`), a do iPhone (`usdz.mjs`), atualize altura/tábua/alvo no medidas.json, refaça a capa e aumente `VER`.

Acabamento embaixo da tábua (madeira limpa, mesma cor, para quem girar por baixo na aba Objeto do iPhone): `node fotos-3d\fundo.mjs <id>.glb <id>.glb` — rodar UMA vez por modelo, antes do mini.mjs e do usdz.mjs.

Em 13/12/2026 os 9 hambúrgueres foram acertados assim (fatores em `fotos-3d\escalas-pao.txt`).

## Para a realidade aumentada funcionar no celular

O site precisa estar num endereço público com HTTPS (Vercel, Netlify ou outro).
Basta publicar a pasta `site\`. No localhost a câmera do celular não abre o prato.
