<template>
  <!-- What comes out at the end: the authentication report. An example, the same size as the two cards of MatchPicture
       beside it, whose shirt and mud it borrows (#mp-kit, #mp-mud). -->
  <svg class="wp-rp" viewBox="0 0 236 390" role="img" aria-label="The authentication report for that shirt">
    <defs>
      <linearGradient id="rp-gold" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFE45C" /><stop offset="1" stop-color="#FFC21A" /></linearGradient>
    </defs>
    <rect y="10" width="236" height="380" rx="16" fill="#061510" opacity="0.45" />
    <rect width="236" height="380" rx="16" fill="#FFFFFF" />
    <path d="M0 16Q0 0 16 0H220Q236 0 236 16V62H0Z" fill="#0B7A46" />
    <text x="16" y="28" class="rp-title">Authentication</text><text x="16" y="48" class="rp-title">report</text>

    <!-- The two photos side by side, with the same stain circled on both -->
    <rect x="14" y="74" width="100" height="100" rx="6" fill="#2A9160" /><rect x="122" y="74" width="100" height="100" rx="6" fill="#D5DFD8" />
    <g transform="translate(20 78) scale(0.42)"><use href="#mp-kit" /><use href="#mp-mud" /></g>
    <g transform="translate(130 78) scale(0.42)"><use href="#mp-kit" /><use href="#mp-mud" opacity="0.62" /></g>
    <g fill="none" stroke="#12B76A" stroke-width="3"><circle cx="79" cy="138" r="12" /><circle cx="189" cy="138" r="12" /><path d="M91 138H177" /></g>

    <rect x="14" y="184" width="208" height="38" rx="8" fill="#E3F3EA" />
    <text x="26" y="209" class="rp-grade">Grade 9</text><text x="210" y="209" text-anchor="end" class="rp-line">Matched</text>

    <g v-for="(t, n) in ['Name position', 'Mud stain', 'Crease']" :key="t" :transform="`translate(26 ${242 + n * 25})`" class="rp-check" :style="{ '--n': n }">
      <circle r="9" fill="#12B76A" /><path d="M-4 0.5l3 3 5.5-6" fill="none" stroke="#fff" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" />
      <text x="18" y="5.5" class="rp-line">{{ t }}</text>
    </g>
    <path d="M16 315H220M16 327H168" stroke="#D3DCD7" stroke-width="5" stroke-linecap="round" />
    <rect x="12" y="338" width="108" height="30" rx="15" fill="#0E2A24" /><text x="66" y="359" text-anchor="middle" class="rp-cap">Your report</text>

    <!-- The star, with small ones flashing in turn around it -->
    <g transform="translate(194 32)"><path :d="star(21)" fill="url(#rp-gold)" stroke="#fff" stroke-width="1.5" stroke-linejoin="round" class="rp-star" /></g>
    <g v-for="(p, n) in sparks" :key="n" :transform="`translate(${p.x} ${p.y})`"><path :d="star(p.r)" fill="#FFD83D" class="rp-star rp-spark" :style="{ '--n': n }" /></g>
  </svg>
</template>

<script setup>
/** A five-pointed star around 0,0. */
const star = (r) => `M${Array.from({ length: 10 }, (_, i) => {
  const a = (i * Math.PI) / 5 - Math.PI / 2, d = i % 2 ? r * 0.46 : r
  return `${(Math.cos(a) * d).toFixed(1)} ${(Math.sin(a) * d).toFixed(1)}`
}).join('L')}Z`
const sparks = [{ x: 165, y: 16, r: 6 }, { x: 222, y: 13, r: 5 }, { x: 163, y: 48, r: 4.5 }, { x: 223, y: 50, r: 6 }]
</script>

<style scoped>
.wp-rp { display: block; width: 100%; height: auto; }
.wp-rp text { font-family: var(--wp-display); }
.rp-title { font-weight: 750; font-size: 18px; letter-spacing: -0.02em; fill: #fff; }
.rp-grade { font-weight: 800; font-size: 19px; fill: #0B7A46; }
.rp-line { font-weight: 600; font-size: 16px; fill: #0E2A24; }
.rp-cap { font-weight: 650; font-size: 17px; fill: #fff; }
/* Each detail is ticked off just after it is joined up in the picture beside it. The star flashes slowly enough to be safe
   for people sensitive to flashing, and stays still for anyone who has asked for less movement. */
@media (prefers-reduced-motion: no-preference) {
  .rp-check { animation: rp-in 0.35s ease-out calc(1.3s + var(--n) * 0.35s) backwards; }
  .rp-star { animation: rp-flash 1.5s ease-in-out infinite; }
  .rp-spark { animation-delay: calc(var(--n) * -0.4s); }
}
@keyframes rp-in { from { opacity: 0; } to { opacity: 1; } }
@keyframes rp-flash { 0%, 100% { opacity: 1; transform: scale(1.08); } 50% { opacity: 0.25; transform: scale(0.82); } }
</style>
