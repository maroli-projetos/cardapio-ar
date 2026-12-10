// Limpa um modelo de fotogrametria (Polycam):
//   tira a mesa embaixo, tira pedaços soltos, põe no chão e no centro,
//   acerta a escala pelo diâmetro do pão e calcula normais suaves (fica menos "facetado").
// Uso: node limpar.mjs <entrada.glb> <saida.glb> [diametroPaoCm=11.5] [lateral] [virar]
//   lateral = troca a lateral de baixo da tábua por madeira lisa (quando ela vem manchada com a cor da mesa)
//   virar   = força desvirar o modelo (normalmente ele já percebe sozinho quando o KIRI exporta de cabeça para baixo)
import { ler, escrever } from './glb.mjs';
import { fazerTampa } from './tampa.mjs';

const [, , ent, sai, paoCm = '11.5', ...modos] = process.argv;
const trocarLateral = modos.includes('lateral');
const m = ler(ent);
const P = m.pos, nv = P.length / 3;
let I = m.idx;

// 0) nivela: acha o maior plano quase horizontal (a mesa) e gira o modelo para ele ficar reto
{
  let s = 7; const r = () => { s = (s * 48271) % 2147483647; return s / 2147483647; };
  let melhor = null;
  for (let it = 0; it < 4000; it++) {
    const a = [0, 1, 2].map(() => Math.floor(r() * nv)).map((k) => [P[k * 3], P[k * 3 + 1], P[k * 3 + 2]]);
    const u = [a[1][0] - a[0][0], a[1][1] - a[0][1], a[1][2] - a[0][2]], v = [a[2][0] - a[0][0], a[2][1] - a[0][1], a[2][2] - a[0][2]];
    let N = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]];
    const l = Math.hypot(...N); if (l < 1e-12) continue; N = N.map((x) => x / l);
    if (Math.abs(N[1]) < 0.97) continue; if (N[1] < 0) N = N.map((x) => -x);
    const d = -(N[0] * a[0][0] + N[1] * a[0][1] + N[2] * a[0][2]);
    let c = 0; for (let i = 0; i < nv; i += 5) if (Math.abs(N[0] * P[i * 3] + N[1] * P[i * 3 + 1] + N[2] * P[i * 3 + 2] + d) < 0.003) c++;
    if (!melhor || c > melhor.c) melhor = { N, c };
  }
  const [nx, ny, nz] = melhor.N, ang = Math.acos(Math.min(1, ny));
  console.log('inclinação da mesa', (ang * 180 / Math.PI).toFixed(2), 'graus — nivelando');
  if (ang > 1e-4) {
    // gira em torno do eixo N × (0,1,0) = (-nz, 0, nx) normalizado (fórmula de Rodrigues)
    const kl = Math.hypot(nz, nx), kx = -nz / kl, kz = nx / kl, c = Math.cos(ang), sn = Math.sin(ang);
    for (let i = 0; i < nv; i++) {
      const x = P[i * 3], y = P[i * 3 + 1], z = P[i * 3 + 2];
      const kv = kx * x + kz * z;                        // k·v (ky = 0)
      const cx = -kz * y, cy = kz * x - kx * z, cz = kx * y; // k × v
      P[i * 3] = x * c + cx * sn + kx * kv * (1 - c);
      P[i * 3 + 1] = y * c + cy * sn;
      P[i * 3 + 2] = z * c + cz * sn + kz * kv * (1 - c);
    }
  }
}

// 0a) desvira: a mesa (camada plana mais cheia) tem que ficar embaixo; se ela estiver na metade de cima,
//     o modelo veio de cabeça para baixo — gira 180° em torno do eixo X
{
  let y0 = Infinity, y1 = -Infinity;
  for (let i = 0; i < nv; i++) { y0 = Math.min(y0, P[i * 3 + 1]); y1 = Math.max(y1, P[i * 3 + 1]); }
  const passo = (y1 - y0) / 200, h = new Map();
  for (let i = 0; i < nv; i++) { const k = Math.floor((P[i * 3 + 1] - y0) / passo); h.set(k, (h.get(k) || 0) + 1); }
  const [kMax] = [...h.entries()].sort((a, b) => b[1] - a[1])[0];
  const deCabeca = modos.includes('virar') || kMax > 100;
  if (deCabeca) {
    for (let i = 0; i < nv; i++) { P[i * 3 + 1] = -P[i * 3 + 1]; P[i * 3 + 2] = -P[i * 3 + 2]; }
    console.log('modelo estava de cabeça para baixo — desvirado');
  }
}

