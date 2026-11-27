<template>
  <div class="wp-sign">
    <canvas ref="canvas" class="wp-sign-canvas" @pointerdown="start" @pointermove="move" @pointerup="end" @pointerleave="end" @pointercancel="end" />
    <div v-if="!modelValue && !drawing" class="wp-sign-hint">Sign here with your mouse, finger or stylus</div>
    <div class="wp-sign-line" />
    <q-btn flat dense no-caps size="sm" icon="backspace" label="Clear" class="wp-sign-clear" :disable="!modelValue" @click="clear" />
  </div>
</template>

<script setup>
// A simple signature pad. v-model is a PNG data URL of the signature (or '' when empty).
import { ref, onMounted, onBeforeUnmount, watch } from 'vue'

const props = defineProps({ modelValue: { type: String, default: '' } })
const emit = defineEmits(['update:modelValue'])
const canvas = ref(null)
const drawing = ref(false)
let ctx = null
let last = null
let resizeObs = null

function setup() {
  const c = canvas.value
  const ratio = window.devicePixelRatio || 1
  const { width, height } = c.getBoundingClientRect()
  if (!width) return
  c.width = Math.round(width * ratio)
  c.height = Math.round(height * ratio)
  ctx = c.getContext('2d')
  ctx.scale(ratio, ratio)
  ctx.lineCap = 'round'
  ctx.lineJoin = 'round'
  ctx.lineWidth = 2.2
  ctx.strokeStyle = '#15150E'
  redraw()
}
function redraw() {
  if (!ctx || !props.modelValue) return
  const img = new Image()
  img.onload = () => {
    const { width, height } = canvas.value.getBoundingClientRect()
    ctx.clearRect(0, 0, width, height)
    // Fit without stretching (a signature loaded from elsewhere may be a different shape from the pad).
    const s = Math.min(width / img.width, height / img.height, 1)
    const w = img.width * s, h = img.height * s
    ctx.drawImage(img, (width - w) / 2, (height - h) / 2, w, h)
  }
  img.src = props.modelValue
}
const pos = (e) => { const r = canvas.value.getBoundingClientRect(); return { x: e.clientX - r.left, y: e.clientY - r.top } }
function start(e) {
  if (!ctx) setup()
  drawing.value = true
  canvas.value.setPointerCapture?.(e.pointerId)
  last = pos(e)
  ctx.beginPath(); ctx.arc(last.x, last.y, 1.1, 0, Math.PI * 2); ctx.fillStyle = '#15150E'; ctx.fill()
}
function move(e) {
  if (!drawing.value) return
  const p = pos(e)
  ctx.beginPath(); ctx.moveTo(last.x, last.y); ctx.lineTo(p.x, p.y); ctx.stroke()
  last = p
}
function end() {
  if (!drawing.value) return
  drawing.value = false
  emit('update:modelValue', canvas.value.toDataURL('image/png'))
}
function clear() {
  const { width, height } = canvas.value.getBoundingClientRect()
  ctx?.clearRect(0, 0, width, height)
  emit('update:modelValue', '')
}

onMounted(() => {
  setup()
  // Re-fit when the pad changes size (e.g. it was hidden in a tab when first mounted).
  resizeObs = new ResizeObserver(() => setup())
  resizeObs.observe(canvas.value)
})
onBeforeUnmount(() => resizeObs?.disconnect())
watch(() => props.modelValue, (v, old) => { if (v && !old && !drawing.value) redraw() })
</script>

<style scoped>
.wp-sign { position: relative; border: 1px dashed var(--wp-line-strong); border-radius: 12px; background: #fff; }
.wp-sign-canvas { display: block; width: 100%; height: 160px; touch-action: none; cursor: crosshair; }
.wp-sign-hint { position: absolute; inset: 0 0 30px; display: flex; align-items: center; justify-content: center; color: var(--wp-muted); font-size: 13px; pointer-events: none; }
.wp-sign-line { position: absolute; left: 24px; right: 24px; bottom: 36px; border-bottom: 1px solid var(--wp-line-strong); pointer-events: none; }
.wp-sign-clear { position: absolute; right: 6px; bottom: 4px; }
</style>
