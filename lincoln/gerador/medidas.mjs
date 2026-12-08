// Lê medidas.txt (saída do gerador) e grava site/medidas.json com as medidas reais de cada prato, em cm.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const aqui = path.dirname(fileURLToPath(import.meta.url));
const linhas = fs.readFileSync(path.join(aqui, 'medidas.txt'), 'utf8').split(/\r?\n/).filter(Boolean);
// diâmetro do recipiente de cada porção (cm), igual ao gerador
const travessa = { 'fritas-1kg': 26, 'fritas-bacon-1kg': 26, 'fritas-cheddar-bacon-1kg': 26, 'rusticas-1kg': 26, 'rusticas-bacon-1kg': 26,
  'tilapia-fritas-1kg': 26, 'frango-passarinho-1kg': 26, 'salada-caesar': 24, 'batata-smile-250': 17, 'batata-palito-infantil-250': 17 };
const out = {};
for (const l of linhas) {
  const [id, resto] = l.replace(/^﻿/, '').split('|');
  const m = resto.match(/: ([\d.]+) x ([\d.]+) cm, altura ([\d.]+) cm/);
  if (!m) continue;
  const H = +m[3];
  const r1 = (x) => Math.round(x * 2) / 2;
  if (/^(smash|combo)|^(abraham|lincoln|franklin|essencial|james|thomas|richard|john|barack|chicken|joe|donald|george|bill)/.test(id)) {
    const diam = id.startsWith('combo') ? 9.6 : id.startsWith('smash') ? 10.4 : /james|thomas|chicken/.test(id) ? 11.6 : 11.4;
    out[id] = { tipo: 'lanche', diametro: diam, altura: r1(H - 2.07), base: 'tábua 26 × 18 cm' };
  } else {
    out[id] = { tipo: 'porcao', diametro: travessa[id] || 20, altura: r1(H) };
  }
}
// pratos feitos a partir de fotos (fotos-3d) não saem do gerador: mantém as medidas deles
const destino = path.join(aqui, '..', 'site', 'medidas.json');
if (fs.existsSync(destino)) for (const [k, v] of Object.entries(JSON.parse(fs.readFileSync(destino, 'utf8')))) if (v.foto && !out[k]) out[k] = v;
fs.writeFileSync(destino, JSON.stringify(out, null, 1));
console.log(Object.keys(out).length + ' medidas gravadas');
