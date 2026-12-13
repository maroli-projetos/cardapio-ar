// Tábua nova, inteira, no lugar da escaneada (que vem com emendas, borda ondulada e manchas do suporte):
//   retângulo de cantos arredondados, com chanfro arredondado em cima, lateral reta e fundo;
//   o tampo usa a FOTO REAL do tampo escaneado (vista de cima), e a lateral/chanfro usam a madeira da beirada do tampo.
// Tudo em coordenadas finais (metros), tábua alinhada aos eixos x/z e centrada em (0, 0); fundo em y = 0, tampo em y = yt.
import jpeg from 'jpeg-js';

const PX = 0.0002;  // 0,2 mm por pixel na foto do tampo
const LPX = 0.0005; // 0,5 mm por pixel ao longo da lateral

// foto do tampo vista de cima: rasteriza as faces do tampo escaneado (cor da textura original) numa imagem de 2a x 2b
export function fotoTopo(topo, img, a, b) {
  const IW = Math.ceil((2 * a) / PX), IH = Math.ceil((2 * b) / PX);
  const cor = new Float32Array(IW * IH * 3), tem = new Uint8Array(IW * IH);
  const amostra = (u, v, o) => { // bilinear
    const x = Math.min(img.width - 1.001, Math.max(0, u * (img.width - 1))), y = Math.min(img.height - 1.001, Math.max(0, v * (img.height - 1)));
    const x0 = Math.floor(x), y0 = Math.floor(y), fx = x - x0, fy = y - y0, d = img.data, W = img.width;
    for (let c = 0; c < 3; c++) {
      const p00 = d[(y0 * W + x0) * 4 + c], p10 = d[(y0 * W + x0 + 1) * 4 + c], p01 = d[((y0 + 1) * W + x0) * 4 + c], p11 = d[((y0 + 1) * W + x0 + 1) * 4 + c];
      o[c] = (p00 * (1 - fx) + p10 * fx) * (1 - fy) + (p01 * (1 - fx) + p11 * fx) * fy;
    }
  };
  const c3 = [0, 0, 0], { pos, uv } = topo;
  for (let t = 0; t < pos.length / 3; t += 3) {
    const ax = (pos[t * 3] + a) / PX, az = (pos[t * 3 + 2] + b) / PX;
    const bx = (pos[t * 3 + 3] + a) / PX, bz = (pos[t * 3 + 5] + b) / PX;
    const cx = (pos[t * 3 + 6] + a) / PX, cz = (pos[t * 3 + 8] + b) / PX;
    const area = (bx - ax) * (cz - az) - (cx - ax) * (bz - az);
    if (Math.abs(area) < 1e-9) continue;
    for (let k = Math.max(0, Math.floor(Math.min(az, bz, cz))); k <= Math.min(IH - 1, Math.ceil(Math.max(az, bz, cz))); k++)
      for (let i = Math.max(0, Math.floor(Math.min(ax, bx, cx))); i <= Math.min(IW - 1, Math.ceil(Math.max(ax, bx, cx))); i++) {
        const px = i + 0.5, pz = k + 0.5;
        const w0 = ((bx - px) * (cz - pz) - (cx - px) * (bz - pz)) / area, w1 = ((cx - px) * (az - pz) - (ax - px) * (cz - pz)) / area, w2 = 1 - w0 - w1;
        if (w0 < -0.02 || w1 < -0.02 || w2 < -0.02) continue;
        amostra(w0 * uv[t * 2] + w1 * uv[t * 2 + 2] + w2 * uv[t * 2 + 4], w0 * uv[t * 2 + 1] + w1 * uv[t * 2 + 3] + w2 * uv[t * 2 + 5], c3);
        const p = k * IW + i; cor[p * 3] = c3[0]; cor[p * 3 + 1] = c3[1]; cor[p * 3 + 2] = c3[2]; tem[p] = 1;
      }
  }
  // buracos (embaixo do pão, beiradas): preenche a partir dos vizinhos, em ondas
  {
    let fila = [];
    for (let p = 0; p < IW * IH; p++) if (!tem[p]) { const i = p % IW, k = (p - i) / IW; if ((i > 0 && tem[p - 1]) || (i < IW - 1 && tem[p + 1]) || (k > 0 && tem[p - IW]) || (k < IH - 1 && tem[p + IW])) fila.push(p); }
    const marca = new Uint8Array(IW * IH);
    while (fila.length) {
      const prox = [], novos = [];
      for (const p of fila) {
        if (tem[p]) continue;
        const i = p % IW, k = (p - i) / IW; let r0 = 0, g0 = 0, b0 = 0, n = 0;
        for (const q of [i > 0 ? p - 1 : -1, i < IW - 1 ? p + 1 : -1, k > 0 ? p - IW : -1, k < IH - 1 ? p + IW : -1]) if (q >= 0 && tem[q] === 1) { r0 += cor[q * 3]; g0 += cor[q * 3 + 1]; b0 += cor[q * 3 + 2]; n++; }
        if (n) { cor[p * 3] = r0 / n; cor[p * 3 + 1] = g0 / n; cor[p * 3 + 2] = b0 / n; novos.push(p); }
      }
      for (const p of novos) tem[p] = 1;
      for (const p of novos) { const i = p % IW, k = (p - i) / IW; for (const q of [i > 0 ? p - 1 : -1, i < IW - 1 ? p + 1 : -1, k > 0 ? p - IW : -1, k < IH - 1 ? p + IW : -1]) if (q >= 0 && !tem[q] && !marca[q]) { marca[q] = 1; prox.push(q); } }
      fila = prox;
    }
  }
  return { cor, IW, IH };
}

