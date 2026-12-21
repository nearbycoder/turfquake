const release='ab968f9ded2ee16692bb'
const assets={
  "./": "sha256-Eb1XfxpJGMRoE1s0z+jtnRRRBCeGe0hwLrGL0RQJIus=",
  "player.js": "sha256-x6bp+Pbc1OimCoWQcFeEzfxVclva3BekLlXvXK3zAgo=",
  "player.css": "sha256-SWxhY4PborVyAUxC1rokeWmRUZNkJRnagK8V+PzS7wU=",
  "game.webmanifest": "sha256-kDVm38M6QlhE5Zqaf8hQ9STmIO9/rFNBfmqNuuS8Nfc=",
  "../fonts.css": "sha256-C8+MXZulkZNvBU45swvu3wQuT3A0eaDkAyl0azOmMvY=",
  "../fonts/Barlow-SemiBold.woff2": "sha256-7Q1QrVsVneA/FolwchfZhfzmjiPkkVob8odY5JwnyI8=",
  "../fonts/BarlowCondensed-Bold.woff2": "sha256-rCCWvBC/FmkT/qdcGBp367CGjndG/K9Z7ovgzIHRuIo=",
  "../fonts/BarlowCondensed-BlackItalic.woff2": "sha256-gPwaiXMm9Z8J6vw26H0S1Zq6pW7UBXdM6YnA3cBPQkU=",
  "../art/cover.webp": "sha256-SBvAJeAP07E7uwUMIQnye15xqw8Hvb3mJfu00PgFbUc=",
  "../art/bolt.svg": "sha256-WGXmZIhL1/KGv83swypjXtPEYsuuVXAr00PeEOypu7M=",
  "../art/word.svg": "sha256-yz+zVvsBcdkY04/PY+LiwSSrLiKWvgOf7Wmv9q13kns=",
  "../art/turfquake.png": "sha256-uz9dHybxc2FtjxQoB5DbHOFL6ZvTbQFq+uJaVnay+DU=",
  "../art/icon-192.png": "sha256-dtb9duXR7LMLUbVGph4lOtAIiUXVjU7Gl2Yek4GSzPU=",
  "../art/icon-512.png": "sha256-jhRESnkA/bLfI7SQaU321Oz6Cfoa643dHoEdBKzhXw8=",
  "Build/Web.loader.js": "sha256-27QraSDu2QdldMv3GLkP9HBRg/hz2GNZAGbfgDiybGo=",
  "Build/Web.framework.js.unityweb": "sha256-RM2skcERcBbZ+8gfAroVzI8nOJRGxTb/NTzVfnHyWZY=",
  "Build/Web.wasm.unityweb": "sha256-hB04OuRoLUH6qaUUE2ieyDa1fUMzupWvjNEDg5/+SFk=",
  "Build/Web.data.unityweb": "sha256-cKWSX9ZaFr4elmm0NNbvTHTkZAziGYbfHY/ovwwh7G0="
}
// Tools/stage.mjs writes the build ID and integrity list above this file.
// Keep an entire working version available while its replacement downloads.
const prefix = 'turfquake:' + self.registration.scope + ':'
const cacheName = prefix + release
const files = new Map(Object.entries(assets).map(([path,hash])=>[new URL(path,self.registration.scope).href,hash]))
const root = self.registration.scope

self.addEventListener('install',event=>{
  event.waitUntil((async()=>{
    const cache = await caches.open(cacheName)
    const requests = [...files].map(([url,integrity])=>new Request(url,{integrity}))
    try {
      await cache.addAll(requests)
    } catch {
      // A stale HTTP cache entry can outlast the deployment. A partial
      // release must never supersede the current, playable offline version.
      try {
        await cache.addAll(requests.map(r=>new Request(r,{cache:'reload'})))
      } catch (error) {
        await caches.delete(cacheName)
        throw error
      }
    }
  })())
})
self.addEventListener('activate',event=>{
  event.waitUntil((async()=>{
    const keys=await caches.keys()
    await Promise.all(keys.filter(k=>k.startsWith(prefix) && k!==cacheName).map(k=>caches.delete(k)))
    await self.clients.claim()
  })())
})
self.addEventListener('fetch',event=>{
  if(event.request.method!=='GET' || event.request.headers.has('range'))return
  const url=new URL(event.request.url)
  if(url.origin!==self.location.origin)return
  url.search=''
  const key=url.href===root+'index.html'?root:url.href
  if(!files.has(key))return
  event.respondWith((async()=>{
    const cache=await caches.open(cacheName)
    return await cache.match(key) || fetch(event.request)
  })())
})
