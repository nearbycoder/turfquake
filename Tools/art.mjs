import {readFileSync, writeFileSync, mkdirSync} from 'node:fs'
import {createCanvas, GlobalFonts, loadImage} from '@napi-rs/canvas'
import {Resvg} from '@resvg/resvg-js'
import {svg, logo, word, emblem, bolt, badges} from './marks.mjs'
import sharp from 'sharp'
const out='Assets/Resources/', site='Site/art/'
mkdirSync(site,{recursive:true})
const png=(str,width)=>new Resvg(str,{fitTo:{mode:'width',value:width}}).render().asPng()
const put=(str,name)=>writeFileSync(site+name+'.svg',str)
const fonts = ['BarlowCondensed-BlackItalic','BarlowCondensed-Bold','Barlow-Bold','Anton-Regular']
fonts.forEach((font,i)=>GlobalFonts.registerFromPath('Art/Fonts/'+font+'.ttf','TQ'+i))
put(word,'word'); put(emblem,'bolt')
let seed=123456
const random=()=>((seed=Math.imul(1664525,seed)+1013904223>>>0)/4294967296)
const cover=readFileSync(out+'Cover.png')
await sharp(cover).webp({quality:93}).toFile(site+'cover.webp')
badges.forEach((b,i)=>put(b,'club-'+i))
const lockup=logo()
const lock=png(lockup,1528)
writeFileSync(site+'turfquake.png',lock)
const appIcon=svg(1024,1024,`<rect width="1024" height="1024" fill="#08112a"/>
 <path d="M0 133L1024 0V98L0 212ZM0 877L1024 706V790L0 946Z" fill="#fc4521"/>
 <path d="M0 224L1024 116V143L0 238ZM0 963L1024 812V838L0 985Z" fill="#ffca19"/>
 <g transform="translate(-22 184) skewY(-4) scale(8.2)">${bolt}</g>`)
writeFileSync('Assets/icon.svg',appIcon)
writeFileSync('Assets/Icon.png',png(appIcon,1024))
writeFileSync(out+"Bolt.png",png(emblem,768))
for(const size of [192,512]) writeFileSync(site+'icon-'+size+'.png',png(appIcon,size))

const canvas=createCanvas(2048,2048)
const c=canvas.getContext('2d')
async function draw(source,x,y,width,ctx=c){
  const img=await loadImage(png(source,width))
  ctx.drawImage(img,x,y)
}
await draw(lockup,0,0,1024)
await draw(word,0,588,1000)
await draw(emblem,1024,523,256)
for(let i=0;i<8;i++) await draw(badges[i],1024+i%4*256,Math.floor(i/4)*256,256)
c.fillStyle='white'
c.fillRect(2018,775,20,20)
// Icons are stored in 64px cells. All use the same bright, tintable ink.
const icons=[
  '<path d="M5 3L21 12 5 21Z" fill="white"/>',
  '<path d="M4 4H9V20H4ZM15 4H20V20H15Z" fill="white"/>',
  '<path d="M12 2L15 9L23 9L17 14L19 22L12 18L5 22L7 14L1 9L9 9Z" fill="white"/>',
  '<path d="M16 1L3 14H11L8 23L22 9H14Z" fill="white"/>',
  '<path d="M5 2H19V9Q19 15 12 17Q5 15 5 9ZM12 18V22M8 22H16M5 5H1Q1 12 6 12M19 5H23Q23 12 18 12"/>',
  '<path d="M5 7Q6 4 10 5L14 5Q18 4 19 7L22 17Q22 22 17 18L15 16H9L7 18Q2 22 2 17ZM5 11H10M7.5 8.5V13.5M15 12H15.1M18 9H18.1"/>',
  '<rect x="1.5" y="5" width="21" height="14" rx="1.5"/><path d="M5 9H6M9 9H10M13 9H14M17 9H18M5 12H6M9 12H10M13 12H14M17 12H18M8 15H16"/>',
  '<rect x="5" y="1" width="14" height="22" rx="2"/><path d="M10 19H14"/>',
  '<path d="M9 2H15L16 5L20 6L22 11L20 13L21 17L17 21L13 20L11 22L6 21L5 17L2 15V10L5 8L5 5L8 5Z"/><circle cx="12" cy="12" r="4"/>',
  '<path d="M3 12H21M12 3V21"/>',
  '<path d="M3 12L9 18L21 5"/>',
  '<path d="M7 3L16 12L7 21"/>',
  '<path d="M17 3L8 12L17 21"/>',
  '<path d="M4 4L20 20M4 20L20 4"/>',
  '<path d="M10 10L20 20Q22 22 20 23L8 13Q1 14 2 4L7 8L10 5L6 1Q15 1 14 8Z"/>',
  '<path d="M1 12H21M13 4L21 12L13 20"/>',
  '<path d="M12 1L21 5V12Q19 19 12 23Q5 19 3 12V5Z"/>',
  '<path d="M2 7H7V18H2ZM17 7H22V18H17ZM7 12H17M1 10V15M23 10V15"/>',
  '<circle cx="12" cy="12" r="9"/><circle cx="12" cy="12" r="4"/><path d="M12 0V5M12 19V24M0 12H5M19 12H24"/>',
  '<path d="M2 8H6L12 3V21L6 16H2ZM16 8Q20 12 16 16M19 4Q26 12 19 20"/>',
  '<path d="M18 4L14 8M3 20L8 14M5 3L21 19M1 5L19 23M3 13L9 19M15 7L19 11"/>',
  '<path d="M2 6Q6 1 12 6Q18 1 22 6V21Q17 17 12 21Q7 17 2 21ZM12 6V21"/>',
  '<path d="M3 8V3H8M16 3H21V8M21 16V21H16M8 21H3V16"/>',
  '<path d="M1 12H20M10 4L2 12L10 20"/>',
]
for(let i=0;i<icons.length;i++)
  await draw(svg(28,28,`<g fill="none" stroke="white" stroke-width="2" stroke-linejoin="round" stroke-linecap="round" transform="translate(2 2)">${icons[i]}</g>`),1280+(i%12)*64,526+Math.floor(i/12)*64,64)

