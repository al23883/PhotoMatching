<template>
  <!-- What the app does, as a picture: a match photo and your shirt, with the same details joined up: the mud and creases
       are the same shapes on both, fresh in the photo and dried in on the shirt. Drawn, not a real photo. -->
  <svg class="wp-mp" viewBox="0 0 496 390" role="img" aria-label="A match photo and your shirt side by side, with the same details joined up">
    <defs>
      <linearGradient id="mp-sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#0C3B30" /><stop offset="1" stop-color="#1C6B50" /></linearGradient>
      <linearGradient id="mp-wall" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#F3F6F2" /><stop offset="1" stop-color="#D5DFD8" /></linearGradient>
      <clipPath id="mp-photo"><rect width="236" height="380" rx="16" /></clipPath>
      <clipPath id="mp-shirt"><path :d="SHIRT" /></clipPath>
      <g id="mp-kit">
        <path :d="SHIRT" fill="#FBFCFA" />
        <g clip-path="url(#mp-shirt)">
          <path v-for="x in [8, 44, 80, 116, 152, 188]" :key="x" :d="`M${x - 8} 0h16v240h-16z`" fill="#BFE3CF" />
          <path d="M150 0H210V240H140Q158 130 150 0Z" fill="#0E2A24" opacity="0.12" />
          <path d="M34 216Q100 228 166 216V240H34Z" fill="#0B7A46" />
          <path d="M-4 92L38 108L34 124L-8 106ZM204 92L162 108L166 124L208 106Z" fill="#0B7A46" />
        </g>
        <path d="M70 13Q100 31 130 13L134 19Q100 41 66 19Z" fill="#0B7A46" />
        <text x="100" y="68" text-anchor="middle" font-size="19" textLength="108" class="wp-mp-print">VERIWORN</text>
        <text x="100" y="163" text-anchor="middle" font-size="102" letter-spacing="-4" class="wp-mp-print">10</text>
        <!-- Creases go over the print, as they do on the cloth: a shadow with a lit edge -->
        <g clip-path="url(#mp-shirt)">
          <template v-for="(c, n) in creases" :key="n"><path :d="c.lit" fill="#fff" opacity="0.75" /><path :d="c.dark" fill="#22443A" opacity="0.55" /></template>
        </g>
      </g>
      <g id="mp-mud" clip-path="url(#mp-shirt)">
        <g v-for="(m, n) in mud" :key="n"><path :d="m.edge" fill="#8A6038" opacity="0.6" /><path :d="m.body" fill="#5F3F22" /><path :d="m.core" fill="#452C16" opacity="0.7" /></g>
      </g>
    </defs>

    <!-- The match photo: a player from behind, under the lights -->
    <g>
      <rect y="10" width="236" height="380" rx="16" fill="#061510" opacity="0.45" />
      <g clip-path="url(#mp-photo)">
        <rect width="300" height="390" fill="url(#mp-sky)" />
        <path d="M0 96Q150 74 300 96V236H0Z" fill="#14503F" />
        <circle v-for="(p, n) in crowd" :key="n" :cx="p.x" :cy="p.y" r="5.5" :fill="p.c" />
        <rect y="222" width="300" height="26" fill="#0A2B22" />
        <rect y="248" width="300" height="142" fill="#2A9160" />
        <path d="M0 292H300V340H0Z" fill="#238354" />
        <path d="M36 0L-60 250H130ZM200 0L110 250H310Z" fill="#fff" opacity="0.06" />
        <g fill="#F2FFF7"><circle v-for="x in [22, 36, 50, 186, 200, 214]" :key="x" :cx="x" cy="22" r="5" /></g>
        <g :transform="matrix(photo)">
          <path d="M8 96L-10 168Q-12 190 2 214L20 206Q14 186 18 168L34 108Z" fill="#B97A56" />
          <path d="M192 96L212 160Q216 182 200 206L184 196Q190 178 186 162L166 108Z" fill="#9C6243" />
          <path d="M42 222H158L166 330H112L100 262L88 330H34Z" fill="#0E2A24" />
          <path d="M82 -8H118V24Q100 34 82 24Z" fill="#A96B4A" />
          <path d="M72 -40Q72 -72 100 -72T128 -40Q128 -4 100 -2T72 -40Z" fill="#B97A56" />
          <path d="M70 -34Q66 -78 100 -78T130 -34Q126 -14 100 -14T70 -34Z" fill="#2B1C16" />
          <use href="#mp-kit" />
          <use href="#mp-mud" />
          <path v-for="(d, n) in splashes" :key="n" :d="d" fill="#5F3F22" />
        </g>
      </g>
      <rect x="12" y="338" width="114" height="30" rx="15" fill="#fff" /><text x="69" y="359" text-anchor="middle" class="wp-mp-cap" fill="#0E2A24">Match photo</text>
    </g>

    <!-- Your shirt, hung on a wall -->
    <g transform="translate(260 0)">
      <rect y="10" width="236" height="380" rx="16" fill="#061510" opacity="0.45" />
      <rect width="236" height="380" rx="16" fill="url(#mp-wall)" />
      <path transform="translate(-32 38)" d="M150 58V40q0-9 9-9t8-9-10-8-9 7M88 76L150 56L212 76" fill="none" stroke="#5E6B64" stroke-width="4" stroke-linecap="round" stroke-linejoin="round" />
      <g :transform="`translate(-260 0) ${matrix(own)}`">
        <path :d="SHIRT" fill="#0E2A24" opacity="0.16" transform="translate(9 11)" />
        <use href="#mp-kit" />
        <use href="#mp-mud" opacity="0.62" />
      </g>
      <rect x="12" y="338" width="100" height="30" rx="15" fill="#0E2A24" /><text x="62" y="359" text-anchor="middle" class="wp-mp-cap" fill="#fff">Your shirt</text>
    </g>

    <!-- The same details on both -->
    <g v-for="(m, n) in marks" :key="m.text" class="wp-mp-mark" :style="{ '--n': n }">
      <path :d="m.line" pathLength="1" class="wp-mp-line" />
      <circle v-for="(e, k) in [m.a, m.b]" :key="k" :cx="e.x" :cy="e.y" :r="m.r" class="wp-mp-ring" />
      <g class="wp-mp-tag" :transform="`translate(${m.mid.x} ${m.mid.y})`">
        <rect :x="-m.w / 2" y="-16" :width="m.w" height="33" rx="16" fill="#12B76A" />
        <text y="6" text-anchor="middle" class="wp-mp-cap" fill="#06251A">{{ m.text }}</text>
      </g>
    </g>
  </svg>
