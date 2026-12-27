<template>
  <!--
    The details of your shirt checked in one match photo, each as a card of the same size: the detail on your shirt
    beside the same spot in the photo, and your answer: Match, Partial match, No match or Unverifiable. It starts as
    the AI read it. A Match counts everywhere (the candidate, the photo rule, the grade and the report), a No match
    counts against the shirt, and the other two count neither way.
  -->
  <div class="wp-pd">
    <div class="wp-pd-bar">
      <span class="wp-pd-title">Details</span>
      <span class="wp-pd-count"><b>{{ tally.match }}</b> of {{ details.length }} match<template v-if="tallyRest(tally)"> · {{ tallyRest(tally) }}</template></span>
      <q-space />
      <span class="wp-pd-legend"><span v-for="a in ANSWERS" :key="a.value"><q-icon :name="a.icon" size="14px" /> {{ a.label }}</span></span>
    </div>

    <div v-if="!cards.length" class="wp-pd-empty"><q-icon name="visibility_off" size="18px" />No detail of your shirt could be read clearly in this photo.</div>

    <div v-else class="wp-pd-grid">
      <div v-for="d in visible" :key="d.key" class="wp-pd-card"
           :class="`is-${d.tone}`">
        <div class="wp-pd-head">
          <span v-if="d.no" class="wp-pd-no">{{ d.no }}</span>
          <span class="wp-pd-name">{{ d.title }}<q-tooltip v-if="d.tip" max-width="320px">{{ d.tip }}</q-tooltip></span>
          <span class="wp-pd-pill">{{ d.pill }}</span>
        </div>

        <!-- Always a pair of images (a detail with no place recorded on your shirt shows the whole shirt). A detail the AI didn't place
             in the match photo shows the player's shirt there instead, so you can look for it yourself. -->
        <div class="wp-pd-pair" role="button" tabindex="0" @click.capture.stop="emit('open', d.featureId ?? null)" @keydown.enter="emit('open', d.featureId ?? null)">
          <div class="wp-pd-frame">
            <BoxOverlay :src="crop('shirt', d.ref.imageId, d.ref.box)" :boxes="d.ref.rings" />
            <span class="wp-pd-cap">{{ d.ref.located === false ? 'Your shirt · whole photo' : 'Your shirt' }}</span>
          </div>
          <div class="wp-pd-frame">
            <BoxOverlay :src="crop('source', comparison.image.id, d.match.box)" :boxes="d.match.rings" />
            <span class="wp-pd-cap">{{ d.match.located ? 'Match photo' : 'Match photo · look for it' }}</span>
          </div>
          <q-tooltip>Compare side by side</q-tooltip>
        </div>

        <div v-if="d.finding && !readonly" class="wp-pd-foot">
          <div class="wp-pd-answers" role="group" aria-label="Your answer">
            <button v-for="a in ANSWERS" :key="a.value" type="button" class="wp-pd-ans" :class="answerOf(d.finding) === a.value && `is-on is-${a.tone}`"
                    :aria-label="a.label" :aria-pressed="answerOf(d.finding) === a.value" :disabled="busy === d.key" @click="choose(d, a.value)">
              <q-icon :name="a.icon" size="16px" /><q-tooltip max-width="260px"><b>{{ a.label }}.</b> {{ a.help }}</q-tooltip>
            </button>
          </div>
          <q-spinner v-if="busy === d.key" size="14px" color="grey-6" />
          <span v-else-if="d.finding.examinerAnswer" class="wp-pd-you">your answer</span>
        </div>
        <div v-else-if="!d.finding" class="wp-pd-foot wp-pd-foot--info">Pattern area, for reference</div>
      </div>
    </div>

  </div>
</template>

<script setup>
import { apiUrl } from '../stores/companyAddress.js'
import { computed, ref } from 'vue'
import BoxOverlay from './BoxOverlay.vue'
import { photoShape } from '../utils/photoShape.js'
import { featureNo, areaLabel, splitWords } from '../utils/lib.js'
import { ANSWERS, answerOf, answerInfo, setAnswer, photoDetails, tallyOf, tallyRest, shirtPhotoFor } from '../utils/findingAnswer.js'

// readonly: the answers are shown but can't be changed (the analysis is still running).
// referenceImages: your shirt's photos, for a detail whose place on your shirt wasn't recorded.
// comparison: one checked photo (with its findings). shirtLandmarks: your shirt's pattern areas, for the pattern cards.
const props = defineProps({ comparison: { type: Object, required: true }, shirtLandmarks: { type: Object, default: null },
  referenceImages: { type: Array, default: () => [] }, readonly: Boolean })
