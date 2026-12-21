import {clubs} from './clubs.js'

const find = s=>document.querySelector(s)
const all = s=>Array.from(document.querySelectorAll(s))
const hamburger = find('#hamburger')
const header = find('.masthead')
function menu(open) {
  hamburger.setAttribute('aria-expanded',String(open))
  header.classList.toggle('open',open)
}
hamburger.onclick = ()=>menu(!header.classList.contains('open'))
document.addEventListener('keydown',event=>{
  if(event.key==='Escape' && header.classList.contains('open')) {
    menu(false)
    hamburger.focus()
  }
})
document.addEventListener('click',event=>{
  if(!hamburger.contains(event.target)) menu(false)
})
function tabs(group,render) {
  const buttons=all(group+' [role=tab]')
  function select(index,focus=false) {
    buttons.forEach((button,i)=>{
      button.setAttribute('aria-selected',String(i===index))
      button.tabIndex = i===index ? 0 : -1
    })
    const tab=buttons[index]
    if(focus)tab.focus({preventScroll:true})
    const panel=find('#'+tab.getAttribute('aria-controls'))
    panel.setAttribute('aria-labelledby',tab.id)
    render(index,panel)
  }
  buttons.forEach((button,i)=>{
    button.addEventListener('click',()=>select(i))
    button.addEventListener('keydown',event=>{
      const n=buttons.length
      const target={ArrowLeft:(i+n-1)%n,ArrowRight:(i+1)%n,Home:0,End:n-1}[event.key]
      if(target===undefined)return
      event.preventDefault()
      select(target,true)
    })
  })
  return select
}
const modes=[
  {
    name:'Quick play',capture:'ready',alt:'The Nitro line up against the Surge with routes drawn on the turf.',
    text:find('#mode').innerHTML
  },{
    name:'Career',capture:'tour',alt:'The Faultline Tour with seven opponents and a new objective at each stop.',
    text:'<p>Lead one club through the seven stops of the <strong>Faultline Tour</strong>. One rival makes you fight for 25-yard first downs. Another puts you at midfield on every new drive.</p><p>Chase bonus objectives, spend bolts on upgrades, and bring friends along for the Quake Bowl. Your career saves on this device.</p>'
  },{
    name:'Practice',capture:'plays',alt:'The offensive playbook, including Crossfire, Jet Sweep and Moonshot.',
    text:'<p>Read each route with <strong>no play clock</strong> ticking down. Try a deep Moonshot, work out when to cut inside, or practice a field goal against a live defense.</p><p>Want to practice tackling? Switch to the away side from the pause menu. The bots handle the offense.</p>'
  }
]
tabs('.modes-tabs',(i,panel)=>{
  const m=modes[i]
  panel.innerHTML=m.text
  find('#mode-shot').src='art/'+m.capture+'.webp'
  find('#mode-shot').alt=m.alt
  find('.monitor figcaption span').textContent=m.name
})
tabs('.logos',i=>{
  const club=clubs[i]
  const region=find('#teams')
  region.style.setProperty('--team',club.primary)
  region.style.setProperty('--panel',club.secondary)
  region.style.setProperty('--trim',club.trim)
  find('#city').textContent=club.city
  find('#club').textContent=club.name
  find('#trait').textContent=club.trait
  find('#stadium').textContent=club.stadium
  find('#crest').src='art/club-'+i+'.svg'
  find('#athlete').src='art/athlete-'+i+'.webp'
  all('.ratings dd').forEach((dd,index)=>{
    const score=club.stats[index]
    dd.querySelector('i').style.setProperty('--value',score*10+'%')
    dd.querySelector('b').textContent=score
  })
})
const schemes=[
  {
    head:'Mouse controls',capture:'pass',alt:find('#guide-shot').alt,
    tip:find('#control-tip').textContent
  },{
    head:'Bring a controller',capture:'teams',alt:'Matchup screen with local player seats.',
    tip:'Press Menu on a free pad to join. Once you’re in, Menu pauses the game. Press View to leave and let a bot take over. Use a separate controller for each additional player.',
    label:'Xbox controller',keys:['Left stick or D-pad','A','X / A / B','Hold RT','Y','LB or B','Menu / View','Menu']
  },{
    head:'Play in landscape',capture:'phonePass',alt:'Touch joystick, receiver indicators and action buttons on a phone.',
    tip:'Start a drag on the left to steer. Tap a receiver or a pass button to throw. Hold Turbo with no direction to chase the ball carrier. Pause to switch sides or drop out.',
    label:'Touch input',keys:['Drag left side','Snap / Hit','L / M / R','Hold Turbo','Spin / Jump','Swap','Players & sides','Pause icon']
  }
]
const table=find('.map table')
const original=table.innerHTML
const showControls=tabs('.controls-tabs',index=>{
  const entry=schemes[index]
  table.innerHTML=original
  if(index!==0){
    Array.from(table.rows).forEach((row,n)=>{
      row.deleteCell(-1)
      row.cells[1].textContent=n===0?entry.label:entry.keys[n-1]
    })
  }
  find('#control-tip').textContent=entry.tip
  find('#guide-shot').src='art/'+entry.capture+'.webp'
  find('#guide-shot').alt=entry.alt
  find('#control-heading').textContent=entry.head
})
if(matchMedia('(pointer:coarse)').matches)showControls(2)
const media=find('#media')
const film=find('#film')
const full=find('#full')
find('[data-trailer]').onclick=event=>{
  if(event.ctrlKey||event.altKey||event.metaKey||event.shiftKey)return
  event.preventDefault()
  full.hidden=true
  film.hidden=false
  media.showModal()
  film.play().catch(()=>{})
}
find('[data-enlarge]').onclick=()=>{
  full.src=find('#mode-shot').src
  full.alt=find('#mode-shot').alt
  full.hidden=false
  film.hidden=true
  media.showModal()
}
find('#close').onclick=()=>media.close()
media.onclick=event=>{if(event.target===media)media.close()}
media.onclose=()=>{
  film.pause()
  if(film.readyState>0)film.currentTime=0
}
find('#ios-open').onclick=()=>{find('#ios').open=true}
if(location.hash==='#ios')find('#ios').open=true
