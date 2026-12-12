'use strict';

const canvas = document.querySelector('canvas');
const status = document.querySelector('.status');
const play = document.querySelector('#play');
const restart = document.querySelector('#restart');
const slider = document.querySelector('#time');
const output = document.querySelector('output');
const duration = 1100;
const impact = .35;
const cut = .63;
const tableTop = 1.25;
const ease = value => value * value * (3 - 2 * value);
const clamp = value => Math.max(0, Math.min(1, value));
const range = (value, min, max) => clamp((value-min)/(max-min));
const lerp = (start, end, t) => start+(end-start)*t;
const seconds = new Intl.NumberFormat('tr', {minimumFractionDigits:2, maximumFractionDigits:2});
let tickId = 0;
let playing = false;
let poster = true;
let time = 120;

async function startPreview() {
  const renderer = new THREE.WebGLRenderer({canvas, antialias:true, powerPreference:'high-performance'});
  renderer.setPixelRatio(Math.min(window.devicePixelRatio, 1.8));
  renderer.outputColorSpace = THREE.SRGBColorSpace;
  renderer.toneMapping = THREE.ACESFilmicToneMapping;
  renderer.toneMappingExposure = 1.19;
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFSoftShadowMap;
  renderer.autoClear = false;

  const loader = new THREE.TextureLoader();
  const {table,tents,assets} = window.strikeArt;
  const [wood, ...skins] = await Promise.all([assets.wood, ...assets.pinSkins].map(async source => {
    const image = await loader.loadAsync(source);
    image.colorSpace = THREE.SRGBColorSpace;
    image.anisotropy = Math.min(8,renderer.capabilities.getMaxAnisotropy());
    return image;
  }));
  wood.wrapS = wood.wrapT = THREE.RepeatWrapping;
  wood.repeat.set(.24,.24);
  const meshes = new WeakMap();
  const materials = new Map();

  function fromArt(model) {
    if (!meshes.has(model)) {
      const source = model.geometry;
      const geometry = new THREE.BufferGeometry();
      geometry.setAttribute('position', new THREE.Float32BufferAttribute(source.vertices,3));
      if (source.normals.length) geometry.setAttribute('normal', new THREE.Float32BufferAttribute(source.normals,3));
      else geometry.computeVertexNormals();
      if (source.uv.length) geometry.setAttribute('uv', new THREE.Float32BufferAttribute(source.uv,2));
      if (source.colors.length) geometry.setAttribute('color', new THREE.Float32BufferAttribute(source.colors,3));
      geometry.setIndex(source.indices);
      for (const group of source.groups) geometry.addGroup(group.start,group.count,group.material);
      const surface = model.materials.map(material => {
        if (materials.has(material.name)) return materials.get(material.name);
        const color = new THREE.Color(...material.color.slice(0,3));
        const common = {color, transparent:material.transparent, opacity:material.color[3],
          vertexColors:material.vertexColors, side:material.doubleSided ? THREE.DoubleSide : THREE.FrontSide};
        if (material.texture === 0) common.map = wood;
        const shader = material.unlit
          ? new THREE.MeshBasicMaterial(common)
          : new THREE.MeshStandardMaterial({...common, roughness:material.roughness, metalness:material.metalness});
        materials.set(material.name,shader);
        return shader;
      });
      meshes.set(model,[geometry,surface.length === 1 ? surface[0] : surface]);
    }
    const mesh = new THREE.Mesh(...meshes.get(model));
    mesh.position.fromArray(model.position);
    mesh.quaternion.fromArray(model.rotation);
    mesh.scale.fromArray(model.scale);
    mesh.castShadow = !model.materials[0].transparent;
    mesh.receiveShadow = true;
    return mesh;
  }

  const backdrop = document.createElement('canvas');
  backdrop.width=16; backdrop.height=256;
  const brush=backdrop.getContext('2d');
  const gradient=brush.createLinearGradient(0,0,0,256);
  gradient.addColorStop(0,'#514766');
  gradient.addColorStop(.53,'#c7949f');
  gradient.addColorStop(1,'#ffe1aa');
  brush.fillStyle=gradient;
  brush.fillRect(0,0,16,256);
  const sky = new THREE.CanvasTexture(backdrop);
  sky.colorSpace = THREE.SRGBColorSpace;

  function light(scene, shadow) {
    scene.add(new THREE.HemisphereLight('#fff1dd','#82609c',1.44));
    const sun = new THREE.DirectionalLight('#ffe0ab',2.35);
    sun.position.set(-4,8,3);
    sun.castShadow = shadow;
    sun.shadow.mapSize.set(768,768);
    sun.shadow.camera.left=-7; sun.shadow.camera.right=7;
    sun.shadow.camera.top=7; sun.shadow.camera.bottom=-7;
    sun.shadow.bias=-.00035; sun.shadow.normalBias=.015;
    scene.add(sun);
    const rim = new THREE.DirectionalLight('#b8d9ff',.74);
    rim.position.set(3,3,-4);
    scene.add(rim);
  }

  const profile = [[.15,0],[.185,.04],[.23,.14],[.265,.30],[.27,.45],[.245,.60],[.19,.75],[.13,.90],[.105,1.02],[.12,1.11],[.17,1.20],[.19,1.30],[.165,1.40],[.10,1.49],[.045,1.523],[0,1.53]];
  const pinGeometry = new THREE.LatheGeometry(profile.map(point=>new THREE.Vector2(...point)),40);
  const uv = pinGeometry.getAttribute('uv');
  const positions = pinGeometry.getAttribute('position');
  for(let i=0;i<uv.count;i++){
    // The PinPop coat follows the true height of the printed pin.
    uv.setXY(i,uv.getX(i),positions.getY(i)/1.53);
  }
  const pinMaterials = skins.map(map => new THREE.MeshPhysicalMaterial({
    map, roughness:.39, clearcoat:.28, clearcoatRoughness:.3,
  }));

  function pin(color,x,z) {
    const mesh = new THREE.Mesh(pinGeometry,pinMaterials[color]);
    mesh.position.set(x,tableTop,z);
    mesh.rotation.y=Math.PI;
    mesh.castShadow = true;
    mesh.receiveShadow = true;
    return mesh;
  }

  const ballGeometry = new THREE.SphereGeometry(.34,42,28);
  const ballColor = new THREE.MeshPhysicalMaterial({color:'#e64780',roughness:.28,clearcoat:.66,clearcoatRoughness:.21});
  const holeColor = new THREE.MeshStandardMaterial({color:'#412338',roughness:.69});
  const holeRim = new THREE.MeshStandardMaterial({color:'#a62d5a',roughness:.46});
  function ball() {
    const group = new THREE.Group();
    const body = new THREE.Mesh(ballGeometry,ballColor);
    body.castShadow=true;
    group.add(body);
    for (const [x,y,radius] of [[-.31,.43,.048],[.22,.48,.048],[-.04,.07,.057]]) {
      const direction=new THREE.Vector3(x,y,1).normalize();
      const drill = new THREE.Group();
      drill.position.copy(direction).multiplyScalar(.339);
      drill.quaternion.setFromUnitVectors(new THREE.Vector3(0,0,1),direction);
      drill.add(new THREE.Mesh(new THREE.CircleGeometry(radius,24),holeColor));
      drill.add(new THREE.Mesh(new THREE.TorusGeometry(radius,.007,7,24),holeRim));
      group.add(drill);
    }
    return group;
  }

  function course() {
    const scene=new THREE.Scene();
    scene.background=sky;
    scene.fog=new THREE.Fog('#cf9f9a',17,53);
    light(scene,true);
    const lawn=new THREE.Mesh(new THREE.PlaneGeometry(130,130),new THREE.MeshLambertMaterial({color:'#9eb77a'}));
    lawn.rotation.x=-Math.PI/2;
    lawn.receiveShadow=true;
    scene.add(lawn);
    for (const model of table) {
      const mesh = fromArt(model);
      mesh.position.z *= 1.12;
      mesh.scale.z *= 1.12;
      scene.add(mesh);
    }
    for (const [index,tent] of tents.entries()) {
      const stand=new THREE.Group();
      stand.position.set(index===0?-4.9:5.6,.0,index===0?-8:-11);
      stand.quaternion.fromArray(tent.rotation);
      stand.scale.fromArray(tent.scale).multiplyScalar(.92);
      for (const model of tent.meshes) stand.add(fromArt(model));
      scene.add(stand);
    }
    const leaves = new THREE.IcosahedronGeometry(1,2);
    const greens=['#6a8b63','#90ad66','#7f9b6c'].map(color=>new THREE.MeshLambertMaterial({color}));
    for(let i=0;i<9;i++){
      const tree=new THREE.Mesh(leaves,greens[i%greens.length]);
      tree.position.set(-17+4.3*i, .25, -16-(i%3)*2.5);
      tree.scale.set(4.8,2.0+(i%4)*.5,2.5);
      scene.add(tree);
    }
    const thread = new THREE.CatmullRomCurve3([
      new THREE.Vector3(-7,5,-7),new THREE.Vector3(0,3.8,-7.6),new THREE.Vector3(7,5,-7),
    ]);
    scene.add(new THREE.Mesh(new THREE.TubeGeometry(thread,24,.022,5,false),new THREE.MeshBasicMaterial({color:'#e8bc82'})));
    const flags = ['#fd7f88','#fcd172','#73d5c0','#be9ff4'];
    for(let i=1;i<15;i++){
      const root=thread.getPoint(i/15);
      const shape=new THREE.BufferGeometry();
      shape.setAttribute('position',new THREE.Float32BufferAttribute([-.31,0,0,.31,0,0,.05,-.52,.08],3));
      const flag=new THREE.Mesh(shape,new THREE.MeshBasicMaterial({color:flags[i%4],side:THREE.DoubleSide}));
      flag.position.copy(root);
      scene.add(flag);
    }
    return scene;
  }

  const first=course(), next=course();
  const pink=pin(0,0,-.70);
  first.add(pin(1,-1.29,-1.15),pink,pin(2,1.25,-1.19));
  const striker=ball();
  first.add(striker);
  const freshBall=ball();
  freshBall.position.set(0,tableTop+.34,3.5);
  next.add(freshBall);
  for (const [color,x,z] of [[1,-2,-2.3],[1,-1.35,-2.3],[2,1.65,-2.35],[2,2.3,-2.35],[0,-.25,-1.35],[0,.40,-1.35],[0,.07,-2.0],[2,1.98,-3.0],[1,-1.68,-3.0]]) {
    next.add(pin(color,x,z));
  }
  const reveal=new THREE.Scene();
  light(reveal,false);
  const coverPin=pin(0,0,0);
  reveal.add(coverPin);
  const camera=new THREE.PerspectiveCamera(45,1,.014,140);
  const nextCamera=new THREE.PerspectiveCamera(45,1,.014,140);
  const aim=new THREE.Vector3();
  const belly=new THREE.Vector3();
  const pose=new THREE.Vector3();
  const easing=new THREE.Vector3();
  const surfaceNormal=new THREE.Vector3();

  function incoming(t) {
    const roll=range(t,0,impact);
    const knee=t<impact ? 0 : ease(range(t,impact,cut));
    const speed=roll*roll;
    striker.position.set(lerp(.45,.05,speed)+.28*knee,tableTop+.34,lerp(2.4,-.14,speed)+knee*.20);
    striker.rotation.set(-speed*7.5 + knee*1.4,.25,-speed*.42);
    pink.position.set(.19*knee,tableTop+.07*Math.sin(knee*Math.PI),-.70+.48*knee);
    pink.rotation.set(.78*knee,Math.PI,-.13*knee);
    pink.updateMatrixWorld(true);
    belly.set(0,.44,0).applyMatrix4(pink.matrixWorld);
    // Move toward the actual surface, so the pin rather than an overlay covers the frame.
    const push=ease(range(t,impact,cut));
    pose.set(lerp(.27,-.05,speed),lerp(2.24,2.44,speed),lerp(3.85,2.93,speed));
    surfaceNormal.set(0,0,-1).applyQuaternion(pink.quaternion);
    easing.copy(belly).addScaledVector(surfaceNormal,.315);
    camera.position.copy(pose).lerp(easing,push);
    aim.set(0,1.80,-.33).lerp(belly,push);
    camera.lookAt(aim);
  }

  function draw(value) {
    time=Math.max(0,Math.min(duration,value));
    const t=time/duration;
    slider.value=Math.round(time);
    output.value=seconds.format(time/1000)+' sn';
    canvas.dataset.phase=t<impact?'shot':t<cut?'impact':t<.88?'cut':'board';

    renderer.clear();
    if (t<cut) {
      incoming(t);
      renderer.render(first,camera);
      return;
    }
    const entry=ease(range(t,cut,1));
    nextCamera.position.set(lerp(-.55,0,entry),lerp(8.65,10.15,entry),lerp(9.3,10.9,entry));
    nextCamera.lookAt(0,tableTop,-.25);
    renderer.render(next,nextCamera);

    if(t<.88) {
      incoming(cut);
      const leaving=ease(range(t,cut,.88));
      coverPin.position.copy(pink.position);
      coverPin.rotation.copy(pink.rotation);
      coverPin.position.x+=leaving*.93;
      coverPin.position.y-=leaving*.61;
      coverPin.rotation.z-=leaving*.32;
      renderer.clearDepth();
      renderer.render(reveal,camera);
    }
  }

  function resize() {
    const {width,height}=canvas.getBoundingClientRect();
    renderer.setSize(width,height,false);
    camera.aspect=nextCamera.aspect=width/height;
    camera.updateProjectionMatrix();
    nextCamera.updateProjectionMatrix();
    draw(time);
  }

  function stop() {
    cancelAnimationFrame(tickId);
    playing=false;
    play.textContent='▶ Oynat';
  }

  function run(from) {
    stop();
    playing=true;
    poster=false;
    play.textContent='Ⅱ Duraklat';
    const began=performance.now()-from;
    function step(now) {
      draw(now-began);
      if(time<duration)tickId=requestAnimationFrame(step);
      else stop();
    }
    tickId=requestAnimationFrame(step);
  }

  slider.addEventListener('input',()=>{stop();poster=false;draw(Number(slider.value));});
  play.addEventListener('click',()=>playing?stop():run(poster||time>=duration?0:time));
  restart.addEventListener('click',()=>run(0));
  new ResizeObserver(resize).observe(canvas);
  resize();
  status.hidden=true;
  play.disabled=restart.disabled=false;
}

startPreview().catch(error=>{
  console.error(error);
  status.textContent='3D önizleme açılamadı. WebGL destekleyen bir tarayıcıda tekrar aç.';
});