// 0b) padroniza a escala: cada site exporta numa escala diferente; deixa a altura total em ~0,5 unidade
//     (as medidas de corte abaixo contam com isso; o tamanho real é acertado depois pelo pão)
{
  let y0 = Infinity, y1 = -Infinity;
  for (let i = 0; i < nv; i++) { y0 = Math.min(y0, P[i * 3 + 1]); y1 = Math.max(y1, P[i * 3 + 1]); }
  const f = 0.5 / (y1 - y0);
  if (Math.abs(f - 1) > 0.15) { for (let i = 0; i < P.length; i++) P[i] *= f; console.log('escala padronizada x' + f.toFixed(3)); }
}

// 1) plano da mesa: a camada horizontal mais baixa com muitos pontos
const ys = Array.from({ length: nv }, (_, i) => P[i * 3 + 1]).sort((a, b) => a - b);
const hist = new Map();
for (const y of ys) { const k = Math.round(y / 0.002); hist.set(k, (hist.get(k) || 0) + 1); }
let mesaY = null;
for (const [k, c] of [...hist.entries()].sort((a, b) => a[0] - b[0])) { if (c > nv * 0.02) { mesaY = k * 0.002; break; } }
const corte = mesaY + 0.006;
console.log('mesa em y =', mesaY.toFixed(4), 'corte', corte.toFixed(4));

// topo da tábua/prato: a camada horizontal mais cheia logo acima da mesa
let topoY = null, topoC = 0;
for (const [k, c] of hist) { const y = k * 0.002; if (y > mesaY + 0.015 && y < mesaY + 0.15 && c > topoC) { topoC = c; topoY = y; } }
const faixaBaixa = mesaY + (topoY - mesaY) * 0.6;
console.log('topo da tábua em y =', topoY.toFixed(4));

// 2) remove a mesa: triângulos na altura da mesa, e pedaços "deitados" (virados para cima)
//    abaixo do topo da tábua — a lateral da tábua é em pé, então fica.
// modo lateral: mapa de "miolo" da tábua (tudo menos uma faixa na beirada), para só trocar a lateral
// de fora e nunca mexer em sulcos/canaletas do tampo
let noMiolo = () => true;
if (trocarLateral) {
  const sup = [];
  for (let i = 0; i < nv; i++) { const y = P[i * 3 + 1]; if (y > topoY - (topoY - corte) * 0.15 && y < topoY + 0.004) sup.push(P[i * 3], P[i * 3 + 2]); }
  let a0 = Infinity, a1 = -Infinity, b0 = Infinity, b1 = -Infinity;
  for (let i = 0; i < sup.length; i += 2) { a0 = Math.min(a0, sup[i]); a1 = Math.max(a1, sup[i]); b0 = Math.min(b0, sup[i + 1]); b1 = Math.max(b1, sup[i + 1]); }
  const cel = Math.max(a1 - a0, b1 - b0) / 400, GW = Math.ceil((a1 - a0) / cel) + 3, GH = Math.ceil((b1 - b0) / cel) + 3;
  let m = new Uint8Array(GW * GH);
  for (let i = 0; i < sup.length; i += 2) m[(Math.floor((sup[i + 1] - b0) / cel) + 1) * GW + Math.floor((sup[i] - a0) / cel) + 1] = 1;
  const morf = (f, r, val) => { const o = Uint8Array.from(f); for (let k = 0; k < GH; k++) for (let i = 0; i < GW; i++) { if (f[k * GW + i] === val) continue; fora: for (let dk = -r; dk <= r; dk++) for (let di = -r; di <= r; di++) { const ii = i + di, kk = k + dk; const v = ii < 0 || kk < 0 || ii >= GW || kk >= GH ? 0 : f[kk * GW + ii]; if (v === val) { o[k * GW + i] = val; break fora; } } } return o; };
  m = morf(morf(m, 4, 1), 4, 0);
  // preenche o interior (embaixo da comida): tudo que não é alcançável a partir da borda da grade
  const fora = new Uint8Array(GW * GH), pilha = [0]; fora[0] = 1;
  while (pilha.length) { const p = pilha.pop(), i = p % GW, k = (p - i) / GW; for (const q of [i > 0 ? p - 1 : -1, i < GW - 1 ? p + 1 : -1, k > 0 ? p - GW : -1, k < GH - 1 ? p + GW : -1]) if (q >= 0 && !m[q] && !fora[q]) { fora[q] = 1; pilha.push(q); } }
  for (let p = 0; p < GW * GH; p++) if (!fora[p]) m[p] = 1;
  const miolo = morf(m, 12, 0); // tira uma faixa de ~3% da largura na beirada
  noMiolo = (x, z) => { const i = Math.floor((x - a0) / cel) + 1, k = Math.floor((z - b0) / cel) + 1; return i >= 0 && k >= 0 && i < GW && k < GH && miolo[k * GW + i] === 1; };
}
const limLat = topoY - (topoY - corte) * 0.08;
let novo = [];
for (let t = 0; t < I.length; t += 3) {
  const a = I[t], b = I[t + 1], c = I[t + 2];
  const ya = P[a * 3 + 1], yb = P[b * 3 + 1], yc = P[c * 3 + 1];
  if (ya < corte && yb < corte && yc < corte) continue;
  const ux = P[b * 3] - P[a * 3], uy = yb - ya, uz = P[b * 3 + 2] - P[a * 3 + 2];
  const vx = P[c * 3] - P[a * 3], vy = yc - ya, vz = P[c * 3 + 2] - P[a * 3 + 2];
  const nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
  const deitado = Math.abs(ny) > 0.6 * Math.hypot(nx, ny, nz);
  if (ya < faixaBaixa && yb < faixaBaixa && yc < faixaBaixa && deitado) continue;
  // modo lateral: tira a lateral de fora (em pé, abaixo de 92% da espessura, na beirada); a borda nova entra no lugar
  if (trocarLateral && ya < limLat && yb < limLat && yc < limLat && !deitado &&
      !noMiolo((P[a * 3] + P[b * 3] + P[c * 3]) / 3, (P[a * 3 + 2] + P[b * 3 + 2] + P[c * 3 + 2]) / 3)) continue;
  // modo lateral: o que sobrou embaixo, na beirada, abaixo da metade da espessura, também sai (restos da mesa)
  if (trocarLateral && ya < faixaBaixa && yb < faixaBaixa && yc < faixaBaixa &&
      !noMiolo((P[a * 3] + P[b * 3] + P[c * 3]) / 3, (P[a * 3 + 2] + P[b * 3 + 2] + P[c * 3 + 2]) / 3)) continue;
  novo.push(a, b, c);
}
console.log('triângulos', I.length / 3, '->', novo.length / 3);