const emit = defineEmits(['open'])
const busy = ref(null)

const crop = (kind, id, box) => apiUrl(`/api/crop?kind=${kind}&id=${id}&box=${box.map(Math.round).join(',')}&mode=natural`)
const parse = (s) => (Array.isArray(s) ? s : String(s).split(',').map(Number))
// Every detail checked in the photo, whatever the AI read, in the AI's order so a card stays where it is when you change its
// answer. The same list the comparison and the counts use.
const details = computed(() => photoDetails(props.comparison))
const tally = computed(() => tallyOf([props.comparison]))

// A square window on the photo, zoomed so the mark always fills about the same part of it: the ring round it (1.3 times
// the mark, see BoxOverlay) comes out the same size on every card and holds the mark, not what is beside it.
// shape: the photo's width / height, as boxes are in thousandths of each side.
const ZOOM = 1.7
function around(b, shape) {
  const w = Math.min(Math.max(b[2], b[3] / shape, 12) * ZOOM, 1000, 1000 / shape), h = w * shape
  return [Math.min(Math.max(0, b[0] + b[2] / 2 - w / 2), 1000 - w), Math.min(Math.max(0, b[1] + b[3] / 2 - h / 2), 1000 - h), w, h]
}
const shapeOf = (kind, id) => photoShape(apiUrl(`/api/${kind}-images/${id}/file`)) ?? 1
const inside = (b, [rx, ry, rw, rh]) => [(b[0] - rx) / rw * 1000, (b[1] - ry) / rh * 1000, b[2] / rw * 1000, b[3] / rh * 1000]

const cards = computed(() => {
  const wholeShirt = shirtPhotoFor(props.comparison, props.referenceImages, props.shirtLandmarks)
  const out = details.value.filter((f) => f.refBox || wholeShirt).map((f) => {
    const { tone, label, help } = answerInfo(f)
    const ring = (b, w) => [{ key: f.shirtFeatureId, tone, shape: 'circle', box: inside(b, w) }]
    // Your shirt: the detail where it was recorded. The match photo: the detail where the AI found it, else the
    // player's shirt (or the whole photo) to look at.
    const rb = f.refBox ? parse(f.refBox) : null
    const mb = f.matchBox ? parse(f.matchBox) : null
    const rw = rb && around(rb, shapeOf('shirt', f.refImageId)), mw = mb && around(mb, shapeOf('source', props.comparison.image.id))
    const shirt = props.comparison.sighting?.shirtBox ? parse(props.comparison.sighting.shirtBox) : [0, 0, 1000, 1000]
    return {
      key: `f-${f.shirtFeatureId}`, finding: f, featureId: f.shirtFeatureId, no: featureNo(f.shirtFeatureId),
      title: areaLabel(f.area) || splitWords(f.category), tone, pill: label,
      tip: [f.featureDescription, f.observation, ['Partial', 'CantSee'].includes(answerOf(f)) && help].filter(Boolean).join(' · '), note: f.observation,
      ref: rb ? { imageId: f.refImageId, box: rw, rings: ring(rb, rw) } : { imageId: wholeShirt, box: [0, 0, 1000, 1000], rings: [], located: false },
      match: mb ? { box: mw, rings: ring(mb, mw), located: true } : { box: shirt, rings: [], located: false },
    }
  })
  // The pattern areas found on both shirts, after the details.
  for (const m of props.comparison.landmarkRegions || []) {
    const r = props.shirtLandmarks?.regions?.find((x) => x.key === m.key)
    if (!r) continue
    out.push({ key: `lm-${m.key}`, title: `Pattern ${m.label}`, tone: 'pattern', pill: 'Pattern',
      ref: { imageId: props.shirtLandmarks.imageId, box: parse(r.box), rings: [] }, match: { box: parse(m.box), rings: [], located: true } })
  }
  return out
})
const visible = cards

// Your answer for a detail, saved as you click it. Clicking the AI's own answer confirms it as yours.
async function choose(d, want) {
  const f = d.finding
  if (!f.rejected && f.examinerAnswer === want) return
  busy.value = d.key
  try {
    await setAnswer(props.comparison, f, want)
  } catch { /* the error is already shown */ } finally { busy.value = null }
}
</script>

