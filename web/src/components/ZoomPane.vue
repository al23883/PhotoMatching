<template>
  <!--
    Zoom and pan for whatever is inside (a photo with its overlay boxes, which zoom with it).
    Wheel = zoom at the cursor, drag = pan, double-click = toggle 3x / fit, buttons for touch and keyboard users.
    Give it focusBox ([x, y, w, h] in thousandths of the content) to zoom straight to a feature.
  -->
  <div ref="container" class="wp-zoom" :class="{ 'wp-zoom--zoomed': scale > 1.01, 'wp-zoom--dragging': dragging, 'wp-zoom--fluid': fluid }"
       @wheel="onWheel" @pointerdown="onDown" @pointermove="onMove" @pointerup="onUp" @pointercancel="onUp"
       @dblclick="onDouble" @click.capture="onClickCapture" @dragstart.prevent>
    <div ref="inner" class="wp-zoom-inner" :style="{ transform: `translate(${tx}px, ${ty}px) scale(${scale})`, '--wp-zoom': scale }">
      <slot />
    </div>
    <div class="wp-zoom-controls no-print" @pointerdown.stop @dblclick.stop>
      <q-btn dense flat round size="sm" icon="remove" @click.stop="zoomBy(1 / 1.5)" :disable="scale <= 1"><q-tooltip>Zoom out</q-tooltip></q-btn>
      <span class="wp-zoom-level">{{ Math.round(scale * 100) }}%</span>
      <q-btn dense flat round size="sm" icon="add" @click.stop="zoomBy(1.5)" :disable="scale >= maxScale"><q-tooltip>Zoom in</q-tooltip></q-btn>
      <q-btn dense flat round size="sm" icon="fit_screen" @click.stop="reset" :disable="scale <= 1"><q-tooltip>Fit</q-tooltip></q-btn>
    </div>
  </div>
</template>

<script setup>
import { ref, watch, nextTick } from 'vue'

const props = defineProps({
  focusBox: { type: Array, default: null },   // [x, y, w, h] in thousandths of the content
  maxScale: { type: Number, default: 8 },
  fluid: Boolean,
})

const container = ref(null)
const inner = ref(null)
const scale = ref(1)
const tx = ref(0)
const ty = ref(0)
const dragging = ref(false)
let drag = null
let moved = false

// Size of the visible area and of the zoomable layer (which fills it at scale 1).
function sizes() {
  // Layout sizes, not getBoundingClientRect: the dialog's opening animation scales everything on screen.
  const c = container.value
  return { cw: c?.clientWidth ?? 0, ch: c?.clientHeight ?? 0, w: inner.value?.offsetWidth ?? 0, h: inner.value?.offsetHeight ?? 0 }
}

// Where the photo itself sits inside the layer (it is centred and may not fill it).
function photoRect() {
  const el = inner.value?.querySelector('.wp-boxes, img') ?? inner.value
  return { x: el?.offsetLeft ?? 0, y: el?.offsetTop ?? 0, w: el?.offsetWidth ?? 0, h: el?.offsetHeight ?? 0 }
}

// Keep the content covering the view when zoomed, centred when it's smaller than the view.
function clamp() {
  const { cw, ch, w, h } = sizes()
  const sw = w * scale.value, sh = h * scale.value
  tx.value = sw <= cw ? (cw - sw) / 2 : Math.min(0, Math.max(cw - sw, tx.value))
  ty.value = sh <= ch ? (ch - sh) / 2 : Math.min(0, Math.max(ch - sh, ty.value))
}

// Zoom keeping the point (px, py) of the view fixed under the cursor.
function zoomAt(factor, px, py) {
  const next = Math.min(props.maxScale, Math.max(1, scale.value * factor))
  const k = next / scale.value
  tx.value = px - (px - tx.value) * k
  ty.value = py - (py - ty.value) * k
  scale.value = next
  clamp()
}

function zoomBy(factor) {
  const { cw, ch } = sizes()
  zoomAt(factor, cw / 2, ch / 2)
}

function reset() {
  scale.value = 1
  clamp()
}

