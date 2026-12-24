<template>
  <!-- A search still being analysed, game by game: a spinner while its photos are checked, a green tick once they all are. -->
  <div>
    <div v-if="!run" class="text-grey-6"><q-spinner-dots color="primary" /> Loading the analysis…</div>
    <template v-else>
      <div class="wp-ga-status" role="status">{{ statusLine }}</div>
      <div v-for="g in games" :key="g.game" class="wp-ga-game" :class="{ 'is-done': g.done }">
        <q-icon v-if="g.done" name="check_circle" size="22px" color="positive" />
        <q-spinner v-else size="20px" color="primary" />
        <div class="wp-ga-name">{{ g.game }}</div>
        <div class="wp-ga-count">{{ g.done ? 'Finished' : `${g.checked} of ${g.total} photo${g.total === 1 ? '' : 's'} checked` }}</div>
      </div>
    </template>
  </div>
</template>

<script setup>
import { ref, computed, onMounted, onBeforeUnmount } from 'vue'
import { api } from '../services/api.js'
import { UNKNOWN_GAME } from '../utils/reportDoc.js'

const props = defineProps({ runId: { type: Number, required: true } })
const emit = defineEmits(['finished'])

const run = ref(null)
// While photos are still being scanned more can turn up for any game, so none is finished until the scan is.
const scanned = computed(() => ['Comparing', 'Reporting', 'Completed'].includes(run.value?.status))
const allChecked = computed(() => ['Reporting', 'Completed'].includes(run.value?.status))
const games = computed(() => {
  const by = new Map()
  for (const c of run.value?.candidates || []) {
    const game = c.image?.event || UNKNOWN_GAME
    if (!by.has(game)) by.set(game, { game, total: 0, checked: 0 })
    const g = by.get(game)
    g.total++
    if (c.compared || c.ruledOut) g.checked++
  }
  return [...by.values()].map((g) => ({ ...g, done: allChecked.value || (scanned.value && g.checked === g.total) }))
    .sort((a, b) => a.game.localeCompare(b.game, undefined, { numeric: true }))
})
const statusLine = computed(() => {
  if (allChecked.value) return 'Every game is done. Finishing off the results…'
  if (!scanned.value) return 'Looking through the match photos for your shirt…'
  return `${games.value.filter((g) => g.done).length} of ${games.value.length} game${games.value.length === 1 ? '' : 's'} finished`
})

let timer = null
let gone = false
async function load() {
  try { run.value = await api.get(`/api/runs/${props.runId}`) } catch { /* the next try may work */ }
  if (gone) return
  if (['Completed', 'Failed'].includes(run.value?.status)) emit('finished')
  else timer = setTimeout(load, 4000)
}
onMounted(load)
onBeforeUnmount(() => { gone = true; clearTimeout(timer) })
</script>

<style scoped>
.wp-ga-status { font-size: 13px; color: var(--wp-muted); margin-bottom: 8px; }
.wp-ga-game { display: flex; align-items: center; gap: 10px; padding: 10px 12px; border: 1px solid var(--wp-line); border-radius: 10px; }
.wp-ga-game + .wp-ga-game { margin-top: 6px; }
.wp-ga-game.is-done { border-color: #0B7A46; background: #F4FBF7; }
.wp-ga-name { flex: 1; min-width: 0; font-weight: 600; overflow-wrap: anywhere; }
.wp-ga-count { font-size: 12.5px; color: var(--wp-muted); white-space: nowrap; }
.is-done .wp-ga-count { color: #0B7A46; font-weight: 700; }
</style>
