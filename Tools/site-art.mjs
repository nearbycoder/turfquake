import {readFileSync,writeFileSync} from 'node:fs'
import {join} from 'node:path'
import sharp from 'sharp'

const dir=process.env.TQ_PHOTOS || 'Builds/Photos'
const cover=await sharp('Site/art/cover.webp').resize(1200,630,{position:'top'}).png().toBuffer()
const logo=await sharp('Site/art/turfquake.png').resize(570).png().toBuffer()
await sharp(cover).composite([{input:logo,left:15,top:139}]).jpeg({quality:92,mozjpeg:true}).toFile('Site/art/share.jpg')

for(let i=0;i<8;i++)await sharp(join(dir,'athlete-'+i+'.png')).resize(870).webp({quality:91}).toFile('Site/art/athlete-'+i+'.webp')
for(const name of ['ready','plays','tour','brawl','phonePass','teams','snap','pass'])
  await sharp(join(dir,name+'.png')).resize(1360).webp({quality:91}).toFile('Site/art/'+name+'.webp')

// Keep the lineup on the website synchronized with the in-game rosters.
const source=readFileSync('Assets/Scripts/Core/Football.cs','utf8')
const clubs=Array.from(source.matchAll(/new Club\(([^\n]+)\)/g),m=>{
  const [city,name,code,primary,secondary,trim,speed,power,hands,stadium,trait]=JSON.parse('['+m[1]+']')
  return {city,name,code,primary:'#'+primary,secondary:'#'+secondary,trim:'#'+trim,stats:[speed,power,hands],stadium,trait}
})
if(clubs.length!==8)throw new Error('Check Club.All in Football.cs')
writeFileSync('Site/clubs.js','// Generated from Club.All by Tools/site-art.mjs\nexport const clubs = '+JSON.stringify(clubs,null,2)+'\n')
