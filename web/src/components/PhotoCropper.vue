<template>
  <!--
    Crop (and rotate) a photo before it's uploaded. Give it a File in `file`; it emits `done` with the cropped File
    (full resolution, the right way up) or `cancel`. Nothing is uploaded here.
  -->
  <q-dialog :model-value="!!file" persistent maximized-on-mobile @update:model-value="(v) => { if (!v) emit('cancel') }"
    @keydown.enter.prevent="apply" @keydown.esc.prevent="emit('cancel')">
    <q-card class="wp-cropper">
      <div class="wp-form-head">
        <div>
          <div class="wp-form-title">{{ title }}</div>
          <div class="wp-form-sub">Drag the box to move it, drag its corners or edges to resize it, or draw a new box on the photo.</div>
          <div v-if="note" class="wp-cropper-note"><q-icon name="info" class="q-mr-xs" />{{ note }}</div>
        </div>
        <q-btn flat round dense icon="close" class="wp-form-close" @click="emit('cancel')" />
      </div>

      <div class="wp-cropper-tools">
        <q-btn-toggle v-model="aspectKey" no-caps unelevated dense toggle-color="primary" color="white" class="wp-view-toggle"
          :options="aspectOptions" @update:model-value="applyAspect" />
        <q-space />
        <q-btn flat dense icon="rotate_left" @click="rotate(-1)"><q-tooltip>Rotate Left</q-tooltip></q-btn>
        <q-btn flat dense icon="rotate_right" @click="rotate(1)"><q-tooltip>Rotate Right</q-tooltip></q-btn>
        <q-btn flat dense no-caps icon="restart_alt" label="Reset" @click="reset" />
      </div>

      <div class="wp-cropper-stage">
        <q-spinner v-if="!displayUrl" size="40px" color="primary" />
        <div v-else ref="frame" class="wp-cropper-frame" @pointerdown="startDraw">
          <img :src="displayUrl" alt="" draggable="false" class="wp-cropper-img" />
          <!-- Everything outside the crop is dimmed (clipped to the photo) -->
          <div class="wp-cropper-shade"><div class="wp-cropper-hole" :style="boxStyle" /></div>
          <div class="wp-cropper-box" :style="boxStyle" @pointerdown.stop="(e) => startDrag(e, 'move')">
            <div class="wp-cropper-grid"><span v-for="n in 9" :key="n" /></div>
            <span v-for="h in handles" :key="h" :class="['wp-cropper-handle', `wp-cropper-handle--${h}`]"
              @pointerdown.stop="(e) => startDrag(e, h)" />
          </div>
        </div>
      </div>

      <div class="wp-form-actions">
        <div class="text-caption text-grey-6 q-mr-auto">{{ sizeLabel }}</div>
        <q-btn flat icon="close" label="Cancel" @click="emit('cancel')" />
        <q-btn v-if="skippable" flat icon="crop_free" label="Use Whole Photo" @click="useWhole" />
        <q-btn color="primary" unelevated icon="crop" label="Crop Photo" :loading="busy" :disable="!displayUrl" @click="apply" />
      </div>
    </q-card>
  </q-dialog>
</template>

<script setup>
import { ref, computed, watch, onBeforeUnmount } from 'vue'

const props = defineProps({
  file: { type: [File, Blob], default: null },
  title: { type: String, default: 'Crop Photo' },
  /** Offer "Use Whole Photo" (for steps where cropping is optional but offered straight away). */
  skippable: Boolean,
  /** Don't make a new file: emit done(null, { quarterTurns, x, y, w, h }) for the server to apply. */
  geometryOnly: Boolean,
  /** An extra line under the title (e.g. what cropping will change). */
  note: String,
  /** Starting shape: 'free', 'original', '1:1', '4:3', '3:4', '16:9'. */
  aspect: { type: String, default: 'free' },
})
const emit = defineEmits(['done', 'cancel'])

const aspectOptions = [
  { label: 'Free', value: 'free' }, { label: 'Original', value: 'original' }, { label: 'Square', value: '1:1' },
  { label: '4:3', value: '4:3' }, { label: '3:4', value: '3:4' }, { label: '16:9', value: '16:9' },
]
const handles = ['nw', 'n', 'ne', 'e', 'se', 's', 'sw', 'w']
const MIN = 0.03 // smallest box, as a fraction of the photo

