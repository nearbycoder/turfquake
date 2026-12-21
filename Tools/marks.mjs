// Hand-built cut lettering and club artwork. The site, menus, field and
// helmet decals all share these paths.
const ink = '#08112a', white = '#fff7df', amber = '#ffcb24', red = '#fb4520'
export const svg = (w,h,body,v=`0 0 ${w} ${h}`) => `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="${v}">${body}</svg>`
const glyphs = {
  T: [99,'M0 0H99V29H66V120H33V29H0Z'],
  U: [99,'M0 0H33V88L38 93H61L66 88V0H99V101L80 120H18L0 101Z'],
  R: [100,'M0 0H81L98 16V59L82 74L102 120H65L48 79H33V120H0ZM33 27V53H60L65 48V32L60 27Z'],
  F: [88,'M0 0H89V29H33V49H78V77H33V120H0Z'],
  Q: [105,'M20 0H85L104 20V98L95 108L120 141L72 120H18L0 102V19ZM34 32V87L40 93H57L47 71L71 82V32L65 26H40Z'],
  A: [110,'M26 0H84L110 120H75L71 98H38L34 120H0ZM54 24L43 73H66L57 24Z'],
  K: [104,'M0 0H34V44L65 0H104L62 57L103 120H63L34 73V120H0Z'],
  E: [90,'M0 0H90V28H33V46H80V73H33V92H90V120H0Z']
}
function letters(text) {
  let x=0, paths=''
  for(const letter of text) {
    const [w,d]=glyphs[letter]
    paths+=`<path transform="translate(${x} 0)" d="${d}" fill-rule="evenodd"/>`
    x+=w+6
  }
  return paths
}
export const word=svg(1000,166,`<g transform="translate(38 9) skewX(-13) scale(1.039 1.14)" fill="${white}">${letters('TURFQUAKE')}</g>`)
export const bolt = `<path d="M12 23L75 19Q95 4 123 7C126 28 121 46 105 60Q78 84 34 73C34 65 34 60 38 53L10 51L46 44L50 38L1 36L56 29L59 26Z" fill="${amber}"/>
<path d="M49 61L85 20L78 39L105 28L65 65L74 48Z" fill="${ink}"/>
<path d="M105 7L126 25M30 51L54 78" stroke="${ink}" stroke-width="5"/>`
export const emblem = svg(128,84,bolt)
function seeded(seed) { return ()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296) }
export function logo() {
  const rand=seeded(87)
  let grunge=''
  for(let i=0;i<1450;i++){
    let x=~~(rand()*710),y=~~(rand()*350),s=(rand()**4*3.1+.25).toFixed(1)
    grunge+=`M${x} ${y}l${s} -${s}h${s}l-${s} ${s}Z`
  }
  const type = `<g transform="translate(117 34) skewX(-13) scale(1.35 1.17)">${letters('TURF')}</g>
    <g transform="translate(80 189) skewX(-13) scale(1.165 1.18)">${letters('QUAKE')}</g>`
  const lines = `<path d="M90 60L133 60L125 77L22 73ZM48 98L154 93L149 107ZM93 124L143 119L139 129L4 129ZM582 124L685 124L582 133ZM38 263L61 258L60 269L1 269Z"/>`
  return svg(764,432,`
  <defs>
   <linearGradient id="heat" x1="0" x2="0" y1="0" y2="1">
    <stop stop-color="#fff155"/><stop offset=".42" stop-color="#ffce23"/><stop offset="1" stop-color="#ff9d11"/>
   </linearGradient>
   <linearGradient id="light" x1="0" x2="0" y1="0" y2="1">
    <stop stop-color="#fffefa"/><stop offset="1" stop-color="#ffecc2"/>
   </linearGradient>
   <clipPath id="type">${type}</clipPath>
  </defs>
  <g transform="translate(21 60) rotate(-4.6)" stroke-linejoin="miter" stroke-miterlimit="2.2">
    <path fill="${red}" d="M110 53L632 32L620 146L683 178L639 351L256 348L85 342ZM36 318L361 333L99 360L166 345L33 347L77 330L4 320Z"/>
    <g fill="${ink}" stroke="${ink}" stroke-width="27" transform="translate(6 18)">${type}</g>
    <g fill="${red}" stroke="${red}" stroke-width="10" transform="translate(3 14)">${type}</g>
    <g fill="${ink}" stroke="${ink}" stroke-width="16" transform="translate(0 5)">${type}</g>
    <g fill="${ink}" stroke="${ink}" stroke-width="12">${type}</g>
    <g transform="translate(0 4)" fill="#bb5821">${type}</g>
    <g fill="url(#light)" transform="translate(117 34) skewX(-13) scale(1.35 1.17)">${letters('TURF')}</g>
    <g fill="url(#heat)" transform="translate(80 189) skewX(-13) scale(1.165 1.18)">${letters('QUAKE')}</g>
    <g fill="${white}">${lines}</g>
    <path d="M71 227L159 221L51 245L2 243L21 238L1 233Z" fill="#ffdc2e"/>
    <path d="M84 234L143 229L56 246L14 245ZM94 80L195 70L65 92ZM76 124L237 107L60 133ZM515 263L697 244L677 253L589 256ZM553 68L685 57L573 73Z" fill="${ink}"/>
    <g clip-path="url(#type)"><path d="${grunge}" fill="${ink}" opacity=".55"/></g>
  </g>`)
}

