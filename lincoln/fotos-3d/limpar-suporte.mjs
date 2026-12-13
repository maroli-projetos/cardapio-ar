// Limpa um lanche escaneado (KIRI/Polycam) que está numa TÁBUA em cima de um SUPORTE (pé de vidro) sobre a mesa:
//   junta vértices repetidos, nivela pela tábua, tira mesa + suporte + fundo da tábua,
//   fecha o fundo com madeira, simplifica, põe no chão/centro e acerta a escala pelo pão.
// Uso: node limpar-suporte.mjs <entrada.glb> <saida.glb> [diametroPaoCm=11.5] [triangulos=200000]
// A tábua escaneada sai inteira e entra uma tábua nova (tabua.mjs), com a foto real do tampo e borda perfeita.
import { ler, escrever } from './glb.mjs';
import { construirTabua, construirRedonda } from './tabua.mjs';
import jpeg from 'jpeg-js';
import { MeshoptSimplifier as S } from 'meshoptimizer';

const [, , ent, sai, paoCm = '11.5', alvoTri = '200000', ...modos] = process.argv;
const m = ler(ent);

// 1) solda: o arquivo vem com cada triângulo solto; junta vértices de mesma posição e mesma coordenada de textura
let P, U, I;
{
  const n = m.pos.length / 3, mapa = new Map(), novo = new Int32Array(n), pos = [], uv = [];
  for (let i = 0; i < n; i++) {
    const k = `${Math.round(m.pos[i * 3] * 1e5)},${Math.round(m.pos[i * 3 + 1] * 1e5)},${Math.round(m.pos[i * 3 + 2] * 1e5)},${Math.round(m.uv[i * 2] * 1e5)},${Math.round(m.uv[i * 2 + 1] * 1e5)}`;
    let v = mapa.get(k); if (v === undefined) { v = pos.length / 3; mapa.set(k, v); pos.push(m.pos[i * 3], m.pos[i * 3 + 1], m.pos[i * 3 + 2]); uv.push(m.uv[i * 2], m.uv[i * 2 + 1]); }
    novo[i] = v;
  }
  P = Float32Array.from(pos); U = Float32Array.from(uv); I = Uint32Array.from(m.idx, (i) => novo[i]);
  console.log('vértices', n, '->', P.length / 3, '| triângulos', I.length / 3);
}
let nv = P.length / 3;
const faixaY = () => { let a = Infinity, b = -Infinity; for (let i = 0; i < nv; i++) { a = Math.min(a, P[i * 3 + 1]); b = Math.max(b, P[i * 3 + 1]); } return [a, b]; };

