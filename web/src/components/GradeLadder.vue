<template>
  <!--
    The grading scale as a ladder: 1 to 10★, the not-passed zone (1–3) in red, the passed zone (4–10★) in green.
    The shirt's grade is lit up; grades above a cap (washed, fewer than 3 photos...) are locked off.
  -->
  <div class="wp-ladder">
    <div class="wp-ladder-rungs">
      <div v-for="r in RUNGS" :key="r.label" class="wp-rung"
           :class="[r.n <= 3 ? 'is-fail' : 'is-pass', { 'is-current': r.n === current, 'is-locked': r.n > ceiling && r.n !== current }]">
        <q-icon v-if="r.n > ceiling && r.n !== current" name="lock" size="12px" class="wp-rung-lock" />
        <span>{{ r.label }}</span>
        <q-tooltip>{{ r.name }}{{ r.n > ceiling ? ` · locked: ${capFor(r.n)}` : '' }}</q-tooltip>
      </div>
    </div>
    <div class="wp-ladder-zones">
      <span class="is-fail">Not passed</span>
      <span class="is-pass">Passed</span>
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue'

// grade: '1'..'10' or '10★' (null when not graded); caps: the grading engine's cap sentences.
const props = defineProps({ grade: { type: String, default: null }, caps: { type: Array, default: () => [] } })

const NAMES = ['Not genuine', 'Major inconsistencies', 'Inconsistencies found', 'Authentic, unconfirmed use', 'Player spec', 'Match issued',
  'Match worn, washed', 'Match worn, unwashed', 'Photo-matched, single photo', 'Photo-matched', 'Photo-matched, unwashed']
const RUNGS = NAMES.map((name, i) => ({ n: i + 1, label: i === 10 ? '10★' : String(i + 1), name }))

const current = computed(() => (props.grade === '10★' ? 11 : props.grade ? Number(props.grade) : null))

// The highest grade the caps still allow (11 = 10★). The engine words every cap the same way, so it's read from the text.
const limits = computed(() => props.caps.map((t) => {
  const m = /highest possible grade is (\d+)/.exec(t)
  return { text: t, max: m ? Number(m[1]) : /cannot score 10★ or 10/.test(t) ? 9 : 11 }
}))
const ceiling = computed(() => Math.min(11, ...limits.value.map((l) => l.max)))
const capFor = (n) => limits.value.filter((l) => l.max < n).map((l) => l.text).join(' ')
</script>

<style scoped>
.wp-ladder-rungs { display: grid; grid-template-columns: repeat(11, 1fr); gap: 4px; }
.wp-rung { position: relative; height: 34px; border-radius: 7px; display: flex; align-items: center; justify-content: center;
  font-family: 'Barlow Condensed', sans-serif; font-weight: 700; font-size: 17px; transition: transform .15s; cursor: default; }
.wp-rung.is-fail { background: rgba(179, 38, 30, .10); color: #9A2A22; }
.wp-rung.is-pass { background: rgba(15, 122, 82, .10); color: #0F6B48; }
.wp-rung.is-locked { background: repeating-linear-gradient(135deg, rgba(0,0,0,.05) 0 6px, rgba(0,0,0,.10) 6px 12px); color: rgba(0,0,0,.30); }
.wp-rung.is-current { transform: scale(1.18); z-index: 1; color: #fff; box-shadow: 0 4px 14px rgba(0,0,0,.22); }
.wp-rung.is-current.is-fail { background: #B3261E; }
.wp-rung.is-current.is-pass { background: var(--wp-emerald, #0F7A52); }
.wp-rung-lock { position: absolute; top: 2px; right: 3px; opacity: .55; }
.wp-ladder-zones { display: grid; grid-template-columns: 3fr 8fr; gap: 4px; margin-top: 6px; font-size: 11px; font-weight: 600;
  text-transform: uppercase; letter-spacing: .06em; }
.wp-ladder-zones span { border-top: 3px solid; padding-top: 3px; text-align: center; }
.wp-ladder-zones .is-fail { border-color: #B3261E; color: #9A2A22; }
.wp-ladder-zones .is-pass { border-color: var(--wp-emerald, #0F7A52); color: #0F6B48; }
</style>