const source = ref(null) // canvas holding the full-resolution photo, upright and rotated as chosen
const displayUrl = ref('')
const frame = ref(null)
const box = ref({ x: 0, y: 0, w: 1, h: 1 }) // crop, as fractions of the (rotated) photo
const aspectKey = ref(props.aspect)
const busy = ref(false)
let original = null // the upright photo before any rotation
let turns = 0

// ---- Loading ----
watch(() => props.file, async (f) => {
  cleanup()
  if (!f) return
  aspectKey.value = props.aspect
  turns = 0
  try {
    // Phone photos are often stored sideways with an EXIF tag: decode them the way people see them.
    original = await createImageBitmap(f, { imageOrientation: 'from-image' })
  } catch {
    original = await new Promise((resolve, reject) => {
      const img = new Image()
      img.onload = () => resolve(img)
      img.onerror = reject
      img.src = URL.createObjectURL(f)
    })
  }
  await render()
  box.value = { x: 0, y: 0, w: 1, h: 1 }
  applyAspect()
}, { immediate: true })

async function render() {
  const w = original.width, h = original.height
  const c = document.createElement('canvas')
  const side = turns % 2 !== 0
  c.width = side ? h : w
  c.height = side ? w : h
  const ctx = c.getContext('2d')
  ctx.translate(c.width / 2, c.height / 2)
  ctx.rotate((turns * Math.PI) / 2)
  ctx.drawImage(original, -w / 2, -h / 2)
  source.value = c
  // A smaller copy for the screen; the crop itself is taken from the full-size canvas.
  const scale = Math.min(1, 1600 / Math.max(c.width, c.height))
  const d = document.createElement('canvas')
  d.width = Math.round(c.width * scale)
  d.height = Math.round(c.height * scale)
  d.getContext('2d').drawImage(c, 0, 0, d.width, d.height)
  if (displayUrl.value) URL.revokeObjectURL(displayUrl.value)
  displayUrl.value = URL.createObjectURL(await new Promise((r) => d.toBlob(r, 'image/jpeg', 0.9)))
}

function cleanup() {
  if (displayUrl.value) URL.revokeObjectURL(displayUrl.value)
  displayUrl.value = ''
  source.value = null
  original?.close?.()
  original = null
}
onBeforeUnmount(cleanup)

// ---- Shape ----
const W = () => source.value?.width || 1
const H = () => source.value?.height || 1
// Width-to-height ratio in pixels, or null for free.
const ratio = computed(() => {
  const k = aspectKey.value
  if (k === 'free') return null
  if (k === 'original') return W() / H() // the photo's own shape (after any rotation)
  const [a, b] = k.split(':').map(Number)
  return a / b
})
// The same ratio in fraction units (box.w / box.h).
const fracRatio = () => {
  let r = ratio.value
  if (r === null) return null
  return r * H() / W()
}

function applyAspect() {
  const fr = fracRatio()
  if (!fr) return
  const b = box.value
  const cx = b.x + b.w / 2, cy = b.y + b.h / 2
  let w = b.w, h = w / fr
  if (h > b.h) { h = b.h; w = h * fr }
  if (w > 1) { w = 1; h = w / fr }
  if (h > 1) { h = 1; w = h * fr }
  box.value = clampMove({ x: cx - w / 2, y: cy - h / 2, w, h })
}
const clampMove = (b) => ({ ...b, x: Math.min(Math.max(0, b.x), 1 - b.w), y: Math.min(Math.max(0, b.y), 1 - b.h) })

async function rotate(dir) {
  turns = (turns + dir + 4) % 4
  await render()
  box.value = { x: 0, y: 0, w: 1, h: 1 }
  applyAspect()
}
async function reset() {
  turns = 0
  aspectKey.value = props.aspect
  await render()
  box.value = { x: 0, y: 0, w: 1, h: 1 }
  applyAspect()
}

