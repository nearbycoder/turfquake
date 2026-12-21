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