<style scoped>
.wp-pd { min-width: 0; }
.wp-pd-bar { display: flex; align-items: center; gap: 10px; margin-bottom: 8px; }
.wp-pd-title { font-size: 11px; font-weight: 700; letter-spacing: .14em; text-transform: uppercase; color: var(--wp-muted); }
.wp-pd-count { font-size: 12.5px; color: var(--wp-muted); }
.wp-pd-count b { color: var(--wp-text); }
.wp-pd-legend { display: inline-flex; flex-wrap: wrap; align-items: center; gap: 2px 12px; font-size: 12px; color: var(--wp-muted); }
.wp-pd-empty { display: flex; align-items: center; gap: 8px; padding: 18px; border: 1px dashed var(--wp-line); border-radius: 10px; color: var(--wp-muted); font-size: 13px; }

/* Equal cards in an even grid: no inner scrolling, every close-up the same size. */
.wp-pd-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(220px, 1fr)); gap: 10px; }
.wp-pd-card { display: flex; flex-direction: column; gap: 8px; padding: 8px; border-radius: 10px; border: 1px solid var(--wp-line);
  background: var(--wp-surface); transition: opacity .15s, border-color .15s; }
.wp-pd-card.is-match { border-top: 3px solid #0B7A46; }
.wp-pd-card.is-partial { border-top: 3px solid #D97706; }
.wp-pd-card.is-mismatch { border-top: 3px solid #B3261E; }
.wp-pd-card.is-unverifiable { border-top: 3px solid #5E6B64; }
.wp-pd-card.is-pattern { border-top: 3px solid var(--wp-line); }
.wp-pd-card.is-off { opacity: .6; border-top: 3px solid var(--wp-line); }
.wp-pd-card.is-off .wp-pd-pair { filter: grayscale(1); }
.wp-pd-head { display: flex; align-items: center; gap: 6px; min-width: 0; height: 22px; }
.wp-pd-no { flex: none; font-family: 'JetBrains Mono', monospace; font-size: 11px; font-weight: 700; padding: 1px 6px; border-radius: 6px;
  background: var(--wp-surface-2); color: var(--wp-muted); }
.wp-pd-name { flex: 1; min-width: 0; font-size: 13px; font-weight: 600; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.wp-pd-pill { flex: none; font-size: 10.5px; font-weight: 700; padding: 1px 7px; border-radius: 999px; background: var(--wp-chip-neutral); color: #fff; }
.is-match .wp-pd-pill { background: #DCFCE7; color: #166534; }
.is-partial .wp-pd-pill { background: #FEF3C7; color: #92400E; }
.is-mismatch .wp-pd-pill { background: #FEE2E2; color: #991B1B; }
.wp-pd-pair { display: grid; grid-template-columns: 1fr 1fr; gap: 4px; cursor: zoom-in; }
/* Each close-up sits whole inside a fixed square, centred, whatever its shape. */
.wp-pd-frame :deep(.wp-box) { pointer-events: none; }
.wp-pd-frame { position: relative; aspect-ratio: 1; border-radius: 6px; overflow: hidden; background: var(--wp-surface-2);
  display: grid; place-items: center; container-type: size; }
.wp-pd-frame :deep(.wp-boxes) { max-width: 100cqw; max-height: 100cqh; }
.wp-pd-frame :deep(.wp-boxes img) { display: block; max-width: 100cqw; max-height: 100cqh; width: auto; height: auto; }
.wp-pd-cap { position: absolute; left: 4px; bottom: 4px; z-index: 2; padding: 0 5px; border-radius: 4px; font-size: 10px; font-weight: 600;
  background: rgba(0, 0, 0, .55); color: #fff; pointer-events: none; }
.wp-pd-foot { display: flex; align-items: center; gap: 6px; min-height: 24px; font-size: 12.5px; }
.wp-pd-answers { display: flex; gap: 4px; }
.wp-pd-ans { display: grid; place-items: center; width: 30px; height: 26px; padding: 0; border: 1px solid var(--wp-line); border-radius: 7px;
  background: var(--wp-surface-2); color: var(--wp-muted); cursor: pointer; }
.wp-pd-ans:hover { border-color: var(--wp-muted); }
.wp-pd-ans:focus-visible { outline: 2px solid var(--q-primary); outline-offset: 1px; }
.wp-pd-ans.is-on { color: #fff; border-color: transparent; }
.wp-pd-ans.is-on.is-match { background: #0B7A46; }
.wp-pd-ans.is-on.is-partial { background: #B45309; }
.wp-pd-ans.is-on.is-mismatch { background: #B3261E; }
.wp-pd-ans.is-on.is-unverifiable { background: #5E6B64; }
.wp-pd-foot--info { color: var(--wp-muted); font-size: 12px; }
.wp-pd-you { margin-left: auto; font-size: 11px; color: var(--wp-muted); }
</style>
