// Mede o diâmetro do pão de cima de um lanche pronto (parte mais larga, de um lado ao outro).
// Uso: node medir-pao.mjs <modelo.glb> [x z do eixo do lanche]  -> imprime o diâmetro em cm
import { ler } from './glb.mjs';
export function diametroPao(pos, X = 0, Z = 0) {
  const n = pos.length / 3; let maxY = -1;
  for (let i = 0; i < n; i++) maxY = Math.max(maxY, pos[i * 3 + 1]);
  const B = 72, passo = 0.002; let maior = 0, desde = 0;
  for (let y0 = maxY; y0 > maxY * 0.3; y0 -= passo) {
    const r = new Array(B).fill(0);
    for (let i = 0; i < n; i++) { const y = pos[i * 3 + 1]; if (y > y0 || y <= y0 - passo) continue; const dx = pos[i * 3] - X, dz = pos[i * 3 + 2] - Z, d = Math.hypot(dx, dz); if (d > 0.09) continue; const b = Math.floor(((Math.atan2(dz, dx) + Math.PI) / (2 * Math.PI)) * B) % B; if (d > r[b]) r[b] = d; }
    const d = 2 * [...r].sort((a, b) => a - b)[B / 2];
    if (d > maior) { maior = d; desde = 0; } else if (maior > 0.05 && (maior - d > 0.006 || ++desde > 6)) break; // pão de cima acabou
  }
  return maior;
}
if (process.argv[1].endsWith('medir-pao.mjs')) {
  const [, , arq, x = '0', z = '0'] = process.argv;
  console.log((diametroPao(ler(arq).pos, Number(x), Number(z)) * 100).toFixed(2));
}
