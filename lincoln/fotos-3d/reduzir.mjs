// Reduz o peso de um modelo grande (ex.: malha do 3DGS do KIRI) para abrir bem no celular.
// Junta vértices repetidos e simplifica a malha mantendo o formato e as costuras da textura.
// Uso: node reduzir.mjs <entrada.glb> <saida.glb> [triangulos=150000]
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { weld, simplify, prune } from '@gltf-transform/functions';
import { MeshoptSimplifier } from 'meshoptimizer';

const [, , ent, sai, alvo = '150000'] = process.argv;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const doc = await io.read(ent);
const contar = () => doc.getRoot().listMeshes().flatMap((m) => m.listPrimitives()).reduce((s, p) => s + (p.getIndices() ? p.getIndices().getCount() : p.getAttribute('POSITION').getCount()) / 3, 0);
const antes = contar();
await MeshoptSimplifier.ready;
await doc.transform(weld());
const ratio = Math.min(1, Number(alvo) / antes);
await doc.transform(simplify({ simplifier: MeshoptSimplifier, ratio, error: 0.0008, lockBorder: true }), prune());
console.log(`triângulos: ${Math.round(antes)} -> ${Math.round(contar())}`);
await io.write(sai, doc);
