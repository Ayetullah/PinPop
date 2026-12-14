const canvas = document.querySelector('#scene');
const ctx = canvas.getContext('2d');
const reference = document.querySelector('#reference');
const concept = document.querySelector('#concept');
const original = document.querySelector('#original');
const status = document.querySelector('#effect-status');
const resources = '../../Assets/Resources/';
const width = 390;
const height = 844;
const tint = ['#ff8297', '#69dbe2', '#b2a0ff', '#ffd37a'];
const palettes = {
  wood: { ground: ['#b7c18c', '#8d9e62', '#a6ad72'], wood: ['#f9dba5', '#e5b97e', '#c89057'], edge: '#543f53', grass: '#e3d28c', shade: '#293524', decor: false },
  day: { ground: ['#dee2a9', '#9fb769', '#8da357'], wood: ['#ffdf9f', '#ebbf83', '#d29c60'], edge: '#52604c', grass: '#f1de9b', shade: '#2f452b', decor: true },
  night: { ground: ['#58446a', '#373855', '#41465f'], wood: ['#f6c88e', '#ce9569', '#a96855'], edge: '#332640', grass: '#d3a3ac', shade: '#1d1935', decor: true }
};
const pinArt = Array.from({length: 4}, (_, i) => load('PinIcons/pin-' + i + '.png'));
const ballArt = Array.from({length: 4}, (_, i) => load('Prepared/Balls/icon-0-' + i + '.png'));
const coin = load('CarnivalUI/coin.png');
const scenePhoto = new Image();
scenePhoto.src = '../LevelTransitions/carnival-lane.jpg';
const edgeArt = document.createElement('canvas');
edgeArt.width = 390;
edgeArt.height = 156;
scenePhoto.addEventListener('load', () => {
  const edge = edgeArt.getContext('2d');
  edge.beginPath();
  edge.rect(0, 0, 88, 156);
  edge.rect(302, 0, 88, 156);
  edge.clip();
  edge.drawImage(scenePhoto, 0, 0, 810, 560, 0, 0, 390, 246);
  edge.globalCompositeOperation = 'destination-in';
  const fade = edge.createLinearGradient(0, 0, 0, 156);
  fade.addColorStop(0, '#fff');
  fade.addColorStop(1, '#ffffff00');
  edge.fillStyle = fade;
  edge.fillRect(0, 0, 390, 156);
  const sides = edge.createLinearGradient(0, 0, 390, 0);
  [0, .12, .225, .775, .88, 1].forEach((stop, i) => {
    sides.addColorStop(stop, i === 2 || i === 3 ? '#ffffff00' : '#fff');
  });
  edge.fillStyle = sides;
  edge.fillRect(0, 0, 390, 156);
});
const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');
const pins = [];
for (let group = 0; group < 4; group++) {
  for (let row = 0; row < 4; row++) {
    for (let column = 0; column < 2; column++) {
      pins.push({
        x: 93 + group * 62 + (column - .5) * (19 + row) + (group - 1.5) * row * 1.1,
        y: 320 + row * 19,
        color: row === 0 ? (group + column + 1) % 4 : group,
        group, row, column
      });
    }
  }
}
const debris = Array.from({length: 26}, (_, i) => ({
  dx: Math.cos(i * 2.399), dy: Math.sin(i * 2.399), size: 1.3 + i % 4 * .65, length: 15 + i * 2 % 44
}));
const grass = Array.from({length: 145}, (_, i) => ({
  x: (i * 97.31) % width, y: 211 + (i * 41.73) % 633, size: 1 + (i * 19 % 11) * .25
}));
const lane = new Path2D('M 63 289 Q 64 275 77 275 H 313 Q 326 275 327 289 L 361 633 Q 363 651 348 651 H 42 Q 27 651 29 633 Z');
let theme = 'wood';
let shot = null;
let previewing = true;
let frame = 0;
let started = performance.now();

