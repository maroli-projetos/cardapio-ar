// Muda o tamanho de um modelo inteiro na mesma proporção (largura, profundidade e altura).
// Uso: node escalar.mjs <entrada.glb> <saida.glb> <fator>   (ex.: 0.9 = 10% menor)
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
const [, , ent, sai, fator] = process.argv;
const k = Number(fator);
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const doc = await io.read(ent);
const feitos = new Set();
for (const p of doc.getRoot().listMeshes().flatMap((m) => m.listPrimitives())) {
  const a = p.getAttribute('POSITION');
  if (feitos.has(a)) continue; feitos.add(a);
  if (a.getComponentType() !== 5126) throw new Error('posições compactadas: use o modelo completo');
  const arr = a.getArray(); for (let i = 0; i < arr.length; i++) arr[i] *= k; a.setArray(arr);
}
for (const n of doc.getRoot().listNodes()) n.setTranslation(n.getTranslation().map((v) => v * k));
await io.write(sai, doc);
console.log(sai, 'x', k.toFixed(4));
