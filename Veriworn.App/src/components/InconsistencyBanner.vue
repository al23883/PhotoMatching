<template>
  <!--
    Shown on the results when the grade says the shirt doesn't fit (grade 2 or 3), or when photos the AI reads as
    contradicting the shirt are waiting for a decision. Says why, photo by photo, and how to override it: the
    examiner's decision on the Grading step always wins.
  -->
  <div v-if="show" class="wp-inc no-print">
    <q-icon name="report_problem" size="26px" class="wp-inc-icon" />
    <div class="wp-inc-body">
      <div class="wp-inc-title">{{ title }}</div>
      <div v-for="(m, i) in messages" :key="'m' + i" class="wp-inc-line">{{ m }}</div>
      <div v-for="g in games" :key="g.game" class="wp-inc-game">
        <div class="wp-inc-game-name">{{ g.game }}: {{ g.photos.length }} photo{{ g.photos.length === 1 ? '' : 's' }} don't fit</div>
        <ul>
          <li v-for="p in g.photos" :key="p.id">
            <span class="wp-inc-photo">{{ fileName(p) }}</span> — {{ p.reasons.join('; ') }}
          </li>
        </ul>
      </div>
      <div class="wp-inc-how">
        If the AI is wrong (for example it counted the shirt's own mud mark as a new one), confirm those photos on the
        Grading step: your decision overrides the AI. If they really aren't this shirt, mark them Not a match.
      </div>
    </div>
    <q-btn v-if="shirtId" unelevated no-caps color="warning" text-color="white" icon="fact_check" label="Review on the Grading step"
           :to="companyPath(`/shirts/${shirtId}/setup/grading`)" class="wp-inc-btn" />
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
const lowGrade = computed(() => ['2', '3'].includes(String(result.value?.grade ?? '')))
// The grade's own reason (Grade 2: ... / Grade 3: ...) and any photos waiting on the examiner because they contradict.
const messages = computed(() => {
  const r = result.value
  if (!r) return []
  const step = lowGrade.value ? (r.steps || []).filter((s) => /^Grade [23]:/.test(s)) : []
  const waiting = (r.reviewReasons || []).filter((s) => /contradicting/i.test(s))
  return [...step, ...waiting]
})
// Each game's photos that don't fit, with the reasons.
const games = computed(() => {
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
const title = computed(() => lowGrade.value
  ? `Inconsistency found: graded ${result.value.grade}, ${result.value.gradeName}`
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
.wp-inc-game { margin-top: 8px; font-size: 13.5px; }
.wp-inc-game-name { font-weight: 700; }
.wp-inc-game ul { margin: 4px 0 0; padding-left: 18px; }
.wp-inc-game li { margin: 2px 0; }
.wp-inc-photo { font-family: ui-monospace, monospace; font-size: 12px; }
.wp-inc-how { margin-top: 10px; font-size: 13px; color: var(--wp-warn-text); }
.wp-inc-btn { flex: none; align-self: center; }
@media (max-width: 700px) { .wp-inc { flex-wrap: wrap; } .wp-inc-btn { width: 100%; } }
</style>
