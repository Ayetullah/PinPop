'use strict';
const assets = '../../Assets/Resources/';
const art = assets + 'CarnivalUI/';
const startup = assets + 'StartupReference/';
const mapArt = assets + 'MapArt/Icons/';
const evidence = '../../Documentation/PolishAudit-20261130/';
const qs = (selector, root = document) => root.querySelector(selector);
const screen = qs('#screen');
const pinFiles = ['pink', 'cyan', 'purple'].map(c => startup + 'menu-pin-' + c + '.png');
const colors = [
  { name:'Pink', tint:'#e976a0', mark:'●' },
  { name:'Teal', tint:'#63c8c3', mark:'▲' },
  { name:'Purple', tint:'#b099e1', mark:'◆' }
];
const scenes = {
  opening:['Açılış ve geçiş','PinPop logosu tamamlanıyor','Duba ve top|Çarpışmadan sonra pembe duba I yuvasına, top kısa bir kavisle O yuvasına oturuyor.','Son dokunuş|Top yerine oturunca üç yıldız parlıyor. Logo kısa süre ekranda kalıyor.','01-launch.png'],
  home:['Ana menü','Oynamaya tek dokunuş','Play ve Map|Play güncel bölümü doğrudan açıyor. Map bölüm seçimine götürüyor.','Üst çubuk|Coin arka planı hafif. Ayarlar ikonu zeminsiz.','02-home.png'],
  game:['Atış ve animasyon','Topu çek ve bırak','Daha sakin nişan|Kısa noktalı çizgi ve ilk aynı renk hedefte kontur. Güç halkası topu sarıyor.','Sıralı efektler|Dubalar ayrı slotlara iner, üçlü öne çıkar ve birleşir. Ardından kuyruk efekti kendi alanında oynar.','aim.png'],
  help:['Nasıl oynanır','Üç kısa gösterim','Sade üst alan|Level ve coin eğitimde görünmüyor. Menüden veya oyun içinden aç.','Görsel adımlar|Çekme, aynı renkten üçlü ve Swap hareketli örneklerle gösteriliyor.','11-how-to.png'],
  map:['Harita','İki ayrı bölge','Ortak renk ve ışık|Lunapark çizimleri, menüyle aynı krem ve sıcak altın arayüz öğelerini taşıyor.','Ayrı görev|Map bölüm seçimi için var. Hazır bölüm, kilitler ve sandık aynı rotada.','08-map.png'],
  store:['Top mağazası','Fiyat görünür, karar net','Satın alma|Yeşil coin harcamayı temsil ediyor. İlerleme için turuncu kullanılıyor.','Yetersiz bakiye|Satın alma durur. Fiyat ve ne kadar coin gerektiği okunur kalır.','03-store.png'],
  helper:['Yardımcılar','Renk, simge ve isim','Yardımcı erişimi|Büyük simgeler, kısa adlar ve stok sayıları tahtanın altında.','Kullanım ve satın alma|Seçim alanı içeriğe göre kısalıyor. Satın alma ve kullanma aynı kartta ayrı görünüyor.','helper-2-tr-390.png'],
  result:['Sonuç ekranları','Tek ekranla sonraki bölüm','Sade sonuç|Seviye bir kez gösteriliyor. Tekrar zaferinde +0 yerine kısa açıklama var.','Mekanik ilerlemesi|Linked Trio ilerlemesi sonuç içinde. Mekanik açıldığı anda İngilizce Continue gösteriliyor.','14-victory-iphone.png'],
  final:['Kampanya finali','Kupa ve açık ödül','Finali hissettir|Campaign Complete, kupa ve benzersiz kapanış.','Sandık ödülü|Coin ve 1 Extra Moves booster ayrı satırlar. Back to Map final düğümüne götürüyor.','final-result.png']
};
let active = 'opening', detail = '', previous = 'home', helpPage = 0, region = 1, compare = false;
let coins = 34, equipped = 'Classic', owned = new Set(['Classic']), high = 1, selected = -1;
let settings = {Sound:true, Music:false, Vibration:true};
let game, epoch = 0, transitionTimer, aim = null, helper = 0;
const motion = matchMedia('(prefers-reduced-motion: reduce)');
const intro = {impact:600, ballLift:800, pinLand:1300, ballLand:1500, duration:1900};
const introDuration = () => motion.matches ? 220 : intro.duration;
const sleep = (ms) => new Promise(resolve => setTimeout(resolve, motion.matches ? Math.min(ms, 35) : ms));
const logo = () => '<div class="logo" aria-label="PinPop"><img src="'+startup+'logo-p.png" alt=""><img class="logo-pin" src="'+pinFiles[0]+'" alt=""><img src="'+startup+'logo-npop.png" alt=""></div>';
const branding = () => '<div class="title">'+logo()+'<p>BOWLING FESTIVAL</p><div class="sparkles" aria-hidden="true">✦ ✦ ✦</div></div>';
const introBranding = () => '<div class="title"><div class="logo intro-logo" aria-label="PinPop">'
  +'<img class="intro-letter-p" src="'+startup+'logo-p.png" alt=""><span class="intro-i-slot"></span>'
  +'<span class="intro-letter-n"><img src="'+startup+'logo-npop.png" alt=""></span>'
  +'<img class="intro-letter-p" src="'+startup+'logo-p.png" alt=""><span class="intro-o-slot"></span>'
  +'<img class="intro-letter-p" src="'+startup+'logo-p.png" alt=""></div>'
  +'<p>BOWLING FESTIVAL</p><div class="sparkles" aria-hidden="true">✦ ✦ ✦</div></div>';
