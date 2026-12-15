'use strict';

const demos = {
  yellow: { level: 3, title: 'BUMPER OBSTACLES', tip: 'Slide to a clear lane.', color: 3, trio: true, blockers: [.30,.70] },
  bumper: { level: 3, title: 'BUMPER OBSTACLES', tip: 'Slide sideways. Shoot around the bumpers.', blockers: [.5] },
  ice: { level: 5, title: 'ICY PIN', tip: 'Break the ice with a matching ball. Hit again.' },
  linked: { level: 7, title: 'LINKED TRIO', tip: 'Break the link with a matching ball. Hit again.', trio: true },
  gate: { level: 9, title: 'MOVING BARRIER', tip: 'Wait for a gap. Then shoot.' }
};
const sequences = {
  yellow: ['yellow'],
  'ice-gate': ['ice','gate'],
  'linked-ice': ['linked','ice'],
  all: ['yellow','ice','linked','gate']
};
const resources = '../../Assets/Resources/';

const get = id => document.getElementById(id);
const board = get('board');
const phone = document.querySelector('.phone');
const playfield = document.querySelector('.playfield');
const pins = [...document.querySelectorAll('.pin')];
const band = document.querySelector('.band');
const gate = document.querySelector('.gate');
const ball = get('ball');
const aim = get('aim');
const lessonScreen = get('lesson-screen');
const lessonActors = get('lesson-actors');
const lessonCopy = get('lesson-copy');
const roll = get('roll');
const left = get('left');
const right = get('right');
const scenarios = [...document.querySelectorAll('[data-demo]')];
const motion = matchMedia('(prefers-reduced-motion: reduce)');
const startY = .87, pinY = .25;
const clamp = (value,min,max) => Math.min(max,Math.max(min,value));

let demo = 'yellow';
let sequence = 'yellow';
let from = .5;
let turns = 12;
let phase = 0;
let running = null;
let pointer = null;
let lessonAnimations = [];
let playback = 0;
let gateTime = 0;
let gateFrame = 0;

function announce(text) { get('status').textContent = text; }

const lessons = {
  yellow: {
    ball: [[0,30,87],[.28,50,87],[.76,50,25],[1,52,21]],
    impact: .76
  },
  bumper: {
    ball: [[0,50,87],[.25,15,87],[.62,50,25],[1,50,25]],
    impact: .62
  },
  ice: {
    ball: [[0,50,87],[.29,50,25],[.38,50,31],[.43,50,87,0],[.54,50,87],[.79,50,25],[1,50,25]],
    release: .29,
    impact: .79
  },
  linked: {
    ball: [[0,50,87],[.29,50,25],[.38,50,31],[.43,50,87,0],[.54,50,87],[.79,50,25],[1,50,25]],
    release: .29,
    impact: .79
  },
  gate: {
    ball: [[0,50,87],[.47,50,87],[.75,50,25],[1,50,25]],
    impact: .75
  }
};

function finishLesson() {
  playback++;
  for (const animation of lessonAnimations) animation.cancel();
  lessonAnimations = [];
  lessonActors.replaceChildren();
  lessonCopy.replaceChildren();
  lessonScreen.hidden = true;
  playfield.hidden = false;
}

function setProps(container,kind) {
  const config = demos[kind];
  const color = config.color ?? 1;
  container.classList.toggle('twin-bumpers',config.blockers?.length === 2);
  const props = [...container.querySelectorAll('.pin')];
  props.forEach((pin,index) => {
    pin.hidden = index > 0 && !config.trio;
    pin.classList.remove('fallen');
    pin.classList.toggle('iced',index === 0 && kind === 'ice');
    pin.querySelector('img').src = resources+'PinIcons/pin-'+color+'.png';
  });
  container.querySelector('.ball img').src = resources+'Prepared/Balls/icon-0-'+color+'.png';
  container.querySelector('.band').hidden = kind !== 'linked';
  container.querySelector('.gate').hidden = kind !== 'gate';
  container.querySelectorAll('.bumper').forEach((bumper,index) => {
    bumper.hidden = config.blockers?.[index] == null;
  });
  return props;
}

