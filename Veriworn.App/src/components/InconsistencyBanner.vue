<template>
  <!--
    Shown on the results when the shirt (or its signature) failed, so it has no grade, or when photos the AI reads as
    contradicting the shirt are waiting for a decision. Says why, photo by photo, and how to override it: the
    examiner's decision on the Grading step always wins. A fail that comes from the questionnaire's answers points there.
  -->
  <div v-if="show" class="wp-inc no-print">
    <q-icon name="report_problem" size="26px" class="wp-inc-icon" />
    <div class="wp-inc-body">
      <div class="wp-inc-title">{{ title }}</div>
      <div v-for="(m, i) in messages" :key="'m' + i" class="wp-inc-line">{{ m }}</div>
      <ul v-if="details.length" class="wp-inc-details">
        <li v-for="d in details" :key="d">{{ d }}</li>
      </ul>
      <div v-for="g in games" :key="g.game" class="wp-inc-game">
        <div class="wp-inc-game-name">{{ g.game }}: {{ g.photos.length }} photo{{ g.photos.length === 1 ? '' : 's' }} don't fit</div>
        <ul>
          <li v-for="p in g.photos" :key="p.id">
            <span class="wp-inc-photo">{{ fileName(p) }}</span> — {{ p.reasons.join('; ') }}
          </li>
        </ul>
      </div>
      <div v-if="fromAnswers" class="wp-inc-how">
        This comes from the answers in the questionnaire, on the Shirt Details step. If one of them is wrong, change it there.
      </div>
      <div v-else class="wp-inc-how">
        If the AI is wrong (for example it counted the shirt's own mud mark as a new one), confirm those photos on the
        Grading step: your decision overrides the AI. If they really aren't this shirt, mark them Not a match.
      </div>
    </div>
    <q-btn v-if="shirtId" unelevated no-caps color="warning" text-color="white" icon="fact_check" :label="fromAnswers ? 'Review the answers' : 'Review on the Grading step'"
           :to="companyPath(`/shirts/${shirtId}/setup/${fromAnswers ? 'details' : 'grading'}`)" class="wp-inc-btn" />
  </div>
</template>

<script setup>
import { companyPath } from '../stores/companyAddress.js'
import { ref, computed, watch, onBeforeUnmount } from 'vue'
import { api } from '../services/api.js'
import { onDataChanged } from '../stores/dataChanged.js'
import { photoInconsistencies, otherShirtPhotos } from '../utils/closestMatch.js'
import { UNKNOWN_GAME } from '../utils/reportDoc.js'

// shirtId: the shirt graded. comparisons: the results' checked photos (the run page already has them).
const props = defineProps({ shirtId: { type: Number, default: null }, comparisons: { type: Array, default: () => [] } })

const grading = ref(null)
async function load() {
  if (!props.shirtId) return
  try { grading.value = await api.get(`/api/shirts/${props.shirtId}/grading`) } catch { grading.value = null }
}
watch(() => props.shirtId, load, { immediate: true })
const stop = onDataChanged(load)
onBeforeUnmount(stop)

const result = computed(() => grading.value?.result || null)
const washed = computed(() => grading.value?.answers?.washed ?? null)
const failed = computed(() => result.value?.passed === false)
const signatureOnly = computed(() => grading.value?.answers?.service === 'SignatureOnly')
// Why it failed, in the server's words ("Failed: ..."; a signature-only check has one step).
const failSteps = computed(() => failed.value
  ? (result.value.steps || []).filter((s) => signatureOnly.value || s.startsWith('Failed:')) : [])
// Failed on the questionnaire's answers (not genuine, a detail that doesn't fit, the signature), not on the photos.
const fromAnswers = computed(() => failed.value && !failSteps.value.some((s) => s.includes('match photos')))
// The details that don't fit, as recorded: the pre-checks answered No, and the inconsistencies typed in.
const details = computed(() => fromAnswers.value && !signatureOnly.value
  ? [...(result.value.reviewReasons || []).filter((s) => s.startsWith('Pre-check answered No')), ...(grading.value.answers?.inconsistencies || [])] : [])
// The reason it failed and any photos waiting on the examiner because they contradict.
const messages = computed(() => {
  const r = result.value
  if (!r) return []
  const waiting = (r.reviewReasons || []).filter((s) => /contradicting/i.test(s))
  return [...failSteps.value, ...waiting]
})
// Each game's photos that don't fit, with the reasons.
const games = computed(() => {
  if (fromAnswers.value) return []
  const by = new Map()
  const inGame = Map.groupBy(props.comparisons, (c) => c.image?.event || UNKNOWN_GAME)
  const otherShirt = new Set([...inGame.values()].flatMap((photos) => [...otherShirtPhotos(photos, true)]))
  for (const c of props.comparisons) {
    if (otherShirt.has(c.id)) continue // another shirt the player wore: it doesn't count against this one
    const reasons = photoInconsistencies(c, washed.value)
    if (!reasons.length) continue
    const g = c.image?.event || UNKNOWN_GAME
    if (!by.has(g)) by.set(g, [])
    by.get(g).push({ id: c.id, image: c.image, reasons })
  }
  return [...by].map(([game, photos]) => ({ game, photos }))
})
const show = computed(() => messages.value.length > 0)
const title = computed(() => failed.value
  ? (signatureOnly.value ? 'The signature failed: no grade' : 'This shirt failed: no grade')
  : 'Some photos contradict the shirt')
const fileName = (p) => (p.image?.externalKey || p.image?.fileName || `Photo ${p.id}`).split(/[\\/]/).pop()
</script>

<style scoped>
.wp-inc { display: flex; align-items: flex-start; gap: 14px; padding: 14px 18px; margin: 0 0 16px; border-radius: 12px;
  background: var(--wp-warn-bg); border: 1px solid var(--wp-warn-line); border-left: 5px solid var(--wp-warn); color: var(--wp-warn-text); }
.wp-inc-icon { color: var(--wp-warn); flex: none; margin-top: 2px; }
.wp-inc-body { flex: 1; min-width: 0; }
.wp-inc-title { font-weight: 700; font-size: 16px; margin-bottom: 4px; color: var(--wp-warn-text); }
.wp-inc-line { font-size: 14px; margin-top: 2px; }
.wp-inc-details { margin: 4px 0 0; padding-left: 18px; font-size: 13.5px; }
.wp-inc-game { margin-top: 8px; font-size: 13.5px; }
.wp-inc-game-name { font-weight: 700; }
.wp-inc-game ul { margin: 4px 0 0; padding-left: 18px; }
.wp-inc-game li { margin: 2px 0; }
.wp-inc-photo { font-family: ui-monospace, monospace; font-size: 12px; }
.wp-inc-how { margin-top: 10px; font-size: 13px; color: var(--wp-warn-text); }
.wp-inc-btn { flex: none; align-self: center; }
@media (max-width: 700px) { .wp-inc { flex-wrap: wrap; } .wp-inc-btn { width: 100%; } }
</style>
