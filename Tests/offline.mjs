// Visit the real Pages deployment, then boot a new tab with network access
// disabled. An offline title screen alone is not sufficient. Call a play.
import {chromium,webkit} from 'playwright'
import {existsSync} from 'node:fs'
import assert from 'node:assert/strict'

const live = process.argv[2]
if(!live)throw new Error('Pass the deployed HTTPS base URL')
const base = new URL('play/',live)
const safari = process.env.BROWSER==='webkit'
const options = {headless:true}
if(!safari){
  if(process.env.CHROME_CHANNEL || existsSync('/Applications/Google Chrome.app')) options.channel = process.env.CHROME_CHANNEL || 'chrome'
  options.args=['--enable-unsafe-swiftshader','--ignore-gpu-blocklist']
}
const browser = await (safari?webkit:chromium).launch(options)
try {
  const context=await browser.newContext({viewport:{width:889,height:410},isMobile:true,hasTouch:true})
  const page=await context.newPage()
  await page.goto(base.href)
  await page.waitForSelector('canvas[data-screen="Title"]',{timeout:90000})
  await page.waitForFunction(()=>!!navigator.serviceWorker.controller,null,{timeout:75000})
  const installed=await page.evaluate(async()=>{
    const keys=await caches.keys()
    const key=keys.find(k=>k.startsWith('turfquake:'+location.href+':'))
    const store=await caches.open(key)
    return (await store.keys()).map(k=>new URL(k.url).pathname)
  })
  for(const file of ['Web.wasm.unityweb','Web.data.unityweb','Web.framework.js.unityweb','Web.loader.js','player.js']){
    assert.ok(installed.some(p=>p.endsWith('/'+file)),'Missing '+file)
  }
  console.log('Cached',installed.length,'game files')
  await context.setOffline(true)
  const reload=await context.newPage()
  await page.close()
  const response=await reload.goto(new URL('index.html?resume=offline',base).href)
  assert.ok(response.ok())
  if(!safari)assert.ok(response.fromServiceWorker())
  const state=(name,phase)=>reload.waitForSelector('canvas[data-screen="'+name+'"]'+(phase?'[data-phase="'+phase+'"]':''),{timeout:60000})
  await state('Title')
  await reload.waitForSelector('#loading.done')
  await reload.waitForTimeout(420)
  async function tap(x,y){
    const box=await reload.locator('canvas').boundingBox()
    const k=Math.min(box.width/1600,box.height/900)
    await reload.touchscreen.tap(box.x+box.width/2+(x-800)*k,box.y+box.height/2+(y-450)*k)
  }
  await tap(288,574)
  await state('Matchup')
  await tap(815,811)
  await state('Play','Huddle')
  await tap(299,355)
  await state('Play','Set')
  await reload.waitForTimeout(500)
  await tap(800+889/410*450-157,741)
  await state('Play','Live')
  console.log('Offline touch kickoff passed.')
}finally{
  await browser.close()
}
