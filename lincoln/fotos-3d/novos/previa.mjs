// prévia leve de um glb pesado (solda por posição+uv e simplifica) — só para olhar
import { ler, escrever } from '../glb.mjs';
import { MeshoptSimplifier as S } from 'meshoptimizer';
const [, , ent, sai, alvo = '300000'] = process.argv;
const m = ler(ent); const P = m.pos, U = m.uv, n = P.length / 3;
const mapa = new Map(), novo = new Int32Array(n), pos = [], uv = [];
for (let i = 0; i < n; i++) { const k = `${Math.round(P[i*3]*1e5)},${Math.round(P[i*3+1]*1e5)},${Math.round(P[i*3+2]*1e5)},${Math.round(U[i*2]*1e5)},${Math.round(U[i*2+1]*1e5)}`; let v = mapa.get(k); if (v === undefined) { v = pos.length / 3; mapa.set(k, v); pos.push(P[i*3], P[i*3+1], P[i*3+2]); uv.push(U[i*2], U[i*2+1]); } novo[i] = v; }
const idx = Uint32Array.from(m.idx, (i) => novo[i]);
console.log('vértices', n, '->', pos.length / 3);
await S.ready;
const fp = Float32Array.from(pos);
const [r, err] = S.simplify(idx, fp, 3, Math.floor(Number(alvo)) * 3, 0.01, []);
console.log('triângulos', idx.length / 3, '->', r.length / 3, 'erro', err);
const nrm = new Float32Array(fp.length);
for (let t = 0; t < r.length; t += 3) { const [a,b,c]=[r[t]*3,r[t+1]*3,r[t+2]*3]; const ux=fp[b]-fp[a],uy=fp[b+1]-fp[a+1],uz=fp[b+2]-fp[a+2],vx=fp[c]-fp[a],vy=fp[c+1]-fp[a+1],vz=fp[c+2]-fp[a+2]; const x=uy*vz-uz*vy,y=uz*vx-ux*vz,z=ux*vy-uy*vx; for (const k of [a,b,c]) { nrm[k]+=x; nrm[k+1]+=y; nrm[k+2]+=z; } }
for (let i = 0; i < nrm.length; i += 3) { const l = Math.hypot(nrm[i],nrm[i+1],nrm[i+2]) || 1; nrm[i]/=l; nrm[i+1]/=l; nrm[i+2]/=l; }
escrever(sai, { pos: fp, uv: Float32Array.from(uv), idx: r, nrm, imagem: m.imagem, mime: m.mime });
