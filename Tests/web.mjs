// Test the same files used on Pages. A local run fulfils requests from Site/
// without starting a web server. Pass the deployed base URL for a live check.
import {chromium,webkit} from 'playwright'
import {existsSync} from 'node:fs'
import {mkdir} from 'node:fs/promises'
import {resolve,sep} from 'node:path'
import assert from 'node:assert/strict'

const live = process.argv[2]
const base = new URL(live || 'https://turfquake.test/turfquake/')
const output = process.env.TQ_SHOTS || 'Builds/Tests'
const safari = process.env.BROWSER==='webkit'
const options = {headless:true}
if(!safari){
  if(process.env.CHROME_CHANNEL || existsSync('/Applications/Google Chrome.app')) options.channel = process.env.CHROME_CHANNEL || 'chrome'
  options.args=['--enable-unsafe-swiftshader','--ignore-gpu-blocklist']
}
const browser = await (safari?webkit:chromium).launch(options)
const errors = []
await mkdir(output,{recursive:true})
async function openPage(touch=false,width=1280,height=770) {
  const page=await browser.newPage({serviceWorkers:live?'allow':'block',viewport:{width,height},hasTouch:touch,isMobile:touch,deviceScaleFactor:1})
  page.setDefaultTimeout(28000)
  if(!live) await page.route(base.href+'**',async route=>{
    let request = new URL(route.request().url())
    let relative = request.pathname.slice(base.pathname.length)
    if(request.pathname.endsWith('/')) relative+='index.html'
    let file = resolve('Site',decodeURIComponent(relative))
    if(!file.startsWith(resolve('Site')+sep)||!existsSync(file)) return route.fulfill({status:404,body:'File missing'})
    return route.fulfill({path:file})
  })
  page.on('pageerror',e=>errors.push(e.message))
  page.on('console',m=>{
    if(m.type()==='error'||/NullReferenceException|IndexOutOfRangeException|missing shader|InvalidOperationException|ArgumentException|Uncaught|WebGL: CONTEXT_LOST/.test(m.text()))errors.push(m.text().slice(0,390))
    if(process.env.TQ_DEBUG)console.log(m.text().slice(0,280))
  })
  return page
}
async function testGame(touch=false){
  const page=await openPage(touch,touch?889:1280,touch?410:770)
  const snap = async id => page.screenshot({path:output+'/'+(touch?'touch':'desk')+'-'+id+'.png',timeout:12000})
  // Verify buffers actually reach Web Audio. Unity logs the initial length
  // query before the asynchronous AAC decode has returned on some browsers.
  await page.addInitScript(()=>{
    window.audioPlayed=[]
    const start=AudioBufferSourceNode.prototype.start
    AudioBufferSourceNode.prototype.start=function(...args){
      if(this.buffer)window.audioPlayed.push([this.buffer.duration,this.loop])
      return start.apply(this,args)
    }
  })
  if(!touch) await page.addInitScript(()=>{
    window.virtualPads=Array.from({length:4},(_,index)=>({
      id:'Xbox wireless controller (STANDARD GAMEPAD Vendor: 045e Product: 02fd)',
      index, mapping:'standard',connected:true,axes:[0,0,0,0],timestamp:1,
      buttons:Array.from({length:17},()=>({touched:false,pressed:false,value:0}))
    }))
    Object.defineProperty(navigator,'getGamepads',{value:()=>window.virtualPads})
  })
  async function screen(name,phase,players) {
    let canvas = 'canvas[data-screen="'+name+'"]'
    if(phase)canvas+='[data-phase="'+phase+'"]'
    if(players!==undefined)canvas+='[data-players="'+players+'"]'
    await page.waitForSelector(canvas)
    console.log((touch?'touch':'desk'),name,phase||'',players??'')
  }
  async function frames(n=3) {
    await page.evaluate(n=>new Promise(done=>{
      function step(){if(n--<=0) done();else requestAnimationFrame(step)}
      requestAnimationFrame(step)
    }),n)
  }
  const press=async key=>{await page.keyboard.down(key);await frames(1);await page.keyboard.up(key);await frames(1)}
  async function pad(index,button) {
    for(let value of [true,false]){
      await page.evaluate(([index,button,value])=>{
        const p=window.virtualPads[index]
        p.buttons[button]={touched:value,pressed:value,value:Number(value)}
        p.timestamp=performance.now()
      },[index,button,value])
      await frames(2)
    }
  }
  async function hit(x,y) {
    const r=await page.locator('canvas').boundingBox()
    const factor=Math.min(r.width/1600,r.height/900)
    const px=r.x+r.width/2+(x-800)*factor,py=r.y+r.height/2+(y-450)*factor
    if(touch)await page.touchscreen.tap(px,py)
    else await page.mouse.click(px,py,{delay:80})
    await frames()
  }
  try{
    await page.goto(new URL('play/',base).href)
    await page.waitForSelector('#loading.done',{timeout:90000})
    await screen('Title',null,0)
    await page.waitForTimeout(450)
    await snap('title')
    if(touch){
      await hit(287,432)
      await screen('Matchup',null,1)
      await hit(792,814)
      await screen('Play','Huddle',1)
      await hit(296,377)
      await screen('Play','Set')
      await frames(12)
      await snap('lineup')
      await hit(800+889/410*450-157,741)
      await screen('Play','Live')
      await hit(800+889/410*450-267,497)
      await screen('Play','Flight')
      await screen('Play','Aftershock')
      await snap('after')
      await hit(800+889/410*450-56,49)
      await screen('Pause')
    }else{
      await press('Enter')
      await screen('Matchup',null,1)
      await press('Digit2')
      await screen('Matchup',null,2)
      await pad(0,9)
      await pad(1,9)
      await screen('Matchup',null,4)
      await snap('teams')
      await press('Enter')
      await screen('Play','Huddle',4)
      await press('Space')
      await press('KeyK')
      await screen('Play','Set')
      await frames(11)
      await snap('lineup')
      await press('Space')
      await screen('Play','Live')
      await pad(0,8)
      await screen('Play','Live',3)
      await press('KeyQ')
      await screen('Play','Flight')
      await screen('Play','Aftershock')
      await snap('after')
      await press('Digit2')
      await screen('Play','Aftershock',2)
      await page.evaluate(()=>{window.virtualPads[1].connected=false})
      await screen('Play',null,1)
      await press('KeyP')
      await screen('Pause')
      await snap('pause')
      await hit(322,405)
      await screen('Guide')
      await press('Escape')
      await screen('Pause')
      await hit(340,583)
      await screen('Replay')
      await press('KeyE')
      await press('ArrowUp')
      await hit(749,761)
      await snap('replay')
      await press('Escape')
      await screen('Pause')
      await hit(301,666)
      await screen('Quit')
      await snap('quit')
      await hit(1020,569)
      await screen('Title')
      await hit(302,508)
      await screen('Matchup')
      await press('Enter')
      await screen('Tour')
      await snap('tour')
      await hit(868,801)
      await screen('Garage')
      await press('Escape')
      await screen('Tour')
      const sound = await page.evaluate(()=>window.audioPlayed)
      console.log('Web Audio',sound.length,'buffers,' ,sound.filter(([,loop])=>loop).length,'loops')
      assert.ok(sound.some(([seconds])=>seconds>20),'silent soundtrack')
      assert.ok(sound.filter(([seconds])=>seconds<3).length>5,'missing sound effects')
      await page.reload()
      await screen('Title')
      await hit(302,501)
      await screen('Tour')
      // Use an entirely separate line-up. The title must accept four pads
      // without reserving a keyboard slot. Remove everybody during live play.
      await page.reload()
      await screen('Title',null,0)
      await frames(5)
      for(let i=0;i<4;i++)await pad(i,9)
      await screen('Title',null,4)
      await pad(0,0)
      await screen('Matchup',null,4)
      await pad(0,0)
      await screen('Play','Huddle',4)
      await pad(0,0)
      await pad(1,0)
      await screen('Play','Set',4)
      await frames(11)
      await snap('pads')
      await pad(0,0)
      await screen('Play','Live',4)
      await pad(0,2)
      await screen('Play','Flight',4)
      for(let i=0;i<4;i++)await pad(i,8)
      await screen('Play',null,0)
      await screen('Play','Aftershock',0)
      await screen('Play','Set',0)
      await pad(3,9)
      await screen('Play',null,1)
      await pad(3,9)
      await screen('Pause',null,1)
      await pad(3,1)
      await screen('Play',null,1)
    }
  }catch(error){
    await snap('failure').catch(()=>{})
    console.error(await page.locator('canvas').evaluate(el=>el.outerHTML).catch(()=>'No canvas'),errors.slice(-4))
    throw error
  }finally{await page.close()}
}
try{
  if(!process.env.TOUCH_ONLY)await testGame()
  if(!process.env.DESKTOP_ONLY)await testGame(true)
  assert.deepEqual([...new Set(errors)],[])
  console.log('Browser checks passed.')
}finally{await browser.close()}
