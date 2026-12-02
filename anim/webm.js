// Minimal, in-repo VP9-only WebM writer. Explicit microsecond PTS; no wall-clock recorder.
(function(root){
 'use strict';
 const bytes=(...x)=>new Uint8Array(x),text=s=>new TextEncoder().encode(s);
 function join(parts){const out=new Uint8Array(parts.reduce((n,p)=>n+p.length,0));let at=0;for(const p of parts){out.set(p,at);at+=p.length;}return out;}
 function uint(n){let length=1;while(n>=Math.pow(256,length))length++;let out=new Uint8Array(length);for(let i=length-1;i>=0;i--){out[i]=n%256;n=Math.floor(n/256);}return out;}
 function size(n){let width=1;while(n>=Math.pow(2,7*width)-1)width++;const out=new Uint8Array(width);for(let i=width-1;i>=0;i--){out[i]=n%256;n=Math.floor(n/256);}out[0]|=1<<(8-width);return out;}
 function id(hex){return bytes(...hex.match(/../g).map(x=>parseInt(x,16)));}
 function el(hex,data){return join([id(hex),size(data.length),data]);}
 const u=(id,n)=>el(id,uint(n)),str=(id,s)=>el(id,text(s));
 function f64(n){const out=new Uint8Array(8);new DataView(out.buffer).setFloat64(0,n,false);return out;}
 function mux(chunks,width,height,fps,duration){
  chunks=chunks.slice().sort((a,b)=>a.timestamp-b.timestamp);
  const header=el('1a45dfa3',join([u('4286',1),u('42f7',1),u('42f2',4),u('42f3',8),str('4282','webm'),u('4287',4),u('4285',2)]));
  const info=el('1549a966',join([u('2ad7b1',1000),str('4d80','Codex deterministic author'),str('5741','Codex deterministic author'),el('4489',f64(duration*1e6))]));
  const track=el('ae',join([u('d7',1),u('73c5',1),u('83',1),str('86','V_VP9'),u('23e383',Math.round(1e9/fps)),el('e0',join([u('b0',width),u('ba',height)]))]));
  const clusters=chunks.map(c=>el('1f43b675',join([u('e7',c.timestamp),el('a3',join([bytes(0x81,0,0,c.key?0x80:0),c.data]))])));
  return join([header,el('18538067',join([info,el('1654ae6b',track),...clusters]))]);
 }
 root.StartupWebM={mux};
})(globalThis);
