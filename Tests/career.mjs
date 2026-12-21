import {chromium} from 'playwright'
import {mkdir} from 'node:fs/promises'
import assert from 'node:assert/strict'
import {existsSync} from 'node:fs'
import sharp from 'sharp'

// A fresh browser profile plays a full game in real time. Switch off the
// last human seat during the throw and let the bots finish the fixture.
if(!process.argv[2])throw new Error('Pass the deployed HTTPS base URL')
const base=new URL('play/',process.argv[2])
const output=process.env.TQ_SHOTS || 'Builds/Tests/season'
await mkdir(output,{recursive:true})
const browser=await chromium.launch({headless:true,channel:existsSync('/Applications/Google Chrome.app')?'chrome':undefined,args:['--enable-unsafe-swiftshader','--ignore-gpu-blocklist']})
const page=await browser.newPage({viewport:{width:960,height:590},deviceScaleFactor:1})
const errors=[]
page.on('pageerror',e=>errors.push(e.message))
page.on('console',m=>{
  if(m.type()==='error'||/Exception|CONTEXT_LOST/.test(m.text())) errors.push(m.text().slice(0,225))
  if(m.text().startsWith('Field:'))console.log(m.text())
})
const canvas=page.locator('canvas')
async function state(screen,phase,count){
  let sel='canvas[data-screen="'+screen+'"]'
  if(phase)sel+='[data-phase="'+phase+'"]'
  if(count!==undefined)sel+='[data-players="'+count+'"]'
  await page.waitForSelector(sel,{timeout:screen==='Results'?900000:60000})
}
async function hit(x,y){
  await page.mouse.click(x*.6,50+y*.6,{delay:85})
}
const capture=async name=>page.screenshot({path:output+'/'+name+'.png'})
const upgrade=async()=>{
  // Sample the center of the first Speed pip, which turns gold on purchase.
  const pixels=await sharp(await page.screenshot()).extract({left:Math.round(.6*1054),top:50+Math.round(.6*221),width:10,height:8}).removeAlpha().raw().toBuffer()
  assert.ok(pixels[0]>215 && pixels[1]>155 && pixels[2]<100,'Pace upgrade missing')
}
try{
  await page.goto(base.href)
  await state('Title')
  await page.waitForTimeout(450)
  await hit(306,504)
  await state('Matchup')
  await hit(802,810)
  await state('Tour')
  await hit(316,812)
  await state('Play','Huddle',1)
  await page.evaluate(()=>{
    const view=document.querySelector('canvas')
    let n=0,latest=''
    new MutationObserver(()=>{
      if(view.dataset.phase==='Aftershock')n++
      const score=view.getAttribute('aria-label').split('. ')[3]
      if(score && latest!==score){
        console.log('Field:',n,'plays',score)
        latest=score
      }
    }).observe(view,{attributeFilter:['data-phase']})
  })
  await hit(288,351)
  await state('Play','Set',1)
  await page.waitForTimeout(450)
  await hit(774,770)
  await state('Play','Live',1)
  await hit(171,393)
  await state('Play','Flight',1)
  console.log('Mouse snap and pass succeeded')
  await page.keyboard.press('1',{delay:125})
  await state('Play',undefined,0)
  await state('Play','Aftershock',0)
  await capture('hands-off')
  await state('Results',undefined,0)
  await capture('score')
  await hit(1386,83)
  await state('Replay')
  await capture('review')
  await page.keyboard.press('Escape',{delay:90})
  await state('Results')
  await hit(543,804)
  await state('Tour')
  await capture('earned')
  await hit(743,818)
  await state('Garage')
  await capture('before')
  await hit(1170,218)
  await page.waitForTimeout(500)
  await capture('after')
  await upgrade()
  await page.reload()
  await state('Title')
  await page.waitForTimeout(450)
  await hit(313,506)
  await state('Tour')
  await hit(743,818)
  await state('Garage')
  await page.waitForTimeout(500)
  await capture('reload')
  await upgrade()
  assert.deepEqual(errors,[])
  console.log('Career match finished, replay exited, earned currency spent and upgrade retained after reload.')
}catch(e){
  console.error(errors.slice(0,5),await canvas.evaluate(c=>c.outerHTML).catch(()=>''));await capture('failure')
  throw e
}finally{await browser.close()}