function addCaption(title,tip) {
  const caption = document.createElement('div');
  caption.className = 'lesson-caption';
  const heading = document.createElement('h2');
  const body = document.createElement('p');
  heading.textContent = title;
  body.textContent = tip;
  caption.append(heading,body);
  return caption;
}

function createScene(kind) {
  const actors = document.createElement('div');
  actors.className = 'lesson-actors-scene';
  for (const item of board.children) {
    if (!item.matches('.deck,.aim')) {
      const prop = item.cloneNode(true);
      prop.removeAttribute('id');
      prop.querySelectorAll('[id]').forEach(element => element.removeAttribute('id'));
      actors.append(prop);
    }
  }
  const shownPins = setProps(actors,kind).filter(pin => !pin.hidden);
  actors.querySelector('.gate').style.transform = '';
  const spark = document.createElement('i');
  spark.className = 'lesson-impact';
  actors.append(spark);
  const config = demos[kind];
  const caption = addCaption(config.title,config.tip);
  const secondCaption = kind === 'yellow' ? addCaption('YELLOW UNLOCKED','Match yellow with yellow.') : null;
  if(secondCaption) secondCaption.style.opacity = '0';
  const copy = document.createElement('div');
  copy.className = 'lesson-caption-group';
  copy.append(caption);
  if(secondCaption)copy.append(secondCaption);
  return { actors, copy, shownPins, spark, caption, secondCaption };
}

function animate(element,frames,duration) {
  const animation = element.animate(frames,{duration,fill:'both'});
  lessonAnimations.push(animation);
  return animation;
}

async function waitFor(animation,id) {
  try { await animation.finished; }
  catch (error) { if (error.name !== 'AbortError') throw error; }
  return playback === id;
}

function playScene(scene,kind) {
  const {actors,shownPins,spark,caption,secondCaption} = scene;
  const lesson = lessons[kind];
  const duration = kind === 'yellow' ? 2900 : lesson.release ? 2350 : 2000;
  if(motion.matches){
    const [,x,y] = lesson.ball[0];
    const stillBall = actors.querySelector('.ball');
    stillBall.style.left = x+'%';
    stillBall.style.top = y+'%';
    if(secondCaption) {
      caption.querySelector('p').textContent = 'Slide to a clear lane. Match yellow with yellow.';
    }
    return animate(actors,[{opacity:1},{opacity:1}],1800);
  }

  animate(actors.querySelector('.ball'),lesson.ball.map(([offset,x,y,opacity=1]) => ({
    offset,left:x+'%',top:y+'%',opacity
  })),duration);

  if(secondCaption){
    animate(caption,[{offset:0,opacity:1},{offset:.33,opacity:1},{offset:.42,opacity:0},{offset:1,opacity:0}],duration);
    animate(secondCaption,[{offset:0,opacity:0},{offset:.33,opacity:0},{offset:.42,opacity:1},{offset:1,opacity:1}],duration);
  }

  if(kind === 'gate'){
    animate(actors.querySelector('.gate'),[
      {offset:0,transform:'translateX(0)'},
      {offset:.16,transform:'translateX(0)'},
      {offset:.46,transform:'translateX(-97%)'},
      {offset:1,transform:'translateX(-97%)'}
    ],duration);
  }

  if(lesson.release){
    const cover = kind === 'ice' ? shownPins[0].querySelector('i') : actors.querySelector('.band');
    animate(cover,[
      {offset:0,opacity:1},
      {offset:lesson.release,opacity:1},
      {offset:lesson.release+.13,opacity:0,transform:'scale(1.2)'},
      {offset:1,opacity:0}
    ],duration);
  }

  shownPins.forEach((pin,index) => {
    const offset = lesson.impact+index*.025;
    animate(pin,[
      {offset:0,transform:'translateX(-50%)'},
      {offset,transform:'translateX(-50%)'},
      {offset:offset+.13,transform:'translateX(-50%) rotate('+ (index === 1 ? -78 : 78) +'deg)',opacity:1},
      {offset:1,opacity:.92}
    ],duration);
  });

  const impacts = lesson.release ? [lesson.release,lesson.impact] : [lesson.impact];
  return animate(spark,impacts.flatMap(offset => [
    {offset:offset-.01,opacity:0,scale:.35},
    {offset,opacity:1,scale:.55},
    {offset:offset+.13,opacity:0,scale:1.6}
  ]),duration);
}