// plano horizontal por amostragem (RANSAC) entre os pontos aceitos por "filtro"
function plano(filtro, tol, semente) {
  let s = semente; const r = () => { s = (s * 48271) % 2147483647; return s / 2147483647; };
  const cand = []; for (let i = 0; i < nv; i++) if (filtro(i)) cand.push(i);
  let melhor = null;
  for (let it = 0; it < 3000; it++) {
    const a = [0, 1, 2].map(() => cand[Math.floor(r() * cand.length)]).map((k) => [P[k * 3], P[k * 3 + 1], P[k * 3 + 2]]);
    const u = [a[1][0] - a[0][0], a[1][1] - a[0][1], a[1][2] - a[0][2]], v = [a[2][0] - a[0][0], a[2][1] - a[0][1], a[2][2] - a[0][2]];
    let N = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]];
    const l = Math.hypot(...N); if (l < 1e-12) continue; N = N.map((x) => x / l);
    if (Math.abs(N[1]) < 0.95) continue; if (N[1] < 0) N = N.map((x) => -x);
    const d = -(N[0] * a[0][0] + N[1] * a[0][1] + N[2] * a[0][2]);
    let c = 0; for (let j = 0; j < cand.length; j += 7) { const k = cand[j]; if (Math.abs(N[0] * P[k * 3] + N[1] * P[k * 3 + 1] + N[2] * P[k * 3 + 2] + d) < tol) c++; }
    if (!melhor || c > melhor.c) melhor = { N, d, c };
  }
  // refina: ajuste por mínimos quadrados (y = ax + bz + c) nos pontos do plano
  const dentro = cand.filter((k) => Math.abs(melhor.N[0] * P[k * 3] + melhor.N[1] * P[k * 3 + 1] + melhor.N[2] * P[k * 3 + 2] + melhor.d) < tol);
  let sxx = 0, sxz = 0, szz = 0, sx = 0, sz = 0, sy = 0, sxy = 0, szy = 0; const q = dentro.length;
  for (const k of dentro) { const x = P[k * 3], y = P[k * 3 + 1], z = P[k * 3 + 2]; sxx += x * x; sxz += x * z; szz += z * z; sx += x; sz += z; sy += y; sxy += x * y; szy += z * y; }
  const M = [[sxx, sxz, sx], [sxz, szz, sz], [sx, sz, q]], B = [sxy, szy, sy];
  const det = (A) => A[0][0] * (A[1][1] * A[2][2] - A[1][2] * A[2][1]) - A[0][1] * (A[1][0] * A[2][2] - A[1][2] * A[2][0]) + A[0][2] * (A[1][0] * A[2][1] - A[1][1] * A[2][0]);
  const D = det(M), col = (c) => M.map((row, i) => row.map((x, j) => (j === c ? B[i] : x)));
  const a = det(col(0)) / D, b = det(col(1)) / D;
  const N = [-a, 1, -b]; const l = Math.hypot(...N);
  return { N: N.map((x) => x / l), pontos: dentro.length };
}
function nivelar(N) {
  const [nx, ny, nz] = N, ang = Math.acos(Math.min(1, ny));
  if (ang < 1e-5) return ang;
  const kl = Math.hypot(nz, nx), kx = -nz / kl, kz = nx / kl, c = Math.cos(ang), sn = Math.sin(ang);
  for (let i = 0; i < nv; i++) {
    const x = P[i * 3], y = P[i * 3 + 1], z = P[i * 3 + 2], kv = kx * x + kz * z;
    P[i * 3] = x * c + -kz * y * sn + kx * kv * (1 - c);
    P[i * 3 + 1] = y * c + (kz * x - kx * z) * sn;
    P[i * 3 + 2] = z * c + kx * y * sn + kz * kv * (1 - c);
  }
  return ang;
}
const hist = (passo, filtro = () => true) => { const [y0] = faixaY(); const h = new Map(); for (let i = 0; i < nv; i++) if (filtro(i)) { const k = Math.floor((P[i * 3 + 1] - y0) / passo); h.set(k, (h.get(k) || 0) + 1); } return { h, y0 }; };

// 2) nivela pela mesa (o maior plano) e desvira se precisar (o lanche fica do lado com mais pontos)
let [y0, y1] = faixaY(); let alt = y1 - y0;
let ang = nivelar(plano(() => true, alt * 0.004, 7).N);
console.log('mesa inclinada', (ang * 180 / Math.PI).toFixed(2), 'graus');
let mesaY;
{
  // as duas camadas planas mais cheias são a mesa e o tampo da tábua; a mesa é a mais LARGA
  [y0, y1] = faixaY(); alt = y1 - y0;
  const { h } = hist(alt / 400);
  const ord = [...h.entries()].sort((a, b) => b[1] - a[1]);
  const kA = ord[0][0], kB = ord.find(([k]) => Math.abs(k - kA) > 20)[0];
  const largura = (k) => { const xs = [], zs = []; for (let i = 0; i < nv; i++) if (Math.floor((P[i * 3 + 1] - y0) / (alt / 400)) === k) { xs.push(P[i * 3]); zs.push(P[i * 3 + 2]); } xs.sort((a, b) => a - b); zs.sort((a, b) => a - b); const q = (a, f) => a[Math.floor(f * (a.length - 1))]; return (q(xs, .95) - q(xs, .05)) * (q(zs, .95) - q(zs, .05)); };
  const [kMesa, kTabua] = largura(kA) > largura(kB) ? [kA, kB] : [kB, kA];
  mesaY = y0 + (kMesa + 0.5) * alt / 400;
  if (kTabua < kMesa) { for (let i = 0; i < nv; i++) { P[i * 3 + 1] = -P[i * 3 + 1]; P[i * 3 + 2] = -P[i * 3 + 2]; } mesaY = -mesaY; console.log('estava de cabeça para baixo — desvirado'); }
  [y0, y1] = faixaY(); alt = y1 - mesaY;
}

