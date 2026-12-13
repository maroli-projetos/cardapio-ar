// Servidor local simples para testar o cardápio: node servidor.mjs [porta]
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const raiz = path.join(path.dirname(fileURLToPath(import.meta.url)), 'site');
const porta = Number(process.argv[2] || 8766);
const tipos = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript', '.css': 'text/css', '.json': 'application/json',
  '.glb': 'model/gltf-binary', '.usdz': 'model/vnd.usdz+zip', '.png': 'image/png', '.jpg': 'image/jpeg', '.svg': 'image/svg+xml', '.webp': 'image/webp' };

http.createServer((req, res) => {
  // usado só pela página capas.html, para salvar as fotos de capa dos pratos
  // só aceita gravar a partir deste computador (nunca por um link de teste aberto para fora)
  const local = /^(localhost|127\.0\.0\.1)(:\d+)?$/.test(req.headers.host || '') && !req.headers['cf-connecting-ip'] && !req.headers['x-forwarded-for'];
  if (req.method !== 'GET' && req.method !== 'HEAD' && !local) { res.writeHead(403); return res.end(); }
  if (req.method === 'POST' && req.url.startsWith('/salvar-capa/')) {
    const id = req.url.slice('/salvar-capa/'.length).replace(/[^a-z0-9-]/g, '');
    const partes = [];
    req.on('data', (c) => partes.push(c));
    req.on('end', () => {
      fs.mkdirSync(path.join(raiz, 'capas'), { recursive: true });
      fs.writeFileSync(path.join(raiz, 'capas', id + '.webp'), Buffer.concat(partes));
      res.writeHead(200); res.end('ok');
    });
    return;
  }
  // usado só pela página usdz.html, para salvar o arquivo de realidade aumentada do iPhone (modelos/<id>.usdz)
  if (req.method === 'POST' && req.url.startsWith('/salvar-usdz/')) {
    const id = req.url.slice('/salvar-usdz/'.length).replace(/[^a-z0-9-]/g, '');
    const partes = [];
    req.on('data', (c) => partes.push(c));
    req.on('end', () => { fs.writeFileSync(path.join(raiz, 'modelos', id + '.usdz'), Buffer.concat(partes)); res.writeHead(200); res.end('ok'); });
    return;
  }
  let p = decodeURIComponent(new URL(req.url, 'http://x').pathname);
  if (p.endsWith('/')) p += 'index.html';
  const f = path.join(raiz, p);
  if (!f.startsWith(raiz)) { res.writeHead(403); return res.end(); }
  fs.readFile(f, (err, data) => {
    if (err) { res.writeHead(404); return res.end('não encontrado'); }
    res.writeHead(200, { 'Content-Type': tipos[path.extname(f)] || 'application/octet-stream', 'Cache-Control': 'no-cache' });
    res.end(data);
  });
}).listen(porta, () => console.log('Cardápio em http://localhost:' + porta));
