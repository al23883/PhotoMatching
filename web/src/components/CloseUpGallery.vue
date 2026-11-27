<template>
  <!--
    Pattern close-ups for one evidence photo: the same area of the reference shirt and the match shirt side by side,
    in natural colour.
    Every matching detail inside a close-up is circled, with the same number on both shirts.
  -->
  <div v-if="shown.length" class="wp-closeups" :class="{ 'wp-closeups--compact': compact }">
    <div v-if="!compact" class="q-mb-sm">
      <div class="wp-eyebrow">Close-Up Evidence</div>
      <div class="text-caption text-grey-5 q-mt-xs">
        Your shirt and this photo at full resolution. Matching details are circled with the same number on both.
      </div>
    </div>
    <div class="row q-col-gutter-md">
      <div v-for="p in shown" :key="p.key" :class="[compact ? 'col-6' : 'col-12 col-lg-6', 'wp-closeup-pair', { 'pdf-block': compact }]">
        <div class="wp-closeup-card" :class="{ 'wp-closeup-card--on': selectable && selected.includes(p.key) }">
          <!-- Pick this comparison for the final report -->
          <q-checkbox v-if="selectable" dense color="primary" class="wp-closeup-pick no-print" label="In Final Report"
            :model-value="selected.includes(p.key)" @update:model-value="emit('toggle', p.key)" />
          <div class="row items-center q-mb-xs no-wrap">
            <q-badge v-if="p.badge" color="positive" class="q-mr-sm">{{ p.badge }}</q-badge>
            <div class="text-weight-medium ellipsis">{{ p.title }}</div>
          </div>
          <div v-if="p.note" class="text-caption text-grey-5 q-mb-xs">{{ p.note }}</div>
          <div class="wp-closeup-grid">
            <div class="wp-closeup-head">Your shirt</div>
            <div class="wp-closeup-head">Match photo</div>
            <BoxOverlay block :src="crop('shirt', p.refImageId, p.refBox)" :boxes="circlesIn(p.refBox, 'ref', p.refImageId)" />
            <BoxOverlay block :src="crop('source', imageId, p.matchBox)" :boxes="circlesIn(p.matchBox, 'match')" />
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue'
import BoxOverlay from './BoxOverlay.vue'
import { splitWords } from '../lib.js'

const props = defineProps({
  imageId: { type: Number, required: true },
  // [{ key, label, box }] on the match shirt, and { imageId, regions } on the reference shirt
  landmarkRegions: { type: Array, default: () => [] },
  shirtLandmarks: { type: Object, default: null },
  findings: { type: Array, default: () => [] },
  maxFeatures: { type: Number, default: 6 },
  // Picking pairs for the final report: show a tick on each, with the picked keys in "selected".
  selectable: Boolean,
  selected: { type: Array, default: () => [] },
  // In the final report: show only these pairs (by key), without the intro.
  only: { type: Array, default: null },
  compact: Boolean,
})
const emit = defineEmits(['toggle'])
const crop = (kind, id, box) => `/api/crop?kind=${kind}&id=${id}&box=${box.join(',')}&mode=natural`
const parse = (s) => (Array.isArray(s) ? s : String(s).split(',').map(Number))

// Matching, fine-detail features: the ones worth circling.
const matches = computed(() => props.findings.filter((f) => f.result === 'Consistent' && (f.distinctiveness ?? 0) >= 3))

// A little context around a feature box so its landmarks are in view.
function expand(b, m) {
  const x = Math.max(0, b[0] - m), y = Math.max(0, b[1] - m)
  const r = Math.min(1000, b[0] + b[2] + m), btm = Math.min(1000, b[1] + b[3] + m)
  return [x, y, r - x, btm - y]
}

// Matching features whose centre falls inside this close-up, re-expressed in the close-up's own coordinates.
function circlesIn(region, side, refImageId) {
  const [rx, ry, rw, rh] = region
  return matches.value
    .map((f) => ({ f, box: side === 'match' ? f.matchBox : (f.refImageId === refImageId ? f.refBox : null) }))
    .filter(({ box }) => box && box[0] + box[2] / 2 > rx && box[0] + box[2] / 2 < rx + rw && box[1] + box[3] / 2 > ry && box[1] + box[3] / 2 < ry + rh)
    .map(({ f, box }) => ({
      key: f.shirtFeatureId, label: `#${f.shirtFeatureId}`, tone: 'match', shape: 'circle',
      box: [(box[0] - rx) / rw * 1000, (box[1] - ry) / rh * 1000, box[2] / rw * 1000, box[3] / rh * 1000],
      tooltip: `${splitWords(f.category)}: ${f.observation}`,
    }))
}

const pairs = computed(() => {
  const out = []
  // 1. The same landmark areas on both shirts.
  if (props.shirtLandmarks) {
    for (const m of props.landmarkRegions || []) {
      const ref = props.shirtLandmarks.regions.find((r) => r.key === m.key)
      if (!ref) continue
      out.push({ key: `lm-${m.key}`, title: `Pattern ${m.label}`, refImageId: props.shirtLandmarks.imageId, refBox: parse(ref.box), matchBox: parse(m.box) })
    }
  }
  // 2. Each matching fine detail located on both photos.
  const located = matches.value
    .filter((f) => f.matchBox && f.refBox && f.refImageId)
    .sort((a, b) => Math.abs(b.weight) - Math.abs(a.weight))
    .slice(0, props.maxFeatures)
  for (const f of located) {
    out.push({
      key: `f-${f.shirtFeatureId}`, badge: `#${f.shirtFeatureId} matches`, title: splitWords(f.category), note: f.observation,
      refImageId: f.refImageId, refBox: expand(f.refBox, 40), matchBox: expand(f.matchBox, 40),
    })
  }
  return out
})
const shown = computed(() => (props.only ? pairs.value.filter((p) => props.only.includes(p.key)) : pairs.value))
</script>

<style lang="sass">
.wp-closeups
  margin: 0 16px 16px
.wp-closeup-card
  border: 1px solid var(--wp-line)
  border-radius: 12px
  padding: 10px
  background: var(--wp-surface)
.wp-closeup-grid
  display: grid
  grid-template-columns: 1fr 1fr
  gap: 6px
  align-items: start
  .wp-boxes
    border-radius: 6px
    background: var(--wp-surface-2)
.wp-closeup-card--on
  border-color: var(--q-positive) !important
  box-shadow: 0 0 0 1px var(--q-positive)
  background: rgba(61, 214, 140, 0.07)
.wp-closeup-pick
  margin-bottom: 4px
  font-weight: 600
.wp-closeups--compact
  margin: 8px 0 0
.wp-closeup-head
  font-size: 11px
  font-weight: 700
  letter-spacing: 0.14em
  text-transform: uppercase
  color: var(--wp-muted)

@media print
  .wp-closeup-pair
    break-inside: avoid
    width: 50%
  .wp-closeup-card
    border: 1px solid #ccc !important
</style>