// 3) tampo da tábua: a camada horizontal mais cheia bem acima da mesa; nivela de novo, agora pela tábua
let topoY;
{
  const passo = alt / 500, { h, y0: b0 } = hist(passo, (i) => P[i * 3 + 1] > mesaY + alt * 0.12);
  // camadas planas fortes; o tampo é a MAIS BAIXA delas (a aba de um prato em cima pode ter mais pontos)
  const suave = new Map(); for (const [kk] of h) suave.set(kk, (h.get(kk - 1) || 0) + h.get(kk) + (h.get(kk + 1) || 0));
  const ordem = [...suave.entries()].sort((a, b) => b[1] - a[1]), maxC = ordem[0][1];
  const fortes = ordem.filter(([, c]) => c >= maxC * 0.45).map(([kk]) => kk);
  console.log('camadas fortes (altura relativa):', fortes.slice(0, 6).map((kk) => ((b0 + kk * passo - mesaY) / alt).toFixed(3)).join(' '));
  const k = Math.min(...fortes);
  const yAprox = b0 + (k + 0.5) * passo;
  const pl = plano((i) => Math.abs(P[i * 3 + 1] - yAprox) < alt * 0.02, alt * 0.002, 11);
  ang = nivelar(pl.N);
  console.log('tábua inclinada', (ang * 180 / Math.PI).toFixed(2), 'graus em relação à mesa');
  const r = hist(alt / 1000, (i) => Math.abs(P[i * 3 + 1] - yAprox) < alt * 0.03);
  const [k2] = [...r.h.entries()].sort((a, b) => b[1] - a[1])[0];
  topoY = r.y0 + (k2 + 0.5) * alt / 1000;
  console.log('mesa', mesaY.toFixed(3), 'tampo da tábua', topoY.toFixed(3));
}