function load(path) {
  const img = new Image();
  img.src = resources + path;
  return img;
}
function art(img, x, y, w, h) {
  if (img.complete && img.naturalWidth) ctx.drawImage(img, x, y, w, h);
}
function clamp(t) { return Math.max(0, Math.min(1, t)); }
function smooth(t) { t = clamp(t); return t * t * (3 - 2 * t); }
function mix(a, b, t) { return a + (b - a) * t; }
function rounded(x, y, w, h, r, fill, stroke) {
  ctx.beginPath();
  ctx.roundRect(x, y, w, h, r);
  ctx.fillStyle = fill;
  ctx.fill();
  if (stroke) { ctx.strokeStyle = stroke; ctx.lineWidth = 1; ctx.stroke(); }
}
function ellipse(x, y, rx, ry, color) {
  ctx.beginPath();
  ctx.ellipse(x, y, rx, ry, 0, 0, Math.PI * 2);
  ctx.fillStyle = color;
  ctx.fill();
}
function polygon(points, fill) {
  ctx.beginPath();
  points.forEach(([x, y], i) => i ? ctx.lineTo(x, y) : ctx.moveTo(x, y));
  ctx.closePath();
  ctx.fillStyle = fill;
  ctx.fill();
}
function line(x, y, endX, endY, color, thickness) {
  ctx.beginPath();
  ctx.moveTo(x, y);
  ctx.lineTo(endX, endY);
  ctx.strokeStyle = color;
  ctx.lineWidth = thickness;
  ctx.stroke();
}
function label(value, x, y, size, color, align = 'center') {
  ctx.font = '700 ' + size + 'px PinPop, system-ui';
  ctx.textAlign = align;
  ctx.textBaseline = 'middle';
  ctx.fillStyle = color;
  ctx.fillText(value, x, y);
}
function glow(x, y, radius, color) {
  const gradient = ctx.createRadialGradient(x, y, 0, x, y, radius);
  gradient.addColorStop(0, color);
  gradient.addColorStop(1, 'transparent');
  ctx.fillStyle = gradient;
  ctx.fillRect(x - radius, y - radius, radius * 2, radius * 2);
}
function scenery(palette, time) {
  const ground = ctx.createLinearGradient(15, 0, 370, height);
  palette.ground.forEach((color, i) => ground.addColorStop(i * .5, color));
  ctx.fillStyle = ground;
  ctx.fillRect(0, 0, width, height);
  const night = theme === 'night';
  glow(16, 250, 370, night ? '#ae729255' : '#fff1aa4d');
  if (palette.decor) {
    ctx.globalAlpha = night ? .47 : .36;
    ctx.drawImage(edgeArt, 0, 0);
    ctx.globalAlpha = 1;
    const left = 104;
    const ropeY = x => 22 + 6 * (1 - Math.pow((x - 195) / 100, 2));
    for (let i = 0; i < 8; i++) {
      const x = left + i * 24;
      const y = ropeY(x);
      const rightY = ropeY(x + 14);
      polygon([[x, y], [x + 14, rightY], [x + 6 + Math.sin(time * 3 + i * .6) * 2, y + 11]], tint[i % 4] + 'd0');
    }
    for (let x = left; x < 290; x += 5) line(x, ropeY(x), x + 5, ropeY(x + 5), '#f8d6a1', 1);
    if (night) {
      for (const x of [8, 25, 44, 348, 366, 383]) {
        const y = 19 + Math.abs(x - 195) * .12;
        glow(x, y, 22, '#ffd39775');
        ellipse(x, y, 2.6, 2.6, '#ffe6ae');
      }
    }
  }
  ctx.globalAlpha = .39;
  for (const tuft of grass) {
    line(tuft.x, tuft.y, tuft.x - 1, tuft.y - tuft.size, palette.shade, .65);
    if (tuft.size > 2.6) line(tuft.x, tuft.y, tuft.x + 1.4, tuft.y - tuft.size * .7, palette.grass, .7);
  }
  ctx.globalAlpha = 1;
}
function table(palette) {
  ctx.save();
  ctx.translate(theme === 'night' ? 4 : 9, 10);
  ctx.shadowColor = palette.shade + 'ae';
  ctx.shadowBlur = 13;
  ctx.fillStyle = palette.shade + '88';
  ctx.fill(lane);
  ctx.restore();
  ctx.save();
  ctx.translate(0, 8);
  ctx.fillStyle = palette.edge;
  ctx.fill(lane);
  ctx.restore();
  const surface = ctx.createLinearGradient(26, 287, 364, 655);
  palette.wood.forEach((color, i) => surface.addColorStop(i * .5, color));
  ctx.fillStyle = surface;
  ctx.fill(lane);
  ctx.save();
  ctx.clip(lane);
  for (let i = 0; i < 92; i++) {
    const u = i / 92;
    const dark = i % 7 === 0;
    line(mix(64, 327, u), 275, mix(28, 362, u), 651, dark ? '#69432621' : '#87522912', dark ? .8 : .38);
  }
  glow(96, 340, 270, theme === 'night' ? '#fff0b665' : '#fff0bc55');
  line(65, 286, 35, 626, '#87583875', 1.6);
  line(325, 286, 355, 626, '#87583875', 1.6);
  ctx.restore();
  ctx.strokeStyle = theme === 'night' ? '#ffd79a' : '#ffe7ad';
  ctx.lineWidth = 1.6;
  ctx.stroke(lane);
}
function pin(pin, t) {
  const knocked = shot?.type === 'match' && pin.group === 0 && pin.row >= 2;
  const fall = knocked ? smooth((t - .62 - (3 - pin.row) * .09) / .43) : 0;
  const x = pin.x + fall * (pin.column ? 21 : -19);
  const y = pin.y - fall * 11;
  const scale = 24 + pin.row * 1.7;
  ctx.save();
  ctx.globalAlpha = 1 - fall * .92;
  ellipse(x + 8, y - 1, 11, 3.1, '#6b482b63');
  ctx.translate(x, y);
  ctx.rotate(fall * (pin.column ? 1.45 : -1.55));
  art(pinArt[pin.color], -scale / 2, -scale * 1.28, scale, scale * 1.33);
  ctx.restore();
}
function ball(x, y, angle) {
  ellipse(x + 5, y + 9, 15, 5, '#563b4063');
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(angle);
  art(ballArt[0], -15.5, -15.5, 31, 31);
  ctx.restore();
}
function spark(x, y, age, color, count, dust = false) {
  if (age < 0 || age > 1) return;
  ctx.save();
  ctx.globalAlpha = (1 - age) * (dust ? .65 : .95);
  if (!dust) {
    ctx.beginPath();
    ctx.ellipse(x, y, 5 + age * 35, 3 + age * 14, 0, 0, Math.PI * 2);
    ctx.strokeStyle = color;
    ctx.lineWidth = 2.4 * (1 - age);
    ctx.stroke();
  }
  for (const item of debris.slice(0, count)) {
    const size = item.size * (dust ? 1.5 + age : 1 - age * .4);
    ellipse(x + item.dx * item.length * age, y + item.dy * item.length * age * .48, size, size * .75, color);
  }
  ctx.restore();
}
function shotFrame(seconds, palette) {
  if (!shot) { ball(195, 622, 0); return; }
  const t = clamp(seconds / shot.duration);
  const roll = clamp(t / .40);
  const aftermath = clamp((t - .40) / .60);
  if (shot.type === 'match') {
    ball(mix(195, 99, roll) - aftermath * 14, mix(622, 385, roll) - aftermath * 34, t * 16);
    spark(97, 378, (t - .40) * 2.1, '#ff8fa7', 24);
    return;
  }
  if (shot.type === 'bounce') {
    ball(mix(195, 278, roll) + smooth(aftermath) * 66, mix(622, 382, roll) + smooth(aftermath) * 140, t * 15);
    spark(282, 377, (t - .40) * 2.9, '#fff4df', 9);
    return;
  }
  const travel = 1 - Math.pow(1 - t, 2.55);
  const x = 195 + travel * 179;
  const y = 622 - travel * 85;
  for (let i = 0; i < 6; i++) {
    const entry = .40 + i * .047;
    const previous = 1 - Math.pow(1 - entry, 2.55);
    spark(195 + previous * 179, 629 - previous * 85, (t - entry) / .42, palette.grass, 10, true);
  }
  ball(x, y, travel * 13);
}
function hud() {
  art(coin, 17, 59, 29, 29);
  label('164', 48, 75, 17, '#fff5dd', 'left');
  label('LEVEL 4', 195, 66, 18, '#fff5dd');
  ctx.save();
  ctx.translate(353, 74);
  const cog = Array.from({length: 32}, (_, i) => {
    const radius = i % 4 === 0 || i % 4 === 3 ? 16 : 13;
    return [Math.cos(i * Math.PI / 16) * radius, Math.sin(i * Math.PI / 16) * radius];
  });
  polygon(cog, '#fff0d3');
  ellipse(0, 0, 6.5, 6.5, palettes[theme].ground[1]);
  ctx.restore();
  rounded(135, 96, 120, 35, 12, '#35283f');
  label('MOVES', 169, 114, 11, '#fff1d5');
  label('24', 221, 114, 13, '#fff1d5');
  rounded(15, 118, 30, 30, 9, '#f7e4b9');
  label('✦', 30, 133, 18, '#523b55');
  rounded(64, 165, 262, 48, 7, '#503d52', '#997783');
  for (let i = 0; i < 10; i++) {
    rounded(69 + i * 25.3, 170, 22, 38, 5, '#30273f', '#79546c');
    ellipse(80 + i * 25.3, 189, 1.25, .65, '#836e85');
  }
  rounded(103, 740, 184, 65, 15, '#fff1d2', '#e3cb99');
  for (let i = 0; i < 3; i++) {
    const x = 137 + i * 57;
    if (i === 0) ellipse(x, 764, 18.5, 18.5, '#dbb66c');
    art(ballArt[i + 1], x - 16, 748, 32, 32);
    label(String(i + 1), x, 791, 12, '#4e3958');
  }
  ellipse(152, 748, 10.2, 10.2, '#624276');
  label('⇄', 152, 748, 13, '#fff3dc');
}
function draw(now) {
  if (!previewing) { frame = 0; return; }
  const palette = palettes[theme];
  const elapsed = shot ? Math.max(0, (now - shot.start) / 1000) : 0;
  const animationTime = reducedMotion.matches ? 0 : (now - started) / 1000;
  ctx.setTransform(2, 0, 0, 2, 0, 0);
  scenery(palette, animationTime);
  table(palette);
  const fallTime = shot?.type === 'match' ? Math.max(0, elapsed - shot.duration * .40 + .62) : 0;
  for (const item of pins) pin(item, fallTime);
  shotFrame(elapsed, palette);
  hud();
  if (shot && elapsed > shot.duration + .24) {
    status.textContent = shot.message;
    shot = null;
  }
  frame = requestAnimationFrame(draw);
}
function showPreview(value) {
  previewing = value;
  canvas.hidden = !value;
  reference.hidden = value;
  concept.setAttribute('aria-pressed', String(value));
  original.setAttribute('aria-pressed', String(!value));
  if (!value) { cancelAnimationFrame(frame); frame = 0; }
  if (value && !frame) frame = requestAnimationFrame(draw);
}
document.querySelectorAll('[name="theme"]').forEach(input => input.addEventListener('change', () => {
  theme = input.value;
  shot = null;
  showPreview(true);
}));
document.querySelectorAll('[data-shot]').forEach(button => button.addEventListener('click', () => {
  const type = button.dataset.shot;
  status.textContent = '';
  shot = {
    type,
    start: performance.now(),
    duration: type === 'grass' ? 2.15 : 1.55,
    message: button.textContent + ' animasyonu tamamlandı.'
  };
  showPreview(true);
  if (matchMedia('(max-width: 690px)').matches)
    canvas.closest('.screen').scrollIntoView({block: 'center', behavior: 'instant'});
}));
concept.addEventListener('click', () => showPreview(true));
original.addEventListener('click', () => { shot = null; showPreview(false); });
showPreview(true);