</template>

<script setup>
// The back of a shirt, drawn in a 200 x 230 space and placed twice.
const SHIRT = 'M70 13Q100 31 130 13L158 23Q178 31 186 56L204 104L166 119L160 98Q157 160 163 222Q100 236 37 222Q43 160 40 98L34 119L-4 104L14 56Q22 31 42 23Z'
const photo = { x: 15, y: 112, s: 0.96, r: -4 }
const own = { x: 282, y: 106, s: 0.96, r: 0 }
const matrix = (t) => `translate(${t.x} ${t.y}) rotate(${t.r}) scale(${t.s})`
function at([x, y], t) {
  const a = (t.r * Math.PI) / 180
  return { x: t.x + t.s * (x * Math.cos(a) - y * Math.sin(a)), y: t.y + t.s * (x * Math.sin(a) + y * Math.cos(a)) }
}
const marks = [
  { text: 'Name position', on: [48, 61], r: 15, w: 136, over: true },
  { text: 'Mud stain', on: [140, 142], r: 23, w: 106 },
  { text: 'Crease', on: [70, 196], r: 20, w: 84 },
].map((m) => {
  const a = at(m.on, photo), b = at(m.on, own)
  // Over the top of the name, so the line doesn't strike it out.
  if (m.over) {
    const y = Math.min(a.y, b.y) - 52
    return { ...m, a, b, mid: { x: 248, y }, line: `M${a.x} ${a.y - m.r}C${a.x} ${y} ${a.x + 40} ${y} ${a.x + 80} ${y}H${b.x - 60}C${b.x - 20} ${y} ${b.x} ${y} ${b.x} ${b.y - m.r}` }
  }
  return { ...m, a, b, mid: { x: 248, y: (a.y + b.y) / 2 }, line: `M${a.x + m.r} ${a.y}C${a.x + 90} ${a.y} ${b.x - 90} ${b.y} ${b.x - m.r} ${b.y}` }
})
// A crease: a sliver that is widest in the middle, from one point to another, bowed towards a third.
const sliver = ([x1, y1, cx, cy, x2, y2], w, o = 0) => `M${x1} ${y1 + o}Q${cx} ${cy + o} ${x2} ${y2 + o}Q${cx + w * 0.6} ${cy + o + w} ${x1} ${y1 + o}Z`
const creases = [
  [[40, 98, 58, 112, 70, 134], 7], [[42, 116, 54, 126, 60, 146], 5], [[160, 98, 144, 110, 134, 130], 7], [[161, 118, 150, 130, 146, 150], 5],
  [[42, 212, 62, 190, 102, 172], 9], [[42, 198, 58, 184, 84, 172], 6], [[56, 218, 76, 200, 108, 190], 7], [[108, 218, 126, 196, 152, 186], 8], [[122, 178, 138, 178, 158, 166], 6],
  [[72, 30, 84, 42, 104, 44], 5], [[20, 62, 26, 80, 24, 100], 6], [[182, 60, 174, 78, 178, 100], 6], [[96, 176, 100, 194, 94, 216], 6],
].map(([line, w]) => ({ dark: sliver(line, w * 1.35), lit: sliver(line, w * 1.35, 4) }))