// 4) contorno da tábua visto de cima (grade) e espessura dela (pela lateral)
const tolTopo = alt * 0.006;
let mnx = Infinity, mxx = -Infinity, mnz = Infinity, mxz = -Infinity;
for (let i = 0; i < nv; i++) if (Math.abs(P[i * 3 + 1] - topoY) < tolTopo) { mnx = Math.min(mnx, P[i * 3]); mxx = Math.max(mxx, P[i * 3]); mnz = Math.min(mnz, P[i * 3 + 2]); mxz = Math.max(mxz, P[i * 3 + 2]); }
const CEL = Math.max(mxx - mnx, mxz - mnz) / 300, gx0 = mnx - 10 * CEL, gz0 = mnz - 10 * CEL;
const GW = Math.ceil((mxx - mnx) / CEL) + 21, GH = Math.ceil((mxz - mnz) / CEL) + 21;
const celula = (x, z) => { const i = Math.floor((x - gx0) / CEL), k = Math.floor((z - gz0) / CEL); return i < 0 || k < 0 || i >= GW || k >= GH ? -1 : k * GW + i; };
let tabua = new Uint8Array(GW * GH);
for (let i = 0; i < nv; i++) if (Math.abs(P[i * 3 + 1] - topoY) < tolTopo) { const c = celula(P[i * 3], P[i * 3 + 2]); if (c >= 0) tabua[c]++; }
for (let c = 0; c < tabua.length; c++) tabua[c] = tabua[c] >= 2 ? 1 : 0;
const morf = (f, r, val) => { const o = Uint8Array.from(f); for (let k = 0; k < GH; k++) for (let i = 0; i < GW; i++) { if (f[k * GW + i] === val) continue; fora: for (let dk = -r; dk <= r; dk++) for (let di = -r; di <= r; di++) { if (di * di + dk * dk > r * r) continue; const ii = i + di, kk = k + dk; const v = ii < 0 || kk < 0 || ii >= GW || kk >= GH ? 0 : f[kk * GW + ii]; if (v === val) { o[k * GW + i] = val; break fora; } } } return o; };
tabua = morf(morf(tabua, 3, 1), 3, 0);
{ // maior peça + preenche o interior (embaixo do lanche)
  const rot = new Int32Array(GW * GH).fill(-1); let maior = -1, tm = 0;
  for (let s = 0; s < GW * GH; s++) { if (!tabua[s] || rot[s] >= 0) continue; let c = 0; const p = [s]; rot[s] = s; while (p.length) { const q = p.pop(); c++; const i = q % GW, k = (q - i) / GW; for (const w of [i > 0 ? q - 1 : -1, i < GW - 1 ? q + 1 : -1, k > 0 ? q - GW : -1, k < GH - 1 ? q + GW : -1]) if (w >= 0 && tabua[w] && rot[w] < 0) { rot[w] = s; p.push(w); } } if (c > tm) { tm = c; maior = s; } }
  for (let s = 0; s < GW * GH; s++) tabua[s] = rot[s] === maior ? 1 : 0;
  const fora = new Uint8Array(GW * GH), p = [0]; fora[0] = 1;
  while (p.length) { const q = p.pop(), i = q % GW, k = (q - i) / GW; for (const w of [i > 0 ? q - 1 : -1, i < GW - 1 ? q + 1 : -1, k > 0 ? q - GW : -1, k < GH - 1 ? q + GW : -1]) if (w >= 0 && !tabua[w] && !fora[w]) { fora[w] = 1; p.push(w); } }
  for (let s = 0; s < GW * GH; s++) if (!fora[s]) tabua[s] = 1;
}
const naTabua = (x, z, folga = 0) => { const c = celula(x, z); return c >= 0 && (folga ? tabuaLarga : tabua)[c] === 1; };
const tabuaLarga = morf(tabua, 4, 1);
const borda = (() => { const dentro = morf(tabua, 6, 0); const o = new Uint8Array(GW * GH); for (let s = 0; s < GW * GH; s++) o[s] = tabuaLarga[s] && !dentro[s] ? 1 : 0; return o; })();
const tabuaLat = morf(tabua, 12, 1);
let fundoY;
{ // a lateral desce do tampo até o fundo; embaixo dela vem um vão (até o suporte/mesa)
  const passo = alt / 1000, cont = new Map();
  for (let i = 0; i < nv; i++) { const y = P[i * 3 + 1]; if (y >= topoY || y < mesaY) continue; const c = celula(P[i * 3], P[i * 3 + 2]); if (c >= 0 && borda[c]) { const k = Math.floor((topoY - y) / passo); cont.set(k, (cont.get(k) || 0) + 1); } }
  const ref = Math.max(...[...cont.entries()].filter(([k]) => k < 30).map(([, c]) => c)) * 0.04;
  let k = 1, vazios = 0;
  for (; k < 1000; k++) { if ((cont.get(k) || 0) < ref) { if (++vazios >= 4) break; } else vazios = 0; }
  fundoY = topoY - (k - vazios + 1) * passo;
  console.log('fundo da tábua', fundoY.toFixed(3), '— espessura', ((topoY - fundoY) / alt * 100).toFixed(1) + '% da altura');
}

