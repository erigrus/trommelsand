const fs=require('fs'), {execFileSync}=require('child_process');
const buf=execFileSync('ffmpeg',['-v','error','-i','../audio/trommelsand.mp3','-ac','1','-ar','24000','-f','f32le','-'],{maxBuffer:64000000})
const wave=new Float32Array(buf.buffer,buf.byteOffset,buf.byteLength/4)
function band(freq,q){
 const w=2*Math.PI*freq/24000,b=Math.sin(w)/(2*q),g=b/(1+b),a=2*Math.cos(w)/(1+b),c=(b-1)/(b+1);
 let u=0,v=0,sum=0,E=[]
 for(let i=0;i<wave.length;i++){
 let z=g*(wave[i]-(wave[i-2]||0))+a*u+c*v;v=u;u=z;sum+=z*z
 if(i%240==239){E.push(Math.sqrt(sum/240));sum=0}
 }
 let mx=E.slice().sort((a,b)=>a-b)[Math.floor(.99*E.length)]
 return E.map(x=>x/mx)
}
const lo=band(68,1.8),sub=band(51,2),sn=band(202,3),body=band(770,.75),tre=band(8300,1.3),snap=band(3700,1.2)
function detect(e,min,span){
 let d=e.map((x,i)=> (x+(e[i+1]||0)+(e[i+2]||0))/3-.76*((e[i-2]||0)+(e[i-3]||0)+(e[i-4]||0)+(e[i-5]||0))/4)
 return d.flatMap((x,i)=>x>min&&x==Math.max(...d.slice(Math.max(0,i-span),i+span+1))?[i/100]:[])
}
const kick=detect(lo.map((x,i)=>.72*x+.28*sub[i]),.40,10).filter(t=>t>=17.3&&t<314.7)
const snare=detect(sn.map((x,i)=>x*.66+snap[i]*.34),.47,12)
const hat=detect(tre,.31,7)
const notes=detect(body,.22,10)
let cuts=Array.from(fs.readFileSync('../docs/02-storyboard.md','utf8').matchAll(/^\| (\d\d[a-z]?) \| (\d):(\d+\.\d) \| (\S+) \| [^|]+\| (.*) \|/gm),([,id,m,s,bar,shot],i)=>({i,id,frame:Math.round((60*m+Number(s))*25),bar,shot}))
if(cuts.length!==58) throw Error('Expected the 58 storyboard cuts. Check docs/02-storyboard.md before rendering.')
// Give the planting gesture a lead-in. The first strike stays at 129.462 s.
cuts.find(c=>c.id==='07c').frame=Math.round(129.12*25)
fs.mkdirSync('out',{recursive:true})
let beats=Array.from({length:74*4},(_,i)=>1.462+i*60/105).concat(Array.from({length:53*4},(_,i)=>170.49+i*60/87.5))
fs.writeFileSync('out/edit.json',JSON.stringify({frames:Math.ceil(wave.length/960),cuts,beats,kick,snare,hat,notes},null,2))
fs.writeFileSync('out/bands.bin',Buffer.from(new Float32Array(body.flatMap((x,i)=>[x,tre[i],lo[i]])).buffer))
console.log(cuts.length,'cuts and',kick.length,'low-end hits. Wrote out/edit.json and out/bands.bin.')
