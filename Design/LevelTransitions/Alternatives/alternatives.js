'use strict';

const canvas = document.querySelector('canvas');
const status = document.querySelector('.status');
const play = document.querySelector('#play');
const restart = document.querySelector('#restart');
const slider = document.querySelector('#time');
const output = document.querySelector('output');
const ticket = document.querySelector('.ticket');
const ink = [ticket.querySelector('.ticket-ink'),ticket.querySelector('.ticket-ring')];
const choices = [...document.querySelectorAll('.option')];
const durations = {reset:1200,ticket:1300,cart:2400,wave:1150};
const format = new Intl.NumberFormat('tr',{minimumFractionDigits:2,maximumFractionDigits:2});
const clamp = x=>Math.max(0,Math.min(1,x));
const range = (x,a,b)=>clamp((x-a)/(b-a));
const ease = x=>x*x*(3-2*x);
const glide = x=>1-Math.pow(1-x,3);
const mix = (a,b,x)=>a+(b-a)*x;
const deck = 1.25;
const colors = ['#ed7097','#62c4c5','#b292df'];
let mode = 'cart', time = 1050, frame = 0, playing = false, poster = true;

async function preview(){
  const renderer = new THREE.WebGLRenderer({canvas,antialias:true});
  renderer.setPixelRatio(Math.min(devicePixelRatio,1.65));
  renderer.outputColorSpace=THREE.SRGBColorSpace;
  renderer.toneMapping=THREE.ACESFilmicToneMapping;
  renderer.toneMappingExposure=1.21;
  renderer.shadowMap.enabled=true;
  renderer.shadowMap.type=THREE.PCFSoftShadowMap;

  const loader = new THREE.TextureLoader();
  const [wood,...skins]=await Promise.all([strikeArt.assets.wood,...strikeArt.assets.pinSkins].map(async path=>{
    const texture=await loader.loadAsync(path);
    texture.colorSpace=THREE.SRGBColorSpace;
    return texture;
  }));
  wood.wrapS=wood.wrapT=THREE.RepeatWrapping;
  wood.repeat.set(.24,.24);

  function fromArt(source){
    const {geometry:data}=source;
    const geometry=new THREE.BufferGeometry();
    geometry.setAttribute('position',new THREE.Float32BufferAttribute(data.vertices,3));
    if(data.uv.length)geometry.setAttribute('uv',new THREE.Float32BufferAttribute(data.uv,2));
    if(data.colors.length)geometry.setAttribute('color',new THREE.Float32BufferAttribute(data.colors,3));
    geometry.setIndex(data.indices);
    if(data.normals.length)geometry.setAttribute('normal',new THREE.Float32BufferAttribute(data.normals,3));
    else geometry.computeVertexNormals();
    for(const section of data.groups)geometry.addGroup(section.start,section.count,section.material);
    const mats=source.materials.map(surface=>{
      const color=new THREE.Color(...surface.color.slice(0,3));
      const options={color,opacity:surface.color[3],transparent:surface.transparent,vertexColors:surface.vertexColors};
      if(surface.texture===0)options.map=wood;
      return surface.unlit?new THREE.MeshBasicMaterial(options):new THREE.MeshStandardMaterial({...options,roughness:surface.roughness,metalness:surface.metalness});
    });
    const mesh=new THREE.Mesh(geometry,mats.length===1?mats[0]:mats);
    mesh.position.fromArray(source.position);
    mesh.quaternion.fromArray(source.rotation);
    mesh.scale.fromArray(source.scale);
    mesh.castShadow=!source.materials[0].transparent;
    mesh.receiveShadow=true;
    return mesh;
  }

  const scene=new THREE.Scene();
  scene.background=new THREE.Color('#c1c8b7');
  scene.fog=new THREE.Fog('#c1c8b7',22,51);
  scene.add(new THREE.HemisphereLight('#fffbe8','#8c709a',1.65));
  const sun=new THREE.DirectionalLight('#ffe7b4',2.15);
  sun.position.set(-5,10,4);
  sun.castShadow=true;
  sun.shadow.mapSize.set(768,768);
  sun.shadow.camera.left=-7;sun.shadow.camera.right=7;
  sun.shadow.camera.top=7;sun.shadow.camera.bottom=-7;
  sun.shadow.bias=-.00045;
  sun.shadow.normalBias=.017;
  scene.add(sun);
  const ground=new THREE.Mesh(new THREE.PlaneGeometry(100,100),new THREE.MeshLambertMaterial({color:'#9eba79'}));
  ground.rotation.x=-Math.PI/2;
  ground.receiveShadow=true;
  scene.add(ground);
  const table = new THREE.Group();
  for(const row of strikeArt.table)table.add(fromArt(row));
  scene.add(table);
  const backgroundStands=new THREE.Group();
  scene.add(backgroundStands);
  for(const [i,tent] of strikeArt.tents.entries()){
    const stand=new THREE.Group();
    stand.position.set(i===0?-5.2:5.2,0,-7.7-i*1.4);
    stand.scale.setScalar(.79);
    for(const mesh of tent.meshes)stand.add(fromArt(mesh));
    backgroundStands.add(stand);
  }
  const leaf=new THREE.IcosahedronGeometry(1,2);
  const green=['#84a46f','#7b9e67','#adc475'].map(color=>new THREE.MeshLambertMaterial({color}));
  for(let i=0;i<8;i++){
    const shrub=new THREE.Mesh(leaf,green[i%3]);
    shrub.position.set(-14+i*4,.2,-12-i%3);
    shrub.scale.set(3.2,1.45+i%3*.40,2.0);
    scene.add(shrub);
  }

  function buildFestivalScenery() {
    const root = new THREE.Group();
    root.name = 'Festival arrival scenery';
    root.position.y = deck;
    const paint = color => new THREE.MeshStandardMaterial({color, roughness: .78});
    const cream = paint('#fff1c9');
    const frame = paint('#ab7755');
    const dark = paint('#624752');
    const gold = paint('#efb95f');
    const rose = paint('#d66c79');
    const teal = paint('#548f92');
    const bulbMat = new THREE.MeshBasicMaterial({color: '#ffe2a0'});
    const bulbGeo = new THREE.SphereGeometry(.055, 8, 6);
    const glowCanvas = document.createElement('canvas');
    glowCanvas.width = glowCanvas.height = 32;
    const brush = glowCanvas.getContext('2d');
    const halo = brush.createRadialGradient(16,16,0,16,16,16);
    halo.addColorStop(0,'#ffdb91cc');
    halo.addColorStop(.3,'#ffc47366');
    halo.addColorStop(1,'#ffb56400');
    brush.fillStyle=halo;
    brush.fillRect(0,0,32,32);
    const glowTexture = new THREE.CanvasTexture(glowCanvas);
    glowTexture.colorSpace = THREE.SRGBColorSpace;
    const glowMaterial = new THREE.SpriteMaterial({map:glowTexture,transparent:true,depthWrite:false,toneMapped:false});

    function block(parent, size, position, material) {
      const mesh = new THREE.Mesh(new THREE.BoxGeometry(...size), material);
      mesh.position.set(...position);
      mesh.receiveShadow = true;
      parent.add(mesh);
    }

    function bulb(parent,x,y,z) {
      const light = new THREE.Mesh(bulbGeo,bulbMat);
      const glow = new THREE.Sprite(glowMaterial);
      light.position.set(x,y,z);
      glow.position.set(x,y,z+.035);
      glow.scale.set(.38,.38,1);
      parent.add(light,glow);
    }

    function stand(x,z,accent,rotation) {
      const booth = new THREE.Group();
      booth.position.set(x,0,z);
      booth.rotation.y = rotation;
      const radius = 1.45;
      const hem = 1.58;
      block(booth,[2.18,.65,1.64],[0,.33,0],accent);
      block(booth,[2.21,.12,1.70],[0,.69,.05],cream);
      block(booth,[1.94,.87,.09],[0,1.11,-.69],dark);
      for(const side of [-1,1]){
        block(booth,[.13,1.52,.13],[side*.99,.76,.71],frame);
        block(booth,[.13,1.52,.13],[side*.99,.76,-.67],frame);
      }
      for(let i=0;i<12;i++){
        const sector = Math.PI/6;
        const profile = [[radius,hem],[1.31,hem+.11],[.95,hem+.26],[.48,hem+.49],[.065,hem+.81]]
          .map(([x,y])=>new THREE.Vector2(x,y));
        const canopy = new THREE.Mesh(new THREE.LatheGeometry(profile,4,i*sector,sector),
          i%2===0?accent:cream);
        booth.add(canopy);
      }
      for(let i=0;i<7;i++){
        const bx=(i-3)*.32;
        block(booth,[.32,.15,.095],[bx,hem-.075,.87],i%2===0?accent:cream);
        bulb(booth,bx,hem-.18,.91);
      }
      const finial = new THREE.Mesh(bulbGeo,gold);
      finial.position.y=hem+.83;
      finial.scale.setScalar(1.55);
      booth.add(finial);
      root.add(booth);
    }
    stand(-3.48,-6.58,rose,.14);
    stand(3.65,-7.45,teal,-.19);

    // The feathered track stays behind the landing area and follows the cart's entry.
    const pathCanvas = document.createElement('canvas');
    pathCanvas.width=256;
    pathCanvas.height=64;
    const pathBrush=pathCanvas.getContext('2d');
    const pathPixels=pathBrush.createImageData(256,64);
    for(let y=0;y<64;y++)for(let x=0;x<256;x++){
      const u=x/255,v=y/63;
      const center=.49+Math.sin(u*3.3)*.09;
      const edge=1-ease(range(Math.abs(v-center),.19,.47));
      const end=1-ease(range(u,.73,.99));
      const texture=Math.sin(x*1.69+y*7.51)*4+Math.sin(x*.17-y*.41)*4;
      const at=(y*256+x)*4;
      pathPixels.data.set([222+texture,185+texture,136+texture,edge*end*215],at);
    }
    pathBrush.putImageData(pathPixels,0,0);
    const pathMap=new THREE.CanvasTexture(pathCanvas);
    pathMap.colorSpace=THREE.SRGBColorSpace;
    const path=new THREE.Mesh(new THREE.PlaneGeometry(9.6,1.96),
      new THREE.MeshLambertMaterial({map:pathMap,transparent:true,depthWrite:false}));
    path.rotation.x=-Math.PI/2;
    path.position.set(-3.48,.012,-3.65);
    path.receiveShadow=true;
    root.add(path);

    const grassPoints=[];
    for(let i=0;i<56;i++){
      const side=i%2===0?-1:1;
      const depth=mix(-2.8,6.4,((i*37)%59)/58);
      const x=side*(mix(3.05,2.17,range(depth,-2.8,6.4))+(i*11%7)*.15);
      const height=.045+(i*9%13)*.008;
      grassPoints.push(
        new THREE.Vector3(x-.029,.006,depth),
        new THREE.Vector3(x+.020,.006,depth),
        new THREE.Vector3(x+.037*side,height,depth-.019)
      );
    }
    const grassGeometry=new THREE.BufferGeometry().setFromPoints(grassPoints);
    grassGeometry.computeVertexNormals();
    const grass=new THREE.Mesh(grassGeometry,new THREE.MeshLambertMaterial({color:'#8aab6e',side:THREE.DoubleSide}));
    root.add(grass);

    const ropePoints=Array.from({length:21},(_,i)=>{
      const u=i/20;
      return new THREE.Vector3(mix(-4.12,4.30,u),2.91-.55*4*u*(1-u),mix(-6.51,-6.92,u));
    });
    const ropeCurve=new THREE.CatmullRomCurve3(ropePoints);
    const rope=new THREE.Mesh(new THREE.TubeGeometry(ropeCurve,48,.017,5,false),frame);
    root.add(rope);
    for(const end of [ropePoints[0],ropePoints[20]]){
      block(root,[.105,end.y,.105],[end.x,end.y/2,end.z],frame);
      bulb(root,end.x,end.y+.08,end.z);
    }
    const flagColors=['#e97991','#f7c664','#79c6bd','#ae91c8'].map(color=>
      new THREE.MeshLambertMaterial({color,side:THREE.DoubleSide}));
    const flags=[];
    for(let i=0;i<12;i++){
      const center=(i+1)/13;
      const left=ropeCurve.getPoint(center-.027);
      const right=ropeCurve.getPoint(center+.027);
      const tip=left.clone().lerp(right,.5).add(new THREE.Vector3(0,-.35,0));
      const geometry=new THREE.BufferGeometry().setFromPoints([left,right,tip]);
      geometry.computeVertexNormals();
      const flag=new THREE.Mesh(geometry,flagColors[i%flagColors.length]);
      flag.frustumCulled=false;
      root.add(flag);
      flags.push({geometry,tip});
    }
    scene.add(root);
    return {
      root,
      flutter(t) {
        flags.forEach(({geometry,tip},i)=>{
          const phase=t*12-i*.72;
          const positions=geometry.getAttribute('position');
          positions.setXYZ(2,tip.x+.072*Math.sin(phase),tip.y+.025*Math.cos(phase),tip.z+.10*Math.sin(phase+.65));
          positions.needsUpdate=true;
          geometry.computeVertexNormals();
        });
      }
    };
  }
  const festival = buildFestivalScenery();

  const outlines=[[.15,0],[.185,.04],[.23,.14],[.265,.30],[.27,.45],[.245,.60],[.19,.75],[.13,.90],[.105,1.02],[.12,1.11],[.17,1.20],[.19,1.30],[.165,1.40],[.10,1.49],[.045,1.523],[0,1.53]];
  const lathe=new THREE.LatheGeometry(outlines.map(p=>new THREE.Vector2(...p)),28);
  const uv=lathe.getAttribute('uv');
  const vertices=lathe.getAttribute('position');
  for(let i=0;i<uv.count;i++)uv.setY(i,vertices.getY(i)/1.53);
  const coats=skins.map(map=>new THREE.MeshPhysicalMaterial({map,roughness:.39,clearcoat:.31}));
  function pin(color,x,z){
    const mesh=new THREE.Mesh(lathe,coats[color]);
    mesh.rotation.y=Math.PI;
    mesh.castShadow=true;
    mesh.receiveShadow=true;
    mesh.position.set(x,deck,z);
    scene.add(mesh);
    return {mesh,x,z,color};
  }
  const old=[pin(0,-1.54,-1.52),pin(1,0,-2.15),pin(2,1.54,-1.52)];
  const fresh=[[0,-1.91,-1.78],[0,-1.35,-1.80],[0,-1.63,-2.47],[1,-.30,-1.38],[1,.31,-1.38],[1,0,-2.03],[2,1.35,-2.06],[2,1.91,-2.06],[2,1.62,-2.73]]
    .map(([color,x,z])=>pin(color,x,z));
  const sphere = new THREE.SphereGeometry(.34,32,24);
  const ballFinish = new THREE.MeshPhysicalMaterial({color:'#ee6392',roughness:.27,clearcoat:.65});
  const ball = new THREE.Group();
  const body = new THREE.Mesh(sphere,ballFinish);
  body.castShadow=true;
  ball.add(body);
  const holes = new THREE.MeshBasicMaterial({color:'#4d2b47'});
  for(const [x,y] of [[-.29,.34],[.23,.42],[-.045,.02]]){
    const recess=new THREE.Mesh(new THREE.CircleGeometry(.047,20),holes);
    const normal=new THREE.Vector3(x,y,1).normalize();
    recess.position.copy(normal).multiplyScalar(.339);
    recess.quaternion.setFromUnitVectors(new THREE.Vector3(0,0,1),normal);
    ball.add(recess);
  }
  scene.add(ball);

  const deliveredPinScale=.88,cargoPinScale=.47*deliveredPinScale;
  const cart=new THREE.Group();
  const chassis=new THREE.Group();
  const canopy=new THREE.Group();
  canopy.position.y=1.68;
  chassis.add(canopy);
  cart.add(chassis);
  const trayPoint=new THREE.Vector3();
  const trayShift=new THREE.Vector3();
  const wheels=[];
  const cartColors=['#a64b5d','#ffd38c','#f4e5bd','#794658','#e98681','#428d8a'].map(color=>new THREE.MeshStandardMaterial({color,roughness:.49}));
  function box(parent,dimensions,material,position){
    const mesh=new THREE.Mesh(new THREE.BoxGeometry(...dimensions),cartColors[material]);
    mesh.position.set(...position);
    mesh.castShadow=true;
    parent.add(mesh);
    return mesh;
  }
  box(chassis,[2.37,.14,.93],1,[0,.36,0]);
  box(chassis,[2.13,.43,.80],0,[0,.59,0]);
  box(chassis,[2.14,.07,.86],2,[0,.82,0]);
  for(const side of [-1,1]) {
    box(chassis,[.085,.99,.085],1,[side*.99,1.28,-.29]);
    box(chassis,[.085,.99,.085],1,[side*.99,1.28,.29]);
    for(const face of [-1,1]){
      const wheel=new THREE.Group();
      const tire=new THREE.Mesh(new THREE.CylinderGeometry(.235,.235,.12,18),cartColors[3]);
      const hub=new THREE.Mesh(new THREE.CylinderGeometry(.155,.155,.135,18),cartColors[1]);
      tire.rotation.x=hub.rotation.x=Math.PI/2;
      wheel.add(tire,hub);
      box(wheel,[.28,.04,.034],0,[0,0,face*.068]);
      box(wheel,[.04,.28,.034],0,[0,0,face*.069]);
      wheel.position.set(side*.78,.24,face*.43);
      wheels.push(wheel);
      cart.add(wheel);
    }
  }
  for(let i=0;i<7;i++){
    const panel=box(canopy,[.344,.055,1.08],i%2===0?4:2,[(i-3)*.344,.09,0]);
    panel.rotation.x=-.16;
    box(canopy,[.343,.18,.075],i%2===0?4:2,[(i-3)*.344,0,.51]);
  }
  const cargo=[0,1,2].map((color,i)=>{
    const model=new THREE.Mesh(lathe,coats[color]);
    model.position.set((i-1)*.57,.85,.16);
    model.rotation.y=Math.PI;
    model.scale.setScalar(cargoPinScale);
    chassis.add(model);
    return model;
  });
  scene.add(cart);

  const lightTexture = document.createElement('canvas');
  lightTexture.width=64;lightTexture.height=256;
  const brush=lightTexture.getContext('2d');
  const light=brush.createLinearGradient(0,0,0,256);
  light.addColorStop(0,'rgba(255,226,145,0)');
  light.addColorStop(.41,'rgba(253,179,138,.18)');
  light.addColorStop(.53,'rgba(255,238,174,.85)');
  light.addColorStop(.62,'rgba(194,250,223,.35)');
  light.addColorStop(1,'rgba(153,251,215,0)');
  brush.fillStyle=light;brush.fillRect(0,0,64,256);
  brush.globalCompositeOperation='source-atop';
  const tints=brush.createLinearGradient(0,0,64,0);
  tints.addColorStop(0,'rgba(255,100,145,.5)');
  tints.addColorStop(.24,'rgba(255,183,139,.44)');
  tints.addColorStop(.50,'rgba(93,244,217,.57)');
  tints.addColorStop(.76,'rgba(181,146,255,.58)');
  tints.addColorStop(1,'rgba(197,159,255,.4)');
  brush.fillStyle=tints;brush.fillRect(0,0,64,256);
  const waveTex=new THREE.CanvasTexture(lightTexture);
  waveTex.colorSpace=THREE.SRGBColorSpace;
  const wave=new THREE.Mesh(new THREE.PlaneGeometry(8.12,1.94),new THREE.MeshBasicMaterial({
    map:waveTex,transparent:true,depthWrite:false,blending:THREE.AdditiveBlending,toneMapped:false,
  }));
  wave.rotation.x=-Math.PI/2;
  scene.add(wave);

  const sparks=Array.from({length:22},(_,i)=>{
    const sprite=new THREE.Mesh(new THREE.OctahedronGeometry(.035+(i%5)*.009),new THREE.MeshBasicMaterial({color:colors[i%3],transparent:true,depthWrite:false}));
    scene.add(sprite);
    return sprite;
  });

  const cartZ=-3.65;
  const parkedX=-.15;
  const readyZ=3.04;
  const trayZ=cartZ+.34;
  const trayBallX=.86;
  const trayHeight=.855;
  const trayEdgeZ=cartZ+.46;
  const ballLandingZ=cartZ+1.16;
  const ballLeavesTray=.302;
  const ballLands=.38;
  const cartBallScale=.76;
  const cartBallRadius=.34*cartBallScale;
  const cartStop=.23;
  const departureTimes=[.60,.66,.72];
  const deliveryDuration=.21;
  const departureFor=(pin,index)=>departureTimes[pin.color]+(index%3)*.011;
  const cartXAt=t=>mix(-6.8,parkedX,ease(range(t,.02,cartStop)));
  function brakeRock(t,start,duration){
    const phase=range(t,start,start+duration);
    return Math.sin(phase*Math.PI*2)*(1-phase)**2;
  }
  const dropAt=t=>range(t,ballLeavesTray,ballLands);
  function ballZAt(t){
    if(t<ballLeavesTray)return mix(trayZ,trayEdgeZ,range(t,.27,ballLeavesTray));
    if(t<ballLands)return mix(trayEdgeZ,ballLandingZ,dropAt(t));

    const roll=range(t,ballLands,.55);
    return mix(ballLandingZ,readyZ,mix(ease(roll),roll*(2-roll),.13));
  }
  const ballXAt=(z,x)=>mix(x+trayBallX,0,ease(range(z,ballLandingZ,readyZ)));

  const dustCanvas=document.createElement('canvas');
  dustCanvas.width=dustCanvas.height=64;
  const dustBrush=dustCanvas.getContext('2d');
  for(const [x,y,r] of [[30,32,19],[23,25,13],[39,23,12],[40,35,15],[22,39,11],[35,42,12]]){
    const haze=dustBrush.createRadialGradient(x,y,0,x,y,r);
    haze.addColorStop(0,'rgba(255,244,218,0.88)');
    haze.addColorStop(.46,'rgba(247,214,172,0.55)');
    haze.addColorStop(1,'rgba(223,171,115,0)');
    dustBrush.fillStyle=haze;
    dustBrush.fillRect(x-r,y-r,2*r,2*r);
  }
  // A few dense grains inside the soft cloud keep the effect readable against the meadow.
  for(const [x,y,r] of [[14,32,1.2],[20,19,.9],[30,37,1.3],[35,26,.85],[44,43,1.0],[51,32,1.15]]) {
    dustBrush.fillStyle='rgba(189,137,87,0.55)';
    dustBrush.beginPath();
    dustBrush.arc(x,y,r,0,Math.PI*2);
    dustBrush.fill();
  }
  const dustTexture=new THREE.CanvasTexture(dustCanvas);
  dustTexture.colorSpace=THREE.SRGBColorSpace;

  function dustPuff({at,x,z,dx,dz,width,life,opacity,rotation,lift=.20,grain=false}){
    const material=new THREE.SpriteMaterial({
      map:dustTexture, color:grain?'#b77a41':'#fff7ea', transparent:true, opacity:0, depthWrite:false, toneMapped:false,
    });
    const sprite=new THREE.Sprite(material);
    scene.add(sprite);
    return {sprite,at,x,z,dx,dz,width,life,opacity,rotation,lift,grain};
  }

  const ballTrailCount=5;
  const trailDust=Array.from({length:ballTrailCount},(_,i)=>{
    const at=mix(ballLands,.543,i/(ballTrailCount-1));
    const z=ballZAt(at);
    const trailZ=z-cartBallRadius-.14;
    const trailX=ballXAt(trailZ,parkedX);
    const behind=new THREE.Vector2(trailX-ballXAt(z,parkedX),trailZ-z).normalize();
    return dustPuff({
      at,x:trailX,z:trailZ,dx:behind.x*.28,dz:behind.y*.28,
      width:.62,life:.100+i%3*.013,opacity:.66-i/125,rotation:i*1.57,
    });
  });
  const landingDust=fresh.map((pin,index)=>{
    const angle=index*.77;
    const directionX=Math.cos(angle),directionZ=Math.sin(angle);
    return dustPuff({
      at:departureFor(pin,index)+deliveryDuration,
      x:pin.x+directionX*.11,z:pin.z+directionZ*.11,dx:directionX*.30,dz:directionZ*.30,
      width:.52,life:.100,opacity:.72,rotation:angle,
    });
  });

  const wheelDust=Array.from({length:15},(_,i)=>{
    const at=mix(.075,.216,i/14);
    const offset=i%2===0?-.78:.78;
    const x=cartXAt(at)+offset-.13;
    // Only wheels traveling over the deck leave a deck-level trail.
    if(Math.abs(x)>4.10)return null;
    return dustPuff({
      at,x,z:cartZ+.43+(i%3-1)*.12,dx:-.48-i%3*.08,dz:.20+i%3*.065,
      width:.88,life:.142+i%3*.016,opacity:.76,rotation:i*1.39,
    });
  }).filter(Boolean);

  const brakeDust=[];
  for(let i=0;i<16;i++){
    const side=i%2===0?-1:1;
    const depth=Math.floor(i/2)%2===0?.43:-.43;
    const x=parkedX+side*.78,z=cartZ+depth;
    const dx=side*(.62+i%3*.16),dz=depth*(.6+i%5*.30);
    brakeDust.push(dustPuff({
      at:cartStop+(i%4)*.004,x,z,dx,dz,width:1.02+i%3*.12,
      life:.163+i%4*.012,opacity:.78,rotation:i*1.57,lift:.26,
    }));
    if(i<8)brakeDust.push(dustPuff({
      at:cartStop+.014+i*.004,x,z,dx:dx*1.48,dz:dz*1.48,width:.17+i%3*.025,
      life:.27+i%3*.024,opacity:.94,rotation:i*1.57,lift:.44+i%4*.09,grain:true,
    }));
  }

  function updateDust(puffs,t){
    for(const p of puffs){
      const age=(t-p.at)/p.life;
      p.sprite.visible=mode==='cart'&&t<1&&age>=0&&age<1;
      if(!p.sprite.visible)continue;
      const spread=glide(age);
      const rise=p.grain?Math.sin(age*Math.PI)*Math.sqrt(age):spread;
      p.sprite.position.set(p.x+p.dx*spread,deck+.07+p.lift*rise,p.z+p.dz*spread);
      const size=p.width*mix(.49,1.32,spread);
      p.sprite.scale.set(size,size*.60,1);
      p.sprite.material.opacity=p.opacity*range(age,0,.10)*Math.pow(1-age,1.35)*(1-range(t,.973,1));
      p.sprite.material.rotation=p.rotation+age*.28;
    }
  }

  const camera=new THREE.PerspectiveCamera(43,1,.08,140);
  camera.position.set(0,9.80,11.65);
  camera.lookAt(0,deck,-.36);

  function posePin({mesh,x,z},y=0,dx=0,dz=0,tilt=0,scale=1){
    mesh.position.set(x+dx,deck+y,z+dz);
    mesh.rotation.set(0,Math.PI,tilt);
    mesh.scale.setScalar(scale);
    mesh.visible=scale>.01;
  }

  function reveal(p,i,t){
    const drop=range(t,.22+i*.041,.51+i*.041);
    const fall=drop*drop;
    const landing=range(t,.51+i*.041,.64+i*.041);
    const height=(1-fall)*2.52+Math.sin(landing*Math.PI)*.18;
    posePin(p,height,0,0,(1-drop)*((i%3)-1)*.18,mix(.82,1,drop));
    p.mesh.scale.y*=1-Math.sin(landing*Math.PI)*.09;
    p.mesh.visible=drop>0;
    return landing;
  }

  function render(milliseconds){
    time=Math.max(0,Math.min(durations[mode],milliseconds));
    const t=time/durations[mode];
    canvas.dataset.mode=mode;
    canvas.dataset.progress=t.toFixed(3);
    slider.max=durations[mode];
    slider.value=Math.round(time);
    output.value=format.format(time/1000)+' sn';
    wave.visible=mode==='wave'&&t>.1&&t<.88;
    cart.visible=mode==='cart';
    table.visible=mode!=='cart';
    festival.root.visible=cart.visible;
    backgroundStands.visible=!cart.visible;
    ground.position.y=cart.visible?deck:0;
    if(cart.visible)festival.flutter(t);
    ticket.hidden=mode!=='ticket'||t<=.025||t>=.96;

    const out=ease(range(t,.02,mode==='ticket'?.52:.25));
    old.forEach((p,i)=>{
      if(mode==='cart')p.mesh.visible=false;
      else posePin(p,.12*Math.sin(out*Math.PI),-out*(4.7+i*.38),0,-out*.39,1-out);
    });
    let ballEntry=ease(range(t,.67,.94));
    for(const spark of sparks)spark.visible=false;

    if(mode==='reset'){
      fresh.forEach((pin,index)=>{
        const b=reveal(pin,index,t);
        if(b===0||b>=1)return;
        for(let j=0;j<2;j++){
          const spark=sparks[index*2+j];
          spark.visible=true;
          spark.position.set(pin.x+(j?.29:-.28)*b,deck+.14+Math.sin(b*Math.PI)*.19,pin.z+.15*b);
          spark.material.opacity=1-b;
        }
      });
    }

    if(mode==='ticket'){
      const up=glide(range(t,.02,.26));
      const stamp=range(t,.27,.53);
      const leave=ease(range(t,.74,.96));
      const hit=Math.sin(stamp*Math.PI);
      ticket.style.transform=`translateY(${mix(125,0,up)+leave*140}%) rotate(${mix(-11,-4,up)+leave*12}deg) scale(${1-hit*.06})`;
      ticket.style.opacity=1-leave;
      const hole=ease(range(t,.60,.84));
      ticket.style.maskImage=`radial-gradient(circle at 63% 50%, transparent 0 ${hole*110}%, #000 ${hole*110+.8}%)`;
      for(const mark of ink){
        mark.style.opacity=range(t,.40,.48)*(1-hole);
        mark.style.transform=`scale(${1.75-ease(stamp)*.75}) rotate(-12deg)`;
      }
      fresh.forEach((pin,index)=>posePin(pin,.18*(1-ease(range(t,.53,.71))),0,0,(index%3-1)*.025,range(t,.49,.58)));
    }

    if(mode==='cart'){
      const x=cartXAt(t);
      cart.position.set(x,deck,cartZ);
      wheels.forEach(wheel=>wheel.rotation.z=-x/.23);
      const bodyRock=brakeRock(t,cartStop,.135);
      chassis.position.y=-.055*Math.max(0,bodyRock);
      chassis.rotation.z=-11*bodyRock*Math.PI/180;
      canopy.rotation.z=-8*brakeRock(t,cartStop+.025,.16)*Math.PI/180;

      const z=ballZAt(t);
      const drop=dropAt(t);
      const height=trayHeight*(1-drop*drop);
      ball.visible=true;
      ball.scale.setScalar(cartBallScale);
      ball.position.set(ballXAt(z,x),deck+cartBallRadius+height,z);
      trayPoint.set(trayBallX,cartBallRadius+trayHeight,z-cartZ);
      trayShift.copy(trayPoint).applyQuaternion(chassis.quaternion).add(chassis.position).sub(trayPoint);
      ball.position.addScaledVector(trayShift,1-ease(range(t,.27,ballLeavesTray)));
      ball.rotation.set(-.48+(z-readyZ)/cartBallRadius,.24,.12);

      cargo.forEach((model,color)=>model.visible=t<=departureTimes[color]);
      fresh.forEach((pin,i)=>{
        const departure=departureFor(pin,i);
        const delivery=range(t,departure,departure+deliveryDuration);
        const fly=ease(delivery);
        const fromX=parkedX+(pin.color-1)*.57;
        posePin(pin,.85*(1-fly)+Math.sin(fly*Math.PI)*.75,(fromX-pin.x)*(1-fly),(cartZ+.16-pin.z)*(1-fly),
          Math.sin(fly*Math.PI)*.18,mix(cargoPinScale,deliveredPinScale,fly));
        pin.mesh.visible=delivery>0;
      });
    }

    if(mode==='wave'){
      const sweep=ease(range(t,.09,.86));
      const front=mix(-5.10,4.9,sweep);
      wave.position.set(0,deck+.019,front);
      wave.material.opacity=.80*Math.sin(Math.PI*range(t,.09,.87));
      fresh.forEach(pin=>{
        const wake=ease(range(front-pin.z-pin.color*.50,-.18,.75));
        posePin(pin,mix(-.15,0,wake),0,0,(1-wake)*.20,mix(.05,1,wake));
        pin.mesh.visible=wake>0;
      });
      ballEntry=ease(range(t,.66,.96));
    }

    if(mode!=='cart'){
      ball.visible=ballEntry>.001;
      ball.scale.setScalar(1);
      ball.position.set(.62*(1-ballEntry),deck+.34,mix(5.25,3.04,ballEntry));
      ball.rotation.set(-1.9+ballEntry*4.4,.24,.12);
    }
    updateDust(trailDust,t);
    updateDust(landingDust,t);
    updateDust(wheelDust,t);
    updateDust(brakeDust,t);
    renderer.render(scene,camera);
  }

  function resize(){
    const {width,height}=canvas.getBoundingClientRect();
    renderer.setSize(width,height,false);
    camera.aspect=width/height;
    camera.updateProjectionMatrix();
    render(time);
  }
  function pause(){
    cancelAnimationFrame(frame);
    playing=false;
    play.textContent='▶ Oynat';
  }
  function run(from){
    pause();
    poster=false;
    playing=true;
    if(matchMedia('(max-width:700px)').matches)canvas.scrollIntoView({block:'center'});
    play.textContent='Ⅱ Duraklat';
    const began=performance.now()-from;
    function update(now){
      render(now-began);
      if(time<durations[mode])frame=requestAnimationFrame(update);
      else pause();
    }
    render(from);
    frame=requestAnimationFrame(update);
  }

  choices.forEach(button=>button.addEventListener('click',()=>{
    mode=button.dataset.mode;
    choices.forEach(choice=>choice.setAttribute('aria-pressed',String(choice===button)));
    run(0);
  }));
  play.addEventListener('click',()=>playing?pause():run(poster||time>=durations[mode]?0:time));
  restart.addEventListener('click',()=>run(0));
  slider.addEventListener('input',()=>{pause();poster=false;render(Number(slider.value));});
  new ResizeObserver(resize).observe(canvas);
  resize();
  status.hidden=true;
  play.disabled=restart.disabled=false;
}

preview().catch(error=>{
  console.error(error);
  status.textContent='3D önizleme açılamadı. WebGL destekleyen bir tarayıcıda tekrar aç.';
});
