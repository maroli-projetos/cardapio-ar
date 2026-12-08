// Lateral nova da tábua (modo "lateral"): quando a lateral escaneada vem manchada com a cor da mesa,
// ela é trocada por uma borda contínua e lisa (sem degraus), coberta com a MADEIRA REAL do tampo:
//   1) "fotografa" o tampo visto de cima (a partir da textura original) numa imagem nova;
//   2) acha o contorno da tábua e suaviza;
//   3) levanta a borda e o fundo, usando a madeira da beirada do tampo, com uma leve sombra embaixo.
import jpeg from 'jpeg-js';

const PX = 0.0005; // 0,5 mm por pixel na imagem do tampo

export function construirLateral({ g, W, H, x0, z0, CEL, pos, idx, uv, img, topoH }) {
  // 1) imagem do tampo vista de cima (só a superfície do tampo, virada para cima)
  const IW = Math.ceil((W * CEL) / PX), IH = Math.ceil((H * CEL) / PX);
  const cor = new Float32Array(IW * IH * 3), tem = new Uint8Array(IW * IH);
  const amostra = (u, v, o) => {
    const x = Math.min(img.width - 1, Math.max(0, u * (img.width - 1))), y = Math.min(img.height - 1, Math.max(0, v * (img.height - 1)));
    const p = (Math.round(y) * img.width + Math.round(x)) * 4;
    o[0] = img.data[p]; o[1] = img.data[p + 1]; o[2] = img.data[p + 2];
  };
  const c3 = [0, 0, 0];
  for (let t = 0; t < idx.length; t += 3) {
    const a = idx[t], b = idx[t + 1], c = idx[t + 2];
    const ya = pos[a * 3 + 1], yb = pos[b * 3 + 1], yc = pos[c * 3 + 1];
    if (Math.min(ya, yb, yc) < topoH * 0.6 || Math.max(ya, yb, yc) > topoH + 0.004) continue;
    const ux = pos[b * 3] - pos[a * 3], uy = yb - ya, uz = pos[b * 3 + 2] - pos[a * 3 + 2];
    const vx = pos[c * 3] - pos[a * 3], vy = yc - ya, vz = pos[c * 3 + 2] - pos[a * 3 + 2];
    const nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
    if (Math.abs(ny) < 0.7 * Math.hypot(nx, ny, nz)) continue;
    const ax = (pos[a * 3] - x0) / PX, az = (pos[a * 3 + 2] - z0) / PX;
    const bx = (pos[b * 3] - x0) / PX, bz = (pos[b * 3 + 2] - z0) / PX;
    const cx = (pos[c * 3] - x0) / PX, cz = (pos[c * 3 + 2] - z0) / PX;
    const area = (bx - ax) * (cz - az) - (cx - ax) * (bz - az);
    if (Math.abs(area) < 1e-9) continue;
    for (let k = Math.floor(Math.min(az, bz, cz)); k <= Math.ceil(Math.max(az, bz, cz)); k++)
      for (let i = Math.floor(Math.min(ax, bx, cx)); i <= Math.ceil(Math.max(ax, bx, cx)); i++) {
        if (i < 0 || k < 0 || i >= IW || k >= IH) continue;
        const px = i + 0.5, pz = k + 0.5;
        const w0 = ((bx - px) * (cz - pz) - (cx - px) * (bz - pz)) / area;
        const w1 = ((cx - px) * (az - pz) - (ax - px) * (cz - pz)) / area;
        const w2 = 1 - w0 - w1;
        if (w0 < -0.01 || w1 < -0.01 || w2 < -0.01) continue;
        amostra(w0 * uv[a * 2] + w1 * uv[b * 2] + w2 * uv[c * 2], w0 * uv[a * 2 + 1] + w1 * uv[b * 2 + 1] + w2 * uv[c * 2 + 1], c3);
        const p = k * IW + i; cor[p * 3] = c3[0]; cor[p * 3 + 1] = c3[1]; cor[p * 3 + 2] = c3[2]; tem[p] = 1;
      }
  }
  // preenche os vazios (embaixo da comida e fora da tábua) espalhando a cor dos vizinhos
  for (let passo = 0; passo < 60; passo++) {
    let mudou = 0; const novo = Uint8Array.from(tem);
    for (let k = 0; k < IH; k++) for (let i = 0; i < IW; i++) {
      const p = k * IW + i; if (tem[p]) continue;
      let r = 0, gg = 0, b = 0, c = 0;
      for (const q of [i > 0 ? p - 1 : -1, i < IW - 1 ? p + 1 : -1, k > 0 ? p - IW : -1, k < IH - 1 ? p + IW : -1])
        if (q >= 0 && tem[q]) { r += cor[q * 3]; gg += cor[q * 3 + 1]; b += cor[q * 3 + 2]; c++; }
      if (c) { cor[p * 3] = r / c; cor[p * 3 + 1] = gg / c; cor[p * 3 + 2] = b / c; novo[p] = 1; mudou++; }
    }
    tem.set(novo); if (!mudou) break;
  }
  const rgba = Buffer.alloc(IW * IH * 4);
  for (let p = 0; p < IW * IH; p++) { rgba[p * 4] = cor[p * 3]; rgba[p * 4 + 1] = cor[p * 3 + 1]; rgba[p * 4 + 2] = cor[p * 3 + 2]; rgba[p * 4 + 3] = 255; }
  const imagem = jpeg.encode({ data: rgba, width: IW, height: IH }, 90).data;
  const UV = (x, z) => [(x - x0) / (IW * PX), (z - z0) / (IH * PX)];

  // 2) contornos: arestas da grade entre cheio e vazio, encadeadas em voltas fechadas
  const cel = (i, k) => (i < 0 || k < 0 || i >= W || k >= H ? 0 : g[k * W + i]);
  const prox = new Map(); // "i,k" (canto) -> lista de cantos seguintes (cheio sempre à esquerda)
  const add = (a, b) => { const k = a.join(','); if (!prox.has(k)) prox.set(k, []); prox.get(k).push(b); };
  for (let k = 0; k < H; k++) for (let i = 0; i < W; i++) {
    if (!g[k * W + i]) continue;
    if (!cel(i, k - 1)) add([i + 1, k], [i, k]);
    if (!cel(i - 1, k)) add([i, k], [i, k + 1]);
    if (!cel(i, k + 1)) add([i, k + 1], [i + 1, k + 1]);
    if (!cel(i + 1, k)) add([i + 1, k + 1], [i + 1, k]);
  }
  const voltas = [];
  for (const [ini] of prox) {
    if (!prox.get(ini).length) continue;
    const volta = []; let atual = ini;
    while (prox.has(atual) && prox.get(atual).length) {
      const [i, k] = atual.split(',').map(Number); volta.push([i, k]);
      atual = prox.get(atual).pop().join(',');
      if (atual === ini) break;
    }
    if (volta.length > 20) voltas.push(volta);
  }

  // 3) suaviza cada volta (média móvel ~6 mm), reamostra a cada ~1,5 mm e levanta a borda
  const P = [], C = [], U = [], I = [];
  const vert = (x, y, z, f, uvx, uvz) => { P.push(x, y, z); C.push(f, f, f); U.push(...UV(uvx, uvz)); return P.length / 3 - 1; };
  const yt = topoH * 0.96, yb = 0;
  for (const volta of voltas) {
    const n = volta.length, J = 6;
    let pts = volta.map((_, i) => {
      let sx = 0, sz = 0; for (let d = -J; d <= J; d++) { const q = volta[(i + d + n) % n]; sx += q[0]; sz += q[1]; }
      return [x0 + (sx / (2 * J + 1)) * CEL, z0 + (sz / (2 * J + 1)) * CEL];
    }).filter((_, i) => i % 2 === 0);
    const m = pts.length;
    // normal para fora: perpendicular da tangente, do lado vazio
    const nor = pts.map((p, i) => {
      const a = pts[(i - 1 + m) % m], b = pts[(i + 1) % m];
      let tx = b[0] - a[0], tz = b[1] - a[1]; const l = Math.hypot(tx, tz) || 1; tx /= l; tz /= l;
      return [tz, -tx];
    });
    const fora = (p, nn, s) => cel(Math.floor((p[0] + nn[0] * s - x0) / CEL), Math.floor((p[1] + nn[1] * s - z0) / CEL)) === 0;
    let votos = 0; for (let i = 0; i < m; i += Math.max(1, Math.floor(m / 20))) votos += fora(pts[i], nor[i], 0.003) ? 1 : -1;
    const sinal = votos >= 0 ? 1 : -1;
    // a madeira da lateral vem de uma faixa da beirada do tampo, um pouco para dentro
    const dentro = (p, nn, d) => [p[0] - sinal * nn[0] * d, p[1] - sinal * nn[1] * d];
    const base = P.length / 3;
    for (let i = 0; i < m; i++) {
      const p = pts[i], nn = nor[i];
      const tTop = dentro(p, nn, 0.004), tBot = dentro(p, nn, 0.004 + topoH * 0.5);
      vert(p[0], yb, p[1], 0.72, tBot[0], tBot[1]);   // embaixo: um pouco mais escuro (sombra)
      vert(p[0], yt * 0.5, p[1], 0.86, (tTop[0] + tBot[0]) / 2, (tTop[1] + tBot[1]) / 2);
      vert(p[0], yt, p[1], 0.95, tTop[0], tTop[1]);
    }
    for (let i = 0; i < m; i++) {
      const a = base + i * 3, b = base + ((i + 1) % m) * 3;
      for (let L = 0; L < 2; L++) {
        if (sinal > 0) I.push(a + L, b + L, b + L + 1, a + L, b + L + 1, a + L + 1);
        else I.push(a + L, b + L + 1, b + L, a + L, a + L + 1, b + L + 1);
      }
    }
  }
  // fundo: faixas da grade (só aparece por baixo), com a mesma madeira
  for (let k = 0; k < H; k++) {
    let i = 0;
    while (i < W) {
      if (!g[k * W + i]) { i++; continue; }
      let j = i; while (j < W && g[k * W + j]) j++;
      const X = (q) => x0 + q * CEL, Z = (q) => z0 + q * CEL;
      const a = vert(X(i), yb, Z(k), 0.6, X(i), Z(k)), b = vert(X(j), yb, Z(k), 0.6, X(j), Z(k));
      const c = vert(X(j), yb, Z(k + 1), 0.6, X(j), Z(k + 1)), d = vert(X(i), yb, Z(k + 1), 0.6, X(i), Z(k + 1));
      I.push(a, c, b, a, d, c);
      i = j;
    }
  }
  console.log(`lateral nova: ${voltas.length} contorno(s), imagem do tampo ${IW}x${IH}, ${I.length / 3} triângulos`);
  return { pos: Float32Array.from(P), cor: Float32Array.from(C), uv: Float32Array.from(U), idx: Uint32Array.from(I), imagem: Buffer.from(imagem) };
}
