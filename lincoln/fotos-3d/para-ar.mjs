// Deixa um modelo feito por foto pronto para a realidade aumentada no iPhone e no Android.
// O iPhone (Quick Look) ignora material "unlit" e mostra a mesa vazia; aqui ele vira material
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
for (const e of doc.getRoot().listExtensionsUsed()) if (e.extensionName === 'KHR_materials_unlit') e.dispose();
await io.write(sai, doc);
console.log('gravado', sai);
