<template>
  <!-- Where the hologram goes on the shirt: required before the report and certificate can be issued. Saves as it is typed. -->
  <div class="wp-holo" :class="{ 'is-missing': !filled }">
    <q-icon name="verified" size="22px" :color="filled ? 'primary' : 'orange-9'" class="q-mt-xs" />
    <div class="col" style="min-width: 0">
      <div class="text-weight-bold">Where the hologram goes on the shirt <span class="text-negative">*</span></div>
      <div class="text-caption text-grey-7 q-mb-sm">Printed on the report beside its reference. Needed before {{ documents }} can be issued.</div>
      <q-input v-model="text" outlined maxlength="100" placeholder="e.g. inside wash label" aria-label="Where the hologram goes on the shirt" aria-required="true"
        :loading="saving" :error="!!error || !filled" :error-message="error || 'Required: say where the hologram goes'"
        @update:model-value="queue" @blur="save" @keyup.enter="save" />
    </div>
  </div>
</template>

<script setup>
import { ref, computed, watch, onBeforeUnmount } from 'vue'
import { api } from '../services/api.js'

// location: as saved. Emits saved with the updated report.
const props = defineProps({ shirtId: { type: [String, Number], required: true }, location: { type: String, default: '' }, documents: { type: String, default: 'the report' } })
const emit = defineEmits(['saved'])

const text = ref(props.location || '')
const stored = ref(text.value) // what the server has
const error = ref('')
const saving = ref(false)
const filled = computed(() => !!text.value?.trim())
const dirty = () => (text.value || '').trim() !== stored.value.trim()

// Changed elsewhere: shown here too, unless something newer is being typed.
watch(() => props.location, (v) => {
  const typing = dirty()
  stored.value = v || ''
  if (!typing) text.value = stored.value
})

let timer = null
let inFlight = null
function queue() { error.value = ''; clearTimeout(timer); timer = setTimeout(save, 600) }

/** Saves what has been typed, waiting for any save already on its way. False when it couldn't be saved. */
async function save() {
  clearTimeout(timer)
  while (inFlight) await inFlight
  if (!dirty()) return !error.value
  const sent = (text.value || '').trim()
  inFlight = (async () => {
    saving.value = true
    try {
      const report = await api.put(`/api/shirts/${props.shirtId}/report/hologram`, { location: sent })
      stored.value = sent
      error.value = ''
      emit('saved', report)
      return true
    } catch (e) {
      error.value = `Not saved: ${e.message}`
      return false
    } finally { saving.value = false; inFlight = null }
  })()
  return inFlight
}
onBeforeUnmount(save)
defineExpose({ save })
</script>

<style scoped>
.wp-holo { display: flex; align-items: flex-start; gap: 12px; padding: 12px 16px; border: 1px solid var(--wp-line); border-radius: 12px; background: var(--wp-surface); }
.wp-holo.is-missing { border-color: #E65100; }
</style>