export function construirTabua({ topo, img, a, b, r, yt }) {
  const rb = Math.min(0.0025, yt * 0.3, r * 0.9); // raio do chanfro de cima
  // ---------- 1) foto do tampo, vista de cima ----------
  const { cor, IW, IH } = fotoTopo(topo, img, a, b);
  const c3 = [0, 0, 0];
  const corTopo = (x, z, o) => { const i = Math.min(IW - 1, Math.max(0, Math.floor((x + a) / PX))), k = Math.min(IH - 1, Math.max(0, Math.floor((z + b) / PX))); const p = k * IW + i; o[0] = cor[p * 3]; o[1] = cor[p * 3 + 1]; o[2] = cor[p * 3 + 2]; };

  // ---------- 2) contorno: retângulo arredondado, percorrido em passos de LPX ----------
  // ponto do contorno "de dentro" (a - rb, b - rb, raio r - rb) com a normal para fora; o chanfro e a lateral saem dele
  const ai = a - rb, bi = b - rb, ri = Math.max(0.0005, r - rb);
  const lados = [2 * (bi - ri), 2 * (ai - ri), 2 * (bi - ri), 2 * (ai - ri)]; // direita (+x), cima (+z), esquerda, baixo
  const arco = (Math.PI / 2) * r; // medido no contorno de fora, para a madeira não esticar nos cantos
  const total = lados.reduce((s, l) => s + l, 0) + 4 * arco;
  const N = Math.ceil(total / LPX);
  const pontoEm = (s) => { // s em [0, total): começa no meio do lado direito, anti-horário
    let d = (s + lados[0] / 2) % total;
    const cantos = [[ai - ri, bi - ri, 0], [-(ai - ri), bi - ri, 1], [-(ai - ri), -(bi - ri), 2], [ai - ri, -(bi - ri), 3]];
    for (let q = 0; q < 4; q++) {
      const L = lados[q];
      if (d < L) { const f = d - L / 2; const dirs = [[1, 0, ai, f], [0, 1, -f, bi], [-1, 0, -ai, -f], [0, -1, f, -bi]]; const [nx, nz, x, z] = dirs[q]; return { x, z, nx, nz }; }
      d -= L;
      if (d < arco || q === 3) { const ang = (q * Math.PI) / 2 + Math.min(1, d / arco) * (Math.PI / 2); const [cx, cz] = cantos[q]; const nx = Math.cos(ang), nz = Math.sin(ang); return { x: cx + nx * ri, z: cz + nz * ri, nx, nz }; }
      d -= arco;
    }
  };

  // ---------- 3) faixa da lateral (chanfro + lateral), "desenrolada" em tiras dentro da mesma imagem ----------
  const SH = 40, TIRA = SH + 4; // altura de cada tira (px) + respiro
  const porTira = IW - 4, nTiras = Math.ceil((N + 1) / porTira);
  const H2 = IH + nTiras * TIRA;
  const rgba = Buffer.alloc(IW * H2 * 4);
  for (let p = 0; p < IW * IH; p++) { rgba[p * 4] = cor[p * 3]; rgba[p * 4 + 1] = cor[p * 3 + 1]; rgba[p * 4 + 2] = cor[p * 3 + 2]; rgba[p * 4 + 3] = 255; }
  // cor da beirada ao longo do contorno: média da madeira do tampo de 2 a 6 mm para dentro, suavizada ao longo
  const beira = new Float32Array((N + 1) * 3);
  for (let j = 0; j <= N; j++) {
    const p = pontoEm(j * LPX); let s0 = 0, s1 = 0, s2 = 0, n = 0;
    for (let d = 0.002; d <= 0.006; d += 0.0005) for (let l = -0.001; l <= 0.001; l += 0.0005) { corTopo(p.x - p.nx * (d - rb) - p.nz * l, p.z - p.nz * (d - rb) + p.nx * l, c3); s0 += c3[0]; s1 += c3[1]; s2 += c3[2]; n++; }
    beira[j * 3] = s0 / n; beira[j * 3 + 1] = s1 / n; beira[j * 3 + 2] = s2 / n;
  }
  // linhas finas horizontais (camadas do bambu na lateral), bem suaves
  const camada = (v) => 1 + 0.035 * Math.sin(v * 2.1) + 0.02 * Math.sin(v * 5.3 + 1.3);
  const fatorV = (v) => { // v = 0 (topo do chanfro) .. SH-1 (pé da lateral)
    const f = v / (SH - 1);
    if (f < 0.25) return 1.0 - (f / 0.25) * 0.08;          // chanfro: escurece um pouco ao virar
    return (0.92 - ((f - 0.25) / 0.75) * 0.1) * camada(v); // lateral: um pouco mais escura embaixo
  };
  const pxTira = (j) => { const t = Math.floor(j / porTira), c = (j % porTira) + 2; return { x: c, y0: IH + t * TIRA + 2 }; };
  for (let j = 0; j <= N; j++) {
    const { x, y0 } = pxTira(j);
    for (let v = -2; v < SH + 2; v++) {
      const vv = Math.min(SH - 1, Math.max(0, v)), f = fatorV(vv), p = ((y0 + v) * IW + x) * 4;
      rgba[p] = Math.min(255, beira[j * 3] * f); rgba[p + 1] = Math.min(255, beira[j * 3 + 1] * f); rgba[p + 2] = Math.min(255, beira[j * 3 + 2] * f); rgba[p + 3] = 255;
      // repete a coluna nas bordas da tira para não vazar na filtragem
      if ((j % porTira) === 0 || (j % porTira) === porTira - 1 || j === N) for (const dx of [-2, -1, 1, 2]) { const q = ((y0 + v) * IW + x + dx) * 4; rgba[q] = rgba[p]; rgba[q + 1] = rgba[p + 1]; rgba[q + 2] = rgba[p + 2]; rgba[q + 3] = 255; }
    }
  }
  const imagem = Buffer.from(jpeg.encode({ data: rgba, width: IW, height: H2 }, 92).data);
  const UVt = (x, z) => [((x + a) / PX) / IW, ((z + b) / PX) / H2];

  // ---------- 4) malha ----------
  const P = [], C = [], U = [], I = [];
  const vert = (x, y, z, u, v) => { P.push(x, y, z); C.push(1, 1, 1); U.push(u, v); return P.length / 3 - 1; };
  // perfil: chanfro (quarto de círculo, 6 passos) + lateral até o chão
  const perfil = [];
  for (let s = 0; s <= 6; s++) { const ph = (s / 6) * (Math.PI / 2); perfil.push({ off: rb * Math.sin(ph), y: yt - rb + rb * Math.cos(ph), v: (s / 6) * (SH - 1) * 0.25 }); }
  perfil.push({ off: rb, y: yt * 0.5, v: (SH - 1) * 0.62 }, { off: rb, y: 0, v: SH - 1 });
  // anéis do perfil ao longo do contorno; quebra a malha onde muda de tira na imagem
  const anel = []; // anel[j] = índices dos vértices do perfil na coluna j
  const colunas = [];
  for (let j = 0; j <= N; j++) {
    const p = pontoEm((j % N) * LPX), { x: px, y0 } = pxTira(j);
    const col = perfil.map((q) => vert(p.x + p.nx * q.off, q.y, p.z + p.nz * q.off, (px + 0.5) / IW, (y0 + q.v + 0.5) / H2));
    colunas.push({ j, col, tira: Math.floor(j / porTira) });
    // ao virar de tira, repete a mesma coluna na tira seguinte (costura da textura)
    if ((j % porTira) === porTira - 1 && j < N) {
      const { x: px2, y0: y2 } = pxTira(j + 1);
      colunas.push({ j, col: perfil.map((q) => vert(p.x + p.nx * q.off, q.y, p.z + p.nz * q.off, (px2 - 1 + 0.5) / IW, (y2 + q.v + 0.5) / H2)), tira: Math.floor((j + 1) / porTira) });
    }
  }
  for (let c = 0; c + 1 < colunas.length; c++) {
    const A = colunas[c], B = colunas[c + 1];
    if (A.tira !== B.tira) continue;
    for (let L = 0; L + 1 < perfil.length; L++) I.push(A.col[L], B.col[L], B.col[L + 1], A.col[L], B.col[L + 1], A.col[L + 1]);
  }
  // tampo: leque a partir do centro, com a foto do tampo
  const centro = vert(0, yt, 0, ...UVt(0, 0));
  const borda = [];
  for (let j = 0; j < N; j++) { const p = pontoEm(j * LPX); borda.push(vert(p.x, yt, p.z, ...UVt(p.x, p.z))); }
  for (let j = 0; j < N; j++) I.push(centro, borda[(j + 1) % N], borda[j]);
  // fundo (não aparece, só fecha): leque virado para baixo
  const fc = vert(0, 0, 0, ...UVt(0, 0)), fundo = [];
  for (let j = 0; j < N; j++) { const p = pontoEm(j * LPX); fundo.push(vert(p.x + p.nx * rb, 0, p.z + p.nz * rb, ...UVt(p.x, p.z))); }
  for (let j = 0; j < N; j++) I.push(fc, fundo[j], fundo[(j + 1) % N]);
  console.log(`tábua nova: ${(2 * a * 100).toFixed(1)} x ${(2 * b * 100).toFixed(1)} cm, cantos r=${(r * 1000).toFixed(1)} mm, chanfro ${(rb * 1000).toFixed(1)} mm, foto do tampo ${IW}x${IH}, ${I.length / 3} triângulos`);
  return { pos: Float32Array.from(P), cor: Float32Array.from(C), uv: Float32Array.from(U), idx: Uint32Array.from(I), imagem };
}

