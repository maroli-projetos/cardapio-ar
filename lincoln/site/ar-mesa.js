// Realidade aumentada própria para Android (WebXR no Chrome), no lugar do app do Google:
//   - o lanche aparece sozinho na mesa, em tamanho real, assim que o celular acha a superfície;
//   - DOIS dedos girando (como uma tampa) giram o lanche; um dedo arrastando também gira;
//   - o tamanho é sempre o real (não dá para aumentar nem diminuir);
//   - dá para andar em volta da mesa (o celular mantém o lanche parado no lugar);
//   - "Mudar de lugar" mostra o alvo de novo e um toque coloca o lanche ali.
// No iPhone (sem WebXR) e em Androids sem suporte, o site continua abrindo o visualizador do próprio celular.
import * as THREE from "three";
import { GLTFLoader } from "three/addons/loaders/GLTFLoader.js";

const estado = { ok: false };
window.AR_MESA = estado;
if (/Android/i.test(navigator.userAgent) && navigator.xr && navigator.xr.isSessionSupported) {
  navigator.xr.isSessionSupported("immersive-ar").then((s) => { estado.ok = s; }).catch(() => {});
}

// ---------- tela por cima da câmera ----------
const ui = document.createElement("div");
ui.id = "xr-ui";
ui.innerHTML = `
  <style>
    #xr-ui { position: fixed; inset: 0; display: none; z-index: 99999; touch-action: none; font: 600 15px/1.35 system-ui, sans-serif; color: #fff; -webkit-user-select: none; user-select: none; }
    #xr-ui.on { display: block; }
    #xr-ui .xr-topo { position: absolute; top: 14px; left: 14px; right: 14px; display: flex; justify-content: space-between; gap: 10px; }
    #xr-ui button { pointer-events: auto; border: 0; border-radius: 999px; padding: 11px 16px; font: inherit; color: #111; background: rgba(255,255,255,.92); box-shadow: 0 2px 10px rgba(0,0,0,.25); }
    #xr-ui .xr-dica { position: absolute; left: 50%; bottom: 34px; transform: translateX(-50%); width: max-content; max-width: 86vw; text-align: center; padding: 10px 16px; border-radius: 14px; background: rgba(0,0,0,.55); }
  </style>
  <div class="xr-topo"><button type="button" id="xr-lugar" hidden>Mudar de lugar</button><span></span><button type="button" id="xr-fechar">Fechar</button></div>
  <div class="xr-dica" id="xr-dica"></div>`;
document.addEventListener("DOMContentLoaded", () => document.body.appendChild(ui));
const $ = (id) => ui.querySelector("#" + id);

const carregador = new GLTFLoader();
const cache = new Map();
function carregar(url) {
  if (!cache.has(url)) cache.set(url, carregador.loadAsync(url).catch((e) => { cache.delete(url); throw e; }));
  return cache.get(url);
}

// sombra suave embaixo da tábua
function sombra(raio) {
  const c = document.createElement("canvas"); c.width = c.height = 128;
  const g = c.getContext("2d"), r = g.createRadialGradient(64, 64, 8, 64, 64, 64);
  r.addColorStop(0, "rgba(0,0,0,.45)"); r.addColorStop(0.6, "rgba(0,0,0,.18)"); r.addColorStop(1, "rgba(0,0,0,0)");
  g.fillStyle = r; g.fillRect(0, 0, 128, 128);
  const m = new THREE.Mesh(new THREE.PlaneGeometry(raio * 2.5, raio * 2.5), new THREE.MeshBasicMaterial({ map: new THREE.CanvasTexture(c), transparent: true, depthWrite: false }));
  m.rotation.x = -Math.PI / 2; m.position.y = 0.0008; m.renderOrder = -1;
  return m;
}

// Chamado direto do clique (a sessão de AR só abre dentro de um toque do usuário).
estado.abrir = function (url) {
  const pedido = navigator.xr.requestSession("immersive-ar", {
    requiredFeatures: ["hit-test"],
    optionalFeatures: ["dom-overlay", "local-floor"],
    domOverlay: { root: ui }
  });
  const modelo = carregar(url);
  iniciar(pedido, modelo).catch((e) => {
    console.error(e);
    fechar();
    if (estado.falhou) estado.falhou(e);
  });
};

let sessao = null, renderer = null;
function fechar() {
  ui.classList.remove("on");
  if (sessao) { const s = sessao; sessao = null; s.end().catch(() => {}); }
}
$("xr-fechar").onclick = fechar;

