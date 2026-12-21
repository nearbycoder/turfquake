// Original percussion, riffs and game sounds synthesized offline for small
// WebGL and mobile builds. No sample packs or platform synthesizers required.
import {writeFileSync, mkdirSync} from 'node:fs'
const root='Assets/Resources/Audio/'
mkdirSync(root,{recursive:true})
const hz=32000,tau=Math.PI*2, sin=x=>Math.sin(tau*x)
let seed=911947
const rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/2147483648-1)
const env=(x,a=.01,d=8)=>Math.min(1,x/a)*Math.exp(-x*d)
let wave
function init(duration){wave=new Float32Array(Math.round(duration*hz))}
function mix(start,len,sample){
  const index=Math.floor(start*hz)
  let last=0
  for(let j=0;j<len*hz;j++){
    const k=(j+index)%wave.length
    const x=j/hz
    wave[k]+=sample(x,j,last)*(Math.min(1,(len-x)*210))
    last=wave[k]
  }
}
function save(name,volume=.93,drive=1) {
  const wav=Buffer.alloc(44+wave.length*2)
  wav.write('RIFF'); wav.writeUInt32LE(wav.length-8,4); wav.write('WAVEfmt ',8)
  wav.writeUInt32LE(16,16);wav.writeUInt16LE(1,20);wav.writeUInt16LE(1,22)
  wav.writeUInt32LE(hz,24);wav.writeUInt32LE(hz*2,28);wav.writeUInt16LE(2,32);wav.writeUInt16LE(16,34)
  wav.write('data',36);wav.writeUInt32LE(wave.length*2,40)
  let peak=.001, dc=0
  for(let i=0;i<wave.length;i++){
    dc+=.003*(wave[i]-dc)
    wave[i]=Math.tanh((wave[i]-dc)*drive)
    peak=Math.max(Math.abs(wave[i]),peak)
  }
  for(let i=0;i<wave.length;i++)wav.writeInt16LE(Math.round(wave[i]*volume*32767/peak),44+i*2)
  writeFileSync(root+name+'.wav',wav)
}
function noise(freq){
  let a=0,b=0
  const k=1-Math.exp(-tau*freq/hz)
  return ()=>{a+=(rand()-a)*k;b+=(a-b)*k;return b}
}
function tone(t,length,f,v,decay=4){
  mix(t,length,x=>(sin(x*f)+.16*sin(x*f*2))*env(x,.004,decay)*v)
}
function splash(t,len,gain){
  const lo=noise(2010),mid=noise(4340)
  mix(t,len,x=>(rand()*.31+lo()*.63+mid()*.4)*env(x,.006,6/len)*gain)
}
function kick(t,vol=1){
  const snap=noise(4600)
  mix(t,.42,x=>vol*(sin(49*x+2.39*(1-Math.exp(-53*x)))*env(x,.001,10)
    +.24*snap()*env(x,.001,66)))
}
function snare(t,vol=1) {
  const fizz=noise(7500), air=noise(1400)
  mix(t,.28,x=>vol*(.48*sin(189*x+.7*(1-Math.exp(-83*x)))*env(x,.001,29)+(fizz()*.72+air()*.79)*env(x,.001,17)))
  splash(t+.017,.245,.34*vol)
}
function hat(t,gain,open=false){
  let prev=0
  mix(t,open?.22:.08,x=>{
    const n=rand(),diff=n-prev;prev=n
    return gain*(diff*.66+sin(7700*x)*sin(5500*x)*.27)*env(x,.001,open?21:95)
  })
}
const beat=60/128,step=beat/4,bar=beat*4
const pitch=n=>440*2**((n-69)/12)
function bass(t,n,len,v){
  let f=pitch(n),smooth=0
  mix(t,len,x=>{
    let a=x*f+.04*sin(4*x)
    const pick=sin(a)+.54*sin(2*a)+.25*sin(3*a)+.17*sin(a*5)
    smooth+=(Math.tanh(pick*2.25)-smooth)*(.07+.47*Math.exp(-17*x))
    return v*(.73*smooth+.44*sin(a))*env(x,.006,2.8)*Math.min(1,(len-x)*34)
  })
}
function chord(t,n,len,v) {
  const f=pitch(n)
  let lp=0,hp=0
  mix(t,len,x=>{
    let phase=x*f+.013*sin(x*5)
    let z=(phase%1-.5)+((phase*1.498)%1-.5)+((phase*2.01)%1-.5)*.68
    lp+=(z-lp)*.23;hp+=(lp-hp)*.044
    return Math.tanh((lp-hp)*3.1)*v*env(x,.007,2.4)*Math.min(1,(len-x)*29)
  })
}
function brass(t,n,len,v){
  let f=pitch(n)
  mix(t,len,x=>{
    let a=f*x-.088*(1-Math.exp(-93*x))+.018*sin(x*5.4)
    return v*(sin(a)*.69+sin(a*2)*.42+sin(a*3)*.24+sin(a*4)*.09)*env(x,.018,1.7)*Math.min(1,(len-x)*15)
  })
}
// 16-bar breakbeat. Syncopated E minor bass, fifths and a brass answer.
init(16*bar)
for(let j=0;j<16;j++){
  let t=j*bar
  let n=[28,28,31,26,28,28,31,33,28,28,31,26,36,35,31,26][j]
  let stops=j===7 || j===15
  for(let s=0;s<16;s++){
    const at=t+(s+(s%2)*.067)*step
    if(stops && s>=12){
      snare(at,s===12?.62:.24);continue
    }
    if([0,3,6,10].includes(s) || (s===14 && j%2))kick(at,.82)
    if(s===4 || s===12)snare(at,.82)
    if(s===7 || s===15)snare(at,.12)
    hat(at,s%2===0?.16:.06,s===10)
  }
  for(const [s,d,k] of [[0,2.6,0],[3,2,0],[6,2.7,12],[9,1,7],[10,2,0],[13,1.5,10],[15,.86,7]]){
    if(stops && s>10) continue
    bass(t+s*step,n+k,d*step,.45)
    if([0,6,10,13].includes(s))chord(t+s*step,n+12+k%12,d*step,.19)
  }
  if(j%4===0)splash(t,.88,.37)
  if(j%4===3)for(let k=0;k<4;k++)tone(t+step*(12+k),.124,pitch(n+12-k*2),.18,19)
  if(j>=4 && j<=11){
    const melody=[ [0,64,3],[5,62,1],[6,59,3],[10,62,2],[13,64,2] ]
    const reply=[ [1,67,2],[4,64,5],[10,59,3] ]
    for(const [s,note,d] of j%2?reply:melody){
      let q=note+(j===6 || j===10?-2:0)
      brass(t+s*step,q,step*d,.16)
      brass(t+(s+3)*step,q,step*d,.041)
    }
  }
}
save('Faultline',.82,1.35)
for(let i=0;i<3;i++){
  init(.69)
  const rumble=noise(260),crunch=noise(1690),snap=noise(6300)
  let shift=.9+i*.15
  mix(0,.67,x=>1.14*sin((x*49+2.6*(1-Math.exp(-49*x)))*shift)*env(x,.002,13)
    +rumble()*3.2*env(x,.009,10)+crunch()*1.08*env(x,.002,19)+snap()*.81*env(x,.001,73))
  splash(.038,.33,.7)
  tone(.036,.14,147+i*21,.25,39)
  tone(.069,.44,75+i*5,.57,13)
  save('Impact'+i,.96,1.66)
}
init(.58)
for(const t of [0,.055,.112])for(const f of [1987,2207,2365])
  mix(t,.392,x=>sin(f*x+sin(x*31)*.07)*env(x,.017,5)*(1+.27*sin(x*47))*(t?.185:.76))
