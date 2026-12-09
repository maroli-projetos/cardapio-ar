// Deixa um modelo feito por foto pronto para a realidade aumentada no iPhone e no Android.
// O iPhone (Quick Look) ignora material "unlit" e malha sem normais, e mostra a mesa vazia; aqui ele vira material
// normal com a foto como emissiva (mesma aparência) e texturas acima de 2048 px são reduzidas pela metade.
// Uso: node para-ar.mjs <entrada.glb> <saida.glb>
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import jpeg from 'jpeg-js';

const [, , ent, sai] = process.argv;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const doc = await io.read(ent);

function reduzir(tex) {
  if (tex.getMimeType() !== 'image/jpeg') return;
  const img = jpeg.decode(tex.getImage(), { useTArray: true, maxMemoryUsageInMB: 1024 });
  if (img.width <= 2048) return;
  const w = img.width >> 1, h = img.height >> 1, o = new Uint8Array(w * h * 4), s = img.data;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) for (let c = 0; c < 4; c++) {
    const i = (y * 2 * img.width + x * 2) * 4 + c, r = img.width * 4;
    o[(y * w + x) * 4 + c] = (s[i] + s[i + 4] + s[i + r] + s[i + r + 4]) >> 2;
  }
  tex.setImage(jpeg.encode({ data: o, width: w, height: h }, 90).data);
  console.log('textura', img.width, '->', w);
}

for (const m of doc.getRoot().listMaterials()) {
  if (!m.getExtension('KHR_materials_unlit')) continue;
  m.setExtension('KHR_materials_unlit', null);
  const t = m.getBaseColorTexture();
  m.setEmissiveTexture(t).setEmissiveFactor([1, 1, 1]);
  m.setBaseColorTexture(null).setBaseColorFactor([0, 0, 0, 1]).setMetallicFactor(0).setRoughnessFactor(1);
  console.log('material', m.getName() || '(sem nome)', '-> emissivo');
}
for (const t of doc.getRoot().listTextures()) reduzir(t);
// o iPhone precisa de normais: sem elas o lanche some no Quick Look
for (const pr of doc.getRoot().listMeshes().flatMap((m) => m.listPrimitives())) {
  if (pr.getAttribute('NORMAL')) continue;
  const P = pr.getAttribute('POSITION').getArray(), n = P.length / 3, N = new Float32Array(n * 3);
  const I = pr.getIndices() ? pr.getIndices().getArray() : Uint32Array.from({ length: n }, (_, i) => i);
  for (let f = 0; f < I.length; f += 3) {
    const [a, b, c] = [I[f] * 3, I[f + 1] * 3, I[f + 2] * 3];
    const u = [P[b] - P[a], P[b + 1] - P[a + 1], P[b + 2] - P[a + 2]], v = [P[c] - P[a], P[c + 1] - P[a + 1], P[c + 2] - P[a + 2]];
    const x = u[1] * v[2] - u[2] * v[1], y = u[2] * v[0] - u[0] * v[2], z = u[0] * v[1] - u[1] * v[0];
    for (const k of [a, b, c]) { N[k] += x; N[k + 1] += y; N[k + 2] += z; }
  }
  for (let i = 0; i < N.length; i += 3) { const l = Math.hypot(N[i], N[i + 1], N[i + 2]) || 1; N[i] /= l; N[i + 1] /= l; N[i + 2] /= l; if (l === 1 && !N[i] && !N[i + 1] && !N[i + 2]) N[i + 1] = 1; }
  pr.setAttribute('NORMAL', doc.createAccessor().setType('VEC3').setArray(N).setBuffer(doc.getRoot().listBuffers()[0]));
}
for (const e of doc.getRoot().listExtensionsUsed()) if (e.extensionName === 'KHR_materials_unlit') e.dispose();
await io.write(sai, doc);
console.log('gravado', sai);