// 3) mantém só a maior peça conectada (tira sobras soltas da mesa)
const pai = new Int32Array(nv).map((_, i) => i);
const acha = (x) => { while (pai[x] !== x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; };
const une = (a, b) => { a = acha(a); b = acha(b); if (a !== b) pai[a] = b; };
// vértices na mesma posição (costuras da textura) contam como ligados
const porPos = new Map();
for (let i = 0; i < nv; i++) { const k = `${Math.round(P[i * 3] * 2e4)},${Math.round(P[i * 3 + 1] * 2e4)},${Math.round(P[i * 3 + 2] * 2e4)}`; if (porPos.has(k)) une(i, porPos.get(k)); else porPos.set(k, i); }
for (let t = 0; t < novo.length; t += 3) { une(novo[t], novo[t + 1]); une(novo[t], novo[t + 2]); }
const tam = new Map();
for (let t = 0; t < novo.length; t += 3) { const r = acha(novo[t]); tam.set(r, (tam.get(r) || 0) + 1); }
const maior = [...tam.entries()].sort((a, b) => b[1] - a[1]);
console.log('peças', maior.length, 'maiores', maior.slice(0, 5).map((x) => x[1]).join(','));
const total = novo.length / 3;
const manter = new Set(maior.filter(([, c]) => c > total * 0.01).map(([r]) => r));
const filtrado = [];
for (let t = 0; t < novo.length; t += 3) if (manter.has(acha(novo[t]))) filtrado.push(novo[t], novo[t + 1], novo[t + 2]);
console.log('depois de tirar sobras', filtrado.length / 3);

// 4) reindexa só os vértices usados
const mapa = new Int32Array(nv).fill(-1);
const pos = [], uv = [], idx = [];
for (const v of filtrado) {
  if (mapa[v] < 0) { mapa[v] = pos.length / 3; pos.push(P[v * 3], P[v * 3 + 1], P[v * 3 + 2]); uv.push(m.uv[v * 2], m.uv[v * 2 + 1]); }
  idx.push(mapa[v]);
}

// 5) escala pelo pão (largura na faixa onde o lanche é mais largo, acima da tábua)
const n2 = pos.length / 3;
let minY = Infinity, maxY = -Infinity;
for (let i = 0; i < n2; i++) { minY = Math.min(minY, pos[i * 3 + 1]); maxY = Math.max(maxY, pos[i * 3 + 1]); }
minY = Math.min(minY, corte); // o chão é o plano de corte da mesa
const faixa = (y0, y1) => { const xs = [], zs = []; for (let i = 0; i < n2; i++) { const y = pos[i * 3 + 1]; if (y >= y0 && y < y1) { xs.push(pos[i * 3]); zs.push(pos[i * 3 + 2]); } } xs.sort((a, b) => a - b); zs.sort((a, b) => a - b); const q = (a, f) => a[Math.floor(f * (a.length - 1))]; return { cx: (q(xs, .01) + q(xs, .99)) / 2, cz: (q(zs, .01) + q(zs, .99)) / 2, d: ((q(xs, .99) - q(xs, .01)) + (q(zs, .99) - q(zs, .01))) / 2 }; };
const alt = maxY - minY;
const pao = faixa(minY + alt * 0.62, minY + alt * 0.82);
const esc = (Number(paoCm) / 100) / pao.d;
console.log('pão (unidades)', pao.d.toFixed(3), 'escala', esc.toFixed(4));

// centro horizontal = centro da caixa toda; chão em y = 0
let mnx = Infinity, mxx = -Infinity, mnz = Infinity, mxz = -Infinity;
for (let i = 0; i < n2; i++) { mnx = Math.min(mnx, pos[i * 3]); mxx = Math.max(mxx, pos[i * 3]); mnz = Math.min(mnz, pos[i * 3 + 2]); mxz = Math.max(mxz, pos[i * 3 + 2]); }
const cx = (mnx + mxx) / 2, cz = (mnz + mxz) / 2;
const out = new Float32Array(pos.length);
for (let i = 0; i < n2; i++) { out[i * 3] = (pos[i * 3] - cx) * esc; out[i * 3 + 1] = (pos[i * 3 + 1] - minY) * esc; out[i * 3 + 2] = (pos[i * 3 + 2] - cz) * esc; }

// 6) normais suaves (média ponderada pela área), juntando vértices na mesma posição (costuras da textura)
const chave = (i) => `${Math.round(out[i * 3] * 1e5)},${Math.round(out[i * 3 + 1] * 1e5)},${Math.round(out[i * 3 + 2] * 1e5)}`;
const grupo = new Map(), gid = new Int32Array(n2);
for (let i = 0; i < n2; i++) { const k = chave(i); if (!grupo.has(k)) grupo.set(k, grupo.size); gid[i] = grupo.get(k); }
const acc = new Float64Array(grupo.size * 3);
for (let t = 0; t < idx.length; t += 3) {
  const [a, b, c] = [idx[t], idx[t + 1], idx[t + 2]];
  const ux = out[b * 3] - out[a * 3], uy = out[b * 3 + 1] - out[a * 3 + 1], uz = out[b * 3 + 2] - out[a * 3 + 2];
  const vx = out[c * 3] - out[a * 3], vy = out[c * 3 + 1] - out[a * 3 + 1], vz = out[c * 3 + 2] - out[a * 3 + 2];
  const nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
  for (const v of [a, b, c]) { const g = gid[v]; acc[g * 3] += nx; acc[g * 3 + 1] += ny; acc[g * 3 + 2] += nz; }
}
const nrm = new Float32Array(n2 * 3);
for (let i = 0; i < n2; i++) { const g = gid[i]; const l = Math.hypot(acc[g * 3], acc[g * 3 + 1], acc[g * 3 + 2]) || 1; nrm[i * 3] = acc[g * 3] / l; nrm[i * 3 + 1] = acc[g * 3 + 1] / l; nrm[i * 3 + 2] = acc[g * 3 + 2] / l; }

// 7) tampa de baixo: fecha o fundo e a lateral de baixo da tábua com a cor da madeira
const tampa = fazerTampa(out, Uint32Array.from(idx), nrm, Float32Array.from(uv), m.imagem, (topoY - minY) * esc, { lateral: trocarLateral });

escrever(sai, { pos: out, uv: Float32Array.from(uv), idx: Uint32Array.from(idx), nrm, imagem: m.imagem, mime: m.mime, tampa });
console.log(`pronto: ${sai}  ${((mxx - mnx) * esc * 100).toFixed(1)} x ${((mxz - mnz) * esc * 100).toFixed(1)} cm, altura ${(alt * esc * 100).toFixed(1)} cm`);
