#!/bin/bash
# limpa os 15 lanches (pula o 01, já aprovado)
cd "C:/Users/Camila/projetos/cardapio-ar/lincoln/fotos-3d"
base="C:/Users/Camila/Downloads/ARQ COMIDAS/ARQ COMIDAS"
n=1
for h in fd3f14ef77994b66b8e36811d9d3c94b b62ee53a0164426e8ec40ef7d3f5df12 213280fc75bb44269791a84f19175c44 169227e64970436a8c1d8671a11fbbc7 97370a3250404c548350f82f3c97651f 700f5a105f0f4297aa96830451be5193 97f42e2eb6ee451dac06b1ffcde001b3 68b61bb2f7214f77b0d680a655e0a9a6 56d28fac013d4adba562b7a3a200ad2a 36a9e93d8d4a448e977410f6282bcd46 29c716a0995f4db799805695069863f9 5ed92a4a5a2e4c178c2e41e2697b0b02 4bb5ebd466cf437c8db484065d634366 2a47f4d4781c4844b2e9038f1499687e 1f504bcd743f4f47a72b27ff9f4ca4e8; do
  id=$(printf "%02d" $n); n=$((n+1))
  echo "$id $h" >> novos/mapa.txt
  [ "$id" = "01" ] && continue
  echo "===== $id ($h)"
  node --max-old-space-size=9000 limpar-suporte.mjs "$base/$h/3DModel.glb" novos/$id-limpo.glb 11.5 200000 2>&1 | grep -v "^\s*at " | tail -12
  cp novos/$id-limpo.glb ../site/_teste/ 2>/dev/null
done
echo FIM