// 5) retângulo da tábua (cantos arredondados), medido pela lateral dela
const esp = topoY - fundoY;
let ret;
{
  const lat = [];
  for (let i = 0; i < nv; i++) { const y = P[i * 3 + 1]; if (y > fundoY + esp * 0.15 && y < topoY - esp * 0.15 && tabuaLat[celula(P[i * 3], P[i * 3 + 2])] === 1) lat.push(P[i * 3], P[i * 3 + 2]); }
  const q = (a, f) => a[Math.floor(f * (a.length - 1))];
  const medir = (ang) => { const c = Math.cos(ang), sn = Math.sin(ang), us = [], vs = []; for (let i = 0; i < lat.length; i += 2) { us.push(lat[i] * c + lat[i + 1] * sn); vs.push(-lat[i] * sn + lat[i + 1] * c); } us.sort((x, y) => x - y); vs.sort((x, y) => x - y); return { us, vs, area: (q(us, .998) - q(us, .002)) * (q(vs, .998) - q(vs, .002)) }; };
  let melhor = null;
  for (let g = 0; g < 90; g += 0.25) { const m2 = medir(g * Math.PI / 180); if (!melhor || m2.area < melhor.area) melhor = { ...m2, ang: g * Math.PI / 180 }; }
  for (let g = -0.25; g <= 0.25; g += 0.02) { const ang = melhor.ang + g * Math.PI / 180, m2 = medir(ang); if (m2.area < melhor.area) melhor = { ...m2, ang }; }
  const u0 = q(melhor.us, .001), u1 = q(melhor.us, .999), v0 = q(melhor.vs, .001), v1 = q(melhor.vs, .999);
  const a = (u1 - u0) / 2, b = (v1 - v0) / 2, cu = (u0 + u1) / 2, cv = (v0 + v1) / 2;
  const c = Math.cos(melhor.ang), sn = Math.sin(melhor.ang);
  // raio dos cantos: o quanto o canto "falta" na diagonal
  const raios = [];
  for (const [su, sv] of [[1, 1], [-1, 1], [-1, -1], [1, -1]]) {
    const ds = []; for (let i = 0; i < lat.length; i += 2) { const u = lat[i] * c + lat[i + 1] * sn - cu, v = -lat[i] * sn + lat[i + 1] * c - cv; if (u * su > 0 && v * sv > 0) ds.push((u * su + v * sv) / Math.SQRT2); }
    ds.sort((x, y) => x - y); const h = q(ds, .999);
    raios.push(((a + b) / Math.SQRT2 - h) / (Math.SQRT2 - 1));
  }
  raios.sort((x, y) => x - y);
  const r = Math.min(Math.min(a, b) * 0.4, Math.max(esp * 0.3, (raios[1] + raios[2]) / 2));
  ret = { ang: melhor.ang, a, b, r, cx: cu * c - cv * sn, cz: cu * sn + cv * c };
  console.log('tábua', (2 * a).toFixed(3), 'x', (2 * b).toFixed(3), 'cantos', raios.map((x) => x.toFixed(3)).join(' '), '-> r', r.toFixed(3), 'giro', (melhor.ang * 180 / Math.PI).toFixed(2) + '°');
}
const dentroRet = (x, z, folga) => { const c = Math.cos(ret.ang), sn = Math.sin(ret.ang); const u = Math.abs((x - ret.cx) * c + (z - ret.cz) * sn), v = Math.abs(-(x - ret.cx) * sn + (z - ret.cz) * c); return u < ret.a + folga && v < ret.b + folga; };

// 5b) tábua redonda? (o "canto" é metade do lado) — mede o perfil do tampo (rebaixo, borda) por raio
const redonda = ret.r >= 0.33 * Math.min(ret.a, ret.b);
let circ = null, perfilRaw = null;
const raio = (x, z) => Math.hypot(x - circ.cx, z - circ.cz);
const alturaRaw = (r) => { const f = Math.min(perfilRaw.length - 1, Math.max(0, (r / circ.R) * (perfilRaw.length - 1))), i = Math.floor(f), j = Math.min(perfilRaw.length - 1, i + 1); return perfilRaw[i] * (1 - (f - i)) + perfilRaw[j] * (f - i); };
if (redonda) {
  circ = { cx: ret.cx, cz: ret.cz };
  const ds = []; for (let i = 0; i < nv; i++) { const y = P[i * 3 + 1]; if (y > fundoY + esp * 0.15 && y < topoY - esp * 0.15) { const c = celula(P[i * 3], P[i * 3 + 2]); if (c >= 0 && tabuaLat[c]) ds.push(Math.hypot(P[i * 3] - circ.cx, P[i * 3 + 2] - circ.cz)); } }
  ds.sort((x, y) => x - y); circ.R = ds[Math.floor(ds.length * 0.995)];
  const NB = 160, ys = Array.from({ length: NB }, () => []);
  for (let t = 0; t < I.length; t += 3) {
    const a = I[t], b = I[t + 1], c = I[t + 2];
    const ya = P[a * 3 + 1], yb = P[b * 3 + 1], yc = P[c * 3 + 1], ym = (ya + yb + yc) / 3;
    if (ym < fundoY + esp * 0.3 || ym > topoY + esp * 0.3) continue;
    const ux = P[b * 3] - P[a * 3], uy = yb - ya, uz = P[b * 3 + 2] - P[a * 3 + 2], vx = P[c * 3] - P[a * 3], vy = yc - ya, vz = P[c * 3 + 2] - P[a * 3 + 2];
    const nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
    if (ny < 0.8 * Math.hypot(nx, ny, nz)) continue;
    const r = Math.hypot((P[a * 3] + P[b * 3] + P[c * 3]) / 3 - circ.cx, (P[a * 3 + 2] + P[b * 3 + 2] + P[c * 3 + 2]) / 3 - circ.cz);
    const k = Math.floor((r / circ.R) * NB); if (k >= 0 && k < NB) ys[k].push(ym);
  }
  // por anel: o mais baixo (10%) das faces viradas para cima = madeira; anéis com pouca madeira visível (embaixo da comida) copiam o vizinho de fora
  const dens = ys.map((v, k) => v.length / (k + 0.5));
  const ref = [...dens.slice(NB / 2)].sort((x, y) => x - y)[Math.floor(NB / 4)];
  perfilRaw = ys.map((v, k) => { if (dens[k] < ref * 0.25) return null; v.sort((x, y) => x - y); return v[Math.floor(v.length * 0.1)]; });
  // a beirada de fora (chanfro escaneado) vira reta: a borda nova tem o próprio chanfro
  const kFora = Math.floor(NB * 0.965); let ult = null; for (let k = kFora; k >= 0; k--) if (perfilRaw[k] !== null) { ult = perfilRaw[k]; break; }
  for (let k = kFora + 1; k < NB; k++) perfilRaw[k] = ult;
  for (let k = NB - 1; k >= 0; k--) if (perfilRaw[k] === null) perfilRaw[k] = perfilRaw[k + 1] ?? ult;
  const med = perfilRaw.map((_, k) => { const w = []; for (let d = -3; d <= 3; d++) w.push(perfilRaw[Math.min(NB - 1, Math.max(0, k + d))]); w.sort((x, y) => x - y); return w[3]; });
  perfilRaw = med.map((_, k) => (med[Math.max(0, k - 1)] + med[k] + med[Math.min(NB - 1, k + 1)]) / 3);
  console.log('tábua REDONDA: diâmetro', (2 * circ.R).toFixed(3), 'perfil (centro→borda)', [0, 0.25, 0.5, 0.75, 0.9, 1].map((f) => ((alturaRaw(f * circ.R) - fundoY) / esp).toFixed(2)).join(' '));
}

