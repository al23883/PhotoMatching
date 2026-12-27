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
        <q-btn flat dense no-caps color="primary" icon="radio_button_unchecked" label="Circles" class="q-mr-md q-px-sm">
          <q-menu anchor="bottom right" self="top right">
            <div class="wp-ring-menu">
              <div class="wp-ring-row"><span>Thickness</span><b>{{ ringStyle.width }} px</b></div>
              <q-slider v-model="ringStyle.width" :min="RING_LIMITS.width[0]" :max="RING_LIMITS.width[1]" :step="0.5" color="primary" aria-label="Circle thickness" />
              <div class="wp-ring-row"><span>Size</span><b>{{ ringStyle.size }}%</b></div>
              <q-slider v-model="ringStyle.size" :min="RING_LIMITS.size[0]" :max="RING_LIMITS.size[1]" :step="5" color="primary" aria-label="Circle size" />
              <div class="text-caption text-grey-7">Changes how every circle looks here, not the report. To change one circle, drag its edge.</div>
              <q-btn flat dense no-caps size="sm" color="primary" icon="undo" label="Reset" class="q-mt-xs" @click="resetRingStyle" />
            </div>
          </q-menu>
        </q-btn>
        <!-- What you have set in this photo, counted as you go (not the AI's overall verdict for the photo). -->
        <span class="wp-compare-tally q-mr-sm"><b class="text-positive">{{ tally.match }}</b> of {{ tally.total }} match<template v-if="tallyRest(tally)"> · {{ tallyRest(tally) }}</template></span>
        <q-btn flat round dense icon="close" @click="$emit('close')" />
      </q-card-section>
      <q-separator />

      <div class="wp-compare-body">
        <div class="wp-compare-main">
          <div class="row q-col-gutter-md">
            <div class="col-12 col-md-6">
              <div class="wp-compare-top">
                <div class="wp-compare-label">Match Photo</div>
                <q-btn v-if="!readonly" class="no-print wp-compare-draw" :outline="!drawing" unelevated dense no-caps color="primary" :icon="drawing ? 'close' : 'add_circle_outline'"
                       :label="drawing ? 'Cancel' : selectedFinding?.matchBox ? 'Redraw Circle' : 'Draw Circle'" :disable="!selectedFinding" @click="drawing = !drawing" />
              </div>
              <div class="wp-compare-stage" :class="{ 'is-drawing': drawing }">
                <ZoomPane ref="matchPane" :focus-box="matchFocus">
                  <BoxOverlay :src="apiUrl(`/api/source-images/${comparison.image.id}/file`)" :boxes="drawing ? [] : matchBoxes" :dimmed="selected !== null" @select="toggle"
                              :ring-width="ringStyle.width" :ring-scale="ringStyle.size / 100" :min-ring="15"
                              :movable="!readonly" :resizable="!readonly" @change="(k, box) => saveBox('match', k, box)"
                              :drawing="drawing" :draw-tone="selectedFinding ? tone(selectedFinding) : 'neutral'" @draw="onDrawn"
                              @load="matchPane?.focusOn(matchFocus)" />
                </ZoomPane>
              </div>
              <div v-if="!readonly" class="text-caption text-grey-5 q-mt-xs no-print">
                <template v-if="drawing">Press on the middle of detail {{ featureNo(selected) }} and drag outwards. Scroll to zoom in first. Esc cancels.</template>
                <template v-else-if="!selectedFinding">Pick a detail on the right to draw its circle.</template>
                <template v-else-if="!selectedFinding.matchBox">Detail {{ featureNo(selected) }} has no circle on this photo yet. Use Draw Circle to mark where it is.</template>
              </div>
            </div>
            <div class="col-12 col-md-6">
              <!-- Which of your photos shows follows the selected feature (the one it was found on). -->
              <div class="wp-compare-top"><div class="wp-compare-label">Your Reference Photo</div></div>
              <div class="wp-compare-stage">
                <ZoomPane v-if="refId" ref="refPane" :focus-box="refFocus">
                  <BoxOverlay :key="refId" :src="apiUrl(`/api/shirt-images/${refId}/file`)" :boxes="refBoxes" :dimmed="selected !== null" @select="toggle"
                              :ring-width="ringStyle.width" :ring-scale="ringStyle.size / 100" :min-ring="15"
                              :movable="!readonly" :resizable="!readonly" @change="(k, box) => saveBox('shirt', k, box)"
                              @load="refPane?.focusOn(refFocus)" />
                </ZoomPane>
                <div v-else class="text-grey-5 q-pa-lg">No reference photos.</div>
              </div>
              <div v-if="refId && selectedFinding && !selectedFinding.refBox" class="text-caption text-orange-9 q-mt-xs">
                Where detail {{ featureNo(selected) }} is on your shirt wasn't recorded, so there's no circle here. The whole photo is shown.</div>
              <div class="text-caption text-grey-5 q-mt-xs no-print">Scroll to zoom, drag to move, double-click to zoom in or out.<template v-if="!readonly"> Drag a circle to move it, or its edge to resize it.</template></div>
            </div>
          </div>

          <!-- The selected feature: what it is, what the AI saw, and your answer. -->
          <div v-if="selectedFinding" class="wp-compare-current">
            <span class="wp-compare-num" :class="`is-${tone(selectedFinding)}`">{{ featureNo(selectedFinding.shirtFeatureId) }}</span>
            <div class="col">
              <div class="text-weight-medium">{{ splitWords(selectedFinding.category) }}
                <span class="text-caption text-grey-6">· {{ answerInfo(selectedFinding).label }} ·
                  <template v-if="changed(selectedFinding)">you changed it (AI read: {{ answerLabel(aiAnswer(selectedFinding)).toLowerCase() }})</template>
                  <template v-else-if="selectedFinding.examinerAnswer">confirmed by you</template>
                  <template v-else>{{ selectedFinding.certainty }} certainty</template></span>
                <q-btn v-if="!edit && !readonly" class="no-print q-ml-sm" flat dense no-caps size="sm" color="primary" icon="edit" label="Edit Text" @click="startEdit" />
                <q-btn v-if="!edit && !readonly && !unproven(selectedFinding)" class="no-print q-ml-xs" flat dense no-caps size="sm" color="primary" icon="auto_awesome"
                       label="Rewrite With AI" :loading="drafting === draftKey(selectedFinding)" :disable="!!busy || !!drafting" @click="rewrite">
                  <q-tooltip max-width="260px">The AI looks at both close-ups again and writes what was seen to fit your decision. You check it before it's saved. Costs about a cent.</q-tooltip>
                </q-btn></div>
              <template v-if="edit">
                <q-input v-model="edit.description" outlined dense autogrow maxlength="1000" label="What the detail is" class="q-mt-sm"
                         hint="Used for this detail on every photo" :error="!edit.description.trim()" error-message="Say what the detail is" />
                <q-input v-model="edit.observation" outlined dense autogrow maxlength="1000" label="What was seen in this photo" class="q-mt-sm"
                         hint="Printed on the report. Leave blank to let it follow your answer" />
                <div v-if="edit.draft && edit.observation === edit.draft" class="text-caption q-mt-xs" :class="edit.supported ? 'text-grey-7' : 'text-orange-9'">
                  <q-icon :name="edit.supported ? 'auto_awesome' : 'warning'" size="14px" />
                  {{ edit.supported ? 'Written by the AI. Check it against the photos before you save.' : 'The AI couldn’t clearly see this in the photos. Check your decision and this wording before you save.' }}</div>
                <div class="row items-center q-gutter-sm q-mt-sm">
                  <q-btn unelevated dense no-caps color="primary" label="Save" class="q-px-md" :loading="savingText" :disable="!edit.description.trim()" @click="saveEdit" />
                  <q-btn flat dense no-caps color="grey-8" label="Cancel" class="q-px-sm" @click="edit = null" />
                  <q-btn v-if="selectedFinding.aiObservation" flat dense no-caps color="primary" icon="undo" label="Use The AI's Text" @click="edit.observation = selectedFinding.aiObservation" />
                </div>
              </template>
              <template v-else>
                <div class="text-caption text-grey-6 wp-compare-words">{{ selectedFinding.featureDescription }}</div>
                <div class="text-body2 q-mt-xs wp-compare-words">{{ selectedFinding.observation }}</div>
                <div v-if="unproven(selectedFinding)" class="text-caption text-grey-7 q-mt-xs">
                  <q-icon name="info" size="14px" /> {{ selectedFinding.examinerAnswer ? 'You marked it unverifiable' : selectedFinding.rejected ? 'You took it out' : 'The AI couldn’t see it clearly' }}, so it counts neither for nor against the shirt and isn't shown on the report.</div>
                <div v-else-if="answerOf(selectedFinding) === 'Partial'" class="text-caption text-grey-7 q-mt-xs">
                  <q-icon name="info" size="14px" /> A partial match counts neither for nor against the shirt and isn't shown on the report.</div>
                <div v-else-if="readonly" class="text-caption text-grey-7 q-mt-xs">
                  <q-icon name="info" size="14px" /> This is the AI's reading so far. You can change it once the analysis finishes.</div>
                <div v-else-if="!selectedFinding.examinerAnswer && answerOf(selectedFinding) === 'NoMatch'" class="text-caption text-grey-7 q-mt-xs">
                  <q-icon name="info" size="14px" /> This is the AI's reading. Click No match to confirm it, or Match if the AI is wrong.</div>
                <div v-else-if="!selectedFinding.examinerAnswer && selectedFinding.area === 'MudAndStains'" class="text-caption text-grey-7 q-mt-xs">
                  <q-icon name="info" size="14px" /> This is the AI's reading. Click Match to confirm this mark: mud and stains only count once you confirm them.</div>
              </template>
            </div>
            <div v-if="!readonly" class="wp-compare-answer no-print">
              <q-btn v-for="a in ANSWERS" :key="a.value" unelevated dense no-caps size="sm" :icon="a.icon" :label="a.label"
                     :loading="busy === `${selectedFinding.shirtFeatureId}:${a.value}`" :aria-pressed="answerOf(selectedFinding) === a.value"
                     :class="['wp-ca-btn', answerOf(selectedFinding) === a.value && `is-on is-${a.tone}`]" @click="answer(selectedFinding, a.value)">
                <q-tooltip max-width="260px">{{ a.help }}</q-tooltip></q-btn>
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
                    :class="{ active: f.shirtFeatureId === selected, faint: !f.matchBox }" @click="toggle(f.shirtFeatureId)">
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
import { apiUrl } from '../stores/companyAddress.js'
import { ref, computed, watch, onBeforeUnmount } from 'vue'
import BoxOverlay from './BoxOverlay.vue'
import ZoomPane from './ZoomPane.vue'
import { api } from '../services/api.js'
import { splitWords, featureNo, answerLabel } from '../utils/lib.js'
import { ANSWERS, aiAnswer, answerOf, answerInfo, unproven, setAnswer, saveText, draftText, photoDetails, tallyOf, tallyRest, shirtPhotoFor } from '../utils/findingAnswer.js'
import { ringStyle, resetRingStyle, RING_LIMITS } from '../stores/ringStyle.js'
import { useQuasar } from 'quasar'

const props = defineProps({
  comparison: { type: Object, default: null },
  referenceImages: { type: Array, default: () => [] },
  // Your shirt's landmark areas: says which of its photos shows the front most squarely.
  shirtLandmarks: { type: Object, default: null },
  initialFeature: { type: Number, default: null },
  // Look only: no answers, words or circles can be changed (the analysis is still running).
  readonly: Boolean,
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

// How many of this photo's details have each answer.
const tally = computed(() => tallyOf([props.comparison]))
const changed = (f) => answerOf(f) !== aiAnswer(f)
// The detail's words, while they are being edited.
const edit = ref(null) // { description, observation }
const savingText = ref(false)
const startEdit = () => { const f = selectedFinding.value; edit.value = { description: f.featureDescription || '', observation: f.observation || '' } }
async function saveEdit() {
  const f = selectedFinding.value, text = edit.value
  savingText.value = true
  try {
    await saveText(props.comparison, f, text)
    if (edit.value === text) edit.value = null
  } catch (e) {
    $q.notify({ type: 'negative', message: `Couldn't save the text: ${e.message}` })
  } finally { savingText.value = false }
}
// Rewrite With AI: a draft to fit the decision, opened in the editor so nothing is saved until you've checked it.
const drafting = ref(null) // the detail (and its answer) being written for
const draftKey = (f) => `${props.comparison?.id}:${f.shirtFeatureId}:${answerOf(f)}`
async function rewrite() {
  const f = selectedFinding.value, key = draftKey(f)
  drafting.value = key
  try {
    const res = await draftText(props.comparison, f)
    // Dropped if you've moved on, changed the answer or started typing while it was being written.
    if (edit.value || !selectedFinding.value || draftKey(selectedFinding.value) !== key) return
    edit.value = { description: f.featureDescription || '', observation: res.observation, draft: res.observation, supported: res.supported }
  } catch { /* already shown */ } finally { drafting.value = null }
}
// Your answer (one of ANSWERS). A Match counts everywhere a match does (the candidate, the photo rule, the grade, the report).
const busy = ref(null)
async function answer(f, want) {
  // One or the other: your answer can't be cleared. Agreeing with the AI is saved too, as your own answer.
  if (!f.rejected && f.examinerAnswer === want) return
  busy.value = `${f.shirtFeatureId}:${want}`
  const before = f.observation || ''
  try {
    await setAnswer(props.comparison, f, want)
    // While the words are being edited: the standard text (or an AI draft for the old answer) is swapped for the new
    // one, anything typed is left alone.
    if (edit.value && [before, edit.value.draft].includes(edit.value.observation)) edit.value.observation = f.observation || ''
  } catch { /* already shown */ } finally { busy.value = null }
}
const located = computed(() => visible.value.filter((f) => f.matchBox || f.refBox))
// Comparable = located on both photos, so it can be circled on both. One with no place on the match photo is listed faint.
const comparable = (f) => !!(f.matchBox && f.refBox && f.refImageId)

// How many features are located on both this match photo and one of your photos (used to pick the photo to open on).
const onBoth = (id) => visible.value.filter((f) => comparable(f) && f.refImageId === id).length
const ordered = visible
// Every feature is a circle; its colour follows the answer that counts (yours, or the AI's): green = match,
// amber = partial match, red = no match, grey = unverifiable. The same colour on both photos, so the pair reads at a glance.
const tone = (f) => answerInfo(f).tone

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
    return true
  } catch (e) {
    f[prop] = before
    $q.notify({ type: 'negative', message: `Couldn't save its new position: ${e.message}` })
  }
}

// Drawing the selected detail's circle on the match photo: for one the AI didn't place, or placed wrongly (the new circle
// replaces it). It says where the detail is, not whether it matches; a detail nobody has answered isn't on the report, so
// its answer is asked for straight away, otherwise the circle would never be seen there.
const drawing = ref(false)
async function onDrawn(box) {
  drawing.value = false
  const f = selectedFinding.value, c = props.comparison
  if (!f || !(await saveBox('match', f.shirtFeatureId, box))) return
  if (!unproven(f) || props.comparison !== c) return
  $q.dialog({
    title: `Does Detail ${featureNo(f.shirtFeatureId)} Match?`,
    message: 'Your circle is saved. Only a Match or No match shows on the report, and a No match counts against the shirt.',
    options: { type: 'radio', model: '', items: ANSWERS.map((a) => ({ label: a.label, value: a.value })), isValid: (v) => !!v },
    persistent: true,
    ok: { label: 'Save', color: 'primary', unelevated: true, noCaps: true },
    cancel: { label: 'Not Now', color: 'grey-8', flat: true, noCaps: true },
  }).onOk((want) => answer(f, want))
}
// Esc stops drawing without closing the window (caught before the dialog hears it).
const onEsc = (e) => {
  if (e.key !== 'Escape') return
  e.stopPropagation()
  if (e.type === 'keyup') drawing.value = false
}
const listen = (on) => ['keydown', 'keyup'].forEach((t) => window[on ? 'addEventListener' : 'removeEventListener'](t, onEsc, true))
watch(drawing, (on) => listen(on))
watch([selected, () => props.comparison, () => props.readonly], () => { drawing.value = false; edit.value = null })
onBeforeUnmount(() => listen(false))

function select(id) {
  selected.value = id
  const f = visible.value.find((x) => x.shirtFeatureId === id)
  focusAt.value = f ? { match: f.matchBox ? [...f.matchBox] : null, ref: f.refBox ? [...f.refBox] : null, refImageId: f.refImageId } : null
  if (f) refId.value = f.refImageId ?? shirtPhotoFor(props.comparison, props.referenceImages, props.shirtLandmarks)
  setTimeout(() => document.querySelector('.wp-compare-pick.active')?.scrollIntoView({ block: 'nearest', behavior: 'smooth' }), 30)
}

// Clicking the selected feature again (its box or its row) clears the selection, so every box returns to normal.
function toggle(id) {
  if (id === selected.value) { selected.value = null; focusAt.value = null }
  else select(id)
}

// On open: start on the requested feature, else the strongest located agreement, else any detail circled on the match photo.
watch(() => props.comparison, (c) => {
  if (!c) return
  // Start on the reference photo holding the most features located on both photos, else one of the same side.
  refId.value = [...props.referenceImages].sort((a, b) => onBoth(b.id) - onBoth(a.id)).find((r) => onBoth(r.id) > 0)?.id
    ?? shirtPhotoFor(c, props.referenceImages, props.shirtLandmarks)
  const start = props.initialFeature
    ?? located.value.find((f) => f.result === 'Consistent' && f.matchBox && f.refBox)?.shirtFeatureId
    ?? located.value.find((f) => f.matchBox)?.shirtFeatureId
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
// One height for both photos' headings, so the photos line up beside each other.
.wp-compare-top
  display: flex
  align-items: center
  justify-content: space-between
  min-height: 36px
  margin-bottom: 6px
  .wp-compare-label
    margin-bottom: 0
.wp-ring-menu
  width: 260px
  padding: 12px 16px
.wp-ring-row
  display: flex
  justify-content: space-between
  font-size: 13px
.wp-compare-draw
  padding: 2px 12px
  border-radius: 8px
.wp-compare-stage.is-drawing
  border-color: var(--q-primary)
  box-shadow: 0 0 0 1px var(--q-primary)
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
    background: #0B7A46
    border-color: #0B7A46
    color: #fff
  &.is-partial
    background: #B45309
    border-color: #B45309
    color: #fff
  &.is-mismatch
    background: #E5484D
    border-color: #E5484D
    color: #fff
  &.is-unverifiable
    background: #5E6B64
    border-color: #5E6B64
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
.wp-compare-words
  white-space: pre-line
.wp-compare-tally
  font-size: 13px
  color: var(--wp-muted)
  white-space: nowrap
.wp-compare-answer
  display: grid
  grid-template-columns: 1fr 1fr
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
  &.is-match
    background: #0B7A46 !important
    color: #fff !important
    border-color: #0B7A46
  &.is-partial
    background: #B45309 !important
    color: #fff !important
    border-color: #B45309
  &.is-unverifiable
    background: #5E6B64 !important
    color: #fff !important
    border-color: #5E6B64
  &.is-mismatch
    background: #B3261E !important
    color: #fff !important
    border-color: #B3261E
</style>
