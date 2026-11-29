const fs=require('fs'),path=require('path'),vm=require('vm');
const {createCanvas,loadImage,Path2D}=require(process.env.PINPOP_CANVAS_MODULE||'@napi-rs/canvas');
const root=process.cwd(),assets=path.join(root,'Assets/Resources/StartupReference'),out=process.argv[2]||'/tmp/pinpop-splash-render/frames';fs.mkdirSync(out,{recursive:true});
const html=fs.readFileSync(path.join(root,'Documentation/References/PinPopSplash/pinpop-splash.html'),'utf8');
const start=html.indexOf('function createPinpopBall('),end=html.indexOf('\n(() => {\n    const frame',start);
const code=html.slice(start,end)+';({pose:pinpopMotion,ball:createPinpopBall,pennants:drawPennants})';
const engine=vm.runInNewContext(code,{document:{createElement:()=>createCanvas(300,150)},Path2D});
(async()=>{
 const [background,pin,p,npop,sub]=await Promise.all(['background.jpeg','pin.png','logo-p.png','logo-npop.png','subtitle-en.png'].map(file=>loadImage(path.join(assets,file))));
 // Tight alpha bounds remove the generator's transparent padding without altering the artwork.
 const sc=createCanvas(sub.width,sub.height),sx=sc.getContext('2d');sx.drawImage(sub,0,0);const data=sx.getImageData(0,0,sub.width,sub.height).data;let x0=sub.width,y0=sub.height,x1=0,y1=0;
 for(let y=0;y<sub.height;y++)for(let x=0;x<sub.width;x++)if(data[(y*sub.width+x)*4+3]>4){x0=Math.min(x0,x);x1=Math.max(x1,x);y0=Math.min(y0,y);y1=Math.max(y1,y);}
 const canvas=createCanvas(830,1896),ctx=canvas.getContext('2d'),paintBall=engine.ball(384),board=new Path2D('M126 1027 H702 L787 1295 H41 Z');
 const letterH=174.3,pW=356/411*letterH,nW=1154/407*letterH,gap=5.395,slotW=.333*letterH,left=(830-pW-nW-slotW-2*gap)/2,top=1895*.21;
 const target={x:left+pW+gap+slotW/2,y:top+letterH+2*(.9*letterH/298),scale:.9*letterH/298};
 function shadow(x,y,w,h,a){ctx.save();ctx.translate(x,y);ctx.scale(w,h);const g=ctx.createRadialGradient(0,0,0,0,0,1);g.addColorStop(0,`rgba(88,37,14,${a})`);g.addColorStop(.42,`rgba(106,50,17,${a*.63})`);g.addColorStop(.78,`rgba(112,53,23,${a*.19})`);g.addColorStop(1,'rgba(112,53,23,0)');ctx.fillStyle=g;ctx.fillRect(-1,-1,2,2);ctx.restore();}
 function drawPin(pose){ctx.save();ctx.translate(pose.x,pose.y);ctx.rotate(pose.angle);ctx.scale(pose.scale/Math.sqrt(pose.stretch),pose.scale*pose.stretch);ctx.drawImage(pin,-60,-304);ctx.restore();}
 for(let frame=0;frame<214;frame++){
  const time=Math.min(3.55,frame/60),pose=engine.pose(time,target);ctx.drawImage(background,0,0,830,1895);engine.pennants(ctx,background,time);
  ctx.save();ctx.clip(board);if(pose.pin.shadow>0)shadow(257,1138,68+18*(1-pose.pin.shadow),18+6*(1-pose.pin.shadow),.47*pose.pin.shadow);
  if(pose.ball.visible){shadow(pose.ball.x+pose.ball.radius*.19,pose.ball.y,pose.ball.radius*.98,pose.ball.radius*.27,.48);shadow(pose.ball.x,pose.ball.y-1,pose.ball.radius*.54,pose.ball.radius*.09,.25);}ctx.restore();
  if(pose.ball.y<pose.pin.y){paintBall(ctx,pose.ball);drawPin(pose.pin);}else{drawPin(pose.pin);paintBall(ctx,pose.ball);}
  ctx.drawImage(p,left,top,pW,letterH);ctx.drawImage(npop,left+pW+gap+slotW+gap,top,nW,letterH);
  ctx.save();ctx.globalAlpha=pose.subtitleReveal;const w=689,h=(y1-y0+1)/(x1-x0+1)*w;ctx.drawImage(sub,x0,y0,x1-x0+1,y1-y0+1,(830-w)/2,top+letterH+gap+(1-pose.subtitleReveal)*6,w,h);ctx.restore();
  fs.writeFileSync(path.join(out,String(frame).padStart(4,'0')+'.png'),canvas.toBuffer('image/png'));
  if(frame===0||frame===213)fs.writeFileSync(path.join(assets,frame===0?'opening-start.png':'opening-end.png'),canvas.toBuffer('image/png'));
  if(frame%60===0)console.log('rendered',frame);
 }
 fs.writeFileSync(path.join(out,'motion.json'),JSON.stringify({fps:60,frames:214,width:830,height:1896,target,impact:1.15,launch:1.26,seat:2.14,duration:3.55},null,2));
})();