// 6) tira a tábua escaneada inteira (e mesa, suporte); guarda os triângulos do tampo para tirar a foto da madeira
const tolCima = esp * 0.15, folga = esp * 0.6;
let novo = [];
const topoTri = [];
for (let t = 0; t < I.length; t += 3) {
  const a = I[t], b = I[t + 1], c = I[t + 2];
  const ya = P[a * 3 + 1], yb = P[b * 3 + 1], yc = P[c * 3 + 1], ymin = Math.min(ya, yb, yc), ymax = Math.max(ya, yb, yc);
  const cx = (P[a * 3] + P[b * 3] + P[c * 3]) / 3, cz = (P[a * 3 + 2] + P[b * 3 + 2] + P[c * 3 + 2]) / 3;
  const ux = P[b * 3] - P[a * 3], uy = yb - ya, uz = P[b * 3 + 2] - P[a * 3 + 2], vx = P[c * 3] - P[a * 3], vy = yc - ya, vz = P[c * 3 + 2] - P[a * 3 + 2];
  const nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, nl = Math.hypot(nx, ny, nz) || 1;
  if (redonda) {
    const rc = raio(cx, cz), sup = alturaRaw(Math.min(rc, circ.R));
    if (rc < circ.R + folga && ny / nl > 0.6 && ymin > fundoY + esp * 0.3 && ymax < sup + tolCima) topoTri.push(a, b, c);
    if (rc >= circ.R + folga) { if (ymin < topoY + esp) continue; }
    else if (ymax < sup + tolCima) continue;                        // a própria tábua (tampo, borda, lateral, fundo) e o que está embaixo
    else if (rc > circ.R - esp * 0.6 && ymax < sup + esp * 0.4) continue; // chanfro de fora
    novo.push(a, b, c); continue;
  }
  const naArea = dentroRet(cx, cz, folga);
  // foto do tampo: faces viradas para cima perto do tampo (inclui o fundo dos sulcos)
  if (naArea && ny / nl > 0.6 && ymin > topoY - esp * 0.6 && ymax < topoY + tolCima) topoTri.push(a, b, c);
  if (ymin < topoY + tolCima && !naArea) continue;                 // fora da tábua, da altura dela para baixo
  if (ymax < topoY - esp * 0.04) continue;                          // lateral, fundo, sulcos, suporte, mesa
  if (ymax < topoY + tolCima && ny / nl > 0.5) continue;            // o próprio tampo
  if (ymax < topoY + tolCima && !dentroRet(cx, cz, -esp * 0.6)) continue; // chanfro/beirada
  novo.push(a, b, c);
}
console.log('triângulos', I.length / 3, '->', novo.length / 3);