async function showLesson() {
  const id = ++playback;
  playfield.hidden = true;
  lessonScreen.hidden = false;
  let previous = null;
  for(const kind of sequences[sequence] ?? [sequence]){
    const scene = createScene(kind);
    lessonActors.append(scene.actors);
    lessonCopy.append(scene.copy);
    const wording = demos[kind];
    announce(wording.title + '. ' + wording.tip + (kind === 'yellow' ? ' Yellow unlocked. Match yellow with yellow.' : ''));

    if(previous){
      if(!motion.matches){
        for(const element of [previous.actors,previous.copy]) {
          animate(element,[{opacity:1},{opacity:0,translate:'0 -7px'}],220);
        }
        animate(scene.copy,[{opacity:0},{opacity:1}],220);
        const entrance=animate(scene.actors,[{opacity:0,translate:'0 7px'},{opacity:1,translate:'0 0'}],220);
        if(!await waitFor(entrance,id))return;
      }
      previous.actors.remove();
      previous.copy.remove();
    }else if(!motion.matches){
      const entrance=animate(lessonScreen,[{opacity:0},{opacity:1}],180);
      if(!await waitFor(entrance,id))return;
    }

    if(!await waitFor(playScene(scene,kind),id))return;
    previous = scene;
  }

  if(!motion.matches){
    playfield.hidden = false;
    const exit = animate(lessonScreen,[{opacity:1},{opacity:0}],260);
    if(!await waitFor(exit,id))return;
  }
  finishLesson();
}

function moveBall(x) {
  from = clamp(x,.12,.88);
  ball.style.left = from*100 + '%';
  ball.style.top = startY*100 + '%';
}

function syncControls() {
  const disabled = running !== null || phase === 2 || turns === 0;
  left.disabled = right.disabled = roll.disabled = disabled;
  get('moves').textContent = turns;
}

function animateGate() {
  cancelAnimationFrame(gateFrame);
  if (demo !== 'gate') return;
  let last = 0;
  function tick(now) {
    if (last && lessonScreen.hidden) gateTime += Math.min(50,now-last);
    last = now;
    gate.style.transform = `translateX(${(gateX(gateTime)-.5)/.3*100}%)`;
    gateFrame = requestAnimationFrame(tick);
  }
  gateFrame = requestAnimationFrame(tick);
}

function gateX(time) {
  if (motion.matches) return time%2400 < 1200 ? .5 : .23;
  return .50 - .30 * Math.sin(time/2400*2*Math.PI);
}

function reset() {
  const previous = running;
  running = null;
  previous?.cancel();
  finishLesson();
  pointer = null;
  aim.hidden = true;
  phase = 0;
  turns = 12;
  gateTime = 0;
  gate.style.transform = '';
  get('level').textContent = 'LEVEL '+demos[demo].level;
  setProps(board,demo);
  moveBall(demo === 'yellow' ? .30 : .5);
  syncControls();
  animateGate();
  showLesson();
}

function coords(event) {
  const bounds = board.getBoundingClientRect();
  return {
    x: clamp((event.clientX-bounds.left)/bounds.width,.07,.93),
    y: clamp((event.clientY-bounds.top)/bounds.height,0,1)
  };
}

