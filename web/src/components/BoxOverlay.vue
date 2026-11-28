<template>
  <!--
    A photo with feature boxes drawn on it. Boxes are [x, y, w, h] in thousandths of the image size, so they line
    up at any display size. An "active" box gets a spotlight; the others fade back.
  -->
  <div class="wp-boxes" :class="{ 'wp-boxes--block': block, 'wp-boxes--has-active': dimmed ?? boxes.some((b) => b.active) }">
    <img :src="src" :alt="alt" :style="imgStyle" @load="onLoad" @error="$emit('load')" />
    <div v-for="b in boxes" :key="b.key" class="wp-box" :class="[`wp-box--${b.tone || 'neutral'}`, { active: b.active, 'wp-box--circle': b.shape === 'circle' }]"
         :style="geometry(b)"
         @click.stop="$emit('select', b.key)">
      <span v-if="b.label" class="wp-box-tag" :class="tagPlace(b)">{{ b.label }}</span>
      <q-tooltip v-if="b.tooltip" max-width="320px">{{ b.tooltip }}</q-tooltip>
    </div>
  </div>
</template>

<script setup>
// boxes: [{ key, label, box: [x,y,w,h], tone: 'match' | 'mismatch' | 'ref' | 'neutral', shape?: 'circle' | 'box', active?, tooltip? }]
import { ref } from 'vue'

defineProps({
  src: { type: String, required: true },
  alt: { type: String, default: '' },
  boxes: { type: Array, default: () => [] },
  imgStyle: { type: [String, Object], default: '' },
  block: { type: Boolean, default: false },
  // Fade every box that isn't active. Defaults to "when any box here is active"; pass true when a feature is selected
  // that has no box on this photo, so the others still step back.
  dimmed: { type: Boolean, default: null },
})
const emit = defineEmits(['select', 'load'])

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
  border-color: #16A34A
  background: rgba(22, 163, 74, 0.08)
  .wp-box-tag
    background: #16A34A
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
