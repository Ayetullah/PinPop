'use strict';

const canvas = document.querySelector('canvas');
const status = document.querySelector('.scene-status');
const angle = document.querySelector('#angle');
const degrees = document.querySelector('output');
const motionButton = document.querySelector('#motion');
const play = document.querySelector('.play');
const settings = document.querySelector('.settings');
const controls = document.querySelector('#preview-controls');
const embedded = document.documentElement.classList.contains('embedded');
let moving = !matchMedia('(prefers-reduced-motion: reduce)').matches;

settings.addEventListener('click', () => {
  controls.hidden = !controls.hidden;
  settings.setAttribute('aria-expanded', String(!controls.hidden));
});

function updateControls() {
  motionButton.textContent = moving ? 'Animasyonu duraklat' : 'Animasyonu oynat';
  motionButton.setAttribute('aria-pressed', String(moving));
}
updateControls();

async function makeMenu() {
  const renderer = new THREE.WebGLRenderer({ canvas, alpha: true, antialias: true });
  renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
  renderer.outputColorSpace = THREE.SRGBColorSpace;
  renderer.toneMapping = THREE.ACESFilmicToneMapping;
  renderer.toneMappingExposure = 1.23;
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFSoftShadowMap;

  const scene = new THREE.Scene();
  const camera = new THREE.PerspectiveCamera(37, 1, .1, 55);
  scene.add(new THREE.HemisphereLight('#ffe6d2', '#654883', 1.55));
  const key = new THREE.DirectionalLight('#ffd5a6', 2.1);
  key.position.set(-3.6, 6, 4.2);
  key.castShadow = true;
  key.shadow.mapSize.set(1024, 1024);
  Object.assign(key.shadow.camera, { left: -4, right: 4, top: 4, bottom: -4, near: .3, far: 15 });
  key.shadow.normalBias = .017;
  key.shadow.bias = -.0002;
  scene.add(key);
  const rim = new THREE.DirectionalLight('#b6bcff', 1.13);
  rim.position.set(4, 3, -5);
  scene.add(rim);

  const loader = new THREE.TextureLoader();
  async function texture(source) {
    const map = await loader.loadAsync(source);
    map.colorSpace = THREE.SRGBColorSpace;
    map.anisotropy = Math.min(8, renderer.capabilities.getMaxAnisotropy());
    return map;
  }
  const { wood: woodSource, pinSkins } = window.strikeArt.assets;
  const [wood, ...skins] = await Promise.all([woodSource, ...pinSkins].map(texture));

  const matte = (color, extra = {}) => new THREE.MeshStandardMaterial({ color, roughness: .72, ...extra });
  const timber = matte('#db936e', { map: wood });
  const apricot = matte('#f8b976', { map: wood });
  const burgundy = matte('#743652');
  const trim = matte('#cb8356', { metalness: .13 });
  const brass = matte('#e6a044', { metalness: .30, roughness: .34 });
  const ivory = matte('#ffe2a3');
  const fabric = ['#c14165', '#fbd89b', '#c14165', '#497b9b'].map(color => matte(color, { side: THREE.DoubleSide }));
  const booth = new THREE.Group();
  scene.add(booth);

  function attach(parent, geometry, material, x, y, z, shadows = true) {
    const object = new THREE.Mesh(geometry, material);
    object.position.set(x, y, z);
    object.castShadow = object.receiveShadow = shadows;
    parent.add(object);
    return object;
  }
  function box(parent, material, x, y, z, w, h, d, shadows = true) {
    return attach(parent, new THREE.BoxGeometry(w, h, d), material, x, y, z, shadows);
  }
  function tube(parent, material, points, radius, segments = 32) {
    const curve = new THREE.CatmullRomCurve3(points);
    attach(parent, new THREE.TubeGeometry(curve, segments, radius, 8, false), material, 0, 0, 0, false);
    return curve;
  }
  const point = (x, y, z) => new THREE.Vector3(x, y, z);

  // Booth rebuilt as solids. The counter projects past the walls on every side.
  box(booth, burgundy, 0, .12, 0, 3.59, .24, 1.81);
  box(booth, timber, 0, .64, 0, 3.46, .92, 1.69);
  for (let i = 0; i < 10; i++) {
    box(booth, i % 2 ? timber : trim, -1.55 + i * .345, .66, .853, .332, .74, .052);
  }
  for (const side of [-1, 1]) {
    for (let i = 0; i < 5; i++) box(booth, i % 2 ? timber : trim, side * 1.74, .66, -.66 + i * .329, .054, .74, .317);
    for (const z of [-.79, .77]) box(booth, trim, side * 1.66, 1.91, z, .12, 1.7, .12);
  }
  const backStripes = ['#794055', '#8d4861'].map(color => matte(color));
  for (let i = 0; i < 12; i++) {
    box(booth, backStripes[i % 2], -1.57 + i * .285, 1.88, -.82, .287, 1.75, .1);
  }
  box(booth, burgundy, 0, 1.09, 0, 3.66, .16, 1.92);
  box(booth, apricot, 0, 1.20, .015, 3.78, .14, 1.99);
  box(booth, brass, 0, 1.155, 1.016, 3.72, .038, .017);

  const sign = document.createElement('canvas');
  sign.width = 512;
  sign.height = 176;
  const ink = sign.getContext('2d');
  await document.fonts.load('700 68px PinPop');
  ink.fillStyle = '#f0b765';
  ink.beginPath();
  ink.roundRect(6, 6, 500, 164, 34);
  ink.fill();
  ink.fillStyle = '#ffe7ab';
  ink.beginPath();
  ink.roundRect(19, 18, 474, 138, 23);
  ink.fill();
  ink.fillStyle = '#613642';
  ink.textAlign = 'center';
  ink.textBaseline = 'middle';
  ink.font = '700 66px PinPop, sans-serif';
  ink.fillText('LEVEL 4', 256, 88);
  const plaque = new THREE.CanvasTexture(sign);
  plaque.colorSpace = THREE.SRGBColorSpace;
  box(booth, burgundy, 0, .67, .9, 1.38, .48, .08);
  attach(booth, new THREE.PlaneGeometry(1.38, .47), new THREE.MeshBasicMaterial({ map: plaque, transparent: true }), 0, .688, .946, false);

  // Alternating curved fabric panels with a real back, so the roof reads in profile.
  const edgeY = 2.68;
  const roofW = 2.03;
  const roofD = 1.13;
  const roofPoint = (u, a) => point(roofW * u * Math.cos(a), edgeY + 1.02 * (1 - u) ** 1.24, roofD * u * Math.sin(a));
  for (let strip = 0; strip < 16; strip++) {
    const vertices = [], indices = [];
    for (let row = 0; row <= 8; row++) {
      for (let col = 0; col <= 6; col++) {
        const a = (strip + col / 6) / 16 * Math.PI * 2;
        const p = roofPoint(Math.max(.006, row / 8), a);
        vertices.push(p.x, p.y, p.z);
        if (row && col) {
          const n = row * 7 + col;
          indices.push(n - 8, n - 7, n, n - 8, n, n - 1);
        }
      }
    }
    const geometry = new THREE.BufferGeometry();
    geometry.setAttribute('position', new THREE.Float32BufferAttribute(vertices, 3));
    geometry.setIndex(indices);
    geometry.computeVertexNormals();
    attach(booth, geometry, fabric[strip % fabric.length], 0, 0, 0);
  }
  const rimPoints = Array.from({ length: 65 }, (_, i) => roofPoint(1, i / 64 * Math.PI * 2));
  tube(booth, brass, rimPoints, .045, 64);
  attach(booth, new THREE.SphereGeometry(.086, 18, 12), brass, 0, 3.725, 0);
  const amber = new THREE.MeshBasicMaterial({ color: '#ffe6ad', toneMapped: false });
  const bulb = new THREE.SphereGeometry(.038, 12, 8);
  for (let i = 0; i <= 28; i++) {
    const angle = i / 28 * Math.PI * 1.14 - .08;
    const p = roofPoint(1, angle);
    attach(booth, bulb, amber, p.x, p.y - .054, p.z, false);
  }
  const lamp = new THREE.PointLight('#ffc068', 5.2, 3, 2);
  lamp.position.set(0, 2.64, .37);
  booth.add(lamp);

  function radial() {
    const panel = document.createElement('canvas');
    panel.width = panel.height = 128;
    const ctx = panel.getContext('2d');
    const fade = ctx.createRadialGradient(64, 64, 4, 64, 64, 62);
    fade.addColorStop(0, '#ffffff');
    fade.addColorStop(.45, '#ffffff99');
    fade.addColorStop(1, '#ffffff00');
    ctx.fillStyle = fade;
    ctx.fillRect(0, 0, 128, 128);
    return new THREE.CanvasTexture(panel);
  }
  const radialMap = radial();
  function contactShadow(parent, x, y, z, width, depth, opacity) {
    const shade = attach(parent, new THREE.PlaneGeometry(width, depth), new THREE.MeshBasicMaterial({
      map: radialMap, color: '#301325', opacity, transparent: true, depthWrite: false
    }), x, y, z, false);
    shade.rotation.x = -Math.PI / 2;
  }
  contactShadow(scene, .17, .008, .15, 5.3, 3.1, .81);

  const pinProfile = [[.15,0],[.185,.04],[.23,.14],[.265,.30],[.27,.45],[.245,.60],[.19,.75],[.13,.90],
    [.105,1.02],[.12,1.11],[.17,1.20],[.19,1.30],[.165,1.40],[.10,1.49],[.045,1.523],[0,1.53]];
  const pinGeometry = new THREE.LatheGeometry(pinProfile.map(([r, y]) => new THREE.Vector2(r, y)), 40);
  const uv = pinGeometry.getAttribute('uv');
  const positions = pinGeometry.getAttribute('position');
  for (let i = 0; i < uv.count; i++) uv.setXY(i, uv.getX(i), positions.getY(i) / 1.53);
  const pins = [2, 1, 0].map((color, index) => {
    const x = (index - 1) * .94;
    const z = index === 1 ? .32 : .18;
    contactShadow(booth, x + .035, 1.272, z - .035, .68, .48, .77);
    const material = new THREE.MeshPhysicalMaterial({ map: skins[color], roughness: .39, clearcoat: .32 });
    const pin = attach(booth, pinGeometry, material, x, 1.27, z);
    pin.scale.setScalar(index === 1 ? .70 : .72);
    pin.rotation.y = Math.PI + .14;
    return pin;
  });

  // Soft far stalls and a foreground rope move at different rates as the camera turns.
  for (const [x, z, color] of [[-3.75, -4.3, '#9d5574'], [3.55, -4.65, '#585780'], [0, -10, '#5f456e']]) {
    const farWood = new THREE.MeshBasicMaterial({ color: '#54334e' });
    box(scene, farWood, x, .66, z, 1.7, 1.32, 1.45, false);
    const top = new THREE.MeshBasicMaterial({ color });
    attach(scene, new THREE.ConeGeometry(1.43, .77, 12), top, x, 1.69, z, false);
    for (let i = 0; i < 6; i++) {
      const glow = new THREE.Sprite(new THREE.SpriteMaterial({ map: radialMap, color: '#ffad66', opacity: .44, depthWrite: false }));
      glow.position.set(x - .7 + .28 * i, 1.29, z + .78);
      glow.scale.setScalar(.30);
      scene.add(glow);
    }
  }

  const rope = tube(scene, ivory, [point(-3.5, 4.49, 1.52), point(-1.75, 4.26, 1.52), point(0, 4.17, 1.52), point(1.75, 4.26, 1.52), point(3.5, 4.49, 1.52)], .013);
  const flagGeometry = new THREE.BufferGeometry();
  flagGeometry.setAttribute('position', new THREE.Float32BufferAttribute([-.15,0,0, .15,0,0, .025,-.28,0], 3));
  flagGeometry.computeVertexNormals();
  const flags = Array.from({ length: 17 }, (_, index) => {
    const t = .04 + index * .0575;
    const p = rope.getPoint(t);
    const color = ['#e9819e', '#ffcf75', '#78c6c9'][index % 3];
    const flag = attach(scene, flagGeometry.clone(), matte(color, { side: THREE.DoubleSide }), p.x, p.y, p.z, false);
    flag.rotation.z = Math.atan2(rope.getTangent(t).y, rope.getTangent(t).x);
    return flag;
  });

  let orbit = Number(angle.value);
  let time = 0;
  let last = 0;
  let pulse = -1;
  let frame = 0;
  function paint() {
    const distance = Math.max(8.4, 4.47 / camera.aspect);
    const yaw = orbit * Math.PI / 180;
    camera.position.set(Math.sin(yaw) * distance, 4.35, Math.cos(yaw) * distance);
    camera.lookAt(0, 2.08, 0);
    for (const [index, flag] of flags.entries()) {
      const position = flag.geometry.getAttribute('position');
      const wave = Math.sin(time * 2.65 + index * .65);
      position.setXYZ(2, .025 + wave * .018, -.28 + wave ** 2 * .025, wave * .091);
      position.needsUpdate = true;
    }
    for (const [index, pin] of pins.entries()) {
      const beat = pulse - index * .12;
      const settle = beat > 0 && beat < .7 ? Math.sin(beat * 12) * Math.exp(-beat * 4) : 0;
      pin.rotation.z = Math.sin(time * 1.8 + index * .76) * .032 + settle * .22;
      pin.rotation.x = settle * -.12;
    }
    renderer.render(scene, camera);
  }
  function animate(now) {
    frame = 0;
    const delta = last ? Math.min(.05, (now - last) / 1000) : 0;
    last = now;
    if (moving) time += delta;
    if (pulse >= 0) pulse = pulse < 1 ? pulse + delta : -1;
    paint();
    if (moving || pulse >= 0) requestPaint();
    else last = 0;
  }
  function requestPaint() {
    if (!frame) frame = requestAnimationFrame(animate);
  }
  const resize = new ResizeObserver(() => {
    const { clientWidth: width, clientHeight: height } = canvas;
    if (!width || !height) return;
    renderer.setSize(width, height, false);
    camera.aspect = width / height;
    camera.updateProjectionMatrix();
    requestPaint();
  });
  resize.observe(canvas);
  angle.addEventListener('input', () => {
    orbit = Number(angle.value);
    degrees.value = (orbit > 0 ? '+' : '') + orbit + '°';
    requestPaint();
  });
  motionButton.addEventListener('click', () => {
    moving = !moving;
    updateControls();
    requestPaint();
  });
  play.addEventListener('click', () => {
    pulse = 0;
    requestPaint();
  });
  status.hidden = true;
  document.documentElement.dataset.ready = 'true';
  if (embedded) window.parent.postMessage('pinpop-home-ready', '*');
}

makeMenu().catch(error => {
  status.textContent = '3D sahne açılamadı. WebGL destekli bir tarayıcıda tekrar aç.';
  if (embedded) window.parent.postMessage('pinpop-home-unavailable', '*');
  console.error(error);
});