// ---- Dragging ----
let drag = null
const pt = (e) => {
  const r = frame.value.getBoundingClientRect()
  return { x: Math.min(Math.max((e.clientX - r.left) / r.width, 0), 1), y: Math.min(Math.max((e.clientY - r.top) / r.height, 0), 1) }
}
function startDrag(e, mode) {
  e.preventDefault()
  drag = { mode, start: pt(e), from: { ...box.value } }
  window.addEventListener('pointermove', onMove)
  window.addEventListener('pointerup', endDrag, { once: true })
}
// Draw a fresh box by dragging on the photo outside the current one.
function startDraw(e) {
  const p = pt(e)
  box.value = { x: p.x, y: p.y, w: 0, h: 0 }
  startDrag(e, 'se')
}
function endDrag() {
  window.removeEventListener('pointermove', onMove)
  const b = box.value
  if (b.w < MIN || b.h < MIN) box.value = drag?.from?.w >= MIN ? drag.from : { x: 0, y: 0, w: 1, h: 1 }
  drag = null
}
function onMove(e) {
  if (!drag) return
  const p = pt(e), f = drag.from, m = drag.mode
  const dx = p.x - drag.start.x, dy = p.y - drag.start.y
  if (m === 'move') { box.value = clampMove({ ...f, x: f.x + dx, y: f.y + dy }); return }

  let x1 = f.x, y1 = f.y, x2 = f.x + f.w, y2 = f.y + f.h
  if (m.includes('w')) x1 = Math.min(f.x + dx, x2 - MIN)
  if (m.includes('e')) x2 = Math.max(f.x + f.w + dx, x1 + MIN)
  if (m.includes('n')) y1 = Math.min(f.y + dy, y2 - MIN)
  if (m.includes('s')) y2 = Math.max(f.y + f.h + dy, y1 + MIN)
  x1 = Math.max(0, x1); y1 = Math.max(0, y1); x2 = Math.min(1, x2); y2 = Math.min(1, y2)

  const fr = fracRatio()
  if (fr) {
    // Keep the shape: the dragged side leads, the other follows, anchored on the opposite corner/edge.
    let w = x2 - x1, h = y2 - y1
    if (m === 'n' || m === 's') w = h * fr
    else h = w / fr
    // Fit inside the photo.
    const maxW = m.includes('w') ? x2 : m.includes('e') ? 1 - x1 : Math.min(1, 2 * Math.min(f.x + f.w / 2, 1 - f.x - f.w / 2))
    const maxH = m.includes('n') ? y2 : m.includes('s') ? 1 - y1 : Math.min(1, 2 * Math.min(f.y + f.h / 2, 1 - f.y - f.h / 2))
    if (w > maxW) { w = maxW; h = w / fr }
    if (h > maxH) { h = maxH; w = h * fr }
    if (m.includes('w')) x1 = x2 - w
    else if (m.includes('e')) x2 = x1 + w
    else { const cx = f.x + f.w / 2; x1 = cx - w / 2; x2 = cx + w / 2 }
    if (m.includes('n')) y1 = y2 - h
    else if (m.includes('s')) y2 = y1 + h
    else { const cy = f.y + f.h / 2; y1 = cy - h / 2; y2 = cy + h / 2 }
  }
  box.value = { x: x1, y: y1, w: x2 - x1, h: y2 - y1 }
}

const boxStyle = computed(() => {
  const b = box.value
  return { left: `${b.x * 100}%`, top: `${b.y * 100}%`, width: `${b.w * 100}%`, height: `${b.h * 100}%` }
})
const px = () => {
  const b = box.value
  return { x: Math.round(b.x * W()), y: Math.round(b.y * H()), w: Math.max(1, Math.round(b.w * W())), h: Math.max(1, Math.round(b.h * H())) }
}
const sizeLabel = computed(() => (source.value ? `${px().w} × ${px().h} pixels` : ''))

