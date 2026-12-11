<template>
  <!--
    A photo with feature boxes drawn on it. Boxes are [x, y, w, h] in thousandths of the image size, so they line
    up at any display size. An "active" box gets a spotlight; the others fade back.
  -->
  <div ref="root" class="wp-boxes" :class="{ 'wp-boxes--block': block, 'wp-boxes--has-active': dimmed ?? boxes.some((b) => b.active) }">
    <img :src="src" :alt="alt" :style="imgStyle" @load="onLoad" @error="$emit('load')" />
    <div v-for="b in placed" :key="b.key" class="wp-box"
         :class="[`wp-box--${b.tone || 'neutral'}`, { active: b.active, 'wp-box--circle': b.shape === 'circle', 'wp-box--movable': canMove(b), dragging: drag?.key === b.key }]"
         :style="[geometry(b), toneStyle(b)]"
         @pointerdown="startDrag($event, b)" @pointermove="onDrag" @pointerup="endDrag" @pointercancel="endDrag"
         @click.stop="onClick(b)">
      <span v-if="b.label" class="wp-box-tag" :class="tagPlace(b)" :style="tagStyle(b)">{{ b.label }}</span>
      <q-tooltip v-if="b.tooltip && !drag" max-width="320px" class="pre-wrap">{{ b.tooltip }}{{ canMove(b) ? '\n\nDrag to move this circle.' : '' }}</q-tooltip>
    </div>
  </div>
</template>

<script setup>
// boxes: [{ key, label, box: [x,y,w,h], tone: 'match' | 'mismatch' | 'ref' | 'neutral', shape?: 'circle' | 'box', active?, tooltip? }]
import { ref, computed } from 'vue'
import { isLight } from '../branding.js'

const props = defineProps({
  src: { type: String, required: true },
  alt: { type: String, default: '' },
  boxes: { type: Array, default: () => [] },
  imgStyle: { type: [String, Object], default: '' },
  block: { type: Boolean, default: false },
  // Fade every box that isn't active. Defaults to "when any box here is active"; pass true when a feature is selected
  // that has no box on this photo, so the others still step back.
  dimmed: { type: Boolean, default: null },
  // Circles can be dragged to a new spot; each drop emits "move" with the circle's key and its new centre [x, y]
  // in thousandths of the photo.
  movable: { type: Boolean, default: false },
  // The colour of matching ("match") circles and boxes, e.g. "#0F7A52". Empty keeps the default green.
  ringColor: { type: String, default: '' },
})
const emit = defineEmits(['select', 'load', 'move'])

// The photo's width / height. Boxes are in thousandths of each side, so a circle has to allow for the photo's
// shape or it comes out as an oval (tall on portrait photos, wide on landscape ones).
const aspect = ref(1)
function onLoad(e) {
  const img = e.target
  if (img.naturalWidth && img.naturalHeight) aspect.value = img.naturalWidth / img.naturalHeight
  emit('load')
}

// A circle is a true circle around the centre of the feature box, a little larger than the box (and at least a
// minimum size) so it rings the detail instead of cutting through it.
function geometry(b) {
  let [x, y, w, h] = b.box
  if (b.shape === 'circle') {
    const a = aspect.value
    // Work in units of thousandths of the photo's WIDTH for both directions, so the circle is round.
    const wW = w, hW = h / a
    // Never wider or taller than the photo, so the ring always sits wholly on it (a ring hanging off the edge is
    // clipped on screen, and the PDF capture draws it outside the photo).
    const d = Math.min(Math.max(Math.max(wW, hW) * 1.3, 40), 1000 * 0.96, (1000 / a) * 0.96)
    const dw = d, dh = d * a // the same diameter, back in thousandths of width and of height
    // Centred on the feature, but nudged inward where needed to stay inside the photo.
    const cx = Math.min(Math.max(x + w / 2, dw / 2 + 2), 1000 - dw / 2 - 2)
    const cy = Math.min(Math.max(y + h / 2, dh / 2 + 2), 1000 - dh / 2 - 2)
    return { left: (cx - dw / 2) / 10 + '%', top: (cy - dh / 2) / 10 + '%', width: dw / 10 + '%', height: dh / 10 + '%' }
  }
  return { left: x / 10 + '%', top: y / 10 + '%', width: w / 10 + '%', height: h / 10 + '%' }
}

// ---- Colour ----
// Set inline rather than through a CSS variable or color-mix(), which the PDF capture (html2canvas) can't read.
const HEX = /^#[0-9a-f]{6}$/i
function rgba(hex, a) {
  const n = parseInt(hex.slice(1), 16)
  return `rgba(${(n >> 16) & 255}, ${(n >> 8) & 255}, ${n & 255}, ${a})`
}
const coloured = (b) => (b.tone || 'neutral') === 'match' && HEX.test(props.ringColor || '')
const toneStyle = (b) => (coloured(b) ? { borderColor: props.ringColor, background: rgba(props.ringColor, 0.08) } : null)
const tagStyle = (b) => (coloured(b) ? { background: props.ringColor, color: isLight(props.ringColor) ? '#0E1012' : '#FFFFFF' } : null)

