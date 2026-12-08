// Leitura e escrita simples de GLB (uma malha, um material com textura) — sem dependências.
import fs from 'node:fs';

export function ler(arq) {
  const b = fs.readFileSync(arq);
  const jl = b.readUInt32LE(12);
  const j = JSON.parse(b.slice(20, 20 + jl).toString());
  const binIni = 20 + jl + 8;
  const bin = b.slice(binIni);
  const vista = (i) => { const v = j.bufferViews[i]; return bin.slice(v.byteOffset || 0, (v.byteOffset || 0) + v.byteLength); };
  const acc = (i) => {
    const a = j.accessors[i], v = vista(a.bufferView), off = a.byteOffset || 0;
    const comps = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4 }[a.type], n = comps * a.count;
    const tam = a.componentType === 5126 || a.componentType === 5125 ? 4 : a.componentType === 5123 ? 2 : 1;
    const passo = j.bufferViews[a.bufferView].byteStride;
    if (passo && passo !== comps * tam) {
      // atributos intercalados (vários no mesmo bloco): copia elemento por elemento
      const o = a.componentType === 5126 ? new Float32Array(n) : a.componentType === 5125 ? new Uint32Array(n) : new Uint16Array(n);
      const ler1 = a.componentType === 5126 ? (p) => v.readFloatLE(p) : a.componentType === 5125 ? (p) => v.readUInt32LE(p) : (p) => v.readUInt16LE(p);
      for (let e = 0; e < a.count; e++) for (let c = 0; c < comps; c++) o[e * comps + c] = ler1(off + e * passo + c * tam);
      return o;
    }
    if (a.componentType === 5121) return Uint16Array.from(v.slice(off, off + n));
    const buf = v.buffer.slice(v.byteOffset + off, v.byteOffset + off + n * tam);
    if (a.componentType === 5126) return new Float32Array(buf);
    if (a.componentType === 5125) return new Uint32Array(buf);
    return new Uint16Array(buf);
  };
  const p = j.meshes[0].primitives[0];
  // imagem de COR do material (alguns arquivos trazem também relevo, sombra e brilho)
  const corTex = j.materials?.[p.material ?? 0]?.pbrMetallicRoughness?.baseColorTexture?.index;
  const img = j.images[corTex !== undefined ? j.textures[corTex].source : 0];
  // aplica a rotação/escala/posição do nó (o KIRI gira o modelo 90° no nó)
  const pos = Float32Array.from(acc(p.attributes.POSITION));
  const no = (j.nodes || []).find((nd) => nd.mesh === 0) || {};
  const [qx, qy, qz, qw] = no.rotation || [0, 0, 0, 1], [sx, sy, sz] = no.scale || [1, 1, 1], [tx, ty, tz] = no.translation || [0, 0, 0];
  for (let i = 0; i < pos.length; i += 3) {
    const x = pos[i] * sx, y = pos[i + 1] * sy, z = pos[i + 2] * sz;
    const ix = qw * x + qy * z - qz * y, iy = qw * y + qz * x - qx * z, iz = qw * z + qx * y - qy * x, iw = -qx * x - qy * y - qz * z;
    pos[i] = ix * qw + iw * -qx + iy * -qz - iz * -qy + tx;
    pos[i + 1] = iy * qw + iw * -qy + iz * -qx - ix * -qz + ty;
    pos[i + 2] = iz * qw + iw * -qz + ix * -qy - iy * -qx + tz;
  }
  return {
    pos,
    uv: Float32Array.from(acc(p.attributes.TEXCOORD_0)),
    idx: Uint32Array.from(acc(p.indices)),
    imagem: Buffer.from(vista(img.bufferView)),
    mime: img.mimeType,
  };
}

function pad4(buf, fill = 0) {
  const r = (4 - (buf.length % 4)) % 4;
  return r ? Buffer.concat([buf, Buffer.alloc(r, fill)]) : buf;
}