const w=white,k='#09122b',r='#ff4824',y='#ffca27',b='#2569fd',c='#62eeff'
const path=(d,color=k,stroke='none',n=0)=>`<path d="${d}" fill="${color}" stroke="${stroke}" stroke-width="${n}" stroke-linejoin="miter" stroke-miterlimit="3"/>`
const eye=(d)=>path(d,w)+path(d,k,'none',0).replace('<path','<path opacity=".08"')
const outline=(d,fill)=>path(d,k,w,10)+path(d,fill,k,5)
export const badges = [
  // Nitro • a flaming piston
  outline('M12 68L64 61L27 16L108 49L102 10L157 55L167 28L191 85L177 145L128 179L50 161L79 145L13 112L60 114Z',r)+
  path('M43 79L97 89L61 49L134 86L129 49Q227 127 115 161L69 142L100 140L44 111L90 119Z',y)+
  path('M82 103L112 65L130 88L168 79L160 127L126 155L78 145L59 128Z')+
  path('M85 111L107 81L114 109L154 94L144 125L118 144L104 139L119 120L78 135Z',w)+
  path('M118 96L178 70L140 110L150 93L119 107Z',r),
  // Surge • a curled electric wave
  outline('M12 114Q21 76 60 54L25 56Q80 3 143 34Q179 51 188 110L158 93L150 123L124 92L112 108L166 125L128 163L139 147L53 183L80 150L14 150L43 123Z',b)+
  path('M38 93Q74 38 138 50L115 55Q158 56 177 89Q121 61 101 98L128 100L41 144L78 99L53 107L79 79Z',c)+
  path('M16 135L120 62L98 100L175 84L64 172L90 123Z',w,k,6)+
  path('M46 123L106 79L85 109L149 94L84 148L104 115Z',y),
  // Fangs • twin emerald viper fangs
  outline('M9 23L63 50L100 30L137 50L191 23L170 115L142 160L126 124L100 186L74 124L58 160L30 115Z','#00aa75')+
  path('M99 45L153 65L129 80L100 137L71 80L47 65Z','#beff40')+
  path('M20 45L80 76L98 122L120 76L180 45L146 101L100 161L53 101Z')+
  path('M42 65L79 84L77 95L55 85ZM158 65L121 84L123 95L145 85Z',y)+
  path('M48 103L80 118L62 146ZM152 103L120 118L138 146Z',w),
  // Aces • spade with a neon star
  outline('M100 11L174 83Q206 119 166 146Q146 160 121 144L140 178L60 178L79 144Q43 165 19 128Q6 108 26 83Z','#7c27de')+
  path('M100 29L163 94Q184 118 156 132L114 116L124 163H77L88 116L46 133Q15 120 40 92Z','#fc65b8')+
  path('M100 38L118 87H167L125 112L139 154L100 127L61 154L75 112L33 87H82Z',w,k,5)+
  path('M100 75L111 98L130 101L113 113L116 130L100 119L84 130L87 113L70 101L89 98Z','#7924cf'),
  // Anvils • forge
  outline('M11 44L67 54L82 28L180 28L184 88L147 97L130 119L166 145L166 170L43 170L47 140L83 120L76 98L37 91Z','#ffc11a')+
  path('M26 57L84 65L94 43L164 44L164 76L80 80L50 77Z',w)+
  path('M29 61L86 71L94 58L174 59L174 75L116 87L104 107L95 89L51 80Z')+
  path('M99 101L118 98L110 128L141 151L63 151L96 128Z')+
  path('M57 14L66 45L34 29L54 30Z',y),
  // Howl • ice wolf
  outline('M12 16L77 49L100 39L123 49L188 16L169 86L187 122L150 120L134 158L100 187L66 158L50 120L13 122L31 86Z','#69daf6')+
  path('M26 33L66 64L43 73ZM174 33L134 64L157 73ZM40 89L78 83L100 52L122 83L160 89L133 128L100 168L67 128Z',w)+
  path('M40 73L86 89L100 119L114 89L160 73L140 106L121 111L117 135L134 134L100 167L66 134L83 135L79 111L60 106Z')+
  eye('M61 88L83 98L80 102L70 99ZM139 88L117 98L120 102L130 99Z')+
  path('M91 131L100 114L109 131Z','#71efff'),
  // Razors • hooked dorsal blade
  outline('M8 126L78 95L55 28Q119 36 152 92L188 111L167 153L139 143L75 175L98 132L50 143L54 129Z','#fb1974')+
  path('M69 42L113 78L96 83L109 112L52 118L133 126L98 155L154 133L167 139L173 118L142 99L117 103L132 88Z','#28ffe4')+
  path('M149 107L172 117L140 123ZM73 122L130 108L117 123Z')+
  path('M67 64L27 88L56 86L29 103L80 86ZM113 137L153 131L139 144L136 135L128 146L126 138Z',w),
  // Havoc • volcanic two-horned skull
  outline('M12 18L64 57L100 45L136 57L188 18L178 84L158 99L162 135L133 139L125 176H75L67 139L38 135L42 99L22 84Z','#ed3f36')+
  path('M25 45L68 78L100 59L132 78L175 45L154 89L141 95L145 121L119 132L115 157H85L81 132L55 121L59 95L46 89Z',w)+
  path('M49 78L94 97L90 111L70 114L59 103ZM151 78L106 97L110 111L130 114L141 103ZM100 110L113 130L100 126L87 130ZM88 143H94V161H88ZM106 143H112V161H106Z')+
  path('M112 27L100 71L114 64L98 95L100 79L87 85Z',r)
].map(body=>svg(200,200,body))
