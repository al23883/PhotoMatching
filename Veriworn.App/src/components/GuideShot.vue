<template>
  <!-- A guide screenshot with its numbered points. The active one is ringed, with an arrow pointing at it; without one
       ("All Steps" and printing) every point is ringed. On a phone the picture zooms in on the active point. -->
  <div class="wp-gs" :class="{ 'has-active': spot }">
    <div class="wp-gs-pan" :style="pan">
      <img :src="screen.image" :alt="`Screenshot: ${screen.title}`" width="1800" height="1125" draggable="false" />
      <div v-if="spot" class="wp-gs-ring" :style="box(spot.at)" />
      <template v-for="(p, i) in screen.points" :key="i">
        <div v-if="!spot" class="wp-gs-outline" :style="box(p.at)" />
        <button type="button" class="wp-gs-num" :class="{ 'is-active': i === active }" :style="corner(p.at)"
                :aria-label="`${i + 1}: ${p.title}`" :tabindex="spot ? 0 : -1" @click="$emit('pick', i)">{{ i + 1 }}</button>
      </template>
      <!-- Keyed, so the arrow lands afresh on each point -->
      <div v-if="spot" :key="`${screen.key}-${active}`" class="wp-gs-arrow" :class="`is-${arrow.side}`" :style="arrow.style" aria-hidden="true">
        <svg viewBox="0 0 48 64"><path d="M24 3 L45 27 H32 V61 H16 V27 H3 Z" /></svg>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue'
import { useQuasar } from 'quasar'

const props = defineProps({
  screen: { type: Object, required: true },
  // Index of the point being explained, or null to show them all.
  active: { type: Number, default: null },
})
defineEmits(['pick'])
const $q = useQuasar()
const ZOOM = 2.3
const spot = computed(() => (props.active == null ? null : props.screen.points[props.active]))
const zoomed = computed(() => !!spot.value && $q.screen.lt.sm)

const box = ([x, y, w, h]) => ({ left: `${x}%`, top: `${y}%`, width: `${w}%`, height: `${h}%` })
const corner = ([x, y]) => ({ left: `${Math.max(x, 1.4)}%`, top: `${Math.max(y, 2.2)}%` })

// The part of the screenshot on show, in %. All of it, except on a phone: a full-page screenshot is too small to read there,
// so the point is moved to the middle and enlarged. A point wider than the view is shown from its left side, where its label is.
const view = computed(() => {
  if (!zoomed.value) return { x: 0, y: 0, size: 100 }
  const [x, y, w, h] = spot.value.at
  const size = 100 / ZOOM
  const start = (from, length) => Math.min(100 - size, Math.max(0, length > size - 6 ? from - 3 : from + length / 2 - size / 2))
  return { x: start(x, w), y: start(y, h), size }
})
const pan = computed(() => (zoomed.value ? { transform: `scale(${ZOOM}) translate(${-view.value.x}%, ${-view.value.y}%)`, '--wp-gs-scale': 1 / ZOOM } : null))

// The arrow stands where there is room for it on show: under the point, above it, beside it, or inside a very large one.
const arrow = computed(() => {
  const [x, y, w, h] = spot.value.at
  const { x: vx, y: vy, size } = view.value
  const left = Math.max(x, vx), right = Math.min(x + w, vx + size), top = Math.max(y, vy), bottom = Math.min(y + h, vy + size)
  const midX = Math.min(vx + size * 0.92, Math.max(vx + size * 0.08, (left + right) / 2))
  const midY = Math.min(vy + size * 0.88, Math.max(vy + size * 0.12, (top + bottom) / 2))
  const tall = zoomed.value ? 23 : 15, wide = zoomed.value ? 14 : 9
  const at = (side, l, t) => ({ side, style: { left: `${l}%`, top: `${t}%` } })
  if (y + h + tall <= vy + size) return at('below', midX, y + h)
  if (y - tall >= vy) return at('above', midX, y)
  if (x - wide >= vx) return at('left', x, midY)
  if (x + w + wide <= vx + size) return at('right', x + w, midY)
  return at('below', midX, Math.min((top + bottom) / 2, vy + size - tall))
})
</script>

<style scoped>
.wp-gs { position: relative; overflow: hidden; border: 1px solid var(--wp-line-strong); border-radius: 12px; background: var(--wp-surface); aspect-ratio: 16 / 10; }
.wp-gs-pan { position: absolute; inset: 0; transform-origin: 0 0; transition: transform .45s var(--wp-ease); --wp-gs-scale: 1; }
.wp-gs img { display: block; width: 100%; height: 100%; }
.wp-gs-ring, .wp-gs-outline { position: absolute; border-radius: 8px; pointer-events: none; }
/* The huge shadow dims everything but the point. */
.wp-gs-ring { border: calc(3px * var(--wp-gs-scale)) solid var(--q-primary); box-shadow: 0 0 0 calc(3px * var(--wp-gs-scale)) #fff, 0 0 0 200vmax rgba(14, 42, 36, .34);
  transition: left .35s var(--wp-ease), top .35s var(--wp-ease), width .35s var(--wp-ease), height .35s var(--wp-ease); }
.wp-gs-outline { border: 2px solid var(--q-primary); box-shadow: 0 0 0 1px #fff; }
.wp-gs-num { position: absolute; z-index: 2; width: 26px; height: 26px; padding: 0; transform: translate(-50%, -50%) scale(var(--wp-gs-scale)); border: 2px solid #fff; border-radius: 50%;
  background: var(--wp-chip-neutral); color: #fff; font: 700 13px/1 var(--wp-display); cursor: pointer; box-shadow: 0 2px 6px rgba(14, 42, 36, .35);
  -webkit-print-color-adjust: exact; print-color-adjust: exact; }
.wp-gs-num.is-active, .wp-gs:not(.has-active) .wp-gs-num { background: var(--q-primary); }
.wp-gs:not(.has-active) .wp-gs-num { cursor: default; }
.wp-gs-num:focus-visible { outline: 3px solid var(--q-primary); outline-offset: 2px; }
.wp-gs-arrow { position: absolute; z-index: 1; width: 0; height: 0; pointer-events: none; scale: var(--wp-gs-scale); }
.wp-gs-arrow svg { position: absolute; left: -21px; top: 8px; width: 42px; height: 56px; overflow: visible; transform-origin: 21px -8px; filter: drop-shadow(0 3px 6px rgba(14, 42, 36, .4)); animation: wp-gs-nudge 1.1s ease-in-out infinite alternate; }
.wp-gs-arrow path { fill: var(--q-primary); stroke: #fff; stroke-width: 4; stroke-linejoin: round; paint-order: stroke; }
.wp-gs-arrow.is-below { rotate: 0deg; } .wp-gs-arrow.is-above { rotate: 180deg; }
.wp-gs-arrow.is-left { rotate: 90deg; } .wp-gs-arrow.is-right { rotate: -90deg; }
@keyframes wp-gs-nudge { from { transform: translateY(0); } to { transform: translateY(10px); } }
@media (prefers-reduced-motion: reduce) { .wp-gs-arrow svg { animation: none; } .wp-gs-pan, .wp-gs-ring { transition: none; } }
</style>