export function escrever(arq, { pos, uv, idx, nrm, imagem, mime, tampa }) {
  const nv = pos.length / 3;
  const grande = nv > 65535;
  const idxBuf = Buffer.from(grande ? Uint32Array.from(idx).buffer : Uint16Array.from(idx).buffer);
  const B = (a) => Buffer.from(a.buffer, a.byteOffset, a.byteLength);
  const partes = [idxBuf, B(pos), B(nrm), B(uv), imagem];
  // tampa de baixo (peça extra, cor por vértice): índices, posições, cores
  if (tampa) partes.push(B(Uint32Array.from(tampa.idx)), B(tampa.pos), B(tampa.cor));
  if (tampa && tampa.uv) partes.push(B(tampa.uv), tampa.imagem); // views 8 (uv) e 9 (imagem da madeira)
  const views = []; let off = 0; const chunks = [];
  partes.forEach((p, i) => {
    const pp = pad4(p);
    views.push({ buffer: 0, byteOffset: off, byteLength: p.length, ...(i === 0 || i === 5 ? { target: 34963 } : i === 4 || i === 9 ? {} : { target: 34962 }) });
    chunks.push(pp); off += pp.length;
  });
  const min = [Infinity, Infinity, Infinity], max = [-Infinity, -Infinity, -Infinity];
  for (let i = 0; i < nv; i++) for (let k = 0; k < 3; k++) { const v = pos[i * 3 + k]; if (v < min[k]) min[k] = v; if (v > max[k]) max[k] = v; }
  const j = {
    asset: { version: '2.0', generator: 'cardapio-ar' }, extensionsUsed: ['KHR_materials_unlit'],
    scene: 0, scenes: [{ nodes: [0] }], nodes: [{ mesh: 0 }],
    meshes: [{ primitives: [{ attributes: { POSITION: 1, NORMAL: 2, TEXCOORD_0: 3 }, indices: 0, material: 0, mode: 4 }] }],
    materials: [{ pbrMetallicRoughness: { baseColorTexture: { index: 0 }, metallicFactor: 0, roughnessFactor: 1 }, extensions: { KHR_materials_unlit: {} } }],
    samplers: [{ magFilter: 9729, minFilter: 9987, wrapS: 33071, wrapT: 33071 }],
    textures: [{ sampler: 0, source: 0 }],
    images: [{ bufferView: 4, mimeType: mime }],
    accessors: [
      { bufferView: 0, componentType: grande ? 5125 : 5123, count: idx.length, type: 'SCALAR' },
      { bufferView: 1, componentType: 5126, count: nv, type: 'VEC3', min, max },
      { bufferView: 2, componentType: 5126, count: nv, type: 'VEC3' },
      { bufferView: 3, componentType: 5126, count: nv, type: 'VEC2' },
    ],
    bufferViews: views,
    buffers: [{ byteLength: off }],
  };
  if (tampa) {
    const tn = tampa.pos.length / 3, tmin = [Infinity, Infinity, Infinity], tmax = [-Infinity, -Infinity, -Infinity];
    for (let i = 0; i < tn; i++) for (let k = 0; k < 3; k++) { const v = tampa.pos[i * 3 + k]; if (v < tmin[k]) tmin[k] = v; if (v > tmax[k]) tmax[k] = v; }
    j.accessors.push({ bufferView: 5, componentType: 5125, count: tampa.idx.length, type: 'SCALAR' }, { bufferView: 6, componentType: 5126, count: tn, type: 'VEC3', min: tmin, max: tmax }, { bufferView: 7, componentType: 5126, count: tn, type: 'VEC3' });
    j.meshes[0].primitives.push({ attributes: { POSITION: 5, COLOR_0: 6 }, indices: 4, material: 1, mode: 4 });
    const mat = { pbrMetallicRoughness: { baseColorFactor: [1, 1, 1, 1], metallicFactor: 0, roughnessFactor: 1 }, doubleSided: true, extensions: { KHR_materials_unlit: {} } };
    if (tampa.uv) {
      j.accessors.push({ bufferView: 8, componentType: 5126, count: tn, type: 'VEC2' });
      j.meshes[0].primitives[1].attributes.TEXCOORD_0 = 7;
      j.images.push({ bufferView: 9, mimeType: 'image/jpeg' });
      j.textures.push({ sampler: 0, source: 1 });
      mat.pbrMetallicRoughness.baseColorTexture = { index: 1 };
    }
    j.materials.push(mat);
  }
  const js = pad4(Buffer.from(JSON.stringify(j)), 0x20);
  const bin = Buffer.concat(chunks);
  const h = Buffer.alloc(12); h.writeUInt32LE(0x46546c67, 0); h.writeUInt32LE(2, 4); h.writeUInt32LE(12 + 8 + js.length + 8 + bin.length, 8);
  const c1 = Buffer.alloc(8); c1.writeUInt32LE(js.length, 0); c1.writeUInt32LE(0x4e4f534a, 4);
  const c2 = Buffer.alloc(8); c2.writeUInt32LE(bin.length, 0); c2.writeUInt32LE(0x004e4942, 4);
  fs.writeFileSync(arq, Buffer.concat([h, c1, js, c2, bin]));
}
