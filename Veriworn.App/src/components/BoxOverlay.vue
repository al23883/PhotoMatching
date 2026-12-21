<template>
  <!--
    A photo with feature boxes drawn on it. Boxes are [x, y, w, h] in thousandths of the image size, so they line
    up at any display size. An "active" box gets a spotlight; the others fade back.
  -->
  <div ref="root" class="wp-boxes" :style="ringWidth ? { '--wp-ring': `${ringWidth}px` } : null" :class="{ 'wp-boxes--block': block, 'wp-boxes--fine': ringWidth > 0, 'wp-boxes--has-active': dimmed ?? boxes.some((b) => b.active) }">
    <img :src="src" :alt="alt" :style="imgStyle" @load="onLoad" @error="$emit('load')" />
    <div v-for="b in boxes" :key="b.key" class="wp-box"
         :class="[`wp-box--${b.tone || 'neutral'}`, { active: b.active, 'wp-box--circle': b.shape === 'circle', 'wp-box--marker': b.shape === 'marker', 'wp-box--movable': canMove(b), 'wp-box--resizable': canResize(b), dragging: dragKey === b.key }]"
         :style="[geometry(b), toneStyle(b)]"
         @pointerdown="startDrag($event, b)" @pointermove="onDrag($event, b)" @pointerup="endDrag" @pointercancel="endDrag"
         @click.stop="onClick(b)">
      <span v-if="b.label" class="wp-box-tag" :class="tagPlace(b)" :style="tagStyle(b)">{{ b.label }}</span>
      <q-tooltip v-if="b.tooltip && !dragKey" max-width="320px" class="pre-wrap" :delay="500">{{ b.tooltip }}{{ canMove(b) ? (canResize(b) ? '\n\nDrag the middle to move it, or its edge to resize it.' : '\n\nDrag to move it.') : '' }}</q-tooltip>
    </div>
    <!-- Drawing a new circle: a sheet over the photo that takes the pointer until it is drawn. -->
    <div v-if="drawing" class="wp-box-sheet" @pointerdown="startDraw" @pointermove="onDraw" @pointerup="endDraw" @pointercancel="drawn = null" @click.stop @dblclick.stop>
      <div v-if="drawn" class="wp-box wp-box--circle active" :class="`wp-box--${drawTone}`" :style="geometry({ shape: 'circle', box: drawn.box })" />
    </div>
  </div>
</template>

