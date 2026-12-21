import {readFileSync,writeFileSync,readdirSync} from 'node:fs'
import {spawnSync} from 'node:child_process'
import {join} from 'node:path'

const dir=process.env.TQ_REEL || 'Builds/Reel'
const frames=readdirSync(dir).filter(f=>/^\d{4}\.jpg$/.test(f)).length
if(frames!==563) throw new Error('Render the full sequence with Turfquake.Editor.Reel.Render first')
const rate=32000
const audio=new Float32Array(Math.round(frames*rate/30))
function mix(frame,name,level,loop=false) {
  const wav=readFileSync('Assets/Resources/Audio/'+name+'.wav')
  if(wav.readUInt32LE(24)!==rate || wav.readUInt16LE(22)!==1) throw new Error(name+' sample format')
  const start=Math.round(frame/30*rate),length=(wav.length-44)/2
  for(let i=0;start+i<audio.length&&(loop||i<length);i++)
    audio[start+i]+=level*wav.readInt16LE(44+2*(i%length))/32768
}
mix(0,'Faultline',.64)
mix(0,'Crowd',.22,true)
for(const line of readFileSync(join(dir,'mix.txt'),'utf8').trim().split(/\r?\n/)){
  const [frame,clip,gain]=line.split(' ')
  mix(+frame,clip,+gain*.86)
}
for(let i=0;i<audio.length;i++)
  audio[i]=Math.tanh(1.11*audio[i])*Math.min(1,(audio.length-i)/(rate*.39),i/(rate*.007))
writeFileSync(join(dir,'audio.f32'),Buffer.from(audio.buffer))
const proc=spawnSync('ffmpeg',[
  '-y','-v','error','-framerate','30','-i',join(dir,'%04d.jpg'),'-f','f32le','-ar',String(rate),'-ac','1',
  '-i',join(dir,'audio.f32'),'-c:v','libx264','-vf','scale=1280:720:flags=lanczos:in_range=full:out_range=limited:out_color_matrix=bt709',
  '-pix_fmt','yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-preset','slow',
  '-crf','20','-c:a','aac','-b:a','128k','-ar','48000','-movflags','+faststart','Site/art/turfquake.mp4'
],{stdio:'inherit'})
if(proc.error)throw proc.error
process.exitCode=proc.status
