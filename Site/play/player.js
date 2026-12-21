'use strict'
const el = id => document.getElementById(id)
const canvas = el('unity-canvas')
const root = document.documentElement
const focusGame = () => canvas.focus({preventScroll:true})
canvas.addEventListener('contextmenu',event=>event.preventDefault())
canvas.addEventListener('pointerdown',focusGame)
el('retry').addEventListener('click',()=>location.reload())
el('expand').addEventListener('click',async()=>{
  try {
    await root.requestFullscreen()
  } catch {
    // Browsers without the fullscreen API can still use the whole viewport.
    root.classList.add('compact')
  }
  focusGame()
})
document.addEventListener('fullscreenchange',focusGame)
window.addEventListener('keydown',event=>{
  if (event.key==='Escape') root.classList.remove('compact')
})

function failure(message) {
  console.error(message)
  el('loading').classList.remove('done')
  el('progress').hidden = true
  el('tip').hidden = true
  el('trouble').hidden = false
  el('reason').textContent = /webgl|graphics/i.test(String(message))
    ? 'Enable hardware acceleration and open this page in a browser that supports WebGL 2.'
    : 'The game files didn’t finish loading. Check your connection or download a local copy.'
}

function updateProgress(amount) {
  const value = Math.min(100,Math.round(amount*100))
  el('stage').textContent = value>=90?'Taking the field':value>10?'Loading the playbook':'Opening the gates'
  el('fill').style.transform = 'scaleX('+Math.max(.005,amount)+')'
  el('percent').textContent = value+'%'
}

const loader = document.createElement('script')
loader.src = 'Build/Web.loader.js'
loader.onerror = () => failure('Unable to load player')
loader.onload = async () => {
  const mobile = matchMedia('(pointer: coarse)').matches
  el('tip').textContent = mobile
    ? 'Tap Snap, then tap a receiver. Hold Turbo to sprint upfield.'
    : 'Space snaps the ball. Pass with Q, Space or E. On a controller use X, A or B.'
  const longest = Math.max(innerWidth,innerHeight)
  try {
    await createUnityInstance(canvas,{
      dataUrl: 'Build/Web.data.unityweb',
      frameworkUrl: 'Build/Web.framework.js.unityweb',
      codeUrl: 'Build/Web.wasm.unityweb',
      streamingAssetsUrl: 'StreamingAssets',
      companyName: 'Turfquake', productName: 'Turfquake', productVersion: '1.0.0',
      devicePixelRatio: Math.min(window.devicePixelRatio || 1, mobile?2:1.5,(mobile?1700:2400)/longest),
      showBanner: (message,type) => type==='error'?failure(message):console.warn(message)
    },updateProgress)
    updateProgress(1)
    el('loading').classList.add('done')
    focusGame()
    keepForOfflinePlay()
  } catch (error) {failure(error)}
}
document.head.append(loader)

// Offline storage is optional. A private browser or disabled storage should
// never prevent a player from using the online game.
async function keepForOfflinePlay() {
  if(!('serviceWorker' in navigator))return
  try {
    const registration=await navigator.serviceWorker.register('offline.js',{updateViaCache:'none'})
    if(registration.active && navigator.onLine)return
    await navigator.serviceWorker.ready
    const status=el('offline')
    status.textContent=navigator.onLine?'Ready for offline play':'Playing offline'
    setTimeout(()=>status.textContent='',2400)
  } catch {
    // Storage may be disabled or full. Keep the active game running.
  }
}