// Alpha ramp and a stipple pattern for the UI.
const fade=c.createLinearGradient(1290,680,2010,680)
fade.addColorStop(0,'rgba(255,255,255,1)');fade.addColorStop(1,'rgba(255,255,255,0)')
c.fillStyle=fade;c.fillRect(1280,668,768,30)
c.fillStyle='#fff'
for(let i=0;i<25;i++) for(let j=0;j<8;j++){
  c.beginPath();c.arc(1030+i*10+j%2*5,715+j*10,1.2+j*.28,0,Math.PI*2);c.fill()
}
const measurements=[]
let x=12,y=815,bottom=y
const sizes=[115,78,53]
for(let f=0;f<sizes.length;f++){
  const size=sizes[f]
  c.font=size+'px TQ'+f
  c.textBaseline='alphabetic'
  const cap=Math.ceil(c.measureText('H').actualBoundingBoxAscent)
  const chars=[...Array.from({length:95},(_,i)=>String.fromCharCode(i+32)),'×','•','—','·','’','±','…','–','°','+','%']
  for(const ch of new Set(chars)){
    if (f<2 && /[a-z]/.test(ch)) continue
    const m=c.measureText(ch)
    const left=Math.ceil(m.actualBoundingBoxLeft)+4, top=Math.ceil(m.actualBoundingBoxAscent)+4
    const w=left+Math.ceil(m.actualBoundingBoxRight)+4,h=top+Math.ceil(m.actualBoundingBoxDescent)+4
    if(x+w>2042){ x=4;y=bottom+2 }
    if(y+h>2048) throw Error('Expand the type atlas '+f+' '+ch+' '+(y+h))
    c.fillText(ch,x+left,y+top)
    measurements.push([f,ch.charCodeAt(0),x,y,w,h,-left,cap-top,m.width,cap])
    x+=w+2; bottom=Math.max(bottom,y+h)
  }
}
const data=Buffer.alloc(measurements.length*40)
measurements.flat().forEach((n,i)=>data.writeFloatLE(n,i*4))
writeFileSync(out+'Type.bytes',data)
writeFileSync(out+'Print.png',canvas.toBuffer('image/png'))
console.log('UI atlas occupied through row',bottom)

// Front, back, name strip and helmet patches share one material.
const kit=createCanvas(2048,1024),kc=kit.getContext('2d')
for(let i=0;i<8;i++){
  let x=i*256
  await draw(badges[i],x+6,4,244,kc)
  kc.textAlign='center'
  kc.textBaseline='alphabetic'
  kc.font='233px TQ3'
  kc.strokeStyle='#131934';kc.lineWidth=14;kc.fillStyle='#fff9e0'
  const n=['07','27','88','19','64','72','54','00'][i]
  kc.strokeText(n,x+128,483,229);kc.fillText(n,x+128,483,229)
  const tag=['ROCKET','SPARK','APEX','GHOST','BRICK','TANK','RHINO','BOSS'][i]
  kc.font='65px TQ1';kc.lineWidth=6
  kc.strokeText(tag,x+128,580,210);kc.fillText(tag,x+128,580,210)
  kc.font='228px TQ3';kc.lineWidth=12
  const d=['51','31','22','24','96','91','99','01'][i]
  kc.strokeText(d,x+128,849,229);kc.fillText(d,x+128,849,229)
}
writeFileSync(out+'Kit.png',kit.toBuffer('image/png'))