function onWheel(e) {
  if (props.fluid && !e.ctrlKey && !e.metaKey && scale.value <= 1.01) return
  e.preventDefault()
  const r = container.value.getBoundingClientRect()
  zoomAt(e.deltaY < 0 ? 1.2 : 1 / 1.2, e.clientX - r.left, e.clientY - r.top)
}

function onDouble(e) {
  if (scale.value > 1.01) return reset()
  const r = container.value.getBoundingClientRect()
  zoomAt(3, e.clientX - r.left, e.clientY - r.top)
}

function onDown(e) {
  if (scale.value <= 1.01 || e.button !== 0) return
  drag = { x: e.clientX, y: e.clientY, tx: tx.value, ty: ty.value }
  moved = false
}

function onMove(e) {
  if (!drag) return
  const dx = e.clientX - drag.x, dy = e.clientY - drag.y
  if (!moved && Math.hypot(dx, dy) > 4) {
    moved = true
    dragging.value = true
    container.value.setPointerCapture?.(e.pointerId)
  }
  if (!moved) return
  tx.value = drag.tx + dx
  ty.value = drag.ty + dy
  clamp()
}

function onUp() {
  drag = null
  dragging.value = false
}

// A drag must not also count as a click on a feature box underneath.
function onClickCapture(e) {
  if (moved) {
    e.stopPropagation()
    e.preventDefault()
    moved = false
  }
}

// Zoom so the box (thousandths of the photo) fills about half the view, centred.
async function focusOn(box) {
  await nextTick()
  const { cw, ch } = sizes()
  const p = photoRect()
  if (!box || !p.w || !p.h) return reset()
  const bw = Math.max(box[2], 20) / 1000 * p.w, bh = Math.max(box[3], 20) / 1000 * p.h
  // Auto-zoom stops at 5x: beyond that a match photo is mostly enlarged pixels. People can still zoom further.
  const next = Math.min(5, props.maxScale, Math.max(1, Math.min(cw / bw, ch / bh) * 0.5))
  const cx = p.x + (box[0] + box[2] / 2) / 1000 * p.w, cy = p.y + (box[1] + box[3] / 2) / 1000 * p.h
  scale.value = next
  tx.value = cw / 2 - cx * next
  ty.value = ch / 2 - cy * next
  clamp()
}

watch(() => props.focusBox, (b) => focusOn(b), { deep: true })

defineExpose({ reset, focusOn })
</script>

<style lang="sass">
.wp-zoom
  position: relative
  overflow: hidden
  width: 100%
  height: 100%
  touch-action: none
  user-select: none
  // The browser's own image drag (the ghost picture) would cancel the pan, so pictures here can't be dragged out.
  img
    -webkit-user-drag: none
    user-drag: none
.wp-zoom--zoomed
  cursor: grab
.wp-zoom--dragging
  cursor: grabbing
.wp-zoom-inner
  position: absolute
  left: 0
  top: 0
  width: 100%
  height: 100%
  display: flex
  align-items: center
  justify-content: center
  transform-origin: 0 0
  img
    max-width: 100%
    max-height: 100%
  transition: transform 0.18s ease-out
.wp-zoom--dragging .wp-zoom-inner
  transition: none
.wp-zoom-controls
  position: absolute
  right: 8px
  bottom: 8px
  display: flex
  align-items: center
  gap: 2px
  padding: 2px 4px
  border-radius: 999px
  background: rgba(255, 255, 255, 0.92)
  box-shadow: 0 2px 10px rgba(14, 16, 18, 0.18)
  z-index: 2
.wp-zoom-level
  font: 600 11px/1 'JetBrains Mono', monospace
  min-width: 38px
  text-align: center
  color: var(--wp-text)
.wp-zoom--fluid
  height: auto
  .wp-zoom-inner
    position: relative
    height: auto
    display: block
  .wp-zoom-controls
    right: 6px
    bottom: 6px
    opacity: 0
    transition: opacity 0.18s
.wp-zoom--fluid:hover, .wp-zoom--fluid:focus-within, .wp-zoom--fluid.wp-zoom--zoomed
  .wp-zoom-controls
    opacity: 1
@media (hover: none)
  .wp-zoom--fluid .wp-zoom-controls
    opacity: 1
@media print
  .wp-zoom-inner
    transform: none !important
</style>
