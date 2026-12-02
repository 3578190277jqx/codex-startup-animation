const assert=require('node:assert/strict');
const T=require('./timeline.js');
assert.equal(T.COUNT,183);assert.equal(T.COUNT/T.FPS,3.05);
for(const [t,w]of [[0,1280],[.3,1280],[.6,1203.2],[.85,1024],[1.6,704],[1.9,704],[2,768],[3.05,1280]])assert.ok(Math.abs(T.frame(t).rect[2]-w)<.00001,`width ${t}`);
assert.deepEqual(T.frame(1.65).rect,T.frame(1.85).rect);
assert.equal(T.frame(1.65).contentTime,T.frame(1.85).contentTime);
for(let i=179;i<183;i++)assert.deepEqual(T.frame(i/60).rect,[0,0,1280,720]);
const keys=T.keyframes();for(let i=1;i<keys.length;i++)assert.ok(keys[i].t>keys[i-1].t);
let maxError=0;
for(let i=38;i<120;i++){
 const t=i/60;let a=keys[0],b=keys[0];for(const k of keys){if(k.t<=t)a=k;else{b=k;break}b=a;}
 const f=b.t>a.t?(t-a.t)/(b.t-a.t):0;
 for(let j=0;j<4;j++)maxError=Math.max(maxError,Math.abs(a.rect[j]+(b.rect[j]-a.rect[j])*f-T.frame(t).rect[j]));
}
assert.ok(maxError<.01,`tracked-frame mismatch ${maxError}`);
assert.equal(T.frame(51/60).flash,true);assert.equal(T.frame(52/60).flash,true);assert.equal(T.frame(53/60).flash,false);
console.log(`PASS deterministic timeline: 183 frames, 3.05s, ${keys.length} keys, linear tracking maxError=${maxError.toFixed(6)}px`);
