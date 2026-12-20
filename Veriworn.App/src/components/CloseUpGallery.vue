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
    <!-- Compact (the report and its PDF): horizontal gutters only. A vertical gutter is a negative top margin, which
         makes each close-up seem to start inside the photo above it, so the PDF page break cut the photo. -->
    <div class="row" :class="compact ? 'q-col-gutter-x-md' : 'q-col-gutter-md'">
      <div v-for="p in shown" :key="p.key" :class="[compact ? 'col-6 q-mb-md' : 'col-12 col-lg-6', 'wp-closeup-pair', { 'pdf-block': compact }]">
        <div class="wp-closeup-card" :class="{ 'wp-closeup-card--on': selectable && isOn(p.key) }">
          <!-- Pick this comparison for the final report -->
          <q-checkbox v-if="selectable" dense color="primary" class="wp-closeup-pick no-print" label="In Final Report"
            :model-value="isOn(p.key)" @update:model-value="toggle(p.key)" />
          <div class="row items-center q-mb-xs no-wrap">
            <q-badge v-if="p.badge" color="positive" class="q-mr-sm">{{ p.badge }}</q-badge>
            <div class="text-weight-medium ellipsis">{{ p.title }}</div>
            <q-space />
            <q-btn v-if="movable && hasMoves(p)" class="no-print" flat dense no-caps size="sm" color="grey-8" icon="restart_alt" label="Reset Circles"
              @click="resetMoves(p)">
              <q-tooltip>Put the circles on this pair back where they were found</q-tooltip>
            </q-btn>
            <q-btn v-if="reviewable && p.featureId" class="no-print" flat dense no-caps size="sm" color="negative" icon="thumb_down_off_alt" label="Not right"
              @click="emit('reject', p.featureId)">
              <q-tooltip>This detail doesn’t really match: remove it from the evidence and rescore</q-tooltip>
            </q-btn>
          </div>
          <div v-if="p.note" class="text-caption text-grey-5 q-mb-xs">{{ p.note }}</div>
          <div class="wp-closeup-grid">
            <div class="wp-closeup-head">Your shirt</div>
            <div class="wp-closeup-head">Match photo</div>
            <template v-if="zoomable">
              <ZoomPane fluid class="wp-closeup-zoom"><BoxOverlay block :src="crop('shirt', p.refImageId, p.refBox)" :boxes="ringsFor(p, 'ref')" :ring-color="ringColor" /></ZoomPane>
              <ZoomPane fluid class="wp-closeup-zoom"><BoxOverlay block :src="crop('source', imageId, p.matchBox)" :boxes="ringsFor(p, 'match')" :ring-color="ringColor" /></ZoomPane>
            </template>
            <template v-else>
              <BoxOverlay block :src="crop('shirt', p.refImageId, p.refBox)" :boxes="ringsFor(p, 'ref')" :ring-color="ringColor"
                :movable="movable" @move="(k, c) => emit('move', moveKey(p, 'ref', k), c)" />
              <BoxOverlay block :src="crop('source', imageId, p.matchBox)" :boxes="ringsFor(p, 'match')" :ring-color="ringColor"
                :movable="movable" @move="(k, c) => emit('move', moveKey(p, 'match', k), c)" />
            </template>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { apiUrl } from '../stores/companyAddress.js'
import { computed } from 'vue'
import BoxOverlay from './BoxOverlay.vue'
import ZoomPane from './ZoomPane.vue'
import { splitWords, featureNo, isUniqueMatch } from '../utils/lib.js'
import { mergeCircles } from '../utils/circles.js'

const props = defineProps({
  imageId: { type: Number, required: true },
  // [{ key, label, box }] on the match shirt, and { imageId, regions } on the reference shirt
  landmarkRegions: { type: Array, default: () => [] },
  shirtLandmarks: { type: Object, default: null },
  findings: { type: Array, default: () => [] },
  maxFeatures: { type: Number, default: 6 },
  // Picking pairs for the final report: show a tick on each, with the picked keys in "selected".
  selectable: Boolean,
  // null = nothing picked yet: the individual matching details count as picked.
  selected: { type: Array, default: null },
  // In the final report: show only these pairs (by key), without the intro.
  only: { type: Array, default: null },
  compact: Boolean,
  // The final report: at most one ring per picture (a close-up of one detail rings just that detail; the logo, crest
  // and sponsor areas get none), and with nothing picked it shows the individual matching details.
  report: Boolean,
  zoomable: Boolean,
  reviewable: Boolean,
  // The report builder: circles can be dragged. Each drop emits "move" with "pairKey:side:circleKey" and the new
  // centre [x, y] in thousandths of that picture (null puts it back where it was found).
  movable: Boolean,
  // Where circles were moved to, by the same keys (saved with the report).
  moves: { type: Object, default: null },
  // The colour of the circles (the report's own choice); empty keeps the default green.
  ringColor: { type: String, default: '' },
})
const emit = defineEmits(['toggle', 'reject', 'move'])
const crop = (kind, id, box) => apiUrl(`/api/crop?kind=${kind}&id=${id}&box=${box.join(',')}&mode=natural`)
const parse = (s) => (Array.isArray(s) ? s : String(s).split(',').map(Number))