// ---- Output ----
async function toFile(canvas) {
  const f = props.file
  // Keep transparency for PNG/WebP (logos, signatures); photos become high-quality JPEGs.
  const keepAlpha = /png|webp/.test(f.type)
  const type = keepAlpha ? 'image/png' : 'image/jpeg'
  const blob = await new Promise((r) => canvas.toBlob(r, type, 0.95))
  const base = (f.name || 'photo').replace(/\.[^.]+$/, '')
  return new File([blob], `${base}${keepAlpha ? '.png' : '.jpg'}`, { type, lastModified: Date.now() })
}
// The edit itself: clockwise quarter turns, then the crop as fractions of the turned photo.
const geometry = () => ({ quarterTurns: turns, x: box.value.x, y: box.value.y, w: box.value.w, h: box.value.h })

async function apply() {
  if (!source.value || busy.value) return
  // The server makes the cropped photo itself (an already-uploaded photo): just say where to crop.
  if (props.geometryOnly) { emit('done', null, geometry()); return }
  busy.value = true
  try {
    const { x, y, w, h } = px()
    const c = document.createElement('canvas')
    c.width = w
    c.height = h
    c.getContext('2d').drawImage(source.value, x, y, w, h, 0, 0, w, h)
    emit('done', await toFile(c), geometry())
  } finally { busy.value = false }
}
// Whole photo, but still the right way up and with any rotation applied.
async function useWhole() {
  if (turns === 0) { emit('done', props.file); return }
  busy.value = true
  try { emit('done', await toFile(source.value)) } finally { busy.value = false }
}
</script>

<style scoped>
.wp-cropper { width: min(1100px, 96vw); max-width: 96vw; display: flex; flex-direction: column; }
.wp-cropper-note { margin-top: 6px; font-size: 13px; color: #F5C76A; display: flex; align-items: flex-start; }
.wp-cropper-tools { display: flex; align-items: center; gap: 6px; flex-wrap: wrap; padding: 6px 26px 10px; }
.wp-cropper-stage { display: flex; align-items: center; justify-content: center; padding: 0 26px; min-height: 300px; height: min(64vh, 720px); }
.wp-cropper-frame { position: relative; display: inline-block; max-width: 100%; max-height: 100%; line-height: 0; touch-action: none;
  user-select: none; cursor: crosshair; border-radius: 6px; background: #000; }
.wp-cropper-img { display: block; max-width: 100%; max-height: min(64vh, 720px); pointer-events: none; }
.wp-cropper-shade { position: absolute; inset: 0; overflow: hidden; pointer-events: none; border-radius: 6px; }
.wp-cropper-hole { position: absolute; box-shadow: 0 0 0 9999px rgba(0, 0, 0, 0.6); }
.wp-cropper-box { position: absolute; outline: 2px solid var(--q-primary); cursor: move; }
/* Rule-of-thirds guide: two lines each way, drawn as borders on a 3×3 grid of cells. */
.wp-cropper-grid { position: absolute; inset: 0; pointer-events: none; display: grid; grid-template: 1fr 1fr 1fr / 1fr 1fr 1fr; }
.wp-cropper-grid span { border-right: 1px solid rgba(255, 255, 255, 0.35); border-bottom: 1px solid rgba(255, 255, 255, 0.35); }
.wp-cropper-grid span:nth-child(3n) { border-right: none; }
.wp-cropper-grid span:nth-child(n + 7) { border-bottom: none; }
.wp-cropper-handle { position: absolute; width: 16px; height: 16px; background: var(--q-primary); border: 2px solid #0A0F0C; border-radius: 4px; }
.wp-cropper-handle--nw { left: -8px; top: -8px; cursor: nwse-resize; }
.wp-cropper-handle--ne { right: -8px; top: -8px; cursor: nesw-resize; }
.wp-cropper-handle--se { right: -8px; bottom: -8px; cursor: nwse-resize; }
.wp-cropper-handle--sw { left: -8px; bottom: -8px; cursor: nesw-resize; }
.wp-cropper-handle--n { left: calc(50% - 8px); top: -8px; cursor: ns-resize; }
.wp-cropper-handle--s { left: calc(50% - 8px); bottom: -8px; cursor: ns-resize; }
.wp-cropper-handle--e { right: -8px; top: calc(50% - 8px); cursor: ew-resize; }
.wp-cropper-handle--w { left: -8px; top: calc(50% - 8px); cursor: ew-resize; }
</style>
