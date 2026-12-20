<template>
  <!--
    The details of your shirt checked in one match photo, each as a card of the same size: the detail on your shirt
    beside the same spot in the photo, and a Match tick. Ticked = this detail matches: it counts as a match everywhere
    (the candidate, the photo rule, the grade and the report). The AI's matches start ticked; untick one that isn't
    right. A detail the AI read as not matching starts unticked; tick it if it does match.
  -->
  <div class="wp-pd">
    <div class="wp-pd-bar">
      <span class="wp-pd-title">Details</span>
      <span class="wp-pd-count"><b>{{ matchCount }}</b> of {{ details.length }} match</span>
      <q-space />
      <span class="wp-pd-legend"><q-icon name="check_box" size="14px" />Tick each detail that matches</span>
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

        <!-- Always a pair of images (details with no image of your shirt aren't listed). A detail the AI didn't place
             in the match photo shows the player's shirt there instead, so you can look for it yourself. -->
        <div class="wp-pd-pair" role="button" tabindex="0" @click.capture.stop="emit('open', d.featureId ?? null)" @keydown.enter="emit('open', d.featureId ?? null)">
          <div class="wp-pd-frame">
            <BoxOverlay :src="crop('shirt', d.ref.imageId, d.ref.box)" :boxes="d.ref.rings" />
            <span class="wp-pd-cap">Your shirt</span>
          </div>
          <div class="wp-pd-frame">
            <BoxOverlay :src="crop('source', comparison.image.id, d.match.box)" :boxes="d.match.rings" />
            <span class="wp-pd-cap">{{ d.match.located ? 'Match photo' : 'Match photo · look for it' }}</span>
          </div>
          <q-tooltip>Compare side by side</q-tooltip>
        </div>

        <div v-if="d.finding" class="wp-pd-foot">
          <q-checkbox dense size="sm" color="positive" :model-value="isMatch(d.finding)" :disable="busy === d.key"
                      label="Match" @update:model-value="(v) => setMatch(d, v)" />
          <q-spinner v-if="busy === d.key" size="14px" color="grey-6" />
          <span v-else-if="d.finding.examinerAnswer" class="wp-pd-you">your answer</span>
        </div>
        <div v-else class="wp-pd-foot wp-pd-foot--info">Pattern area, for reference</div>
      </div>
    </div>

  </div>
</template>

<script setup>
import { apiUrl } from '../stores/companyAddress.js'
import { computed, ref } from 'vue'
import BoxOverlay from './BoxOverlay.vue'
import { featureNo, areaLabel, splitWords } from '../utils/lib.js'
import { aiAnswer, isMatch, unproven, setAnswer, photoDetails, tallyOf } from '../utils/findingAnswer.js'

// comparison: one checked photo (with its findings). shirtLandmarks: your shirt's pattern areas, for the pattern cards.
const props = defineProps({ comparison: { type: Object, required: true }, shirtLandmarks: { type: Object, default: null } })
const emit = defineEmits(['open'])
const busy = ref(null)

const crop = (kind, id, box) => apiUrl(`/api/crop?kind=${kind}&id=${id}&box=${box.map(Math.round).join(',')}&mode=natural`)
const parse = (s) => (Array.isArray(s) ? s : String(s).split(',').map(Number))
// Every detail checked in the photo, whatever the AI read (the AI's matches start ticked, the rest unticked), in the
// AI's order so a card stays where it is when you tick or untick it. The same list the comparison and the counts use.
const details = computed(() => photoDetails(props.comparison))
const matchCount = computed(() => tallyOf([props.comparison]).match)

// A square-ish window around a feature box with some context, and the feature's ring inside it.
function around(b) {
  const size = Math.min(1000, Math.max(b[2], b[3]) + 90)
  const cx = b[0] + b[2] / 2, cy = b[1] + b[3] / 2
  const x = Math.min(Math.max(0, cx - size / 2), 1000 - size), y = Math.min(Math.max(0, cy - size / 2), 1000 - size)
  return [x, y, size, size]
}
const inside = (b, [rx, ry, rw, rh]) => [(b[0] - rx) / rw * 1000, (b[1] - ry) / rh * 1000, b[2] / rw * 1000, b[3] / rh * 1000]

const cards = computed(() => {
  const out = details.value.map((f) => {
    // Match or No match, never neither.
    const match = isMatch(f)
    const tone = match ? 'match' : 'nomatch'
    const ring = (b, w) => [{ key: f.shirtFeatureId, label: featureNo(f.shirtFeatureId), tone: match ? 'match' : 'mismatch', shape: 'circle', box: inside(b, w) }]
    // Your shirt: the detail where it was recorded. The match photo: the detail where the AI found it, else the
    // player's shirt (or the whole photo) to look at.
    const rb = parse(f.refBox)
    const mb = f.matchBox ? parse(f.matchBox) : null
    const rw = rb && around(rb), mw = mb && around(mb)
    const shirt = props.comparison.sighting?.shirtBox ? parse(props.comparison.sighting.shirtBox) : [0, 0, 1000, 1000]
    return {
      key: `f-${f.shirtFeatureId}`, finding: f, featureId: f.shirtFeatureId, no: featureNo(f.shirtFeatureId),
      title: areaLabel(f.area) || splitWords(f.category), tone, pill: match ? 'Match' : 'No match',
      tip: [f.featureDescription, f.observation, unproven(f) && 'Not seen clearly, so it isn’t held against the shirt'].filter(Boolean).join(' · '), note: f.observation,
      ref: { imageId: f.refImageId, box: rw, rings: ring(rb, rw) },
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

// Tick: it matches (the AI's match stands, or your Match replaces the AI's "doesn't match").
// Untick: an AI match is taken out (it no longer counts either way); your own Match goes back to the AI's reading.
async function setMatch(d, on) {
  const f = d.finding
  const ai = aiAnswer(f)
  busy.value = d.key
  try {
    await setAnswer(props.comparison, f, on ? 'Match' : ai === 'NoMatch' ? 'NoMatch' : null)
  } catch { /* the error is already shown */ } finally { busy.value = null }
}
</script>

<style scoped>
.wp-pd { min-width: 0; }
.wp-pd-bar { display: flex; align-items: center; gap: 10px; margin-bottom: 8px; }
.wp-pd-title { font-size: 11px; font-weight: 700; letter-spacing: .14em; text-transform: uppercase; color: var(--wp-muted); }
.wp-pd-count { font-size: 12.5px; color: var(--wp-muted); }
.wp-pd-count b { color: var(--wp-text); }
.wp-pd-legend { display: inline-flex; align-items: center; gap: 4px; font-size: 12px; color: var(--wp-muted); }
.wp-pd-empty { display: flex; align-items: center; gap: 8px; padding: 18px; border: 1px dashed var(--wp-line); border-radius: 10px; color: var(--wp-muted); font-size: 13px; }

/* Equal cards in an even grid: no inner scrolling, every close-up the same size. */
.wp-pd-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(220px, 1fr)); gap: 10px; }
.wp-pd-card { display: flex; flex-direction: column; gap: 8px; padding: 8px; border-radius: 10px; border: 1px solid var(--wp-line);
  background: var(--wp-surface); transition: opacity .15s, border-color .15s; }
.wp-pd-card.is-match { border-top: 3px solid #0B7A46; }
.wp-pd-card.is-nomatch { border-top: 3px solid #B3261E; }
.wp-pd-card.is-pattern { border-top: 3px solid var(--wp-line); }
.wp-pd-card.is-off { opacity: .6; border-top: 3px solid var(--wp-line); }
.wp-pd-card.is-off .wp-pd-pair { filter: grayscale(1); }
.wp-pd-head { display: flex; align-items: center; gap: 6px; min-width: 0; height: 22px; }
.wp-pd-no { flex: none; font-family: 'JetBrains Mono', monospace; font-size: 11px; font-weight: 700; padding: 1px 6px; border-radius: 6px;
  background: var(--wp-surface-2); color: var(--wp-muted); }
.wp-pd-name { flex: 1; min-width: 0; font-size: 13px; font-weight: 600; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.wp-pd-pill { flex: none; font-size: 10.5px; font-weight: 700; padding: 1px 7px; border-radius: 999px; background: var(--wp-chip-neutral); color: #fff; }
.is-match .wp-pd-pill { background: #DCFCE7; color: #166534; }
.is-nomatch .wp-pd-pill { background: #FEE2E2; color: #991B1B; }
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
.wp-pd-foot--info { color: var(--wp-muted); font-size: 12px; }
.wp-pd-you { margin-left: auto; font-size: 11px; color: var(--wp-muted); }
</style>