const flags = () => '<div class="bunting" aria-hidden="true">'+Array.from({length:11},(_,i)=>'<i style="--flag:'+['#dd7a9c','#efc381','#78c3bc'][i%3]+'"></i>').join('')+'</div>';
const coin = () => '<img class="pay-icon" src="'+art+'coin.png" alt="">';
const btn = (label, action, style='primary', attrs='') => '<button class="btn '+style+'" data-do="'+action+'" '+attrs+'>'+label+'</button>';
const ball = (color, extra='', style='', showMark=true) => '<span class="ball '+extra+'" style="--ball:'+colors[color].tint+';'+style+'" aria-label="'+colors[color].name+'">'+(showMark?'<b>'+colors[color].mark+'</b>':'')+'</span>';
const printWallet = () => '<span class="wallet"><img src="'+art+'coin.png" alt="Coins">'+coins+'</span>';
const close = (action='back') => '<button class="close" data-do="'+action+'" aria-label="Close">×</button>';
const head = (label='') => '<header class="hdr">'+printWallet()+(label?'<strong>'+label+'</strong>':'')+'<button class="icon" data-do="settings" aria-label="Settings">⚙</button></header>';
const sheet = (title, html, opts={}) => '<article class="sheet '+(opts.crest===false?'':'has-crest')+'">'+(opts.crest===false?'':'<img class="crest" src="'+art+'bowling-emblem.png" alt="">')+(opts.close===false?'':close(opts.close||'back'))+(opts.chip?'<span class="chip">'+opts.chip+'</span>':'')+'<h2>'+title+'</h2>'+html+'</article>';
const toast = (text) => { const t=qs('.toast'); if(t) t.textContent=text; };
function resetGame(level=high, preset='') {
  game={level,moves:level===1?6:9,pins:[],queue:[0,1,2,0,1,2],tray:[],swaps:3,x:50,stock:[3,2,2,2],style:equipped,merging:[],broken:-1,busy:false,scanned:0,rainbow:false,pocket:null,preset};
  for(let color=0;color<3;color++) for(let i=0;i<3;i++) {
    game.pins.push({id:color*3+i,color,x:24+color*26+[-5,5,0][i],y:28-(i===2?12:0),gone:false});
  }
  if(preset==='near-full'){game.tray=[0,1,2,0,1,2,0,1,2];game.queue=[2,0,1,2];}
}
function nav(scene, arg='') {
  epoch++;
  aim=null;
  clearTimeout(transitionTimer);
  const change=active!==scene;
  if(scene==='helper' && arg!=='') helper=Number(arg);
  if(scene==='result' || scene==='opening') detail=arg;
  if(change) compare=false;
  if(scene!=='game' && game)game.busy=false;
  active=scene;
  render();
}
function goLevel(level, preset='') {
  resetGame(level,preset);
  nav('opening','transition');
  const token=epoch;
  transitionTimer=setTimeout(()=>{if(token===epoch)nav('game');},introDuration());
}
function renderOpening() {
  const pins = [1,0,2].map((color,i) =>
    '<img class="intro-pin intro-pin-'+i+'" src="'+pinFiles[color]+'" alt="">'
  ).join('');
  return '<div class="view transition" style="--intro-duration:'+introDuration()+'ms">'+introBranding()+flags()
    +'<div class="roll-stage" aria-hidden="true">'
    +'<img class="intro-table" src="'+startup+'transition-table.png" alt="">'+pins
    +'<img class="roll" src="'+startup+'transition-ball.png" alt=""><span class="impact-flash">✦</span></div>'
    +'<div class="loader">'+(detail==='transition'?'READY TO ROLL':'BOWLING FESTIVAL')
    +'<div class="meter"><b></b></div></div></div>';
}
function playBowlingIntro() {
  const view = qs('.transition',screen);
  if (!view) return;
  const stage = qs('.roll-stage',view);
  const ball = qs('.roll',view);
  const pink = qs('.intro-pin-1',view);
  const effect = qs('.impact-flash',view);
  const box = view.getBoundingClientRect();
  const lane = stage.getBoundingClientRect();
  const pinBox = pink.getBoundingClientRect();
  const socket = element => {
    const r = element.getBoundingClientRect();
    return [r.left+r.width/2-box.left,r.top+r.height/2-box.top,r.width,r.height];
  };
  const onLane = (x,y) => [lane.left-box.left+lane.width*x,lane.top-box.top+lane.height*y];
  const pinStart = socket(pink), pinEnd = socket(qs('.intro-i-slot',view));
  // Give the transparent edges of the pin sprite room beyond the letter spacing.
  pinEnd[2] = pinEnd[3]*.75;
  const ballEnd = socket(qs('.intro-o-slot',view));
  const ballWidth = lane.width*.16;
  const pose = ([x,y,w,h],turn=0) => ({
    left:(x/box.width*100)+'%',top:(y/box.height*100)+'%',
    width:(w/box.width*100)+'%',height:(h/box.height*100)+'%',
    transform:'translate(-50%,-50%) rotate('+turn+'deg)'
  });
  const move = (item,frames,duration) => {
    item.className='intro-flight';
    view.append(item);
    item.animate(motion.matches?[frames.at(-1)]:frames,{
      duration:motion.matches?0:duration,fill:'both'
    });
  };
  const rolling = (x,y,scale) => [...onLane(x,y),ballWidth*scale,ballWidth*scale];
  const contact = rolling(.49,.61,.80);
  const lift = rolling(.57,.57,.82);
  const ballArc = Array.from({length:13},(_,i)=>{
    const progress=i/12, t=1-(1-progress)**1.4, s=1-t;
    const curve=(axis,a,b)=>s**3*lift[axis]+3*s*s*t*a+3*s*t*t*b+t**3*ballEnd[axis];
    const x=curve(0,lift[0]+box.width*.34,ballEnd[0]+box.width*.18);
    const y=curve(1,lift[1]-box.height*.11,ballEnd[1]+box.height*.13);
    const w=lift[2]+(ballEnd[2]-lift[2])*t;
    return {...pose([x,y,w,w],365+355*t),offset:(intro.ballLift+(intro.ballLand-intro.ballLift)*progress)/intro.ballLand};
  });

  move(pink,[
    {...pose(pinStart),offset:0},
    {...pose(pinStart),offset:intro.impact/intro.pinLand,easing:'ease-out'},
    {...pose([pinStart[0]-box.width*.045,pinStart[1]-pinBox.height*.12,...pinStart.slice(2)],-34),offset:.58,easing:'ease-out'},
    {...pose([pinEnd[0]-box.width*.10,pinEnd[1]+box.height*.10,...pinEnd.slice(2)],-18),offset:.85,easing:'ease-out'},
    {...pose(pinEnd),offset:1}
  ],intro.pinLand);
  move(ball,[
    {...pose(rolling(.14,.77,1.05),-40),offset:0,easing:'cubic-bezier(.48,.08,.77,.58)'},
    {...pose(contact,270),offset:intro.impact/intro.ballLand,easing:'ease-out'},
    ...ballArc
  ],intro.ballLand);
  if (motion.matches) return;

  effect.animate([
    {opacity:0,transform:'translate(-50%,-50%) scale(.35)'},
    {opacity:1,transform:'translate(-50%,-50%) scale(1.25)',offset:.25},
    {opacity:0,transform:'translate(-50%,-50%) scale(1.75)'}
  ],{delay:intro.impact,duration:300,easing:'ease-out'});

  for (const [i, direction] of [[0,-1],[2,1]]) {
    qs('.intro-pin-'+i,view).animate([
      {transform:'translateX(-50%) rotate(0deg)'},
      {transform:'translateX(-50%) rotate('+(direction*44)+'deg)',offset:.36},
      {transform:'translate('+(direction*70-50)+'%, 15%) rotate('+(direction*83)+'deg)',offset:.72},
      {transform:'translate('+(direction*92-50)+'%, 23%) rotate('+(direction*87)+'deg)'}
    ],{delay:intro.impact+(i===2?85:25),duration:490,fill:'forwards',easing:'ease-out'});
  }
  qs('.sparkles',view).animate([
    {filter:'brightness(1)',transform:'scale(1)'},
    {filter:'brightness(1.65) drop-shadow(0 0 5px #ffda94)',transform:'scale(1.12)',offset:.36},
    {filter:'brightness(1)',transform:'scale(1)'}
  ],{delay:intro.ballLand,duration:320,easing:'ease-out'});
}
function renderHome() {
  return '<div class="view home">'+head()+branding()+flags()+'<div class="stand"><div class="stand-back"></div><div class="stand-pins">'+pinFiles.map(file=>'<img src="'+file+'" alt="">').join('')+'</div><div class="shelf"></div><div class="stand-front"><span class="level-sign">LEVEL '+high+'</span></div><div class="roof"></div></div><div class="home-actions">'+btn('PLAY','play','primary go')+'<div class="duo">'+btn('STORE','store','dark-btn')+btn('MAP','map','dark-btn')+'</div></div></div>';
}
const toolInfo = [
  {name:'Color Picker', short:'Color', icon:'◉', cost:20, about:'Choose the next ball’s color. Your move count stays the same.'},
  {name:'Rainbow Roll', short:'Rainbow', icon:'🌈', cost:30, about:'Your next shot can move pins of any color.'},
  {name:'Tray Pocket', short:'Pocket', icon:'▣', cost:25, about:'Move one waiting pin out of the tray. Two matching pins complete its trio.'},
  {name:'Extra Moves', short:'+3 Moves', icon:'↻', cost:35, about:'Add three moves to the current level.'},
  {name:'Get Swaps', short:'Swap', icon:'⇄', cost:10, about:'Move the current ball to the end of the queue without using a move.'}
];
function renderGame() {
  const g=game;
  const tray = Array.from({length:10},(_,i)=>'<span class="slot '+(g.merging.includes(i)?'merge':'')+'" style="--shift:'+(g.merging[1]-i)*5+'px">'+(g.tray[i]===undefined?'':'<img src="'+pinFiles[g.tray[i]]+'" alt="'+colors[g.tray[i]].name+'">')+'</span>').join('');
  const status = g.pocket!==null ? 'POCKET '+colors[g.pocket].name.toUpperCase() : g.tray.length+'/10';
  const queue = g.queue.slice(1,4).map((c,i)=>ball(c, g.broken===c?'scatter':i===0?'new':'')).join('');
  const pins = g.pins.filter(p=>!p.gone).map(p=>'<img class="pin" data-pin="'+p.id+'" style="left:'+p.x+'%;top:'+p.y+'%;--target:'+colors[p.color].tint+'" src="'+pinFiles[p.color]+'" alt="'+colors[p.color].name+' pin">').join('');
  const assist = toolInfo.slice(0,4).map((t,i)=>'<button class="tool" aria-label="'+t.name+'" data-do="helper-'+i+'" '+(g.busy?'disabled':'')+'><b>'+t.icon+'</b><span>'+t.short+'</span><i>'+g.stock[i]+'</i></button>').join('');
  const hint = g.preset==='bank'?'Try a bank shot. Pull away from a side rail.':g.tray.length>=8?'Match a trio or use Pocket before the tray fills.':'';
  return '<div class="view game">'+head('LEVEL '+g.level)+'<div class="moves">MOVES <b>'+g.moves+'</b></div><div class="tray-wrap"><div class="tray-label"><span>COLLECTION TRAY</span><span class="'+(g.tray.length>=8?'alert':'')+'">'+(g.tray.length>=8?'NEARLY FULL · ':'')+status+'</span></div><div class="tray '+(g.tray.length>=8?'hot':'')+'">'+tray+'</div></div><div class="toast" role="status">'+hint+'</div><div class="board" aria-label="Bowling table" tabindex="0"><div class="guide"></div>'+(g.preset==='bank'?'<div class="obstacle"></div>':'')+pins+'<svg class="aim-line" viewBox="0 0 100 100" preserveAspectRatio="none" aria-hidden="true"><line visibility="hidden"></line></svg><div class="ring" hidden></div>'+ball(g.queue[0]??0,'ready '+g.style.toLowerCase(),'left:'+g.x+'%;top:83%;',false)+'</div><div class="helpers">'+assist+'</div><div class="dock"><div><div class="dock-label">UP NEXT</div><div class="queue" aria-label="Upcoming balls">'+queue+'</div></div>'+btn('⇄ SWAP <small>'+(g.swaps||'+')+'</small>','swap','dark-btn',g.busy?'disabled':'')+'</div><div class="game-actions"><button data-do="help" '+(g.busy?'disabled':'')+'>How to play</button><button data-do="demo-shot" '+(g.busy?'disabled':'')+'>Try a shot ↗</button></div></div>';
}
const helpText=[
 ['PULL, RELEASE, ROLL','Drag back from the ball. Its power ring fills as you pull. Release to roll the other way.'],
 ['MATCH THREE','Only matching colors move. Three pins of one color join and leave the tray.'],
 ['PLAN YOUR QUEUE','Swap sends the active ball to the back. It uses a swap credit and keeps your moves.']
];
function renderHelp() {
  const show = helpPage===1?'<div class="mini-tray">'+[0,1,2].map(()=>'<img src="'+pinFiles[0]+'" alt="">').join('')+'</div>':helpPage===2?'<div class="mini-tray help-queue">'+colors.map((_,i)=>ball(i)).join('')+'</div><span class="help-swap">⇄ SWAP</span>':'<img class="help-pin hit" src="'+pinFiles[0]+'" alt="">'+ball(0,'help-ball');
  return '<div class="view overlay">'+sheet('HOW TO PLAY','<div class="help-step">'+(helpPage+1)+' / 3</div><div class="help-stage">'+show+'</div><h3>'+helpText[helpPage][0]+'</h3><p>'+helpText[helpPage][1]+'</p><div class="duo">'+btn('BACK','help-prev','quiet',helpPage===0?'disabled':'')+btn(helpPage===2?'DONE':'NEXT','help-next')+'</div>')+'</div>';
}
const layouts=[['Ticket Booth','3 colors · Trio','ticket'],['Balloon Street','3 colors · Trio','balloons'],['First Bumper','4 colors · Bank shots','bumper'],['Candy Stop','4 colors · Trio','candy'],['Icy Passage','5 colors · Ice','snowflake'],['Sky Ride','5 colors · Trio','wheel']];
function renderMap() {
  const list=region===2?[[38,'Last Lap','8 colors · Mixed','rings'],[39,'Final Lights','8 colors · Mixed','sparkler'],[40,"Champion’s Trophy",'8 colors · Gate','trophy']]:layouts.map((row,i)=>[i+1,...row]);
  const cards=list.map(([n,name,desc,icon])=>{
    const locked=n>high && !(n===40&&high===40);
    return '<button class="node '+(n===high?'current':'')+'" data-do="level-'+n+'" '+(locked?'disabled':'')+'><img src="'+mapArt+(locked?'lock':icon)+'.png" alt=""><span><strong>'+n+' · '+name+'</strong><small>'+desc+'</small></span></button>';
  });
  cards.splice(region===2?3:5,0,'<div class="node chest"><img src="'+mapArt+'chest.png" alt=""><span><strong>'+(high===40?'CHEST CLAIMED':'BONUS CHEST')+'</strong><small>'+(high===40?'Campaign reward collected':'Complete 5 levels')+'</small></span></div>');
  return '<div class="view map '+(region===2?'region2':'')+'"><div class="map-head">'+close('home')+'<h2>'+(region===2?'FERRIS WHEEL':'CARNIVAL GATE')+'</h2><p>'+(high===40?'All levels complete':'Pick a level along the festival route')+'</p><div class="duo">'+btn('CARNIVAL','region-1',region===1?'primary':'quiet')+btn('FERRIS WHEEL','region-2',region===2?'primary':'quiet')+'</div></div><div class="path">'+cards.join('')+'</div></div>';
}
const catalog=[['Classic',0],['Marble',90],['Orbit',180],['Galaxy',300]];
function renderStore() {
  const cards=catalog.map(([name,price],i)=>{
    const own=owned.has(name), enough=coins>=price;
    return '<div class="item">'+ball(i%3,name.toLowerCase(),'width:13cqw',false)+'<strong>'+name+'</strong><small>'+(!price?'Free':price+' coins')+'</small>'+btn(own?(equipped===name?'SELECTED':'SELECT'):coin()+'BUY · '+price,'buy-ball-'+i,own?'quiet':'buy',equipped===name||(!own&&!enough)?'disabled':'')+(!own&&!enough?'<small>Need '+(price-coins)+' more</small>':'')+'</div>';
  }).join('');
  return '<div class="view overlay">'+sheet('BALL SHOP','<p>One roll, four looks.</p><p class="inventory">BALANCE '+coin()+' '+coins+'</p><div class="shop-grid">'+cards+'</div>')+'</div>';
}
function renderHelper() {
  const g=game, t=toolInfo[helper], stock=helper===4?g.swaps:g.stock[helper];
  const ids=helper===2?[...new Set(g.tray)]:[...new Set(g.pins.filter(p=>!p.gone).map(p=>p.color))];
  const choices=(helper===0||helper===2)?'<div class="choices">'+ids.map(i=>'<button class="choice '+(selected===i?'selected':'')+'" data-do="choice-'+i+'" aria-pressed="'+(selected===i)+'">'+(helper===2?'<img src="'+pinFiles[i]+'" alt="">':ball(i))+'<span>'+colors[i].mark+' '+colors[i].name+'</span></button>').join('')+'</div>':'';
  const canUse=stock>0 && ((helper!==0&&helper!==2)||ids.includes(selected)) && (helper!==2||g.pocket===null);
  return '<div class="view overlay">'+sheet(t.name.toUpperCase(),'<p>'+t.about+'</p><span class="inventory">INVENTORY '+stock+' · BALANCE '+coins+'</span>'+choices+(helper===2&&!ids.length?'<p>Your tray is empty.</p>':'')+btn('USE '+t.short.toUpperCase(),'use-helper','primary',canUse?'':'disabled')+btn(coin()+'BUY · '+t.cost,'buy-helper','buy',coins>=t.cost?'':'disabled')+(coins<t.cost?'<small>Need '+(t.cost-coins)+' more coins</small>':''))+'</div>';
}
function featureLine(pct) {
  return '<div class="feature"><small><span>LINKED TRIO</span><span>'+pct+'%</span></small><div class="meter"><b style="--progress:'+pct+'%"></b></div></div>';
}
function renderResult() {
  const g=game;
  if(detail==='unlock')return '<div class="view overlay">'+sheet('LINKED TRIO UNLOCKED','<img class="big-icon" src="'+art+'binding.png" alt=""><p>Hit a linked pin with the matching ball to loosen the trio.</p>'+btn('CONTINUE','next-level'),{crest:false})+'</div>';
  if(detail==='miss'||detail==='full'||detail==='close') {
    const title=detail==='full'?'TRAY FULL':detail==='close'?'SO CLOSE!':'OUT OF MOVES';
    const description=detail==='full'?'All 10 slots are occupied. Use Pocket before the last slot fills.':detail==='close'?'One pin is still on the table.':'Several pins are still standing. Aim for groups of one color first.';
    return '<div class="view overlay">'+sheet(title,'<img class="big-icon" src="'+art+'heart.png" alt=""><p>'+description+'</p>'+btn('TRY AGAIN','retry')+btn('BACK TO MAP','map','quiet'),{chip:'LEVEL '+g.level,crest:false})+'</div>';
  }
  const replay=detail==='replay';
  return '<div class="view overlay">'+sheet('TABLE CLEARED','<div class="win-stars" aria-label="Three stars">★ ★ ★</div><div class="statrow"><span>Pins collected<b>9</b></span><span>Moves left<b>'+g.moves+'</b></span></div>'+(replay?'<p>Reward already claimed.</p>':'<div class="reward">'+coin()+'+'+(30+2*g.moves)+'</div>')+featureLine(g.level===6?100:Math.min(100,g.level*17))+btn(g.level===6?'VIEW UNLOCK':'NEXT LEVEL',g.level===6?'unlock':'next-level'),{chip:'LEVEL '+g.level})+'</div>';
}
function renderFinal() {
  return '<div class="view overlay">'+sheet('CAMPAIGN COMPLETE','<img class="big-icon" src="'+mapArt+'trophy.png" alt=""><p>40 / 40 levels cleared</p><div class="reward-lines"><div><span>Level reward</span><strong>'+coin()+'126</strong></div><div><span>Championship chest</span><strong>'+coin()+'100</strong></div><div><span>Extra Moves booster</span><strong>×1</strong></div></div>'+btn('BACK TO MAP','final-map'),{crest:false})+'</div>';
}
function renderSettings() {
  return '<div class="view overlay">'+sheet('SETTINGS',Object.entries(settings).map(([name,on])=>'<div class="settings-row"><span>'+name+'</span><button class="toggle" data-do="toggle-'+name+'" aria-pressed="'+on+'">'+(on?'ON':'OFF')+'</button></div>').join('')+btn('HOW TO PLAY','help','quiet')+(previous==='game'?btn('MAIN MENU','home','quiet'):'') )+'</div>';
}
function renderNotes() {
  const row=scenes[active]||['Ayarlar','Zeminsiz ikon ve temiz kart','Ayarlar|Ses, müzik ve titreşim anahtarları aynı biçimde.','Sayfa başlığı|Ayarlar açıldığında level ve coin gizli.',''];
  const extras={game:[['bank','Sekme örneği'],['near-full','Slot uyarısı'],['normal','Normal tahta']],helper:[['helper-0','Renk'],['helper-1','Gökkuşağı'],['helper-2','Cep'],['helper-3','Hamle'],['helper-4','Swap']],result:[['result-win','Zafer'],['result-replay','Tekrar'],['result-miss','Kayıp'],['result-close','Az kaldı'],['result-full','Slot doldu'],['unlock','Açılan mekanik']],opening:[['show-transition','Bölüm geçişi']],store:[['demo-balance','Bakiyeyi değiştir']]};
  const shortcuts=(extras[active]||[]).map(([action,label])=>'<button data-do="'+action+'">'+label+'</button>').join('');
  qs('#notes').innerHTML='<h2>'+row[1]+'</h2><ol>'+row.slice(2,4).map(t=>{const [a,b]=t.split('|');return '<li><b>'+a+'</b>'+b+'</li>';}).join('')+'</ol>'+(shortcuts?'<div class="shortcuts">'+shortcuts+'</div>':'')+(row[4]?'<button class="compare" data-do="compare" aria-expanded="'+compare+'">'+(compare?'Önceki ekranı gizle':'Önceki ekranı göster')+'</button>'+(compare?'<a href="'+evidence+row[4]+'" target="_blank" rel="noopener"><img class="comparison" src="'+evidence+row[4]+'" alt="İnceleme raporundaki önceki ekran"></a>':''):'');
  for(const b of document.querySelectorAll('#scenes button')) b.setAttribute('aria-current',String(b.dataset.scene===active));
}
function render() {
  const pages={opening:renderOpening,home:renderHome,game:renderGame,help:renderHelp,map:renderMap,store:renderStore,helper:renderHelper,result:renderResult,final:renderFinal,settings:renderSettings};
  screen.innerHTML=pages[active]();
  renderNotes();
  if(active==='opening'){
    if(detail!=='transition'){
      clearTimeout(transitionTimer);
      const token=epoch;
      transitionTimer=setTimeout(()=>{if(token===epoch)nav('home');},introDuration());
    }
    playBowlingIntro();
  }
  if(active==='game')bindBoard();
  if(active==='help')bindHelpSwipe();
  if(active==='map'&&region===2&&high===40)qs('.node.current')?.scrollIntoView({block:'nearest',inline:'nearest'});
}
function back() {
  const destination=previous;
  previous='home';
  nav(destination);
}
function action(id) {
  if(id==='compare'){compare=!compare;renderNotes();return;}
  if(id==='home'){previous='home';nav('home');return;}
  if(id==='play'){goLevel(high);return;}
  if(id==='show-transition'){goLevel(game.level);return;}
  if(id==='back'){back();return;}
  if(id==='store'||id==='settings'){if(active==='game'&&game.busy)return;previous=active;nav(id);return;}
  if(id==='map'){region=high===40?2:1;nav('map');return;}
  if(id.startsWith('region-')){region=Number(id.slice(7));render();return;}
  if(id.startsWith('level-')){goLevel(Number(id.slice(6)));return;}
  if(id==='help'){previous=active==='game'?'game':active==='settings'&&previous==='game'?'game':'home';helpPage=0;nav('help');return;}
  if(id==='help-next'){if(helpPage===2)back();else{helpPage++;render();}return;}
  if(id==='help-prev'){helpPage=Math.max(0,helpPage-1);render();return;}
  if(id.startsWith('toggle-')){const key=id.slice(7);settings[key]=!settings[key];render();return;}
  if(id==='demo-balance'){coins=coins<90?210:34;render();return;}
  if(id.startsWith('buy-ball-')){
    const [name,price]=catalog[Number(id.slice(9))];
    if(!owned.has(name)&&coins>=price){coins-=price;owned.add(name);}
    if(owned.has(name)){equipped=name;game.style=name;}
    render();return;
  }
  if(id==='retry'){goLevel(game.level,game.preset);return;}
  if(id==='next-level'){if(game.level===40)nav('final');else goLevel(game.level+1);return;}
  if(id==='final-map'){high=40;region=2;nav('map');return;}
  if(id==='unlock'){game.level=6;nav('result','unlock');return;}
  if(id.startsWith('result-')){const type=id.slice(7);resetGame(1);game.moves=type==='win'||type==='replay'?2:0;nav('result',type);return;}
  if(id==='bank'||id==='near-full'||id==='normal'){resetGame(id==='bank'?6:1,id==='normal'?'':id);nav('game');return;}
  if(id==='swap'){
    if(game.busy)return;
    if(!game.swaps){previous='game';selected=-1;nav('helper','4');return;}
    game.queue.push(game.queue.shift());game.swaps--;render();return;
  }
  if(id.startsWith('helper-')){if(active==='game'&&game.busy)return; if(active!=='helper')previous=active;selected=-1;nav('helper',id.slice(7));return;}
  if(id.startsWith('choice-')){selected=Number(id.slice(7));render();return;}
  if(id==='buy-helper'){
    const price=toolInfo[helper].cost;
    if(coins>=price){coins-=price;if(helper===4)game.swaps++;else game.stock[helper]++;render();}
    return;
  }
  if(id==='use-helper'){
    if(helper===4){game.swaps--;game.queue.push(game.queue.shift());}
    else {
      if(game.stock[helper]<=0)return;
      if(helper===0){if(selected<0)return;game.queue[0]=selected;}
      if(helper===1)game.rainbow=true;
      if(helper===2){if(selected<0||game.pocket!==null)return;game.pocket=selected;game.tray.splice(game.tray.indexOf(selected),1);}
      if(helper===3)game.moves+=3;
      game.stock[helper]--;
    }
    nav('game');return;
  }
  if(id==='demo-shot')demoShot();
}
function bindHelpSwipe() {
  let start;
  const stage=qs('.help-stage');
  stage.addEventListener('touchstart',e=>{start=e.touches[0].clientX;},{passive:true});
  stage.addEventListener('touchend',e=>{
    const dx=e.changedTouches[0].clientX-start;
    if(Math.abs(dx)>32)action(dx<0?'help-next':'help-prev');
  },{passive:true});
}
function bindBoard() {
  const board=qs('.board');
  const coord=e=>{
    const r=board.getBoundingClientRect();
    return {x:100*(e.clientX-r.left)/r.width,y:100*(e.clientY-r.top)/r.height};
  };
  board.addEventListener('pointerdown',e=>{
    const p=coord(e);
    if(game.busy||Math.hypot(p.x-game.x,p.y-83)>15)return;
    board.setPointerCapture(e.pointerId);
    aim={start:p,id:e.pointerId,mode:null,power:0,angle:0};
  });
  board.addEventListener('pointermove',e=>{
    if(!aim||aim.id!==e.pointerId)return;
    const p=coord(e), dx=p.x-aim.start.x, dy=p.y-aim.start.y;
    if(!aim.mode&&Math.hypot(dx,dy)>3)aim.mode=Math.abs(dx)>Math.abs(dy)*1.45?'position':'shoot';
    if(aim.mode==='position'){
      game.x=Math.max(13,Math.min(87,p.x));
      qs('.ready',board).style.left=game.x+'%';return;
    }
    if(aim.mode==='shoot'){
      aim.power=Math.min(1,Math.max(0,(dy-2)/22));
      aim.angle=Math.max(-1.65,Math.min(1.65,-dx/Math.max(5,dy)));
      drawAim(aim.angle,aim.power);
    }
  });
  board.addEventListener('pointerup',()=>{
    const shot=aim; aim=null;
    if(shot?.mode==='shoot'&&shot.power>.12)shoot(shot.angle,shot.power);
    else drawAim(0,0);
  });
  board.addEventListener('pointercancel',()=>{aim=null;drawAim(0,0);});
  board.addEventListener('keydown',e=>{
    if(game.busy)return;
    if(e.key==='ArrowLeft'||e.key==='ArrowRight'){
      e.preventDefault();game.x=Math.min(87,Math.max(13,game.x+(e.key==='ArrowLeft'?-5:5)));
      qs('.ready',board).style.left=game.x+'%';
    }
    if(e.key==='Enter'||e.key===' '){e.preventDefault();demoShot();}
  });
}
function route(angle,y) {
  const raw=game.x+(83-y)*angle;
  return raw<5?10-raw:raw>95?190-raw:raw;
}
function predicted(angle) {
  const pins=game.pins.filter(p=>!p.gone).sort((a,b)=>b.y-a.y);
  return pins.find(p=>Math.abs(p.x-route(angle,p.y))<9);
}
function drawAim(angle,power) {
  const line=qs('.aim-line line'), ring=qs('.ring');
  if(!line||!ring)return;
  line.setAttribute('visibility',power?'visible':'hidden');
  ring.hidden=!power;
  for(const pin of document.querySelectorAll('.pin.target'))pin.classList.remove('target');
  if(!power)return;
  ring.style.cssText='left:'+game.x+'%;top:83%;--arc:'+(power*360)+'deg;--power:'+(power>.81?'#f27e78':power>.48?'#ffcf69':'#6bd2c4');
  line.setAttribute('x1',route(angle,76));line.setAttribute('y1',76);
  line.setAttribute('x2',route(angle,50));line.setAttribute('y2',50);
  const first=predicted(angle);
  if(first && (first.color===game.queue[0]||game.rainbow))qs('[data-pin="'+first.id+'"]')?.classList.add('target');
}
function blockedRoute(angle) {
  return game.preset==='bank' && route(angle,45)>30 && route(angle,45)<70;
}
function demoShot() {
  if(game.busy)return;
  const target=game.pins.find(p=>!p.gone&&p.color===game.queue[0]);
  let angle=target?(target.x-game.x)/(83-target.y):0;
  if(game.preset==='bank'){
    for(let candidate=-1.65;candidate<=1.65;candidate+=.025){
      const hit=predicted(candidate);
      const raw=game.x+(83-(hit?.y??12))*candidate;
      if(hit?.color===game.queue[0]&&!blockedRoute(candidate)&&(raw<5||raw>95)){angle=candidate;break;}
    }
  }
  const token=epoch;
  game.busy=true;
  for(const el of document.querySelectorAll('.helpers button,.dock button,.game-actions button')) el.disabled=true;
  drawAim(angle,.88);
  sleep(430).then(()=>{if(token===epoch){game.busy=false;shoot(angle,.88);}});
}
async function shoot(angle,power) {
  const g=game, token=epoch;
  if(g.busy||g.moves<=0)return;
  g.busy=true;g.moves--;
  qs('.moves b').textContent=g.moves;
  for(const el of document.querySelectorAll('.helpers button,.dock button,.game-actions button')) el.disabled=true;
  const color=g.queue[0], pin=predicted(angle);
  const blocked=blockedRoute(angle);
  const hits=(!blocked&&pin&&(pin.color===color||g.rainbow))?g.pins.filter(p=>!p.gone&&p.color===pin.color&&Math.abs(p.x-pin.x)<15):[];
  const impact=hits.length?hits[0].y:blocked?45:12, duration=power>.65?450:610;
  const rolling=qs('.ready');
  drawAim(0,0);
  const rawEnd=g.x+(83-impact)*angle;
  const sides=rawEnd<5?5:rawEnd>95?95:null;
  const tracks=sides===null?[{left:g.x+'%',top:'83%'},{left:route(angle,impact)+'%',top:impact+'%'}]:[{left:g.x+'%',top:'83%'},{left:sides+'%',top:(83-(sides-g.x)/angle)+'%'},{left:route(angle,impact)+'%',top:impact+'%'}];
  rolling.animate(tracks,{duration:motion.matches?35:duration,fill:'forwards',easing:'ease-in'});
  await sleep(duration);if(token!==epoch)return;
  for(const hit of hits)qs('[data-pin="'+hit.id+'"]')?.classList.add('fall');
  if(!hits.length)toast(blocked?'Try the side rail to reach the pins.':pin?'Different color. The pins stay in place.':'No pins hit.');
  await sleep(300);if(token!==epoch)return;
  for(const hit of hits){
    hit.gone=true;
    if(g.tray.length>=10)break;
    const slot=qs('.slot:nth-child('+(g.tray.length+1)+')');
    const source=qs('[data-pin="'+hit.id+'"]')?.getBoundingClientRect();
    const dest=slot?.getBoundingClientRect();
    if(source&&dest){
      const box=qs('.game').getBoundingClientRect();
      const fly=document.createElement('img');
      fly.className='flight-pin';fly.src=pinFiles[hit.color];fly.alt='';
      fly.style.left=source.x+source.width/2-box.x+'px';
      fly.style.top=source.y-box.y+'px';
      qs('.game').append(fly);
      fly.animate([{transform:'translate(-50%,0) rotate(23deg)'},{transform:'translate('+(dest.x+dest.width/2-source.x-source.width/2)+'px,'+(dest.y-source.y)+'px) rotate(-8deg) scale(.65)'}],{duration:motion.matches?25:195,fill:'forwards',easing:'ease-out'});
      await sleep(190);if(token!==epoch)return;
      fly.remove();
    }
    g.tray.push(hit.color);
    if(slot)slot.innerHTML='<img src="'+pinFiles[hit.color]+'" alt="'+colors[hit.color].name+'">';
    await sleep(135);if(token!==epoch)return;
  }
  await sleep(200);if(token!==epoch)return;
  if(g.tray.length>=10){g.busy=false;nav('result','full');return;}
  for(const c of colors.map((_,i)=>i)){
    let match=g.tray.flatMap((v,i)=>v===c?[i]:[]);
    while(match.length+(g.pocket===c?1:0)>=3){
      g.merging=match.slice(0,g.pocket===c?2:3);
      for(const i of g.merging){
        const el=qs('.slot:nth-child('+(i+1)+')');
        el?.style.setProperty('--shift',((g.merging[1]??i)-i)*15+'px');
        el?.classList.add('merge');
      }
      await sleep(460);if(token!==epoch)return;
      g.tray=g.tray.filter((_,i)=>!g.merging.includes(i));
      if(g.pocket===c)g.pocket=null;
      g.merging=[];match=g.tray.flatMap((v,i)=>v===c?[i]:[]);
    }
  }
  const retire=hits.length&&!g.pins.some(p=>!p.gone&&p.color===hits[0].color)?hits[0].color:-1;
  if(retire>=0){
    g.broken=retire;
    const queue=qs('.queue');
    queue.innerHTML=g.queue.slice(1,4).map(c=>ball(c,c===retire?'scatter':'')).join('');
    await sleep(370);if(token!==epoch)return;
  }
  g.broken=-1;g.queue.shift();g.rainbow=false;
  const remaining=[...new Set(g.pins.filter(p=>!p.gone).map(p=>p.color))];
  g.queue=g.queue.filter(c=>remaining.includes(c));
  while(remaining.length&&g.queue.length<5)g.queue.push(remaining[g.queue.length%remaining.length]);
  g.busy=false;
  if(!remaining.length&&!g.tray.length){
    const replay=g.level<high;
    if(!replay){coins+=30+2*g.moves;high=Math.min(40,g.level+1);}
    nav(g.level===40?'final':'result',replay?'replay':'win');
  }else if(g.tray.length>=10)nav('result','full');
  else if(!g.moves)nav('result',g.pins.filter(p=>!p.gone).length===1?'close':'miss');
  else {render();if(!hits.length)toast(blocked?'Try the side rail.':pin?'Different color. Pins stay put.':'No pins hit.');}
}
qs('#scenes').innerHTML=Object.entries(scenes).map(([key,row],i)=>'<button data-scene="'+key+'"><span>'+String(i+1).padStart(2,'0')+'</span>'+row[0]+'</button>').join('');
document.addEventListener('click',e=>{
  if(!(e.target instanceof Element))return;
  const b=e.target.closest('button');
  if(!b||b.disabled)return;
  if(b.dataset.do){action(b.dataset.do);return;}
  if(!b.dataset.scene)return;
  const target=b.dataset.scene;
  previous=target==='helper'?'game':'home';
  if(target==='helper'){helper=0;selected=-1;}
  if(target==='help')helpPage=0;
  if(target==='map')region=high===40?2:1;
  if(target==='game'&&game.busy)resetGame();
  nav(target,target==='result'?'win':'');
});
qs('#run').addEventListener('click',()=>{
  resetGame();nav('opening');
});
qs('#reset').addEventListener('click',()=>{
  coins=34;high=1;owned=new Set(['Classic']);equipped='Classic';
  helpPage=0;selected=-1;region=1;resetGame();
  nav(active,active==='result'?'win':'');
});
resetGame();
render();
