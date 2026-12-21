import {mkdir,copyFile,stat,readFile,writeFile} from 'node:fs/promises'
import {createHash} from 'node:crypto'
import {join} from 'node:path'

const from = join(process.env.TQ_BUILD_DIR ?? 'Builds','Web/Build')
const to = 'Site/play/Build'
await mkdir(to, {recursive:true})
let total = 0
const bundle=['./','player.js','player.css','game.webmanifest','../fonts.css',
  '../fonts/Barlow-SemiBold.woff2','../fonts/BarlowCondensed-Bold.woff2','../fonts/BarlowCondensed-BlackItalic.woff2',
  '../art/cover.webp','../art/bolt.svg','../art/word.svg','../art/turfquake.png','../art/icon-192.png','../art/icon-512.png']
for (const ext of ['loader.js','framework.js.unityweb','wasm.unityweb','data.unityweb']) {
    const name = 'Web.' + ext
    const {size} = await stat(join(from,name))
    if(size < 1000) throw new Error('Incomplete player file: '+name)
    await copyFile(join(from,name),join(to,name))
    bundle.push('Build/'+name)
    total += size
}
// The worker updates only after the whole new player matches its published
// content hashes. The website and trailer stay outside the offline download.
const assets={}
for(const path of bundle){
    const bytes=await readFile(join('Site/play',path==='./'?'index.html':path))
    assets[path]='sha256-'+createHash('sha256').update(bytes).digest('base64')
}
const worker=await readFile('Tools/offline.js','utf8')
const release=createHash('sha256').update(JSON.stringify(assets)).update(worker).digest('hex').slice(0,20)
await writeFile('Site/play/offline.js',"const release='"+release+"'\nconst assets="+JSON.stringify(assets,null,2)+'\n'+worker)
console.log('Browser player staged at '+to+' ('+(total/1048576).toFixed(1)+' MiB), offline version '+release)