<script setup>
// boxes: [{ key, label, box: [x,y,w,h], tone: 'match' | 'partial' | 'mismatch' | 'unverifiable' | 'ref' | 'neutral', shape?: 'circle' | 'box', active?, tooltip? }]
import { ref, nextTick, watch } from 'vue'
import { isLight } from '../utils/branding.js'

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
  // Movable circles can also be resized, by a handle on the ring. Every move or resize also emits "change" with the
  // circle's key and its new feature box [x, y, w, h] in thousandths of the photo.
  resizable: { type: Boolean, default: false },
  // The colour of matching ("match") circles and boxes, e.g. "#0B7A46". Empty keeps the default green.
  ringColor: { type: String, default: '' },
  // Draw a circle: press on the middle of the detail and drag outwards (a click gives a standard size). Emits "draw"
  // with its feature box [x, y, w, h] in thousandths of the photo. drawTone: its colour while it is drawn.
  drawing: { type: Boolean, default: false },
  drawTone: { type: String, default: 'neutral' },
  // How circles are drawn: the line's thickness in screen px (0 = the standard 3), their size against the standard one
  // (0.5 = half as wide), and the smallest they are drawn at size 1, in thousandths of the photo's width.
  ringWidth: { type: Number, default: 0 },
  ringScale: { type: Number, default: 1 },
  minRing: { type: Number, default: 40 },
})
const emit = defineEmits(['select', 'load', 'move', 'change', 'draw'])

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
  // A marker: a small numbered dot on the very centre of the feature (kept a little in from the edges so it shows whole).
  if (b.shape === 'marker') {
    const cx = Math.min(Math.max(x + w / 2, 25), 975), cy = Math.min(Math.max(y + h / 2, 25), 975)
    return { left: cx / 10 + '%', top: cy / 10 + '%', width: '0', height: '0' }
  }
  if (b.shape === 'circle') {
    const a = aspect.value
    // Work in units of thousandths of the photo's WIDTH for both directions, so the circle is round.
    const wW = w, hW = h / a
    // Never wider or taller than the photo, so the ring always sits wholly on it (a ring hanging off the edge is
    // clipped on screen, and the PDF capture draws it outside the photo).
    const d = Math.min(Math.max(Math.max(wW, hW) * 1.3, props.minRing) * props.ringScale, 1000 * 0.96, (1000 / a) * 0.96)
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
const toneStyle = (b) => (coloured(b) ? { borderColor: props.ringColor, background: b.shape === 'circle' ? 'transparent' : rgba(props.ringColor, 0.08) } : null)
const tagStyle = (b) => (coloured(b) ? { background: props.ringColor, color: isLight(props.ringColor) ? '#0E1012' : '#FFFFFF' } : null)

// ---- Moving and resizing ----
// Grab the middle of a circle or box to move it; grab its edge (a circle's ring, a box's side or corner) to resize
// it. The cursor shows which. While dragging, only the shape being dragged is touched, straight on the page once a
// frame and on its own layer, so nothing else re-renders and the (often enlarged) photo underneath isn't repainted.
// Vue hears about it once, on release: "change" with the new feature box (and "move" with the centre, after a move).
const root = ref(null)
const dragKey = ref(null) // the shape being dragged (hides tooltips, marks it as dragging)
let drag = null // { el, b, mode, edges, centre (screen px), pointerId, start: [px, py], startBox, box, size: [w, h] (photo px), frame, moved }
let justDragged = false
// Circles and boxes can be moved (a marker is a fixed dot).
const canMove = (b) => props.movable && b.shape !== 'marker'
const canResize = (b) => canMove(b) && props.resizable
const clamp = (v, lo, hi) => Math.min(hi, Math.max(lo, v))

// What a press at this point would do: move, or resize (and for a box, which edges).
function hitTest(e, el, b) {
  if (!canResize(b)) return { mode: 'move' }
  const r = el.getBoundingClientRect()
  if (b.shape === 'circle') {
    const rad = r.width / 2
    const dist = Math.hypot(e.clientX - (r.left + rad), e.clientY - (r.top + r.height / 2))
    // On a small circle the edge takes at most half of it, so there is always a middle to move it by.
    return dist > rad - Math.min(Math.max(9, rad * 0.25), rad * 0.5) ? { mode: 'resize' } : { mode: 'move' }
  }
  const band = (len) => Math.min(Math.max(8, len * 0.2), len * 0.35)
  const edges = {
    l: e.clientX - r.left < band(r.width), r: r.right - e.clientX < band(r.width),
    t: e.clientY - r.top < band(r.height), b: r.bottom - e.clientY < band(r.height),
  }
  return edges.l || edges.r || edges.t || edges.b ? { mode: 'resize', edges } : { mode: 'move' }
}
function cursorFor(hit, b) {
  if (hit.mode === 'move') return 'move'
  if (b.shape === 'circle') return 'nwse-resize'
  const { l, r, t, b: bt } = hit.edges
  if ((l && t) || (r && bt)) return 'nwse-resize'
  if ((r && t) || (l && bt)) return 'nesw-resize'
  return l || r ? 'ew-resize' : 'ns-resize'
}

function startDrag(e, b) {
  if (!canMove(b) || e.button !== 0) return
  // Keep a surrounding ZoomPane from panning while a shape is moved.
  e.stopPropagation()
  e.preventDefault()
  const el = e.currentTarget
  const r = root.value.getBoundingClientRect()
  const hit = hitTest(e, el, b)
  const c = el.getBoundingClientRect()
  drag = { el, b, ...hit, centre: [c.left + c.width / 2, c.top + c.height / 2], pointerId: e.pointerId, start: [e.clientX, e.clientY], startBox: [...b.box], box: [...b.box], size: [r.width, r.height], frame: 0, moved: false }
  el.setPointerCapture?.(e.pointerId)
  el.style.willChange = 'left, top, width, height'
}

function onDrag(e, b) {
  const d = drag
  if (!d) {
    // Not dragging: show what a press here would do.
    if (canMove(b)) e.currentTarget.style.cursor = cursorFor(hitTest(e, e.currentTarget, b), b)
    return
  }
  if (e.pointerId !== d.pointerId) return
  const dxPx = e.clientX - d.start[0], dyPx = e.clientY - d.start[1]
  if (!d.moved) {
    if (Math.hypot(dxPx, dyPx) < 3) return // a click, not a drag
    d.moved = true
    dragKey.value = d.b.key
  }
  const dx = dxPx / d.size[0] * 1000, dy = dyPx / d.size[1] * 1000 // in thousandths of the photo
  const [x, y, w, h] = d.startBox
  if (d.mode === 'move') {
    d.box = [clamp(x + dx, -w / 2, 1000 - w / 2), clamp(y + dy, -h / 2, 1000 - h / 2), w, h]
  } else if (d.b.shape === 'circle') {
    // The ring grows or shrinks by how much nearer or further from its centre the pointer is than where it started.
    const [cxp, cyp] = d.centre
    const from = Math.max(4, Math.hypot(d.start[0] - cxp, d.start[1] - cyp))
    const k = clamp(Math.hypot(e.clientX - cxp, e.clientY - cyp) / from, 0.1, 20)
    const nw = clamp(w * k, 4, 1000), nh = clamp(h * k, 4, 1000)
    d.box = [x + w / 2 - nw / 2, y + h / 2 - nh / 2, nw, nh]
  } else {
    // A box: the grabbed sides follow the pointer.
    let x0 = x, y0 = y, x1 = x + w, y1 = y + h
    if (d.edges.l) x0 = clamp(x + dx, 0, x1 - 8)
    if (d.edges.r) x1 = clamp(x + w + dx, x0 + 8, 1000)
    if (d.edges.t) y0 = clamp(y + dy, 0, y1 - 8)
    if (d.edges.b) y1 = clamp(y + h + dy, y0 + 8, 1000)
    d.box = [x0, y0, x1 - x0, y1 - y0]
  }
  // Drawn at most once a frame, straight onto the shape.
  if (!d.frame) d.frame = requestAnimationFrame(() => {
    if (drag !== d) return
    d.frame = 0
    Object.assign(d.el.style, geometry({ shape: d.b.shape, box: d.box }))
  })
}

function endDrag(e) {
  const d = drag
  if (!d || e.pointerId !== d.pointerId) return
  drag = null
  if (d.frame) cancelAnimationFrame(d.frame)
  d.el.style.willChange = ''
  dragKey.value = null
  if (!d.moved) return
  justDragged = true
  // The new feature box, kept inside the photo.
  const [w, h] = d.box.slice(2).map((v) => clamp(v, 4, 1000))
  const box = [clamp(d.box[0], 0, 1000 - w), clamp(d.box[1], 0, 1000 - h), w, h].map((v) => Math.round(v))
  if (d.mode === 'move') emit('move', d.b.key, [box[0] + box[2] / 2, box[1] + box[3] / 2].map((v) => Math.round(v)))
  emit('change', d.b.key, box)
  // The page now draws it from the new box; if the new box was not taken up, put the shape back where its box says.
  nextTick(() => {
    const now = props.boxes.find((x) => x.key === d.b.key)
    if (now && d.el.isConnected) Object.assign(d.el.style, geometry(now))
  })
}
function onClick(b) {
  if (justDragged) { justDragged = false; return }
  emit('select', b.key)
}

// ---- Drawing ----
const drawn = ref(null) // { box, start: [screen x, y], centre: [x, y] in thousandths, pointerId }
const STANDARD = 60 // a click's circle: its feature box, in thousandths of the photo's width
// The feature box of a circle this wide round a centre: the ring is drawn 1.3 times its box (see geometry), so the ring
// comes out where it was drawn. Slid inwards where it would hang off the photo.
function boxRound([cx, cy], width) {
  const w = clamp(width, 10, Math.min(900, 900 / aspect.value)), h = Math.min(w * aspect.value, 900)
  return [clamp(cx - w / 2, 0, 1000 - w), clamp(cy - h / 2, 0, 1000 - h), w, h].map(Math.round)
}
function startDraw(e) {
  if (e.button !== 0) return
  // Keep a surrounding ZoomPane from panning (the wheel still zooms).
  e.stopPropagation()
  e.preventDefault()
  const r = root.value.getBoundingClientRect()
  const centre = [(e.clientX - r.left) / r.width * 1000, (e.clientY - r.top) / r.height * 1000]
  e.currentTarget.setPointerCapture?.(e.pointerId)
  drawn.value = { pointerId: e.pointerId, start: [e.clientX, e.clientY], centre, box: boxRound(centre, STANDARD) }
}
function onDraw(e) {
  const d = drawn.value
  if (!d || e.pointerId !== d.pointerId) return
  const reach = Math.hypot(e.clientX - d.start[0], e.clientY - d.start[1])
  if (reach < 4) return // a click so far
  d.box = boxRound(d.centre, reach * 2 / root.value.getBoundingClientRect().width * 1000 / 1.3)
}
function endDraw(e) {
  const d = drawn.value
  if (!d || e.pointerId !== d.pointerId) return
  drawn.value = null
  emit('draw', d.box)
}
watch(() => props.drawing, () => { drawn.value = null })

// Where a label goes so it stays on the photo: above the shape normally, below it when the shape is at the top
// edge, and just inside the ring when the ring fills the photo from top to bottom.
function tagPlace(b) {
  if (b.shape === 'marker') return {}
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
  border-color: #0B7A46
  background: rgba(11, 122, 70, 0.08)
  .wp-box-tag
    background: #0B7A46
.wp-box--mismatch
  border-color: #E5484D
  background: rgba(229, 72, 77, 0.08)
  .wp-box-tag
    background: #E5484D
.wp-box--partial
  border-color: #D97706
  background: rgba(217, 119, 6, 0.08)
  .wp-box-tag
    background: #B45309
.wp-box--unverifiable
  border-color: #5E6B64
  background: rgba(94, 107, 100, 0.08)
  .wp-box-tag
    background: #5E6B64
.wp-box--ref
  border-color: #2B59FF
  background: rgba(43, 89, 255, 0.08)
  .wp-box-tag
    background: #2B59FF
.wp-box--circle
  border-radius: 50%
  // A clear middle: the ring never tints the detail inside it.
  background: transparent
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
.wp-box-sheet
  position: absolute
  inset: 0
  z-index: 4
  cursor: crosshair
  touch-action: none
  .wp-box
    pointer-events: none
    transition: none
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

// A marker: no outline, just a small round numbered dot centred on the feature, with a white edge so it reads on
// any photo.
.wp-box.wp-box--marker
  border: 0 !important
  background: transparent !important
  box-shadow: none !important
  .wp-box-tag
    left: 0
    top: 0
    width: 18px
    height: 18px
    padding: 0 !important
    font-size: 10px !important
    line-height: 14px
    text-align: center
    border-radius: 50%
    border: 2px solid #FFFFFF
    box-sizing: border-box
    transform: translate(-50%, -50%)
    box-shadow: 0 1px 3px rgba(0, 0, 0, 0.45)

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
// Shapes that can be moved stay visible enough to grab while another one is selected.
.wp-boxes--has-active .wp-box--movable:not(.active)
  opacity: 0.55
  border-width: calc(2px / var(--wp-zoom, 1))
.wp-box.dragging
  opacity: 1 !important
  transition: none !important
  z-index: 3
.wp-box.active
  border-width: calc(3px / var(--wp-zoom, 1))
  box-shadow: 0 0 0 4000px rgba(14, 16, 18, 0.45)
  z-index: 1

// Circles with a chosen thickness (ringWidth). Browsers round a border up to a whole pixel before the zoom enlarges it,
// so at 5x nothing thinner than 5px could be drawn; a shadow isn't rounded, so the line is drawn as one instead.
.wp-boxes--fine .wp-box.wp-box--circle
  border-width: 0
  &:not(.active)
    box-shadow: none
  &::before
    content: ''
    position: absolute
    inset: 0
    border-radius: 50%
    pointer-events: none
    box-shadow: inset 0 0 0 calc(var(--wp-ring) / var(--wp-zoom, 1)) var(--wp-ring-tone, #FFFFFF)
  &.wp-box--match
    --wp-ring-tone: #0B7A46
  &.wp-box--mismatch
    --wp-ring-tone: #E5484D
  &.wp-box--partial
    --wp-ring-tone: #D97706
  &.wp-box--unverifiable
    --wp-ring-tone: #5E6B64
  &.wp-box--ref
    --wp-ring-tone: #2B59FF
// With nothing selected, a white edge keeps the line readable on any photo.
.wp-boxes--fine:not(.wp-boxes--has-active) .wp-box.wp-box--circle::before
  box-shadow: 0 0 0 calc(var(--wp-ring) * 0.5 / var(--wp-zoom, 1)) rgba(255, 255, 255, 0.85), inset 0 0 0 calc(var(--wp-ring) / var(--wp-zoom, 1)) var(--wp-ring-tone, #FFFFFF)
</style>
