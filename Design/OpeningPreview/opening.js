'use strict';

const motion = matchMedia('(prefers-reduced-motion: reduce)');
const splash = document.querySelector('.splash');
const backdrop = splash.querySelector('.backdrop');
const halo = splash.querySelector('.halo');
const beam = splash.querySelector('.beam');
const trace = splash.querySelector('.orbit-trace');
const ball = splash.querySelector('.orbit-ball');
const curtains = [...splash.querySelectorAll('.curtain')];
const stars = [...splash.querySelectorAll('.stars i')];
const home = document.querySelector('#home');
const play = document.querySelector('#play');
const restart = document.querySelector('#restart');
const seek = document.querySelector('#timeline');
const elapsed = document.querySelector('#elapsed');
const status = document.querySelector('#status');
const choices = [...document.querySelectorAll('.choice')];
const durations = { light: 1300, spiral: 1550, curtain: 1650 };
const seconds = new Intl.NumberFormat('tr', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

const clamp = value => Math.max(0, Math.min(1, value));
const range = (value, start, end) => clamp((value - start) / (end - start));
const ease = t => t * t * (3 - 2 * t);
const mix = (start, end, t) => start + (end - start) * t;
const format = ms => seconds.format(ms / 1000);
let mode = splash.dataset.mode;
let time = 0;
let frame = 0;
let ready = false;
let activated = false;
let requested = false;

function draw(ms) {
  const duration = durations[mode];
  time = Math.max(0, Math.min(duration, ms));
  const t = time / duration;
  seek.value = Math.round(time);
  elapsed.value = `${format(time)} / ${format(duration)} sn`;

  const moveStart = mode === 'spiral' ? .58 : mode === 'curtain' ? .35 : .44;
  const rise = ease(range(t, moveStart, .85));
  const reveal = ease(range(t, .56, .94));
  splash.dataset.phase = t === 1 ? 'home' : 'opening';
  splash.style.setProperty('--logo-top', `${mix(37, 12, rise)}%`);
  splash.style.setProperty('--logo-scale', mix(.94, 1, ease(range(t, .03, .32))));
  splash.style.setProperty('--logo-alpha', mix(.12, 1, ease(range(t, 0, .22))));
  backdrop.style.opacity = 1 - reveal;

  for (const [index, star] of stars.entries()) {
    const glow = ease(range(t, .15 + index * .035, .32 + index * .035));
    star.style.opacity = glow;
    star.style.transform = `scale(${mix(.55, 1, glow)})`;
  }
  halo.style.opacity = .52 + Math.sin(Math.PI * range(t, 0, .72)) * .45;

  if (mode === 'light') {
    const sweep = ease(range(t, .03, .59));
    beam.style.transform = `translateX(${mix(-66, 61, sweep)}%)`;
    beam.style.opacity = Math.sin(Math.PI * sweep) * .9;
  }
  if (mode === 'spiral') {
    const turn = range(t, .08, .63);
    const angle = Math.PI * (1.02 - 1.30 * turn);
    const radius = mix(35, 26, ease(turn));
    const x = 50 + Math.cos(angle) * radius;
    const y = 54 + Math.sin(angle) * mix(9.5, 6, turn);
    const fade = ease(range(t, .08, .20)) * (1 - ease(range(t, .48, .65)));
    ball.style.left = `${x}%`;
    ball.style.top = `${y}%`;
    ball.style.opacity = fade;
    ball.style.transform = `translate(-50%,-50%) scale(${mix(.75, 1.05, turn)}) rotate(${turn * 310}deg)`;
    trace.style.opacity = fade * .58;
  }
  if (mode === 'curtain') {
    const open = ease(range(t, .38, .88));
    curtains[0].style.transform = `translateX(${-103 * open}%)`;
    curtains[1].style.transform = `translateX(${103 * open}%)`;
  }
}

function stop() {
  if (frame) cancelAnimationFrame(frame);
  frame = 0;
  requested = false;
  play.textContent = time >= durations[mode] ? 'Yeniden oynat' : 'Oynat';
}

function start(from) {
  stop();
  draw(from);
  if (!ready) {
    requested = true;
    status.textContent = '3D ana menü hazırlanıyor…';
    return;
  }
  const began = performance.now() - time;
  play.textContent = 'Duraklat';
  function tick(now) {
    draw(now - began);
    if (time < durations[mode]) frame = requestAnimationFrame(tick);
    else stop();
  }
  frame = requestAnimationFrame(tick);
}

function select(next) {
  mode = next;
  splash.dataset.mode = mode;
  seek.max = durations[mode];
  for (const choice of choices) choice.setAttribute('aria-pressed', String(choice.dataset.mode === mode));
  start(0);
}

for (const choice of choices) {
  choice.addEventListener('click', () => {
    activated = true;
    select(choice.dataset.mode);
  });
}
play.addEventListener('click', () => {
  activated = true;
  if (frame || requested) stop();
  else start(time >= durations[mode] ? 0 : time);
});
restart.addEventListener('click', () => {
  activated = true;
  start(0);
});
seek.addEventListener('input', () => {
  activated = true;
  draw(Number(seek.value));
  stop();
});

window.addEventListener('message', event => {
  if (event.source !== home.contentWindow) return;
  if (event.data === 'pinpop-home-unavailable') {
    stop();
    status.textContent = '3D menü açılamadı. Açılış animasyonunu yine oynatabilirsin.';
    ready = true;
    return;
  }
  if (event.data !== 'pinpop-home-ready') return;
  ready = true;
  status.textContent = '';
  document.documentElement.dataset.ready = 'true';
  if (requested || (!activated && !motion.matches)) start(time);
});
draw(0);
home.src = '../Home3D/index.html?embed=1';