// 7) só as peças grandes (tira farelos soltos)
{
  const pai = new Int32Array(nv).map((_, i) => i);
  const acha = (x) => { while (pai[x] !== x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; };
  const porPos = new Map();
  for (let i = 0; i < nv; i++) { const k = `${Math.round(P[i * 3] * 1e5)},${Math.round(P[i * 3 + 1] * 1e5)},${Math.round(P[i * 3 + 2] * 1e5)}`; if (porPos.has(k)) { const a = acha(i), b = acha(porPos.get(k)); if (a !== b) pai[a] = b; } else porPos.set(k, i); }
  for (let t = 0; t < novo.length; t += 3) for (const o of [novo[t + 1], novo[t + 2]]) { const a = acha(novo[t]), b = acha(o); if (a !== b) pai[a] = b; }
  const tam = new Map(); for (let t = 0; t < novo.length; t += 3) { const r = acha(novo[t]); tam.set(r, (tam.get(r) || 0) + 1); }
  const total = novo.length / 3, manter = new Set([...tam.entries()].filter(([, c]) => c > total * 0.01).map(([r]) => r));
  console.log('peças', tam.size, '— mantidas', manter.size);
  novo = novo.filter((_, j) => j % 3 === 0).flatMap((_, t) => (manter.has(acha(novo[t * 3])) ? [novo[t * 3], novo[t * 3 + 1], novo[t * 3 + 2]] : []));
}

// 8) reindexa e simplifica (mantém costuras da textura)
let pos, uv, idx;
{
  const mapa = new Int32Array(nv).fill(-1), p = [], u = [], ix = [];
  for (const v of novo) { if (mapa[v] < 0) { mapa[v] = p.length / 3; p.push(P[v * 3], P[v * 3 + 1], P[v * 3 + 2]); u.push(U[v * 2], U[v * 2 + 1]); } ix.push(mapa[v]); }
  await S.ready;
  const fp = Float32Array.from(p), [r] = S.simplify(Uint32Array.from(ix), fp, 3, Math.min(ix.length, Number(alvoTri) * 3), 0.002, []);
  const mp = new Int32Array(fp.length / 3).fill(-1); pos = []; uv = []; idx = [];
  for (const v of r) { if (mp[v] < 0) { mp[v] = pos.length / 3; pos.push(fp[v * 3], fp[v * 3 + 1], fp[v * 3 + 2]); uv.push(u[v * 2], u[v * 2 + 1]); } idx.push(mp[v]); }
  console.log('simplificado', ix.length / 3, '->', idx.length / 3, 'triângulos');
}

// 8) escala pelo pão, centro na tábua, chão no fundo da tábua
const n2 = pos.length / 3;
let maxY = -Infinity; for (let i = 0; i < n2; i++) maxY = Math.max(maxY, pos[i * 3 + 1]);
const faixa = (ya, yb) => { const xs = [], zs = []; for (let i = 0; i < n2; i++) { const y = pos[i * 3 + 1]; if (y >= ya && y < yb) { xs.push(pos[i * 3]); zs.push(pos[i * 3 + 2]); } } xs.sort((a, b) => a - b); zs.sort((a, b) => a - b); const q = (a, f) => a[Math.floor(f * (a.length - 1))]; return ((q(xs, .99) - q(xs, .01)) + (q(zs, .99) - q(zs, .01))) / 2; };
const hl = maxY - topoY;
const pao = faixa(topoY + hl * 0.75, topoY + hl * 0.92); // parte de cima do pão
// tábua redonda (pratos, pizza): sem pão para medir; usa a escala do próprio escaneamento (~7,3 cm por unidade,
// média medida nos lanches de tábua quadrada deste mesmo lote)
const esc = redonda ? 0.073 * (Number(paoCm) / 11.5) : (Number(paoCm) / 100) / pao;
const giro = redonda ? (x, z) => [x - circ.cx, z - circ.cz] : (x, z) => { const c = Math.cos(ret.ang), sn = Math.sin(ret.ang), dx = x - ret.cx, dz = z - ret.cz; return [dx * c + dz * sn, -dx * sn + dz * c]; };
const out = new Float32Array(pos.length);
for (let i = 0; i < n2; i++) { const [x, z] = giro(pos[i * 3], pos[i * 3 + 2]); out[i * 3] = x * esc; out[i * 3 + 1] = (pos[i * 3 + 1] - fundoY) * esc; out[i * 3 + 2] = z * esc; }

// 9) normais suaves
const nrm = new Float32Array(n2 * 3);
{
  const grupo = new Map(), gid = new Int32Array(n2);
  for (let i = 0; i < n2; i++) { const k = `${Math.round(out[i * 3] * 1e5)},${Math.round(out[i * 3 + 1] * 1e5)},${Math.round(out[i * 3 + 2] * 1e5)}`; if (!grupo.has(k)) grupo.set(k, grupo.size); gid[i] = grupo.get(k); }
  const acc = new Float64Array(grupo.size * 3);
  for (let t = 0; t < idx.length; t += 3) {
    const [a, b, c] = [idx[t], idx[t + 1], idx[t + 2]];
    const ux = out[b * 3] - out[a * 3], uy = out[b * 3 + 1] - out[a * 3 + 1], uz = out[b * 3 + 2] - out[a * 3 + 2];
    const vx = out[c * 3] - out[a * 3], vy = out[c * 3 + 1] - out[a * 3 + 1], vz = out[c * 3 + 2] - out[a * 3 + 2];
    const nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
    for (const v of [a, b, c]) { const g = gid[v]; acc[g * 3] += nx; acc[g * 3 + 1] += ny; acc[g * 3 + 2] += nz; }
  }
  for (let i = 0; i < n2; i++) { const g = gid[i]; const l = Math.hypot(acc[g * 3], acc[g * 3 + 1], acc[g * 3 + 2]) || 1; nrm[i * 3] = acc[g * 3] / l; nrm[i * 3 + 1] = acc[g * 3 + 1] / l; nrm[i * 3 + 2] = acc[g * 3 + 2] / l; }
}

// 10) tábua nova
const tp = new Float32Array(topoTri.length * 3), tu = new Float32Array(topoTri.length * 2);
topoTri.forEach((v, j) => { const [x, z] = giro(P[v * 3], P[v * 3 + 2]); tp[j * 3] = x * esc; tp[j * 3 + 1] = (P[v * 3 + 1] - fundoY) * esc; tp[j * 3 + 2] = z * esc; tu[j * 2] = U[v * 2]; tu[j * 2 + 1] = U[v * 2 + 1]; });
const img = jpeg.decode(m.imagem, { useTArray: true, maxMemoryUsageInMB: 2048 });
const tampa = redonda
  ? construirRedonda({ topo: { pos: tp, uv: tu }, img, R: circ.R * esc, perfil: perfilRaw.map((y, k) => ({ r: (k / (perfilRaw.length - 1)) * circ.R * esc, y: (y - fundoY) * esc })) })
  : construirTabua({ topo: { pos: tp, uv: tu }, img, a: ret.a * esc, b: ret.b * esc, r: ret.r * esc, yt: esp * esc });
escrever(sai, { pos: out, uv: Float32Array.from(uv), idx: Uint32Array.from(idx), nrm, imagem: m.imagem, mime: m.mime, tampa });
let ax = Infinity, bx = -Infinity, az = Infinity, bz = -Infinity; for (let i = 0; i < n2; i++) { ax = Math.min(ax, out[i * 3]); bx = Math.max(bx, out[i * 3]); az = Math.min(az, out[i * 3 + 2]); bz = Math.max(bz, out[i * 3 + 2]); }
console.log(`pronto: ${sai}  ${((bx - ax) * 100).toFixed(1)} x ${((bz - az) * 100).toFixed(1)} cm, altura ${(maxY - fundoY) * esc * 100 | 0} cm, tábua ${(esp * esc * 100).toFixed(1)} cm de espessura`);