save('Whistle',.64)
init(.49)
let n=noise(1121)
mix(0,.45,x=>(n()+.13*sin(x*590-470*x*x))*Math.sin(Math.PI*x/.45)**3)
save('Air',.8)
init(.36)
splash(.005,.15,.88);tone(.012,.27,136,.59,27);kiss()
function kiss(){tone(.04,.16,291,.16,35)}
save('Catch')
init(.18);tone(0,.075,472,.9,61);tone(.035,.142,703,.72,35);hat(0,.46);save('Tick',.66)
init(.44);kick(0,.44);[330,440,659,988].forEach((f,i)=>tone(i*.045,.26,f,.51,16));save('Lock',.74)
init(1.47)
for(let i=0;i<10;i++){tone(.05*i,.67,pitch([52,55,59,62,64][i%5]+(i>=5?12:0)),.51,7)}
kick(.18,.45);splash(.12,.7,.51);save('Charge')
init(2.16)
for (let f of [132,165,198]){
  for(let k=1;k<7;k++)mix(0,1.98,x=>sin(x*f*k+.061*sin(3.6*x))*env(x,.025,1.23)*Math.min(1,(1.98-x)*5)/(k+.5))
}
save('Horn',.86,1.3)
init(2.54)
for(let [s,n,d] of [[0,52,1],[1,52,1],[2,59,1],[3,64,3],[7,62,1],[8,64,5]]){
  for(let k of [0,7,12])brass(.159*s,n+k,d*.159,.59)
  if(s%2===0)kick(.159*s,.73)
}
snare(.159*3,.57);splash(.159*8,.83,.5)
save('Score',.87)
init(.37)
const hi=noise(970)
mix(0,.28,x=>(.9*hi()+.65*sin(134*x+sin(x*246)*.33)+.31*sin(657*x)+.23*sin(1232*x))*env(x,.026,16))
splash(.04,.22,.33)
save('Hut',.74)
function fans(length,cheer) {
  init(length)
  const top=noise(3640), body=noise(660), low=noise(265)
  mix(0,length,x=>(.36*top()+body()*1.2+low()*1.53)*(.89+.105*sin(x*.625))*(cheer?env(x,.19,.51):1))
  for(let i=0;i<450;i++) {
    const t=(rand()+1)*.5*(cheer?.77:length)
    const f=350+rand()*227
    let v=.032+rand()*.013
    mix(t,.49+rand()*.22,x=>v*(sin(f*x+2.4*sin(1.17*x))+.74*sin(2*f*x+3.1*sin(1.9*x)))*env(x,.088,6))
  }
  if(!cheer)for(let i=0;i<3200;i++){
    let u=i/3200
    wave[i]=wave[i]*u+wave[i+wave.length-3200]*(1-u)
  }
}
fans(8,false);save('Crowd',.76)
fans(4,true);save('Roar',.92)
