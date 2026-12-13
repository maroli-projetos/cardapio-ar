// Versão leve de um lanche para girar dentro do card do cardápio (o 3D completo continua na ficha e na mesa):
// malha simplificada (lanche ~30 mil triângulos), números compactados (quantize) e fotos de no máximo 1024 px.
// Uso: node mini.mjs <entrada.glb> <saida.glb>
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { weld, simplify, textureCompress, prune, dedup, quantize } from '@gltf-transform/functions';
import { MeshoptSimplifier } from 'meshoptimizer';
import sharp from 'sharp';

const [, , ent, sai] = process.argv;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const doc = await io.read(ent);
await MeshoptSimplifier.ready;
const prims = doc.getRoot().listMeshes().flatMap((m) => m.listPrimitives());
const antes = prims.map((p) => p.getIndices().getCount() / 3);
await doc.transform(weld(), simplify({ simplifier: MeshoptSimplifier, ratio: 30000 / Math.max(...antes), error: 0.002, lockBorder: true }));
await doc.transform(textureCompress({ encoder: sharp, targetFormat: 'jpeg', resize: [1024, 1024], quality: 78 }), dedup(), prune(), quantize());
await io.write(sai, doc);
const depois = prims.map((p) => p.getIndices().getCount() / 3);
console.log(sai, antes.join('+'), '->', depois.join('+'), 'triângulos');