async function iniciar(pedido, modeloP) {
  const s = await pedido;
  sessao = s;
  ui.classList.add("on");
  const dica = $("xr-dica"), lugar = $("xr-lugar");
  dica.textContent = "Carregando o lanche…";
  lugar.hidden = true;

  if (!renderer) {
    renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
    renderer.setPixelRatio(window.devicePixelRatio);
    renderer.setSize(window.innerWidth, window.innerHeight);
    renderer.xr.enabled = true;
    renderer.domElement.style.display = "none";
    document.body.appendChild(renderer.domElement);
  }
  renderer.xr.setReferenceSpaceType("local");
  await renderer.xr.setSession(s);

  const cena = new THREE.Scene();
  const camera = new THREE.PerspectiveCamera();
  cena.add(new THREE.HemisphereLight(0xffffff, 0x888888, 1.2));

  // alvo (anel) que mostra onde o lanche vai ficar
  const alvo = new THREE.Mesh(new THREE.RingGeometry(0.07, 0.085, 48).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ color: 0xffffff, transparent: true, opacity: 0.85 }));
  alvo.matrixAutoUpdate = false; alvo.visible = false; cena.add(alvo);

  const grupo = new THREE.Group(); grupo.visible = false; cena.add(grupo);
  let colocado = false, escolhendo = true, pronto = false;

  modeloP.then((gltf) => {
    if (sessao !== s) return;
    const m = gltf.scene.clone(true);
    const caixa = new THREE.Box3().setFromObject(m), tam = caixa.getSize(new THREE.Vector3());
    m.position.set(-(caixa.min.x + caixa.max.x) / 2, -caixa.min.y, -(caixa.min.z + caixa.max.z) / 2);
    const giro = new THREE.Group(); giro.add(m); giro.name = "giro";
    grupo.add(giro, sombra(Math.max(tam.x, tam.z) / 2));
    pronto = true;
    dica.textContent = "Aponte para a mesa e mova o celular devagar · para girar, use dois dedos";
  }).catch(() => { dica.textContent = "Não deu para carregar o lanche. Verifique a internet."; });

  const ref = renderer.xr.getReferenceSpace();
  const viewer = await s.requestReferenceSpace("viewer");
  const fonte = await s.requestHitTestSource({ space: viewer });

  // ---------- dois dedos giram (um dedo arrastando também) ----------
  let xAnt = null, moveu = 0, angAnt = null;
  const angulo = (e) => Math.atan2(e.touches[1].clientY - e.touches[0].clientY, e.touches[1].clientX - e.touches[0].clientX);
  ui.ontouchstart = (e) => {
    if (e.target.closest("button")) return;
    if (e.touches.length >= 2) { angAnt = angulo(e); xAnt = null; moveu = 99; return; }
    xAnt = e.touches[0].clientX; moveu = 0;
  };
  ui.ontouchmove = (e) => {
    if (!colocado) return;
    const g = grupo.getObjectByName("giro"); if (!g) return;
    if (e.touches.length >= 2 && angAnt !== null) { const a = angulo(e); let d = a - angAnt; if (d > Math.PI) d -= 2 * Math.PI; if (d < -Math.PI) d += 2 * Math.PI; angAnt = a; g.rotation.y -= d; return; }
    if (xAnt === null) return;
    const x = e.touches[0].clientX, dx = x - xAnt; xAnt = x; moveu += Math.abs(dx);
    g.rotation.y += dx * 0.012;
  };
  ui.ontouchend = (e) => {
    if (e.touches.length < 2) angAnt = null;
    if (xAnt === null) return; xAnt = null;
    if (moveu < 8 && escolhendo && alvo.visible && pronto) colocar();
  };
  // os toques na tela não viram "select" do WebXR (o giro não move o lanche)
  ui.addEventListener("beforexrselect", (e) => e.preventDefault());

  function colocar() {
    grupo.position.setFromMatrixPosition(alvo.matrix);
    // de frente para quem está olhando
    const cam = renderer.xr.getCamera();
    const p = new THREE.Vector3().setFromMatrixPosition(cam.matrixWorld);
    grupo.rotation.y = Math.atan2(p.x - grupo.position.x, p.z - grupo.position.z);
    grupo.visible = true; colocado = true; escolhendo = false; alvo.visible = false;
    lugar.hidden = false;
    dica.textContent = "Gire com dois dedos · tamanho real · ande em volta para ver de perto";
    clearTimeout(colocar.t); colocar.t = setTimeout(() => { if (sessao === s && !escolhendo) dica.style.opacity = "0"; }, 6000);
  }
  lugar.onclick = () => {
    escolhendo = true; dica.style.opacity = "1";
    dica.textContent = "Aponte para outro lugar e toque na tela";
  };

  s.addEventListener("end", () => {
    renderer.setAnimationLoop(null);
    fonte.cancel && fonte.cancel();
    ui.classList.remove("on"); ui.ontouchstart = ui.ontouchmove = ui.ontouchend = null;
    dica.style.opacity = "1";
    if (sessao === s) sessao = null;
  });

  renderer.setAnimationLoop((t, frame) => {
    if (!frame) return;
    if (escolhendo) {
      const hits = frame.getHitTestResults(fonte);
      if (hits.length) {
        const pose = hits[0].getPose(ref);
        alvo.matrix.fromArray(pose.transform.matrix); alvo.visible = true;
        // a primeira vez coloca sozinho, como o visualizador do celular
        if (!colocado && pronto) colocar();
      } else alvo.visible = false;
    }
    renderer.render(cena, camera);
  });
}