// Turf line paint, seen from the attacking end. A separate shader lays it
// over the grass, alternating mow strips and team-tinted end zones.
const field=createCanvas(1536,3840),fc=field.getContext('2d')
fc.scale(32,32)
fc.translate(24,110)
fc.fillStyle='#fff'
fc.fillRect(-19.35,-110,.85,120);fc.fillRect(18.5,-110,.85,120)
fc.fillRect(-19.35,-110,38.7,.82);fc.fillRect(-19.35,9.18,38.7,.82)
for(let y=0;y<=100;y++){
  if(y%5==0) fc.fillRect(-18.5,-y-.063,37,.126)
  if(y===0 || y===100) fc.fillRect(-18.5,-y-.17,37,.34)
  for(let s of [-1,1]){
    if(y%5!==0) {
      fc.fillRect(s*5.65-.31,-y-.04,.62,.08)
      fc.fillRect(s*17.84-.44,-y-.04,.88,.08)
    }
    if(y>0 && y<100 && y%10===0){
      fc.save()
      fc.translate(s*14,-y)
      fc.rotate(s<0?Math.PI/2:-Math.PI/2)
      fc.font='3.25px TQ3'
      fc.textAlign='center';fc.textBaseline='middle'
      fc.scale(1.45,1)
      fc.fillText(String(Math.min(y,100-y)),0,.05)
      if(y!==50){
        const dir=(y<50?1:-1)*s
        fc.beginPath();fc.moveTo(dir*1.85,-.6);fc.lineTo(dir*1.85,.5);fc.lineTo(dir*2.44,-.05);fc.fill()
      }
      fc.restore()
    }
    if(y%10===5) {
      fc.save();fc.translate(18.96*s,-y);fc.fillStyle='#192237';fc.fillRect(-.08,-.18,.16,.36);fc.restore()
    }
  }
}
for(const y of [5,-105]){
  fc.save()
  fc.translate(0,y)
  if(y>0)fc.rotate(Math.PI)
  const img=await loadImage(png(word,1200))
  fc.drawImage(img,-15.8,-2.9,31.6,5.8)
  fc.restore()
}
fc.setTransform(1,0,0,1,0,0)
let fieldImg=field.toBuffer('image/png')
await sharp(fieldImg).extractChannel(3).png().toFile(out+'Field.png')
const grass=Buffer.alloc(512*512*3)
for(let i=0;i<512*512;i++) {
  const cut=90+random()*150
  grass[i*3]=cut
  grass[i*3+1]=random()*255
  grass[i*3+2]=i>512 ? .5*grass[(i-512)*3]+.5*cut:cut
}
await sharp(grass,{raw:{width:512,height:512,channels:3}}).png().toFile(out+'Fibers.png')

// Continuous stand sections with thousands of individually painted silhouettes.
// Red within the crowd texture becomes each club's live jersey color.
const crowd=createCanvas(2048,1024),f=crowd.getContext('2d')
f.fillStyle='#091021';f.fillRect(0,0,2048,1024)
const skin=['#eb995f','#b86e53','#dca17f','#843d2c','#f2a871','#a95f3a']
const shirts=['#ef4130','#ed3d23','#385482','#2452bb','#ddedfb','#ef432f','#dd3828','#071534','#8d9fc2','#d33722','#badbed','#2b63a4','#d32134']
function oval(x,y,a,b,color){
  f.fillStyle=color; f.beginPath();f.ellipse(x,y,a,b,0,0,Math.PI*2);f.fill()
}
for(let j=0;j<19;j++){
  const y=j*55+6
  f.fillStyle='#1a2038';f.fillRect(0,y-2,2048,4)
  for(let i=0;i<57;i++){
    const x=(i+(j%2)*.5)*36+random()*9-6
    const h=y+random()*15
    const shirt=shirts[~~(random()*shirts.length)],face=skin[~~(random()*skin.length)]
    f.globalAlpha=.55+.45*random()
    for(const d of [-1,1]) if(random()<.42){
      f.lineCap='round'
      f.strokeStyle=face; f.lineWidth=5;f.beginPath()
      f.moveTo(x+d*10,h+19);f.lineTo(x+d*17,h+7);f.lineTo(x+d*19,h-7);f.stroke()
      oval(x+d*19,h-7,3.2,4,face)
    }
    oval(x,h+35,16,22,shirt)
    oval(x,h+22,17,10,shirt)
    oval(x,h+7,7.7,9.7,face)
    if(random()<.85) oval(x-1,h+2,8.1,4,random()>.46?'#0c1121':shirt)
    if(random()<.5){
      f.fillStyle='#cbe1f9';f.fillRect(x-4,h+23,4,12);f.fillRect(x+2,h+23,5,12)
    }
    if(random()<.022){
      f.fillStyle=shirt;f.fillRect(x-36,h-23,72,24)
      f.fillStyle='#fff';f.font='19px TQ0';f.textAlign='center';f.fillText(random()>.5?'GO!':'LOUD',x,h-5)
    }
    if(random()<.055) oval(x+7,h+14,2,2,'#ffffff')
  }
}
await sharp(crowd.toBuffer('image/png')).resize(1536,768).png().toFile(out+'Crowd.png')
