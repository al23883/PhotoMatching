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
        <!-- What you have set in this photo, counted as you go (not the AI's overall verdict for the photo). -->
        <span class="wp-compare-tally q-mr-sm"><b class="text-positive">{{ tally.match }}</b> of {{ tally.total }} match</span>
        <q-btn flat round dense icon="close" @click="$emit('close')" />
      </q-card-section>
      <q-separator />

      <div class="wp-compare-body">
        <div class="wp-compare-main">
          <div class="row q-col-gutter-md">
            <div class="col-12 col-md-6">
              <div class="wp-compare-label">Match Photo</div>
              <div class="wp-compare-stage">
                <ZoomPane ref="matchPane" :focus-box="matchFocus">
                  <BoxOverlay :src="`/api/source-images/${comparison.image.id}/file`" :boxes="matchBoxes" :dimmed="selected !== null" @select="toggle"
                              movable resizable @change="(k, box) => saveBox('match', k, box)"
                              @load="matchPane?.focusOn(matchFocus)" />
                </ZoomPane>
              </div>
            </div>
            <div class="col-12 col-md-6">
              <!-- Which of your photos shows follows the selected feature (the one it was found on). -->
              <div class="wp-compare-label">Your Reference Photo</div>
              <div class="wp-compare-stage">
                <ZoomPane v-if="refId" ref="refPane" :focus-box="refFocus">
                  <BoxOverlay :key="refId" :src="`/api/shirt-images/${refId}/file`" :boxes="refBoxes" :dimmed="selected !== null" @select="toggle"
                              movable resizable @change="(k, box) => saveBox('shirt', k, box)"
                              @load="refPane?.focusOn(refFocus)" />
                </ZoomPane>
                <div v-else-if="referenceImages.length" class="text-grey-5 q-pa-lg">
                  None of these features has been located on your reference photos, so there is nothing to circle on your
                  shirt. Re-analyse the shirt on its shirt page, then run it again.
                </div>
                <div v-else class="text-grey-5 q-pa-lg">No reference photos.</div>
              </div>
              <div class="text-caption text-grey-5 q-mt-xs no-print">Scroll to zoom, drag to move, double-click to zoom in or out. Drag a circle to move it, or its edge to resize it.</div>
            </div>
          </div>

          <!-- The selected feature: what it is, what the AI saw, and your answer. -->
          <div v-if="selectedFinding" class="wp-compare-current">
            <span class="wp-compare-num" :class="`is-${tone(selectedFinding)}`">{{ featureNo(selectedFinding.shirtFeatureId) }}</span>
            <div class="col">
              <div class="text-weight-medium">{{ splitWords(selectedFinding.category) }}
                <span class="text-caption text-grey-6">· {{ ANSWER[answerOf(selectedFinding)].label }} ·
                  <template v-if="changed(selectedFinding)">you changed it (AI read: {{ ANSWER[aiAnswer(selectedFinding)].label.toLowerCase() }})</template>
                  <template v-else>{{ selectedFinding.certainty }} certainty</template></span></div>
              <div class="text-caption text-grey-6">{{ selectedFinding.featureDescription }}</div>
              <div class="text-body2 q-mt-xs">{{ selectedFinding.observation }}</div>
            </div>
            <div class="wp-compare-answer no-print">
              <q-btn unelevated dense no-caps size="sm" icon="check" label="Match" :loading="busy === `${selectedFinding.shirtFeatureId}:Match`"
                     :class="['wp-ca-btn', { 'is-on is-yes': answerOf(selectedFinding) === 'Match' }]" @click="answer(selectedFinding, 'Match')">
                <q-tooltip>{{ answerOf(selectedFinding) === 'Match' ? 'Click again to count it neither way' : 'This detail matches your shirt' }}</q-tooltip></q-btn>
              <q-btn unelevated dense no-caps size="sm" icon="close" label="No match" :loading="busy === `${selectedFinding.shirtFeatureId}:NoMatch`"
                     :class="['wp-ca-btn', { 'is-on is-no': answerOf(selectedFinding) === 'NoMatch' }]" @click="answer(selectedFinding, 'NoMatch')">
                <q-tooltip>{{ answerOf(selectedFinding) === 'NoMatch' ? 'Click again to count it neither way' : 'This detail does not match your shirt' }}</q-tooltip></q-btn>
            </div>
          </div>
          <div v-else class="wp-compare-current wp-compare-current--empty">
            <q-icon name="arrow_forward" size="20px" class="q-mr-sm" />
            Showing every feature. Pick a number on the right (or a circle) to compare that feature on its own, on both photos.
          </div>
        </div>

        <!-- Every feature checked, by number, in the colour of its circle. Click one to compare it; hover for what it is. -->
        <div class="wp-compare-rail no-print">
          <div class="wp-compare-rail-panel">
          <div class="wp-compare-rail-head">
            <div class="wp-compare-rail-title">Features</div>
          </div>
          <div class="wp-compare-rail-list">
            <div v-if="!located.length" class="text-grey-6 text-caption q-pa-sm">
              No feature locations were recorded for this comparison. Re-analyse the shirt and run it again.
            </div>
            <button v-for="f in ordered" :key="f.shirtFeatureId" type="button" class="wp-compare-pick"
                    :class="{ active: f.shirtFeatureId === selected, faint: !comparable(f) }" @click="toggle(f.shirtFeatureId)">
              <span class="wp-compare-num" :class="`is-${tone(f)}`">{{ featureNo(f.shirtFeatureId) }}</span>
              <q-tooltip anchor="center left" self="center right" max-width="280px">
                {{ splitWords(f.category) }}: {{ f.featureDescription }}</q-tooltip>
            </button>
          </div>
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
import { splitWords, featureNo, api } from '../lib.js'
import { aiAnswer, answerOf, setAnswer, photoDetails, tallyOf } from '../findingAnswer.js'
import { useQuasar } from 'quasar'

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
// Where to zoom is taken when a feature is picked, not followed live: moving or resizing its circle must not make the
// photo jump to it again.
const selectedFinding = computed(() => visible.value.find((f) => f.shirtFeatureId === selected.value) ?? null)
const focusAt = ref(null) // { match, ref, refImageId } of the selected feature, as it was when picked
const matchFocus = computed(() => (autoZoom.value ? focusAt.value?.match ?? null : null))
const refFocus = computed(() => (autoZoom.value && focusAt.value?.refImageId === refId.value ? focusAt.value?.ref ?? null : null))

// Every detail checked in the photo, the same list (and order) as its cards on the results page.
const visible = computed(() => photoDetails(props.comparison))

const ANSWER = { Match: { label: 'Match', color: 'positive' }, NoMatch: { label: 'No match', color: 'negative' }, CantSee: { label: 'Not seen clearly', color: 'grey-6' } }
// The details set to Match and to No match in this photo.
const tally = computed(() => tallyOf([props.comparison]))
const changed = (f) => answerOf(f) !== aiAnswer(f)
// Match / No match: your answer counts everywhere a match does (the candidate, the photo rule, the grade, the report).
const busy = ref(null)
async function answer(f, want) {
  busy.value = `${f.shirtFeatureId}:${want}`
  try { await setAnswer(props.comparison, f, answerOf(f) === want ? null : want) } catch { /* already shown */ } finally { busy.value = null }
}
const located = computed(() => visible.value.filter((f) => f.matchBox || f.refBox))
// Comparable = located on both photos, so it can be shown side by side. Others are listed last, very faint.
const comparable = (f) => !!(f.matchBox && f.refBox && f.refImageId)

// How many features are located on both this match photo and one of your photos (used to pick the photo to open on).
const onBoth = (id) => visible.value.filter((f) => comparable(f) && f.refImageId === id).length
const ordered = visible
// Every feature is a circle; its colour follows the answer that counts (yours, or the AI's): green = match,
// red = no match, grey = not decided. The same colour on both photos, so the pair reads at a glance.
const tone = (f) => ({ Match: 'match', NoMatch: 'mismatch' }[answerOf(f)] || 'neutral')

// With a feature selected, only its circle is drawn (on both photos); the rest come back when it is unselected.
const shown = (f) => selected.value === null || f.shirtFeatureId === selected.value
const matchBoxes = computed(() => visible.value.filter((f) => f.matchBox && shown(f)).map((f) => ({
  key: f.shirtFeatureId, label: featureNo(f.shirtFeatureId), box: f.matchBox, tone: tone(f),
  shape: 'circle',
  active: f.shirtFeatureId === selected.value, tooltip: `${splitWords(f.category)}: ${f.observation}`,
})))
const refBoxes = computed(() => visible.value.filter((f) => f.refBox && f.refImageId === refId.value && shown(f)).map((f) => ({
  key: f.shirtFeatureId, label: featureNo(f.shirtFeatureId), box: f.refBox,
  tone: tone(f), shape: 'circle',
  active: f.shirtFeatureId === selected.value, tooltip: f.featureDescription,
})))

// A circle or box moved or resized by hand: saved (the match photo's finding, or the feature's place on your shirt),
// and shown at once. The photos here are whole, so the box is already in thousandths of the photo. The report uses it too.
const $q = useQuasar()
async function saveBox(side, key, box) {
  const f = visible.value.find((x) => x.shirtFeatureId === key)
  if (!f) return
  const prop = side === 'match' ? 'matchBox' : 'refBox'
  const before = f[prop]
  f[prop] = box
  try {
    await api.put(`/api/comparisons/${props.comparison.id}/findings/${key}/box`, { side, box })
  } catch (e) {
    f[prop] = before
    $q.notify({ type: 'negative', message: `Couldn't save its new position: ${e.message}` })
  }
}

function select(id) {
  selected.value = id
  const f = visible.value.find((x) => x.shirtFeatureId === id)
  focusAt.value = f ? { match: f.matchBox ? [...f.matchBox] : null, ref: f.refBox ? [...f.refBox] : null, refImageId: f.refImageId } : null
  if (f?.refImageId) refId.value = f.refImageId
  setTimeout(() => document.querySelector('.wp-compare-pick.active')?.scrollIntoView({ block: 'nearest', behavior: 'smooth' }), 30)
}

// Clicking the selected feature again (its box or its row) clears the selection, so every box returns to normal.
function toggle(id) {
  if (id === selected.value) { selected.value = null; focusAt.value = null }
  else select(id)
}

// On open: start on the requested feature, else the strongest located agreement.
watch(() => props.comparison, (c) => {
  if (!c) return
  // Start on the reference photo holding the most features located on both photos; none if no photo has any.
  refId.value = [...props.referenceImages].sort((a, b) => onBoth(b.id) - onBoth(a.id)).find((r) => onBoth(r.id) > 0)?.id ?? null
  const start = props.initialFeature
    ?? located.value.find((f) => f.result === 'Consistent' && f.matchBox && f.refBox)?.shirtFeatureId
    ?? located.value[0]?.shirtFeatureId ?? null
  selected.value = null
  focusAt.value = null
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
.wp-compare-body
  display: flex
  gap: 16px
  padding: 16px
  align-items: stretch
.wp-compare-main
  flex: 1
  min-width: 0
.wp-compare-current
  display: flex
  align-items: flex-start
  gap: 12px
  margin-top: 12px
  padding: 10px 12px
  border: 1px solid var(--wp-line)
  border-radius: 10px
  background: var(--wp-surface-2)
  min-height: 64px
.wp-compare-current--empty
  align-items: center
  color: var(--wp-muted)
// The feature numbers, down the right; as tall as the photos plus the panel under them, scrolling inside.
.wp-compare-rail
  flex: none
  width: 148px
  position: relative
.wp-compare-rail-panel
  position: absolute
  top: 0
  right: 0
  bottom: 0
  width: 100%
  display: flex
  flex-direction: column
  border: 1px solid var(--wp-line)
  border-radius: 10px
  overflow: hidden
  background: var(--wp-surface, #fff)
.wp-compare-rail-head
  padding: 8px 10px
  border-bottom: 1px solid var(--wp-line)
  background: var(--wp-surface-2)
.wp-compare-rail-title
  font-size: 12px
  font-weight: 700
  line-height: 1.25
  letter-spacing: 0.12em
  text-transform: uppercase
  color: var(--wp-muted)
.wp-compare-rail-list
  flex: 1
  overflow-y: auto
  padding: 6px
  display: flex
  flex-direction: column
  gap: 4px
.wp-compare-pick
  display: flex
  align-items: center
  gap: 10px
  width: 100%
  padding: 6px 8px
  border: 1px solid transparent
  border-radius: 8px
  background: none
  font: inherit
  color: inherit
  text-align: left
  cursor: pointer
  transition: background 0.12s, border-color 0.12s
  &:hover
    background: var(--wp-surface-2)
    border-color: var(--wp-line)
  &.active
    background: var(--wp-tint)
    border-color: var(--q-primary)
  // Not located on both photos: nothing to compare side by side, so it recedes.
  &.faint
    opacity: 0.35
// Numbers only: a grid of them, filling the same column the descriptions use.
.wp-compare-rail .wp-compare-rail-list
  display: grid
  grid-template-columns: repeat(auto-fill, minmax(56px, 1fr))
  align-content: start
.wp-compare-rail .wp-compare-pick
  justify-content: center
  padding: 6px 4px
// A feature's number, in the colour of its circle on the photos.
.wp-compare-num
  flex: none
  min-width: 34px
  height: 26px
  padding: 0 6px
  border-radius: 13px
  display: inline-flex
  align-items: center
  justify-content: center
  font-size: 12px
  font-weight: 700
  border: 2px solid #9AA0A6
  background: #fff
  color: #0E1012
  &.is-match
    background: #0F7A52
    border-color: #0F7A52
    color: #fff
  &.is-mismatch
    background: #E5484D
    border-color: #E5484D
    color: #fff
@media (max-width: 900px)
  .wp-compare-body
    flex-direction: column
  .wp-compare-rail
    width: auto
  .wp-compare-rail-panel
    position: static
    width: auto
    box-shadow: none
  .wp-compare-rail-list
    flex-direction: row
    flex-wrap: wrap
    max-height: 30vh
  .wp-compare-rail .wp-compare-pick
    width: auto
.wp-compare-tally
  font-size: 13px
  color: var(--wp-muted)
  white-space: nowrap
.wp-compare-answer
  display: flex
  gap: 4px
  margin-left: 12px
  align-self: center
  flex: none
.wp-ca-btn
  background: var(--wp-surface-2) !important
  color: var(--wp-muted) !important
  border: 1px solid var(--wp-line)
  border-radius: 8px
  padding: 2px 10px
  &.is-yes
    background: #0F7A52 !important
    color: #fff !important
    border-color: #0F7A52
  &.is-no
    background: #B3261E !important
    color: #fff !important
    border-color: #B3261E
</style>
