// Fecha o fundo da tábua: um "molde" com o formato da tábua vista de cima,
// com fundo e lateral baixa, na cor da madeira (tirada da própria foto), um pouco recuado
// para ficar por trás da lateral original onde ela existe e tapar onde ela falhou.
import jpeg from 'jpeg-js';
import { construirLateral } from './lateral.mjs';

const CEL = 0.001;      // grade de 1 mm
const RECUO = 2;        // recuo da lateral (mm)
const FURO_MIN = 120;   // buracos menores que isso (mm²) são tapados; maiores (ex.: furo do cabo) ficam

export function fazerTampa(pos, idx, nrm, uv, imagemJpeg, topoH, { lateral = false } = {}) {
  const n = pos.length / 3;
  let mnx = Infinity, mxx = -Infinity, mnz = Infinity, mxz = -Infinity;
  for (let i = 0; i < n; i++) { mnx = Math.min(mnx, pos[i * 3]); mxx = Math.max(mxx, pos[i * 3]); mnz = Math.min(mnz, pos[i * 3 + 2]); mxz = Math.max(mxz, pos[i * 3 + 2]); }
  const x0 = mnx - 0.005, z0 = mnz - 0.005;
  const W = Math.ceil((mxx - mnx + 0.01) / CEL), H = Math.ceil((mxz - mnz + 0.01) / CEL);
  let g = new Uint8Array(W * H);
  const tudo = new Uint8Array(W * H); // sombra de tudo (comida incluída)

  // 1) pega a "sombra" da tábua: triângulos até um pouco acima do topo dela
  const lim = topoH + 0.003;
  for (let t = 0; t < idx.length; t += 3) {
    const a = idx[t], b = idx[t + 1], c = idx[t + 2];
    const alto = Math.max(pos[a * 3 + 1], pos[b * 3 + 1], pos[c * 3 + 1]) > lim;
    const ax = (pos[a * 3] - x0) / CEL, az = (pos[a * 3 + 2] - z0) / CEL;
    const bx = (pos[b * 3] - x0) / CEL, bz = (pos[b * 3 + 2] - z0) / CEL;
    const cx = (pos[c * 3] - x0) / CEL, cz = (pos[c * 3 + 2] - z0) / CEL;
    const i0 = Math.floor(Math.min(ax, bx, cx)), i1 = Math.ceil(Math.max(ax, bx, cx));
    const k0 = Math.floor(Math.min(az, bz, cz)), k1 = Math.ceil(Math.max(az, bz, cz));
    const area = (bx - ax) * (cz - az) - (cx - ax) * (bz - az);
    for (let k = k0; k <= k1; k++) for (let i = i0; i <= i1; i++) {
      const px = i + 0.5, pz = k + 0.5;
      const w0 = ((bx - px) * (cz - pz) - (cx - px) * (bz - pz)) / area;
      const w1 = ((cx - px) * (az - pz) - (ax - px) * (cz - pz)) / area;
      const ok = Math.abs(area) < 1e-9 ? false : w0 >= -0.05 && w1 >= -0.05 && 1 - w0 - w1 >= -0.05;
      if (ok || (i === Math.round(ax) && k === Math.round(az))) if (i >= 0 && k >= 0 && i < W && k < H) { tudo[k * W + i] = 1; if (!alto) g[k * W + i] = 1; }
    }
  }

  const viz = (f, r, valor) => { // dilata (valor=1) ou erode (valor=0) por r células
    const o = Uint8Array.from(f);
    for (let k = 0; k < H; k++) for (let i = 0; i < W; i++) {
      if (f[k * W + i] === valor) continue;
      search: for (let dk = -r; dk <= r; dk++) for (let di = -r; di <= r; di++) {
        if (di * di + dk * dk > r * r) continue;
        const ii = i + di, kk = k + dk;
        const v = ii < 0 || kk < 0 || ii >= W || kk >= H ? 0 : f[kk * W + ii];
        if (v === valor) { o[k * W + i] = valor; break search; }
      }
    }
    return o;
  };
  g = viz(viz(g, 3, 1), 3, 0); // fecha fresinhas

  // 2) componentes: mantém a maior peça cheia; tapa buracos pequenos
  const comp = (alvo) => {
    const rot = new Int32Array(W * H).fill(-1), tams = [];
    for (let s = 0; s < W * H; s++) {
      if (g[s] !== alvo || rot[s] >= 0) continue;
      const id = tams.length, pilha = [s]; rot[s] = id; let c = 0, borda = false;
      while (pilha.length) {
        const p = pilha.pop(); c++;
        const i = p % W, k = (p - i) / W;
        if (i === 0 || k === 0 || i === W - 1 || k === H - 1) borda = true;
        for (const q of [i > 0 ? p - 1 : -1, i < W - 1 ? p + 1 : -1, k > 0 ? p - W : -1, k < H - 1 ? p + W : -1])
          if (q >= 0 && g[q] === alvo && rot[q] < 0) { rot[q] = id; pilha.push(q); }
      }
      tams.push({ c, borda });
    }
    return { rot, tams };
  };
  const cheio = comp(1);
  const maior = cheio.tams.reduce((m, t, i) => (t.c > cheio.tams[m].c ? i : m), 0);
  for (let s = 0; s < W * H; s++) if (g[s] && cheio.rot[s] !== maior) g[s] = 0;
  const vazio = comp(0);
  let furos = 0;
  for (let s = 0; s < W * H; s++) {
    const t = vazio.tams[vazio.rot[s]];
    if (!g[s] && t && !t.borda) { if (t.coberto === undefined) t.coberto = 0; }
  }
  for (let s = 0; s < W * H; s++) { const t = !g[s] && vazio.tams[vazio.rot[s]]; if (t && !t.borda && tudo[s]) t.coberto++; }
  for (let s = 0; s < W * H; s++) {
    const t = vazio.tams[vazio.rot[s]];
    if (!g[s] && t && !t.borda) { if (t.c < FURO_MIN || t.coberto > t.c * 0.6) g[s] = 1; else if (!t.contado) { t.contado = true; furos++; } }
  }
  // recua para ficar por dentro da lateral original (no modo lateral a tampa É a lateral: sem recuo)
  if (!lateral) g = viz(g, RECUO, 0);

  const img = jpeg.decode(imagemJpeg, { useTArray: true, maxMemoryUsageInMB: 1024 });
  // modo lateral: borda nova, lisa, com a madeira real do tampo
  if (lateral) return construirLateral({ g, W, H, x0, z0, CEL, pos, idx, uv, img, topoH });

  // 3) cor da madeira: mediana da lateral da tábua na própria textura
  const rs = [], gs = [], bs = [];
  for (let i = 0; i < n; i++) {
    const y = pos[i * 3 + 1];
    // cor: da lateral original; no modo lateral, do tampo (a lateral original veio manchada)
    if (lateral ? (Math.abs(y - topoH) > topoH * 0.12 || nrm[i * 3 + 1] < 0.9) : (y < topoH * 0.25 || y > topoH * 0.8 || Math.abs(nrm[i * 3 + 1]) > 0.35)) continue;
    const u = Math.min(img.width - 1, Math.max(0, Math.round(uv[i * 2] * (img.width - 1))));
    const v = Math.min(img.height - 1, Math.max(0, Math.round(uv[i * 2 + 1] * (img.height - 1))));
    const p = (v * img.width + u) * 4;
    rs.push(img.data[p]); gs.push(img.data[p + 1]); bs.push(img.data[p + 2]);
  }
  const med = (a) => { a.sort((x, y) => x - y); return a[Math.floor(a.length / 2)] / 255; };
  const lin = (c) => (c <= 0.04045 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4));
  const madeira = [med(rs), med(gs), med(bs)].map((c) => (lateral ? c * 0.9 : c));
  // veio da madeira: faixas finas ao longo do comprimento da tábua (eixo x), com leve ondulação
  const veio = (x, z) => 0.9 + 0.06 * Math.sin(z * 1300 + Math.sin(x * 55) * 2.5) + 0.04 * Math.sin(z * 410 + x * 9);
  // no modo lateral a madeira fica lisa, com variação de tom bem suave (o veio em pé parecia listra)
  const suave = (x, z) => 0.97 + 0.03 * Math.sin(x * 60 + z * 45);
  const cor = (x, z, f) => madeira.map((c) => lin(Math.min(1, c * f * (lateral ? suave(x, z) : veio(x, z)))));

  // 4) monta a malha: fundo em faixas por linha + paredes nas bordas
  const P = [], C = [], I = [];
  const vert = (x, y, z, f) => { P.push(x, y, z); C.push(...cor(x, z, f)); return P.length / 3 - 1; };
  const X = (i) => x0 + i * CEL, Z = (k) => z0 + k * CEL;
  const yb = 0, yt = lateral ? topoH * 0.85 : Math.max(0.004, topoH - 0.003);
  for (let k = 0; k < H; k++) {
    let i = 0;
    while (i < W) {
      if (!g[k * W + i]) { i++; continue; }
      let j = i; while (j < W && g[k * W + j]) j++;
      const a = vert(X(i), yb, Z(k), 0.8), b = vert(X(j), yb, Z(k), 0.8), c = vert(X(j), yb, Z(k + 1), 0.8), d = vert(X(i), yb, Z(k + 1), 0.8);
      I.push(a, c, b, a, d, c); // virado para baixo
      i = j;
    }
  }
  const cel = (i, k) => (i < 0 || k < 0 || i >= W || k >= H ? 0 : g[k * W + i]);
  const parede = (xa, za, xb, zb) => {
    const fb = lateral ? 0.9 : 0.88, ft = lateral ? 1 : 0.95;
    const a = vert(xa, yb, za, fb), b = vert(xb, yb, zb, fb), c = vert(xb, yt, zb, ft), d = vert(xa, yt, za, ft);
    I.push(a, b, c, a, c, d);
  };
  let paredes = 0;
  for (let k = 0; k < H; k++) for (let i = 0; i < W; i++) {
    if (!g[k * W + i]) continue;
    if (!cel(i - 1, k)) { parede(X(i), Z(k + 1), X(i), Z(k)); paredes++; }
    if (!cel(i + 1, k)) { parede(X(i + 1), Z(k), X(i + 1), Z(k + 1)); paredes++; }
    if (!cel(i, k - 1)) { parede(X(i), Z(k), X(i + 1), Z(k)); paredes++; }
    if (!cel(i, k + 1)) { parede(X(i + 1), Z(k + 1), X(i), Z(k + 1)); paredes++; }
  }
  console.log(`tampa: madeira rgb(${madeira.map((c) => Math.round(c * 255)).join(',')}), ${furos} furo(s) mantido(s), ${paredes} trechos de parede, altura ${(yt * 100).toFixed(1)} cm, ${I.length / 3} triângulos`);
  return { pos: Float32Array.from(P), cor: Float32Array.from(C), idx: Uint32Array.from(I) };
}