// Tábua REDONDA nova (sólido de revolução): copia o perfil real do tampo (rebaixo, borda) medido no escaneamento,
// com chanfro arredondado na borda de fora, lateral reta e fundo. Centro em (0, 0), fundo em y = 0.
//   perfil = [{ r, y }] do centro (r = 0) até a borda de fora (r = R), altura do tampo em cada raio
export function construirRedonda({ topo, img, R, perfil }) {
  const rb = Math.min(0.003, perfil[perfil.length - 1].y * 0.25);
  const { cor, IW, IH } = fotoTopo(topo, img, R, R);
  const c3 = [0, 0, 0];
  const corTopo = (x, z, o) => { const i = Math.min(IW - 1, Math.max(0, Math.floor((x + R) / PX))), k = Math.min(IH - 1, Math.max(0, Math.floor((z + R) / PX))); const p = k * IW + i; o[0] = cor[p * 3]; o[1] = cor[p * 3 + 1]; o[2] = cor[p * 3 + 2]; };
  const alturaEm = (r) => { if (r <= perfil[0].r) return perfil[0].y; for (let i = 1; i < perfil.length; i++) if (r <= perfil[i].r) { const f = (r - perfil[i - 1].r) / (perfil[i].r - perfil[i - 1].r); return perfil[i - 1].y * (1 - f) + perfil[i].y * f; } return perfil[perfil.length - 1].y; };
  const yt = alturaEm(R - rb);

  const N = Math.ceil((2 * Math.PI * R) / LPX); // colunas ao redor (0,5 mm na borda)
  const SH = 40, TIRA = SH + 4, porTira = IW - 4, nTiras = Math.ceil((N + 1) / porTira), H2 = IH + nTiras * TIRA;
  const rgba = Buffer.alloc(IW * H2 * 4);
  for (let p = 0; p < IW * IH; p++) { rgba[p * 4] = cor[p * 3]; rgba[p * 4 + 1] = cor[p * 3 + 1]; rgba[p * 4 + 2] = cor[p * 3 + 2]; rgba[p * 4 + 3] = 255; }
  const beira = new Float32Array((N + 1) * 3);
  for (let j = 0; j <= N; j++) {
    const ang = (j / N) * 2 * Math.PI, nx = Math.cos(ang), nz = Math.sin(ang); let s0 = 0, s1 = 0, s2 = 0, n = 0;
    for (let d = 0.002; d <= 0.006; d += 0.0005) for (let l = -0.001; l <= 0.001; l += 0.0005) { corTopo(nx * (R - d) - nz * l, nz * (R - d) + nx * l, c3); s0 += c3[0]; s1 += c3[1]; s2 += c3[2]; n++; }
    beira[j * 3] = s0 / n; beira[j * 3 + 1] = s1 / n; beira[j * 3 + 2] = s2 / n;
  }
  const camada = (v) => 1 + 0.035 * Math.sin(v * 2.1) + 0.02 * Math.sin(v * 5.3 + 1.3);
  const fatorV = (v) => { const f = v / (SH - 1); if (f < 0.25) return 1.0 - (f / 0.25) * 0.08; return (0.92 - ((f - 0.25) / 0.75) * 0.1) * camada(v); };
  const pxTira = (j) => { const t = Math.floor(j / porTira), c = (j % porTira) + 2; return { x: c, y0: IH + t * TIRA + 2 }; };
  for (let j = 0; j <= N; j++) {
    const { x, y0 } = pxTira(j);
    for (let v = -2; v < SH + 2; v++) {
      const vv = Math.min(SH - 1, Math.max(0, v)), f = fatorV(vv), p = ((y0 + v) * IW + x) * 4;
      rgba[p] = Math.min(255, beira[j * 3] * f); rgba[p + 1] = Math.min(255, beira[j * 3 + 1] * f); rgba[p + 2] = Math.min(255, beira[j * 3 + 2] * f); rgba[p + 3] = 255;
      if ((j % porTira) === 0 || (j % porTira) === porTira - 1 || j === N) for (const dx of [-2, -1, 1, 2]) { const q = ((y0 + v) * IW + x + dx) * 4; rgba[q] = rgba[p]; rgba[q + 1] = rgba[p + 1]; rgba[q + 2] = rgba[p + 2]; rgba[q + 3] = 255; }
    }
  }
  const imagem = Buffer.from(jpeg.encode({ data: rgba, width: IW, height: H2 }, 92).data);
  const UVt = (x, z) => [((x + R) / PX) / IW, ((z + R) / PX) / H2];

  const P = [], C = [], U = [], I = [];
  const vert = (x, y, z, u, v) => { P.push(x, y, z); C.push(1, 1, 1); U.push(u, v); return P.length / 3 - 1; };
  // tampo: anéis do centro até R - rb, seguindo o perfil; ângulos com a mesma divisão da borda (reduzida perto do centro)
  const NA = Math.min(N, 480), passoR = 0.0025;
  const aneis = [];
  for (let r = 0; r < R - rb - 1e-6; r += passoR) aneis.push(r);
  aneis.push(R - rb);
  const centro = vert(0, alturaEm(0), 0, ...UVt(0, 0));
  let ant = null;
  for (const r of aneis.slice(1)) {
    const y = alturaEm(r), anel = [];
    for (let j = 0; j < NA; j++) { const ang = (j / NA) * 2 * Math.PI, x = Math.cos(ang) * r, z = Math.sin(ang) * r; anel.push(vert(x, y, z, ...UVt(x, z))); }
    if (!ant) for (let j = 0; j < NA; j++) I.push(centro, anel[(j + 1) % NA], anel[j]);
    else for (let j = 0; j < NA; j++) { const j2 = (j + 1) % NA; I.push(ant[j], anel[j2], anel[j], ant[j], ant[j2], anel[j2]); }
    ant = anel;
  }
  // borda de fora: costura do último anel do tampo (NA pontos) com o chanfro (N colunas): usa NA = N quando possível
  // chanfro + lateral: perfil em volta (com a textura da tira)
  const perf = [];
  for (let s = 0; s <= 6; s++) { const ph = (s / 6) * (Math.PI / 2); perf.push({ off: rb * Math.sin(ph), y: yt - rb + rb * Math.cos(ph), v: (s / 6) * (SH - 1) * 0.25 }); }
  perf.push({ off: rb, y: yt * 0.5, v: (SH - 1) * 0.62 }, { off: rb, y: 0, v: SH - 1 });
  const colunas = [];
  for (let j = 0; j <= N; j++) {
    const ang = ((j % N) / N) * 2 * Math.PI, nx = Math.cos(ang), nz = Math.sin(ang), { x: px, y0 } = pxTira(j), r0 = R - rb;
    colunas.push({ tira: Math.floor(j / porTira), col: perf.map((q) => vert(nx * (r0 + q.off), q.y, nz * (r0 + q.off), (px + 0.5) / IW, (y0 + q.v + 0.5) / H2)) });
    if ((j % porTira) === porTira - 1 && j < N) { const { x: px2, y0: y2 } = pxTira(j + 1); colunas.push({ tira: Math.floor((j + 1) / porTira), col: perf.map((q) => vert(nx * (r0 + q.off), q.y, nz * (r0 + q.off), (px2 - 1 + 0.5) / IW, (y2 + q.v + 0.5) / H2)) }); }
  }
  for (let c = 0; c + 1 < colunas.length; c++) { const A = colunas[c], B = colunas[c + 1]; if (A.tira !== B.tira) continue; for (let L = 0; L + 1 < perf.length; L++) I.push(A.col[L], B.col[L], B.col[L + 1], A.col[L], B.col[L + 1], A.col[L + 1]); }
  // emenda do tampo com o chanfro: o último anel do tampo e o topo do chanfro estão no mesmo círculo e mesma altura;
  // liga cada ponto do anel ao topo do chanfro mais próximo (faixa fininha, mesma cor)
  const topoCh = []; for (let j = 0; j < N; j++) topoCh.push(vert(Math.cos((j / N) * 2 * Math.PI) * (R - rb), yt, Math.sin((j / N) * 2 * Math.PI) * (R - rb), ...UVt(Math.cos((j / N) * 2 * Math.PI) * (R - rb), Math.sin((j / N) * 2 * Math.PI) * (R - rb))));
  for (let j = 0; j < N; j++) { const a = Math.floor((j / N) * NA) % NA, b = Math.floor(((j + 1) / N) * NA) % NA; I.push(ant[a], topoCh[(j + 1) % N], topoCh[j]); if (a !== b) I.push(ant[a], ant[b], topoCh[(j + 1) % N]); }
  // fundo
  const fc = vert(0, 0, 0, ...UVt(0, 0)), fundo = [];
  for (let j = 0; j < NA; j++) { const ang = (j / NA) * 2 * Math.PI, x = Math.cos(ang) * R, z = Math.sin(ang) * R; fundo.push(vert(x, 0, z, ...UVt(x * 0.98, z * 0.98))); }
  for (let j = 0; j < NA; j++) I.push(fc, fundo[j], fundo[(j + 1) % NA]);
  console.log(`tábua redonda nova: diâmetro ${(2 * R * 100).toFixed(1)} cm, altura ${(yt * 100).toFixed(1)} cm, foto ${IW}x${IH}, ${I.length / 3} triângulos`);
  return { pos: Float32Array.from(P), cor: Float32Array.from(C), uv: Float32Array.from(U), idx: Uint32Array.from(I), imagem };
}
