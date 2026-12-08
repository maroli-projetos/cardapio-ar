// Acha onde está o lanche (o pão) num modelo limpo e grava em site/medidas.json (campo "alvo"),
// para a capa enquadrar o lanche do mesmo jeito que nos outros pratos.
// Uso: node centro.mjs <id> [<id> ...]
import fs from 'node:fs';
import { ler } from './glb.mjs';
const arqMed = '../site/medidas.json';
const med = JSON.parse(fs.readFileSync(arqMed, 'utf8'));
for (const id of process.argv.slice(2)) {
  const P = ler(`../site/modelos/${id}.glb`).pos, n = P.length / 3;
  let maxY = 0; for (let i = 0; i < n; i++) maxY = Math.max(maxY, P[i * 3 + 1]);
  const xs = [], zs = [];
  for (let i = 0; i < n; i++) { const y = P[i * 3 + 1]; if (y > maxY * 0.62 && y < maxY * 0.82) { xs.push(P[i * 3]); zs.push(P[i * 3 + 2]); } }
  xs.sort((a, b) => a - b); zs.sort((a, b) => a - b);
  const q = (a, f) => a[Math.floor(f * (a.length - 1))];
  const alvo = { x: +((q(xs, .01) + q(xs, .99)) / 2).toFixed(4), z: +((q(zs, .01) + q(zs, .99)) / 2).toFixed(4), y: +(maxY * 0.5).toFixed(4) };
  med[id].alvo = alvo;
  console.log(id, alvo);
}
fs.writeFileSync(arqMed, JSON.stringify(med, null, 1));