// Mud: an uneven blob with flecks thrown off it. The same numbers every time, so both shirts get the same stains.
const noise = (n) => { const v = Math.sin(n * 127.1) * 43758.5453; return v - Math.floor(v) }
function blob(x, y, rx, ry, seed) {
  const N = 13
  const p = Array.from({ length: N }, (_, i) => { const a = (i / N) * Math.PI * 2, k = 0.68 + noise(seed + i) * 0.5; return [x + Math.cos(a) * rx * k, y + Math.sin(a) * ry * k] })
  const half = (a, b) => `${((a[0] + b[0]) / 2).toFixed(1)} ${((a[1] + b[1]) / 2).toFixed(1)}`
  return `M${half(p[N - 1], p[0])}${p.map((q, i) => `Q${q[0].toFixed(1)} ${q[1].toFixed(1)} ${half(q, p[(i + 1) % N])}`).join('')}Z`
}
const flecks = (x, y, rx, ry, seed, count) => Array.from({ length: count }, (_, i) => {
  const a = noise(seed + i * 3) * Math.PI * 2, far = 1.05 + noise(seed + i * 5) * 0.75, r = 0.8 + noise(seed + i * 7) * 1.9
  return blob(x + Math.cos(a) * rx * far, y + Math.sin(a) * ry * far, r * 1.3, r, seed + i)
}).join('')
const stain = (x, y, rx, ry, seed, count) => ({ edge: blob(x, y, rx * 1.14, ry * 1.16, seed), body: blob(x, y, rx, ry, seed) + flecks(x, y, rx, ry, seed, count), core: blob(x + rx * 0.1, y + ry * 0.12, rx * 0.55, ry * 0.5, seed + 40) })
const mud = [stain(141, 142, 16, 15, 3, 12), stain(134, 212, 25, 10, 21, 12), stain(50, 170, 9, 14, 57, 8), stain(170, 60, 12, 8, 75, 8), stain(28, 84, 7, 6, 90, 6)]
// On the player only: arms and shorts.
const splashes = [blob(4, 176, 6, 13, 11), blob(200, 170, 6, 11, 31), blob(66, 258, 17, 11, 45), blob(142, 250, 12, 15, 63), flecks(100, 256, 44, 16, 81, 14)]
const SEATS = ['#1E6B53', '#2B7F64', '#0F4435', '#3B8E73', '#185A46']
const crowd = Array.from({ length: 126 }, (_, i) => ({ x: (i % 21) * 15 + (Math.floor(i / 21) % 2) * 7, y: 112 + Math.floor(i / 21) * 19, c: SEATS[(i * 7 + (i >> 2)) % 5] }))
</script>

<style scoped>
.wp-mp { display: block; width: 100%; height: auto; }
.wp-mp-print { font-family: var(--wp-display); font-weight: 800; fill: #0E2A24; }
.wp-mp-cap { font-family: var(--wp-display); font-weight: 650; font-size: 17px; }
.wp-mp-line { fill: none; stroke: #12B76A; stroke-width: 3; stroke-dasharray: 1; }
.wp-mp-ring { fill: none; stroke: #12B76A; stroke-width: 3.5; }
/* Each match is found in turn, once, when the page opens. */
@media (prefers-reduced-motion: no-preference) {
  .wp-mp-line { animation: mp-draw 0.7s var(--wp-ease) calc(0.5s + var(--n) * 0.35s) backwards; }
  .wp-mp-ring { animation: mp-in 0.35s ease-out calc(0.35s + var(--n) * 0.35s) backwards; }
  .wp-mp-tag { animation: mp-in 0.35s ease-out calc(0.8s + var(--n) * 0.35s) backwards; }
}
@keyframes mp-draw { from { stroke-dashoffset: 1; } to { stroke-dashoffset: 0; } }
@keyframes mp-in { from { opacity: 0; } to { opacity: 1; } }
</style>
