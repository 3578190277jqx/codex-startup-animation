(function(root){
 'use strict';
 const W=1280,H=720,FPS=60,DURATION=3.05,COUNT=183;
 const clamp=x=>Math.max(0,Math.min(1,x));
 const expo=x=>x>=1?1:1-Math.pow(2,-10*clamp(x));
 const mix=(a,b,f)=>a+(b-a)*f;
 function frame(time){
  const t=Math.max(0,Math.min(DURATION,time));let s=1,dx=0,dy=0;
  if(t<.3){dx=2*Math.sin(t*17);dy=1.3*Math.sin(t*11);}
  else if(t<.6)s=mix(1,.94,expo((t-.3)/.3));
  else if(t<.85)s=mix(.94,.8,(t-.6)/.25);
  else if(t<1.6)s=mix(.8,.55,(t-.85)/.75);
  else if(t<1.9)s=.55;
  else if(t<2)s=mix(.55,.6,expo((t-1.9)/.1));
  else s=mix(.6,1,expo((t-2)/(DURATION-2)));
  if(t>=179/FPS)s=1;
  const rect=[(W-W*s)/2+dx,(H-H*s)/2+dy,W*s,H*s];
  return {t,scale:s,rect,contentTime:t>=1.6&&t<1.9?1.6:t,code:t<.60,
   flash:t>=51/FPS&&t<53/FPS,split:t>=115/FPS&&t<116/FPS,
   sweep:t>=.9&&t<1.6?(t-.9)/.7:null};
 }
 function keyframes(){
  const points=new Set([0,.3,.6,.62,.85,1.6,1.9,2,DURATION]);
  for(let i=0;i<COUNT;i++)if(i>=114||i%2===0)points.add(i/FPS);
  return Array.from(points).sort((a,b)=>a-b).map(t=>({t,rect:frame(t).rect}));
 }
 const api={W,H,FPS,DURATION,COUNT,expo,frame,keyframes};
 if(typeof module!=='undefined')module.exports=api;root.StartupTimeline=api;
})(typeof globalThis!=='undefined'?globalThis:window);
