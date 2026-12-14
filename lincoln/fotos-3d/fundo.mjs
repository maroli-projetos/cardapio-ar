// Acabamento embaixo da tábua: troca a imagem do fundo (que repetia a foto de cima, com manchas onde ficava o lanche)
// por madeira limpa, da mesma cor da tábua, com veios suaves. Não muda o formato nem o tamanho de nada.
// Uso: node fundo.mjs <entrada.glb> <saida.glb>
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import jpeg from 'jpeg-js';

const [, , ent, sai] = process.argv;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const doc = await io.read(ent);
const prim = doc.getRoot().listMeshes().flatMap((m) => m.listPrimitives()).find((p) => p.getAttribute('COLOR_0'));
if (!prim) throw new Error('não achei a tábua');
const mat = prim.getMaterial(), tex = mat.getEmissiveTexture() || mat.getBaseColorTexture();
const img = jpeg.decode(tex.getImage(), { useTArray: true, maxMemoryUsageInMB: 1024 });
const W = img.width, H = img.height;

const pos = prim.getAttribute('POSITION'), uvA = prim.getAttribute('TEXCOORD_0'), idxA = prim.getIndices();
const n = pos.getCount(), P = pos.getArray(), UV = uvA.getArray(), IDX = Array.from(idxA.getArray());
let minX = Infinity, maxX = -Infinity, minZ = Infinity, maxZ = -Infinity, maxY = 0;
for (let i = 0; i < n; i++) { const x = P[i * 3], y = P[i * 3 + 1], z = P[i * 3 + 2]; minX = Math.min(minX, x); maxX = Math.max(maxX, x); minZ = Math.min(minZ, z); maxZ = Math.max(maxZ, z); maxY = Math.max(maxY, y); }

// cor da madeira: mediana do tampo perto da borda (longe do lanche)
const rs = [], gs = [], bs = [];
const cx = (minX + maxX) / 2, cz = (minZ + maxZ) / 2, rx = (maxX - minX) / 2, rz = (maxZ - minZ) / 2;
for (let i = 0; i < n; i++) {
  if (P[i * 3 + 1] < maxY * 0.9) continue;
  const fx = Math.abs(P[i * 3] - cx) / rx, fz = Math.abs(P[i * 3 + 2] - cz) / rz;
  if (Math.max(fx, fz) < 0.8 || Math.max(fx, fz) > 0.95) continue;
  const x = Math.min(W - 1, Math.max(0, Math.round(UV[i * 2] * (W - 1)))), y = Math.min(H - 1, Math.max(0, Math.round(UV[i * 2 + 1] * (H - 1)))), o = (y * W + x) * 4;
  rs.push(img.data[o]); gs.push(img.data[o + 1]); bs.push(img.data[o + 2]);
}
const med = (a) => { a.sort((p, q) => p - q); return a[a.length >> 1]; };
const base = [med(rs), med(gs), med(bs)];

// faixa nova de madeira embaixo da imagem
const PH = 512, H2 = H + PH, out = new Uint8Array(W * H2 * 4);
out.set(img.data.subarray(0, W * H * 4));
let semente = 7; const rnd = () => (semente = (semente * 16807) % 2147483647) / 2147483647;
const ondas = Array.from({ length: 6 }, () => [0.02 + rnd() * 0.25, rnd() * 6.28, 0.015 + rnd() * 0.03]);
for (let j = 0; j < PH; j++) for (let i = 0; i < W; i++) {
  const g = j + 5 * Math.sin(i * 0.006 + 1.7) + 2 * Math.sin(i * 0.017);
  let f = 0.97; for (const [fr, fa, am] of ondas) f += am * Math.sin(g * fr + fa);
  f += (rnd() - 0.5) * 0.03;
  const o = ((H + j) * W + i) * 4;
  for (let c = 0; c < 3; c++) out[o + c] = Math.max(0, Math.min(255, base[c] * f));
  out[o + 3] = 255;
}
tex.setImage(Buffer.from(jpeg.encode({ data: out, width: W, height: H2 }, 90).data));
// a imagem ficou mais alta: reposiciona os UVs que já existiam
for (let i = 0; i < n; i++) UV[i * 2 + 1] *= H / H2;

// faces do fundo (todos os pontos no chão): ganham pontos próprios, com a madeira nova
const novo = new Map(), sem = prim.listSemantics();
const arrays = Object.fromEntries(sem.map((s) => [s, Array.from(prim.getAttribute(s).getArray())]));
const tam = Object.fromEntries(sem.map((s) => [s, prim.getAttribute(s).getElementSize()]));
let nf = 0;
const noChao = (v) => P[v * 3 + 1] < 1e-4;
for (let t = 0; t < IDX.length; t += 3) {
  if (!(noChao(IDX[t]) && noChao(IDX[t + 1]) && noChao(IDX[t + 2]))) continue;
  nf++;
  for (let k = 0; k < 3; k++) {
    const v = IDX[t + k];
    if (!novo.has(v)) {
      const nv = arrays.POSITION.length / 3;
      for (const s of sem) for (let c = 0; c < tam[s]; c++) arrays[s].push(arrays[s][v * tam[s] + c]);
      const u = 0.01 + 0.98 * (P[v * 3] - minX) / (maxX - minX), w = (H + 2 + (PH - 4) * (P[v * 3 + 2] - minZ) / (maxZ - minZ)) / H2;
      arrays.TEXCOORD_0[nv * 2] = u; arrays.TEXCOORD_0[nv * 2 + 1] = w;
      if (arrays.NORMAL) { arrays.NORMAL[nv * 3] = 0; arrays.NORMAL[nv * 3 + 1] = -1; arrays.NORMAL[nv * 3 + 2] = 0; }
      novo.set(v, nv);
    }
    IDX[t + k] = novo.get(v);
  }
}
for (const s of sem) { const a = prim.getAttribute(s), Tipo = a.getArray().constructor; a.setArray(new Tipo(arrays[s])); }
for (let i = 0; i < n; i++) prim.getAttribute('TEXCOORD_0').getArray()[i * 2 + 1] = UV[i * 2 + 1];
idxA.setArray(new Uint32Array(IDX));
await io.write(sai, doc);
console.log(sai, `fundo: ${nf} faces, madeira rgb(${base.join(',')}), imagem ${W}x${H} -> ${W}x${H2}`);