function previewAim(x) {
  const w = board.clientWidth, h = board.clientHeight;
  const delta = (x-from)*w;
  const length = (startY-pinY)*h;
  aim.style.left = from*100+'%';
  aim.style.top = startY*100+'%';
  aim.style.height = Math.hypot(delta,length)+'px';
  aim.style.transform = `rotate(${Math.atan2(-delta,-length)}rad)`;
  aim.hidden = false;
}

function shoot(target) {
  if (roll.disabled || !lessonScreen.hidden) return;
  aim.hidden = true;
  turns--;
  const config = demos[demo];
  const impactY = config.blockers ? .62 : .47;
  const crossing = from +(target-from)*(startY-impactY)/(startY-pinY);
  const blocks = demo === 'gate' ? [gateX(gateTime+230)] : config.blockers ?? [];
  const clearance = blocks.length > 1 ? .106 : .175;
  const obstructed = blocks.some(barX => Math.abs(crossing-barX) < clearance);
  const hit = Math.abs(target-.5) < .17 && !obstructed;
  const endX = obstructed ? crossing : target;
  const endY = obstructed ? impactY+.04 : pinY;
  const keyframes = [
    {left:from*100+'%',top:startY*100+'%'},
    {left:endX*100+'%',top:endY*100+'%'}
  ];
  if (obstructed) keyframes.push({left:clamp(endX+.09,.12,.88)*100+'%',top:(endY+.15)*100+'%'});
  const shot = running = ball.animate(keyframes, {duration:motion.matches?20:obstructed?550:420,easing:'ease-out'});
  syncControls();
  shot.onfinish = () => {
    if (running !== shot) return;
    running = null;
    moveBall(from);
    if (!hit) {
      announce(obstructed?'Atış engele çarptı.':'Atış dubanın yanından geçti.');
    } else if (phase === 0 && (demo === 'ice' || demo === 'linked')) {
      phase = 1;
      pins[0].classList.remove('iced');
      band.hidden = true;
      announce(demo === 'ice'?'Buz kırıldı. Bir daha vur.':'Bağ koptu. Bir daha vur.');
    } else {
      phase = 2;
      for (const pin of pins) pin.classList.add('fallen');
      announce('Dubalar devrildi.');
    }
    syncControls();
  };
}

board.addEventListener('pointerdown',event => {
  if (!lessonScreen.hidden || roll.disabled || pointer || event.button !== 0) return;
  const point = coords(event);
  pointer = {id:event.pointerId,positioning:point.y>.74};
  board.setPointerCapture(event.pointerId);
  if (pointer.positioning) moveBall(point.x);
  else previewAim(point.x);
});
board.addEventListener('pointermove',event => {
  if (pointer?.id !== event.pointerId) return;
  const point = coords(event);
  if (pointer.positioning) moveBall(point.x);
  else previewAim(point.x);
});
board.addEventListener('pointerup',event => {
  if (pointer?.id !== event.pointerId) return;
  const {positioning} = pointer;
  pointer = null;
  if (!positioning) shoot(coords(event).x);
});
board.addEventListener('pointercancel',()=>{ pointer=null; aim.hidden=true; });

left.addEventListener('click',()=>moveBall(demo === 'yellow' ? .40 : .15));
right.addEventListener('click',()=>moveBall(demo === 'yellow' ? .60 : .85));
roll.addEventListener('click',()=>shoot(.5));
function replay() {
  reset();
  if (matchMedia('(max-width: 680px)').matches) phone.scrollIntoView({block:'center'});
}
get('reset').addEventListener('click',replay);

for (const option of scenarios) option.addEventListener('click',()=>{
  sequence = option.dataset.demo;
  demo = ({'ice-gate':'gate','linked-ice':'ice',all:'gate'})[sequence] ?? sequence;
  for (const item of scenarios) item.setAttribute('aria-pressed',String(item===option));
  replay();
});
phone.addEventListener('keydown',event=>{
  if (roll.disabled || !lessonScreen.hidden) return;
  if(event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
  event.preventDefault();
  (event.key === 'ArrowLeft' ? left : right).click();
});
reset();
