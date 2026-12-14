import { ler } from '../glb.mjs';
for (const f of process.argv.slice(2)) {
  const P = ler(f).pos, n = P.length / 3; const h = new Map();
  for (let i = 0; i < n; i++) { const k = Math.round(P[i*3+1] / 0.02); h.set(k, (h.get(k)||0)+1); }
  const ord=[...h.entries()].sort((a,b)=>b[1]-a[1]);
  // centro horizontal dos pontos fora da camada mais cheia (mesa) e com maior densidade horizontal
  let sx=0,sz=0,c=0,ymin=1e9,ymax=-1e9; const kM=ord[0][0];
  const xs=[],zs=[]; for(let i=0;i<n;i++){ if(Math.abs(Math.round(P[i*3+1]/0.02)-kM)>8){xs.push(P[i*3]);zs.push(P[i*3+2]);} }
  xs.sort((a,b)=>a-b); zs.sort((a,b)=>a-b);
  console.log(f, 'mesa y', (kM*0.02).toFixed(2), 'centro', xs[xs.length>>1].toFixed(2), zs[zs.length>>1].toFixed(2), 'camadas', ord.slice(0,5).map(([k,c])=>(k*0.02).toFixed(2)+':'+c).join(' '));
}