// Matching, fine-detail features: the ones worth circling.
const matches = computed(() => props.findings.filter((f) => !f.rejected && isUniqueMatch(f)))

// A little context around a feature box so its landmarks are in view.
function expand(b, m) {
  const x = Math.max(0, b[0] - m), y = Math.max(0, b[1] - m)
  const r = Math.min(1000, b[0] + b[2] + m), btm = Math.min(1000, b[1] + b[3] + m)
  return [x, y, r - x, btm - y]
}

const centreIn = (box, [rx, ry, rw, rh]) =>
  !!box && box[0] + box[2] / 2 > rx && box[0] + box[2] / 2 < rx + rw && box[1] + box[3] / 2 > ry && box[1] + box[3] / 2 < ry + rh

// Matching features circled in a close-up pair, re-expressed in that picture's own coordinates.
// A feature is circled only when it sits inside the close-up on BOTH pictures: the match photo, and the reference
// photo this pair shows. With several reference photos, a feature found on a different reference photo would
// otherwise be circled on the match photo with no partner on yours.
// A close-up made for one feature circles just that feature; neighbouring details would only add more rings on
// the same small area. Elsewhere, details on the same spot share one ring.
function circlesIn(p, side) {
  const [rx, ry, rw, rh] = side === 'match' ? p.matchBox : p.refBox
  return mergeCircles(matches.value
    .filter((f) => p.featureId === null || p.featureId === undefined || f.shirtFeatureId === p.featureId)
    .filter((f) => f.refImageId === p.refImageId && centreIn(f.refBox, p.refBox) && centreIn(f.matchBox, p.matchBox))
    .map((f) => ({ f, box: side === 'match' ? f.matchBox : f.refBox }))
    .map(({ f, box }) => ({
      key: f.shirtFeatureId, label: featureNo(f.shirtFeatureId), tone: 'match', shape: 'circle',
      box: [(box[0] - rx) / rw * 1000, (box[1] - ry) / rh * 1000, box[2] / rw * 1000, box[3] / rh * 1000],
      tooltip: `${splitWords(f.category)}: ${f.observation}`,
    })))
}

// The rings on one picture of a pair. In the report there is never more than one: the detail the close-up is for.
// A ring moved in the report builder is drawn where it was put (same size, new centre).
const moveKey = (p, side, ringKey) => `${p.key}:${side}:${ringKey}`
function ringsFor(p, side) {
  if (props.report && !p.featureId) return []
  const rings = circlesIn(p, side)
  return (props.report ? rings.slice(0, 1) : rings).map((r) => {
    const c = props.moves?.[moveKey(p, side, r.key)]
    return Array.isArray(c) ? { ...r, box: [c[0] - r.box[2] / 2, c[1] - r.box[3] / 2, r.box[2], r.box[3]] } : r
  })
}
const hasMoves = (p) => !!props.moves && Object.keys(props.moves).some((k) => k.startsWith(`${p.key}:`))
function resetMoves(p) {
  for (const k of Object.keys(props.moves || {})) if (k.startsWith(`${p.key}:`)) emit('move', k, null)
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
      key: `f-${f.shirtFeatureId}`, featureId: f.shirtFeatureId, badge: `${featureNo(f.shirtFeatureId)} matches`, title: splitWords(f.category), note: f.observation,
      refImageId: f.refImageId, refBox: expand(f.refBox, 40), matchBox: expand(f.matchBox, 40),
    })
  }
  return out
})
const isDetail = (key) => key.startsWith('f-')
const shown = computed(() => (props.only ? pairs.value.filter((p) => props.only.includes(p.key))
  : props.report ? pairs.value.filter((p) => isDetail(p.key)) : pairs.value))
// Picking for the report. The first change turns the default (the individual details) into an explicit list.
const isOn = (key) => (props.selected ? props.selected.includes(key) : isDetail(key))
function toggle(key) {
  const on = pairs.value.map((p) => p.key).filter(isOn)
  emit('toggle', key, on)
}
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
  .wp-closeup-zoom
    border-radius: 6px
    background: var(--wp-surface-2)
    .wp-boxes
      border-radius: 0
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