// ---- Dragging circles ----
const root = ref(null)
const drag = ref(null) // { key, pointerId, offset: [dx, dy], start: [x, y], centre: [x, y], moved }
let justDragged = false
const canMove = (b) => props.movable && b.shape === 'circle'
// The boxes as drawn: the one being dragged follows the pointer.
const centredOn = ([, , w, h], [cx, cy]) => [cx - w / 2, cy - h / 2, w, h]
const placed = computed(() => props.boxes.map((b) => (drag.value?.key === b.key ? { ...b, box: centredOn(b.box, drag.value.centre) } : b)))
function centreOf(b) {
  const g = geometry(b)
  return [(parseFloat(g.left) + parseFloat(g.width) / 2) * 10, (parseFloat(g.top) + parseFloat(g.height) / 2) * 10]
}
function pointer(e) {
  const r = root.value.getBoundingClientRect()
  return [(e.clientX - r.left) / r.width * 1000, (e.clientY - r.top) / r.height * 1000]
}
const clamp = (v) => Math.min(1000, Math.max(0, v))
function startDrag(e, b) {
  if (!canMove(b) || e.button !== 0) return
  // Keep a surrounding ZoomPane from panning while a circle is moved.
  e.stopPropagation()
  e.preventDefault()
  const [px, py] = pointer(e)
  const [cx, cy] = centreOf(b)
  drag.value = { key: b.key, pointerId: e.pointerId, offset: [px - cx, py - cy], start: [cx, cy], centre: [cx, cy], moved: false }
  e.currentTarget.setPointerCapture?.(e.pointerId)
}
function onDrag(e) {
  const d = drag.value
  if (!d || e.pointerId !== d.pointerId) return
  const [px, py] = pointer(e)
  d.centre = [clamp(px - d.offset[0]), clamp(py - d.offset[1])]
  if (Math.hypot(d.centre[0] - d.start[0], d.centre[1] - d.start[1]) > 4) d.moved = true
}
function endDrag(e) {
  const d = drag.value
  if (!d || e.pointerId !== d.pointerId) return
  drag.value = null
  if (d.moved) {
    justDragged = true
    emit('move', d.key, d.centre.map((v) => Math.round(v)))
  }
}
function onClick(b) {
  if (justDragged) { justDragged = false; return }
  emit('select', b.key)
}

// Where a label goes so it stays on the photo: above the shape normally, below it when the shape is at the top
// edge, and just inside the ring when the ring fills the photo from top to bottom.
function tagPlace(b) {
  if (b.shape !== 'circle') return { inside: b.box[1] < 70 }
  const g = geometry(b)
  const top = parseFloat(g.top), bottom = top + parseFloat(g.height)
  if (top >= 7) return {}
  return bottom <= 93 ? { inside: true } : { within: true }
}
</script>

<style lang="sass">
.wp-boxes
  position: relative
  display: inline-block
  line-height: 0
  max-width: 100%
  overflow: hidden
  img
    display: block
    max-width: 100%
    height: auto
.wp-boxes--block
  display: block
  img
    width: 100%

// Inside a ZoomPane, --wp-zoom is the zoom factor: outlines and labels are divided by it so they stay the same
// size on screen while the photo is magnified underneath.
.wp-box
  position: absolute
  border: calc(2px / var(--wp-zoom, 1)) solid
  border-radius: 4px
  cursor: pointer
  transition: opacity 0.2s, box-shadow 0.2s, border-width 0.1s
  &:hover
    border-width: 3px
.wp-box--match
  border-color: #0F7A52
  background: rgba(15, 122, 82, 0.08)
  .wp-box-tag
    background: #0F7A52
.wp-box--mismatch
  border-color: #E5484D
  background: rgba(229, 72, 77, 0.08)
  .wp-box-tag
    background: #E5484D
.wp-box--ref
  border-color: #2B59FF
  background: rgba(43, 89, 255, 0.08)
  .wp-box-tag
    background: #2B59FF
.wp-box--circle
  border-radius: 50%
  border-width: calc(3px / var(--wp-zoom, 1))
  box-shadow: 0 0 0 calc(2px / var(--wp-zoom, 1)) rgba(255, 255, 255, 0.85), inset 0 0 0 calc(1px / var(--wp-zoom, 1)) rgba(255, 255, 255, 0.6)
  .wp-box-tag
    left: 50%
    top: -4px
    transform: translate(-50%, -100%)
    border-radius: 999px
    &.inside
      top: auto
      bottom: -4px
      transform: translate(-50%, 100%)
    &.within
      top: 6%
      transform: translate(-50%, 0)
.wp-box--movable
  cursor: grab
  touch-action: none
  &.dragging
    cursor: grabbing
    transition: none
    z-index: 2
.wp-box--neutral
  border-color: #FFFFFF
  .wp-box-tag
    background: #0E1012

.wp-box-tag
  font-size: calc(11px / var(--wp-zoom, 1)) !important
  padding: calc(3px / var(--wp-zoom, 1)) calc(5px / var(--wp-zoom, 1)) !important
  position: absolute
  left: -2px
  top: -2px
  transform: translateY(-100%)
  padding: 3px 5px
  border-radius: 4px 4px 4px 0
  color: #FFFFFF
  font: 600 11px/1 'Plus Jakarta Sans Variable', sans-serif
  white-space: nowrap
  &.inside
    transform: none
    border-radius: 0 0 4px 0

// Spotlight: the active box stays bright, the photo around it dims, and every other box steps right back - a
// hairline outline with no fill, ring or label - so nothing competes with the selected area. Hovering one brings
// it up enough to see what it is and click it.
.wp-boxes--has-active .wp-box:not(.active)
  opacity: 0.18
  border-width: calc(1px / var(--wp-zoom, 1))
  background: transparent
  box-shadow: none
  .wp-box-tag
    display: none
  &:hover
    opacity: 0.6
    border-width: calc(1px / var(--wp-zoom, 1))
.wp-box.active
  border-width: calc(3px / var(--wp-zoom, 1))
  box-shadow: 0 0 0 4000px rgba(14, 16, 18, 0.45)
  z-index: 1
</style>
