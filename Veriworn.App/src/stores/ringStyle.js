import { reactive, watch } from 'vue'

// How the circles look in the side-by-side comparison, remembered on this device. Only how they are drawn: the saved
// place and size of each detail don't change, nor does the report.
const KEY = 'wp-compare-rings'
export const RING_LIMITS = { width: [0.5, 5], size: [30, 150] }
const DEFAULTS = { width: 2, size: 80 } // line thickness in screen px; size as a % of the standard circle

function load() {
  let saved = null
  try { saved = JSON.parse(localStorage.getItem(KEY)) } catch { /* unreadable: the defaults */ }
  const ok = (k) => Number.isFinite(saved?.[k]) && saved[k] >= RING_LIMITS[k][0] && saved[k] <= RING_LIMITS[k][1]
  return { width: ok('width') ? saved.width : DEFAULTS.width, size: ok('size') ? saved.size : DEFAULTS.size }
}

export const ringStyle = reactive(load())
export const resetRingStyle = () => Object.assign(ringStyle, DEFAULTS)
watch(ringStyle, (v) => localStorage.setItem(KEY, JSON.stringify(v)))
