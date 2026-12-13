// Gera o arquivo de realidade aumentada do iPhone (.usdz) a partir do .glb do site, leve e rápido de abrir:
//   malha indexada (sem repetir pontos), números curtos e fotos em JPG; material com a foto como cor (o iPhone
//   ignora material "unlit"/emissivo). A malha fica dentro de um prim sem tipo ("Geometry"), como no exportador
//   do three.js: referenciar um Mesh direto num Xform faria ele virar Xform e sumir. Ancorado no plano horizontal (mesa), metros, eixo Y para cima.
// Uso: node usdz.mjs <entrada.glb> <saida.usdz>
import fs from 'node:fs';
import zlib from 'node:zlib';
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import jpeg from 'jpeg-js';

const [, , ent, sai] = process.argv;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const doc = await io.read(ent);

const arquivos = []; // { nome, dados }
const f = (x, d) => { const s = x.toFixed(d); return s.includes('.') ? s.replace(/0+$/, '').replace(/\.$/, '') : s; };
const fotos = new Map();
function foto(tex) {
  if (fotos.has(tex)) return fotos.get(tex);
  let dados = Buffer.from(tex.getImage());
  if (tex.getMimeType() !== 'image/jpeg') throw new Error('textura não é JPG');
  const img = jpeg.decode(dados, { useTArray: true, maxMemoryUsageInMB: 1024 });
  if (img.width > 2048) throw new Error('textura grande demais');
  const nome = `textures/foto${fotos.size}.jpg`;
  arquivos.push({ nome, dados });
  fotos.set(tex, nome);
  return nome;
}

let objetos = '', materiais = '', k = 0;
for (const malha of doc.getRoot().listMeshes()) for (const pr of malha.listPrimitives()) {
  const P = pr.getAttribute('POSITION').getArray(), N = pr.getAttribute('NORMAL')?.getArray(), T = pr.getAttribute('TEXCOORD_0')?.getArray();
  const I = pr.getIndices().getArray(), nv = P.length / 3;
  const m = pr.getMaterial(), tex = m.getBaseColorTexture() || m.getEmissiveTexture();
  const pts = [], nrm = [], st = [];
  for (let i = 0; i < nv; i++) {
    pts.push(`(${f(P[i * 3], 4)},${f(P[i * 3 + 1], 4)},${f(P[i * 3 + 2], 4)})`);
    if (N) nrm.push(`(${f(N[i * 3], 2)},${f(N[i * 3 + 1], 2)},${f(N[i * 3 + 2], 2)})`);
    if (T) st.push(`(${f(T[i * 2], 4)},${f(1 - T[i * 2 + 1], 4)})`);
  }
  const geo = `#usda 1.0
(
    defaultPrim = "Geometry"
    metersPerUnit = 1
    upAxis = "Y"
)

def "Geometry"
{
  def Mesh "Geometry"
  {
    int[] faceVertexCounts = [${new Array(I.length / 3).fill(3).join(',')}]
    int[] faceVertexIndices = [${Array.from(I).join(',')}]
    point3f[] points = [${pts.join(',')}]
${N ? `    normal3f[] normals = [${nrm.join(',')}] (
        interpolation = "vertex"
    )
` : ''}${T ? `    texCoord2f[] primvars:st = [${st.join(',')}] (
        interpolation = "vertex"
    )
` : ''}    uniform token subdivisionScheme = "none"
    uniform bool doubleSided = 1
  }
}
`;
  arquivos.push({ nome: `geometries/g${k}.usda`, dados: Buffer.from(geo) });
  objetos += `
        def Xform "Peca${k}" (
            prepend references = @./geometries/g${k}.usda@</Geometry>
            prepend apiSchemas = ["MaterialBindingAPI"]
        )
        {
            rel material:binding = </Materials/M${k}>
        }
`;
  const cor = tex ? `color3f inputs:diffuseColor.connect = </Materials/M${k}/Foto${k}.outputs:rgb>` : 'color3f inputs:diffuseColor = (0.8, 0.8, 0.8)';
  materiais += `
        def Material "M${k}"
        {
            token outputs:surface.connect = </Materials/M${k}/Superficie${k}.outputs:surface>
            def Shader "Superficie${k}"
            {
                uniform token info:id = "UsdPreviewSurface"
                ${cor}
                float inputs:roughness = 1
                float inputs:metallic = 0
                token outputs:surface
            }
${tex ? `            def Shader "Coords${k}"
            {
                uniform token info:id = "UsdPrimvarReader_float2"
                token inputs:varname = "st"
                float2 outputs:result
            }
            def Shader "Foto${k}"
            {
                uniform token info:id = "UsdUVTexture"
                asset inputs:file = @${foto(tex)}@
                float2 inputs:st.connect = </Materials/M${k}/Coords${k}.outputs:result>
                token inputs:sourceColorSpace = "sRGB"
                token inputs:wrapS = "clamp"
                token inputs:wrapT = "clamp"
                float3 outputs:rgb
            }
` : ''}        }
`;
  k++;
}
const raiz = `#usda 1.0
(
    defaultPrim = "Root"
    metersPerUnit = 1
    upAxis = "Y"
)

def Xform "Root" (
    assetInfo = { string name = "Root" }
)
{
    token preliminary:anchoring:type = "plane"
    token preliminary:planeAnchoring:alignment = "horizontal"
${objetos}}

def "Materials"
{${materiais}}
`;
arquivos.unshift({ nome: 'model.usda', dados: Buffer.from(raiz) });

