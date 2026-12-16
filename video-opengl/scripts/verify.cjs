const {execFileSync,spawn}=require("child_process")
const f="out/Trommelsand.mp4"
const {frames,cuts}=require('../out/edit.json')
function pcm(file){
 const p=execFileSync("ffmpeg",["-v","error","-i",file,"-map","0:a:0","-ar","12000","-ac","1","-f","f32le","-"],{maxBuffer:24e6})
 return new Float32Array(p.buffer,p.byteOffset,p.byteLength/4)
}
let a=pcm('../audio/trommelsand.mp3'),b=pcm(f)
for(let t of [0,80,160,240,310]){
 let x=0,y=0,z=0;
 for(let k=t*12000;k<(t+10)*12000;k++){x+=a[k]*a[k];y+=b[k]*b[k];z+=a[k]*b[k]}
 console.log('Audio correlation at '+t+' s', (z/Math.sqrt(x*y)).toFixed(5))
}
const proc=spawn("ffmpeg",["-v","error","-xerror","-i",f,"-vf","scale=96:54:flags=area,format=gray","-f","rawvideo","-"],{stdio:['ignore','pipe','inherit']})
let rem=Buffer.alloc(0),last,i=0,blacks=[],jumps=[],stills=[]
const size=96*54
proc.stdout.on('data',data=>{
 rem=Buffer.concat([rem,data])
 while(rem.length>=size){
 const x=rem.subarray(0,size)
 let sum=0,d=0
 for(let k=0;k<size;k++){sum+=x[k];if(last)d+=Math.abs(x[k]-last[k])}
 if(sum/size<.85)blacks.push(i)
 if(d/size>48&&!cuts.some(c=>c.frame===i))jumps.push(i/25)
 if(d/size<.35&&sum/size>5)stills.push(i/25)
 i++;last=x;rem=rem.subarray(size)
 }
})
proc.on('close',status=>{
 console.log({status,decoded:i,expected:frames,blacks,jumps,stills:stills.slice(0,30)})
 const breakFrames=Array.from({length:21},(_,j)=>7070+j)
 if(status||i!==frames||breakFrames.some(k=>!blacks.includes(k))||
    blacks.some(k=>k>60&&k<8000&&!breakFrames.includes(k)))process.exitCode=1
})
