<template>
  <!-- Side by side: the match photo and the uploaded reference photo, with the selected feature highlighted on both. -->
  <q-dialog :model-value="!!comparison" @update:model-value="(v) => { if (!v) $emit('close') }">
    <q-card v-if="comparison" class="wp-compare">
      <q-card-section class="row items-center no-wrap q-py-sm">
        <div>
          <div class="text-subtitle1 text-weight-medium">Image {{ comparison.image.id }} against your shirt</div>
          <div class="text-caption text-grey-5 ellipsis">{{ comparison.image.event }} · {{ comparison.image.externalKey }}</div>
        </div>
        <q-space />
        <q-toggle v-model="autoZoom" dense size="sm" color="primary" label="Zoom To Selected Feature" class="q-mr-md text-caption" />
        <q-badge :color="verdictColor(comparison.verdict)" class="q-mr-sm">{{ verdictLabel(comparison.verdict) }} · {{ comparison.score }}/100</q-badge>
        <q-btn flat round dense icon="close" @click="$emit('close')" />
      </q-card-section>
      <q-separator />

      <div class="row q-col-gutter-md q-pa-md">
        <div class="col-12 col-md-6">
          <div class="wp-compare-label">Match Photo</div>
          <div class="wp-compare-stage">
            <ZoomPane ref="matchPane" :focus-box="matchFocus">
              <BoxOverlay :src="`/api/source-images/${comparison.image.id}/file`" :boxes="matchBoxes" :dimmed="selected !== null" @select="toggle"
                          @load="matchPane?.focusOn(matchFocus)" />
            </ZoomPane>
          </div>
        </div>
        <div class="col-12 col-md-6">
          <div class="row items-center">
            <div class="wp-compare-label">Your Reference Photo</div>
            <q-space />
            <q-btn-toggle v-if="referenceImages.length > 1" v-model="refId" dense unelevated no-caps size="sm"
                          toggle-color="primary" color="white" text-color="black"
                          :options="refOptions" />
          </div>
          <div class="wp-compare-stage">
            <ZoomPane v-if="refId" ref="refPane" :focus-box="refFocus">
              <BoxOverlay :key="refId" :src="`/api/shirt-images/${refId}/file`" :boxes="refBoxes" :dimmed="selected !== null" @select="toggle"
                          @load="refPane?.focusOn(refFocus)" />
            </ZoomPane>
            <div v-else class="text-grey-5 q-pa-lg">No reference photos.</div>
          </div>
          <div class="text-caption text-grey-5 q-mt-xs no-print">Scroll to zoom, drag to move, double-click to zoom in or out.</div>
        </div>
      </div>

      <q-separator />
      <div class="wp-compare-findings">
        <div v-if="!located.length" class="text-grey-5 q-pa-md">
          No feature locations were recorded for this comparison. Re-analyse the shirt and run it again
          again to get highlighted matches.
        </div>
        <div v-for="f in ordered" :key="f.shirtFeatureId" class="wp-compare-row"
             :class="{ active: f.shirtFeatureId === selected, 'wp-compare-row--faint': !comparable(f) }"
             @click="toggle(f.shirtFeatureId)">
          <q-badge :color="resultColor(f.result)" class="q-mr-sm">{{ featureNo(f.shirtFeatureId) }} {{ splitWords(f.result) }}</q-badge>
          <div class="col">
            <div class="text-weight-medium">{{ splitWords(f.category) }} <span class="text-caption text-grey-5">· {{ f.certainty }} certainty</span></div>
            <div class="text-caption text-grey-5">{{ f.featureDescription }}</div>
            <div class="text-body2 q-mt-xs">{{ f.observation }}</div>
          </div>
          <div class="text-caption text-grey-5 q-ml-sm" style="white-space: nowrap">
            <q-icon :name="f.matchBox ? 'crop_free' : 'block'" /> match
            <q-icon :name="f.refBox ? 'crop_free' : 'block'" class="q-ml-xs" /> ref
          </div>
        </div>
      </div>
    </q-card>
  </q-dialog>
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import BoxOverlay from './BoxOverlay.vue'
import ZoomPane from './ZoomPane.vue'
import { viewLabel, verdictColor, verdictLabel, resultColor, splitWords, featureNo } from '../lib.js'

const props = defineProps({
  comparison: { type: Object, default: null },
  referenceImages: { type: Array, default: () => [] },
  initialFeature: { type: Number, default: null },
})
defineEmits(['close'])

const selected = ref(null)
const refId = ref(null)
const matchPane = ref(null)
const refPane = ref(null)

// With "zoom to selected feature" on, both photos zoom to the selected feature; off, they stay where you put them.
const autoZoom = ref(true)
const selectedFinding = computed(() => visible.value.find((f) => f.shirtFeatureId === selected.value))
const matchFocus = computed(() => (autoZoom.value ? selectedFinding.value?.matchBox ?? null : null))
const refFocus = computed(() => (autoZoom.value && selectedFinding.value?.refImageId === refId.value ? selectedFinding.value?.refBox ?? null : null))

