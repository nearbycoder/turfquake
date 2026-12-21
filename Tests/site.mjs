import {chromium,webkit} from 'playwright'
import {resolve,sep} from 'node:path'
import {existsSync} from 'node:fs'
import {mkdir} from 'node:fs/promises'
import assert from 'node:assert/strict'
const base = new URL(process.argv[2] || 'https://turfquake.test/turfquake/')
const output = process.env.TQ_SHOTS || 'Builds/Tests'
const safari = process.env.BROWSER==='webkit'
const options = {headless:true}
if(!safari && (process.env.CHROME_CHANNEL || existsSync('/Applications/Google Chrome.app'))) options.channel=process.env.CHROME_CHANNEL || 'chrome'
const browser = await (safari?webkit:chromium).launch(options)
const errors=[]
await mkdir(output,{recursive:true})
try {
  const page=await browser.newPage({reducedMotion:'reduce'})
  page.on('pageerror',e=>errors.push(e.message))
  page.on('console',m=>{if(m.type()==='error')errors.push(m.text())})
  page.on('response',r=>{if(r.status()>=400)errors.push(r.url()+' '+r.status())})
  if(!process.argv[2])await page.route(base.href+'**',r=>{
    const relative=new URL(r.request().url()).pathname.slice(base.pathname.length)
    const file=resolve('Site',decodeURIComponent(relative)||'index.html')
    if(!file.startsWith(resolve('Site')+sep) || !existsSync(file))return r.fulfill({status:404,body:'Not found'})
    return r.fulfill({path:file})
  })
  await page.goto(base.href)
  await page.evaluate(async()=>{
    await document.fonts.ready
    await Promise.all([...document.images].filter(im=>im.src).map(im=>{im.loading='eager';return im.decode()}))
  })
  const expected=['Nitro','Surge','Fangs','Aces','Anvils','Howl','Razors','Havoc']
  for(let [width,height] of [[1440,900],[1280,800],[1920,1080],[1024,768],[791,850],[768,1024],[680,970],[390,844],[360,680],[320,568]]){
    await page.setViewportSize({width,height})
    await page.evaluate(()=>window.scrollTo(0,0))
    const size=await page.evaluate(()=>[document.body.scrollWidth,document.body.scrollHeight])
    assert.ok(size[0]<=width,'Horizontal scroll at '+width)
    console.log(width+'px fits',size)
    if(width===1440||width===390||width===768) await page.screenshot({path:output+'/site-'+width+'.png',fullPage:true})
  }
  await page.click('#hamburger')
  await page.locator('#links a[href="#teams"]').click()
  assert.equal(await page.getAttribute('#hamburger','aria-expanded'),'false')
  for(let i=0;i<8;i++){
    await page.click('#team-'+i)
    await page.locator('#athlete').evaluate(el=>el.decode())
    assert.equal(await page.textContent('#club'),expected[i])
    const score=await page.locator('.ratings b').allTextContents()
    assert.equal(score.map(Number).reduce((a,b)=>a+b),24)
  }
  await page.locator('#team-7').press('ArrowRight')
  assert.equal(await page.textContent('#club'),'Nitro')
  for(let i of [1,2,0]){
    await page.click('#c-'+i)
    assert.equal(await page.locator('thead th').count(),i===0?3:2)
    await page.click('#m-'+i)
    await page.click('[data-enlarge]')
    await page.locator('#full').evaluate(img=>img.decode())
    assert.ok(await page.isVisible('dialog[open] img'))
    await page.keyboard.press('Escape')
    assert.ok(!await page.isVisible('dialog[open]'))
  }
  await page.click('#ios-open')
  assert.ok(await page.isVisible('details[open] p:first-of-type'))
  await page.click('[data-trailer]')
  await page.waitForFunction(()=>document.querySelector('#film').currentTime>.13,null,{timeout:16000})
  const film=await page.evaluate(()=>{
    const v=document.querySelector('#film')
    return [v.duration,v.videoWidth,v.videoHeight]
  })
  assert.ok(film[0]>18 && film[1]===1280 && film[2]===720)
  await page.click('#close')
  await page.waitForFunction(()=>document.querySelector('#film').paused)
  assert.equal(await page.getAttribute('.cta','href'),'play/')
  if(process.argv[2]){
    const releases=await page.locator('a[href*="/releases/download/"]').evaluateAll(a=>a.map(el=>el.href))
    assert.equal(new Set(releases).size,6,'One or more release links are missing')
    for(const href of releases) {
      const response=await fetch(href,{method:'HEAD',redirect:'follow'})
      assert.equal(response.status,200,href)
      console.log(href.split('/').pop(),response.headers.get('content-length'),'bytes')
    }
  }
  assert.deepEqual(errors,[])
  console.log('Site checks passed.')
}finally{await browser.close()}