// zip sem compressão, com cada arquivo começando em múltiplo de 64 bytes (exigência do USDZ)
const partes = [], central = []; let off = 0;
for (const a of arquivos) {
  const nome = Buffer.from(a.nome), crc = zlib.crc32(a.dados);
  let extra = (64 - ((off + 30 + nome.length) % 64)) % 64; if (extra > 0 && extra < 4) extra += 64;
  const ex = Buffer.alloc(extra); if (extra) { ex.writeUInt16LE(0x1986, 0); ex.writeUInt16LE(extra - 4, 2); }
  const h = Buffer.alloc(30);
  h.writeUInt32LE(0x04034b50, 0); h.writeUInt16LE(20, 4); h.writeUInt16LE(0, 6); h.writeUInt16LE(0, 8); h.writeUInt32LE(0, 10);
  h.writeUInt32LE(crc, 14); h.writeUInt32LE(a.dados.length, 18); h.writeUInt32LE(a.dados.length, 22); h.writeUInt16LE(nome.length, 26); h.writeUInt16LE(extra, 28);
  const c = Buffer.alloc(46);
  c.writeUInt32LE(0x02014b50, 0); c.writeUInt16LE(20, 4); c.writeUInt16LE(20, 6); c.writeUInt32LE(0, 12);
  c.writeUInt32LE(crc, 16); c.writeUInt32LE(a.dados.length, 20); c.writeUInt32LE(a.dados.length, 24); c.writeUInt16LE(nome.length, 28); c.writeUInt32LE(off, 42);
  central.push(c, nome);
  partes.push(h, nome, ex, a.dados);
  off += 30 + nome.length + extra + a.dados.length;
}
const cd = Buffer.concat(central), fim = Buffer.alloc(22);
fim.writeUInt32LE(0x06054b50, 0); fim.writeUInt16LE(arquivos.length, 8); fim.writeUInt16LE(arquivos.length, 10); fim.writeUInt32LE(cd.length, 12); fim.writeUInt32LE(off, 16);
fs.writeFileSync(sai, Buffer.concat([...partes, cd, fim]));
console.log(`${sai}: ${(off / 1e6).toFixed(1)} MB, ${k} peça(s), ${fotos.size} foto(s)`);
