import { ler } from '../glb.mjs';
const m = ler(process.argv[2]); const P = m.pos, n = P.length/3;
let y0=Infinity,y1=-Infinity; for(let i=0;i<n;i++){y0=Math.min(y0,P[i*3+1]);y1=Math.max(y1,P[i*3+1]);}
console.log('y',y0,y1);
// histograma y (100 faixas) total e "perto do centro" (raio < 0.8)
let cx=0,cz=0; const B=120, h=new Array(B).fill(0), hc=new Array(B).fill(0);
for(let i=0;i<n;i++){const k=Math.min(B-1,Math.floor((P[i*3+1]-y0)/(y1-y0)*B)); h[k]++; if(Math.hypot(P[i*3],P[i*3+2]+0)<1.2) hc[k]++;}
for(let k=0;k<B;k++) console.log((y0+(k+.5)*(y1-y0)/B).toFixed(3), String(h[k]).padStart(8), String(hc[k]).padStart(8));