const visible = computed(() => (props.comparison?.findings ?? []).filter((f) => f.result !== 'NotVisible'))
const located = computed(() => visible.value.filter((f) => f.matchBox || f.refBox))
// Comparable = located on both photos, so it can be shown side by side. Others are listed last, very faint.
const comparable = (f) => !!(f.matchBox && f.refBox && f.refImageId)

// Reference photos with nothing to compare against this match photo (no feature located on both) are shown very
// faint; numbering same-view photos (Front 1, Front 2...) tells them apart.
const refOptions = computed(() => {
  const counts = {}
  return props.referenceImages.map((r) => {
    const n = (counts[r.view] = (counts[r.view] ?? 0) + 1)
    const total = props.referenceImages.filter((x) => x.view === r.view).length
    const useful = visible.value.some((f) => comparable(f) && f.refImageId === r.id)
    return {
      label: total > 1 ? `${viewLabel(r.view)} ${n}` : viewLabel(r.view), value: r.id, icon: 'photo_camera',
      class: useful ? '' : 'wp-ref-faint',
      title: useful ? 'Has features to compare' : 'Nothing to compare on this photo',
    }
  }).sort((a, b) => a.label.localeCompare(b.label, undefined, { numeric: true }))
})
const ordered = computed(() => [...visible.value.filter(comparable), ...visible.value.filter((f) => !comparable(f))])
const tone = (r) => (r === 'Consistent' ? 'match' : 'mismatch')

const matchBoxes = computed(() => visible.value.filter((f) => f.matchBox).map((f) => ({
  key: f.shirtFeatureId, label: featureNo(f.shirtFeatureId), box: f.matchBox, tone: tone(f.result),
  shape: f.result === 'Consistent' ? 'circle' : 'box',
  active: f.shirtFeatureId === selected.value, tooltip: `${splitWords(f.category)}: ${f.observation}`,
})))
const refBoxes = computed(() => visible.value.filter((f) => f.refBox && f.refImageId === refId.value).map((f) => ({
  key: f.shirtFeatureId, label: featureNo(f.shirtFeatureId), box: f.refBox,
  // A matching feature is circled in green on both photos, so the pair reads at a glance.
  tone: f.result === 'Consistent' ? 'match' : 'ref', shape: f.result === 'Consistent' ? 'circle' : 'box',
  active: f.shirtFeatureId === selected.value, tooltip: f.featureDescription,
})))

function select(id) {
  selected.value = id
  const f = visible.value.find((x) => x.shirtFeatureId === id)
  if (f?.refImageId) refId.value = f.refImageId
  setTimeout(() => document.querySelector('.wp-compare-row.active')?.scrollIntoView({ block: 'nearest', behavior: 'smooth' }), 30)
}

// Clicking the selected feature again (its box or its row) clears the selection, so every box returns to normal.
function toggle(id) {
  if (id === selected.value) selected.value = null
  else select(id)
}

// On open: start on the requested feature, else the strongest located agreement.
watch(() => props.comparison, (c) => {
  if (!c) return
  refId.value = props.referenceImages[0]?.id ?? null
  const start = props.initialFeature
    ?? located.value.find((f) => f.result === 'Consistent' && f.matchBox && f.refBox)?.shirtFeatureId
    ?? located.value[0]?.shirtFeatureId ?? null
  selected.value = null
  if (start !== null) select(start)
}, { immediate: true })
</script>

<style lang="sass">
.wp-compare
  width: min(1240px, 96vw)
  max-width: 96vw !important
.wp-compare-label
  font-size: 11px
  font-weight: 700
  letter-spacing: 0.16em
  text-transform: uppercase
  color: var(--wp-muted)
  margin-bottom: 6px
.wp-compare-stage
  position: relative
  height: 52vh
  min-height: 240px
  background: var(--wp-surface-2)
  border: 1px solid var(--wp-line)
  border-radius: 10px
  overflow: hidden
  // The photo must fit the pane at 100% (percentage heights don't resolve inside the overlay wrapper).
  img
    max-height: max(calc(52vh - 2px), 238px)
.wp-compare-findings
  max-height: 28vh
  overflow-y: auto
.wp-compare-row
  display: flex
  align-items: flex-start
  padding: 10px 16px
  border-bottom: 1px solid var(--wp-line)
  cursor: pointer
  transition: background 0.15s
  &:hover
    background: var(--wp-surface-2)
  &.active
    background: var(--wp-tint)
// A reference photo with nothing to compare against this match photo.
.wp-ref-faint
  opacity: 0.22
  &:hover, &.q-btn--active, &[aria-pressed="true"]
    opacity: 0.6
// Not located on both photos: nothing to compare side by side, so it recedes.
.wp-compare-row--faint
  opacity: 0.22
  transition: opacity 0.15s, background 0.15s
  &:hover, &.active
    opacity: 0.55
</style>
