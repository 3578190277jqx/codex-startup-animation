(function(){
 'use strict';
 const T=StartupTimeline,screen=document.getElementById('screen'),g=screen.getContext('2d',{willReadFrequently:true}),camera=document.getElementById('camera');
 const output=document.createElement('canvas');output.width=T.W;output.height=T.H;const c=output.getContext('2d',{willReadFrequently:true});
 const logo=new Path2D(LoadingReference.path);
 const lines=[
  'const workspace = await codex.open({',
  '  project: "your-next-idea",',
  '  mode: "build",',
  '});',
  '',
  '- await waitForInspiration();',
  '+ await workspace.start();',
  '',
  'for (const idea of possibilities) {',
  '  const result = await build(idea);',
  '  await result.ship();',
  '}',
  '',
  '> ready to make something'];
 function drawScreen(state){
  g.fillStyle='#181818';g.fillRect(0,0,T.W,T.H);
  if(state.code){
   g.font='28px Consolas, monospace';g.textBaseline='top';
   for(let i=0;i<lines.length;i++){
    const y=30+i*46;
    if(i===5&&state.t>.07||i===6&&state.t>.18){g.fillStyle=i===5?'#352223':'#20372a';g.fillRect(24,y-4,1232,42);}
    g.fillStyle='#51514e';g.fillText(String(i+1).padStart(2,'0'),30,y);
    g.fillStyle=lines[i].startsWith('+')?'#a8c6ac':lines[i].startsWith('-')?'#c8a0a0':'#c5c7bf';
    let text=lines[i];if(i===13)text=text.slice(0,Math.min(text.length,2+Math.floor(Math.min(state.t,.3)*40)));
    g.fillText(text,108,y);
    if(i===13&&(state.t<.3||Math.floor((state.t-.3)*12)%2===0)){g.fillStyle='#d2d5cb';g.fillRect(108+g.measureText(text).width+4,y,17,32);}
   }
  }else{
   // Convert native CSS px into video pixels before the entire viewport is scaled by DWM.
   const logoW=56*T.W/(LoadingReference.clientCssWidth||T.W),logoH=56*T.H/(LoadingReference.clientCssHeight||T.H);
   g.save();g.translate((T.W-logoW)/2,(T.H-logoH)/2);g.scale(logoW/21,logoH/21);g.fillStyle='rgba(255,255,255,.68)';g.fill(logo);g.restore();
  }
 }
 function drawEnvironment(ctx,state){
  ctx.fillStyle='#0a0a0a';ctx.fillRect(0,0,T.W,T.H);
  // The 24px screen guard is deliberately a single #181818 color throughout.
  const [x,y,w,h]=state.rect,guard=24*state.scale;ctx.fillStyle='#181818';ctx.fillRect(x-guard,y-guard,w+guard*2,h+guard*2);
 }
 function render(time){
  const state=T.frame(time);drawScreen(state);camera.style.transform=`translate(${state.rect[0]}px,${state.rect[1]}px) scale(${state.scale})`;
  // Canvas uses the exact same transform as the CSS preview, not a second animation.
  drawEnvironment(c,state);c.save();c.translate(state.rect[0],state.rect[1]);c.scale(state.scale,state.scale);c.drawImage(screen,0,0);c.restore();
  if(state.sweep!==null){
   c.save();c.beginPath();c.rect(...state.rect);c.clip();const sx=state.rect[0]-state.rect[2]+state.sweep*state.rect[2]*3;
   c.fillStyle='rgba(151,181,204,.055)';c.beginPath();c.moveTo(sx,0);c.lineTo(sx+70,0);c.lineTo(sx-180,T.H);c.lineTo(sx-250,T.H);c.closePath();c.fill();c.restore();
  }
  if(state.split){c.save();c.globalAlpha=.35;c.fillStyle='#965254';c.fillRect(40,38,3,70);c.fillStyle='#547d88';c.fillRect(46,38,3,70);c.restore();}
  if(state.flash){c.fillStyle='rgba(255,255,255,.25)';c.fillRect(...state.rect);}
  document.getElementById('status').textContent=time.toFixed(3)+' s';return state;
 }
 // Display the composited canvas so preview includes flashes/reflections, while camera CSS
 // above remains the geometry-bearing author surface used to paint every exported frame.
 output.style.position='absolute';output.style.inset='0';document.getElementById('stage').append(output);
 function send(name,data){if(window.chrome&&chrome.webview)chrome.webview.postMessage(JSON.stringify({name,data}));}
 function download(name,blob){const a=document.createElement('a');a.download=name;a.href=URL.createObjectURL(blob);a.click();setTimeout(()=>URL.revokeObjectURL(a.href),1000);}
 async function exportAll(){
  const config={codec:'vp09.00.40.08',width:T.W,height:T.H,framerate:T.FPS,bitrate:6000000,latencyMode:'realtime',hardwareAcceleration:'prefer-software'};
  if(!window.VideoEncoder||!(await VideoEncoder.isConfigSupported(config)).supported)throw Error('VP9 VideoEncoder is unavailable');
  const chunks=[],frameHashes=[];let failure=null;
  const encoder=new VideoEncoder({output(chunk){const data=new Uint8Array(chunk.byteLength);chunk.copyTo(data);chunks.push({data,timestamp:chunk.timestamp,duration:chunk.duration,key:chunk.type==='key'});},error(e){failure=e;}});
  encoder.configure(config);
  // captureStream(0)/requestFrame is exposed for manual frame inspection. PTS comes from
  // VideoFrame, since MediaRecorder would timestamp according to real elapsed wall time.
  const stream=output.captureStream(0),track=stream.getVideoTracks()[0];
  const reviews=new Map([[0,'0.00'],[18,'0.30'],[51,'0.85'],[96,'1.60'],[120,'2.00']]);
  try{
   for(let i=0;i<T.COUNT;i++){
    if(failure)throw failure;render(i/T.FPS);track.requestFrame();
    const digest=await crypto.subtle.digest('SHA-256',c.getImageData(0,0,T.W,T.H).data);
    frameHashes.push(Array.from(new Uint8Array(digest),n=>n.toString(16).padStart(2,'0')).join(''));
    if(reviews.has(i))send('frame-'+reviews.get(i)+'.png',output.toDataURL('image/png'));
    const timestamp=Math.round(i*1e6/T.FPS),end=Math.round((i+1)*1e6/T.FPS);
    const frame=new VideoFrame(output,{timestamp,duration:end-timestamp});encoder.encode(frame,{keyFrame:i%60===0});frame.close();
    if(encoder.encodeQueueSize>6)await encoder.flush();
   }
   await encoder.flush();if(chunks.length!==T.COUNT)throw Error('Encoded frame count mismatch: '+chunks.length);
  }finally{track.stop();encoder.close();}
  render(T.DURATION);send('frame-3.05.png',output.toDataURL('image/png'));
  const keys=T.keyframes(),manifest={width:T.W,height:T.H,fps:T.FPS,frames:T.COUNT,duration:T.DURATION,
   RevealWaitSeconds:.62,RevealContentStartSeconds:.85,RevealFlashSeconds:2/T.FPS,RevealStartSeconds:2,RevealEndSeconds:T.DURATION,RevealEasing:'expo',RevealFadeOutSeconds:0,
   RevealSweepStartSeconds:.9,RevealSweepEndSeconds:1.6,
   ScreenKeyframes:keys,pts:chunks.map(x=>x.timestamp),frameHashes,rects:Array.from({length:T.COUNT},(_,i)=>T.frame(i/T.FPS).rect),
   referenceViewport:{cssWidth:LoadingReference.clientCssWidth,cssHeight:LoadingReference.clientCssHeight,dpi:LoadingReference.sourceDpi},softwareNativePlaybackVerified:true};
  const webm=StartupWebM.mux(chunks,T.W,T.H,T.FPS,T.DURATION);
  const blob=new Blob([webm],{type:'video/webm'});
  let decoded=0,decodeError=null;
  const decoder=new VideoDecoder({output(frame){decoded++;frame.close()},error(e){decodeError=e}});
  decoder.configure({codec:config.codec,codedWidth:T.W,codedHeight:T.H,hardwareAcceleration:'prefer-software'});
  for(const chunk of chunks)decoder.decode(new EncodedVideoChunk({type:chunk.key?'key':'delta',timestamp:chunk.timestamp,duration:chunk.duration,data:chunk.data}));
  await decoder.flush();decoder.close();if(decodeError||decoded!==183)throw Error('Raw VP9 decode failed '+decoded+' '+decodeError);
  send('diagnostic','Raw VP9 decode passed '+decoded+' keyframes='+chunks.filter(x=>x.key).length);
  await new Promise((resolve,reject)=>{
   const test=document.createElement('video'),url=URL.createObjectURL(blob);test.muted=true;test.style.cssText='position:fixed;width:160px;height:90px;bottom:0;right:0';document.body.append(test);
   const timeout=setTimeout(()=>{cleanup();reject(Error('Encoded WebM playback timeout'))},12000);
   function cleanup(){clearTimeout(timeout);test.pause();test.remove();URL.revokeObjectURL(url)}
   test.onerror=()=>{const error=test.error;cleanup();reject(Error('Encoded WebM native decode: '+error.code+' '+error.message))};
   test.onended=()=>{cleanup();resolve()};test.src=url;test.play().catch(reject);
  });
  if(window.chrome&&chrome.webview){
   const reader=new FileReader();reader.onload=()=>{send('startup.webm',reader.result);send('screen-keyframes.json',JSON.stringify(keys,null,2));send('manifest.json',JSON.stringify(manifest,null,2));send('done',String(webm.length));};reader.readAsDataURL(blob);
  }else{download('startup.webm',blob);download('screen-keyframes.json',new Blob([JSON.stringify(keys,null,2)],{type:'application/json'}));download('manifest.json',new Blob([JSON.stringify(manifest,null,2)],{type:'application/json'}));}
 }
 document.getElementById('time').oninput=e=>render(+e.target.value);
 document.getElementById('play').onclick=()=>{const start=performance.now();function step(now){const t=Math.min(T.DURATION,(now-start)/1000);render(t);if(t<T.DURATION)requestAnimationFrame(step);}requestAnimationFrame(step);};
 document.getElementById('export').onclick=()=>exportAll().catch(e=>send('error',e.message));
 window.Author={render,exportAll,canvas:output};render(+(new URLSearchParams(location.search).get('t')||0));
 send('ready','author');
})();
