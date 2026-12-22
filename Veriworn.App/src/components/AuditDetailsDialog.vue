<template>
  <!-- One audit log entry in full, with the request behind it for developers. entry: the row to show, or null when closed. -->
  <q-dialog :model-value="!!entry" @update:model-value="(v) => { if (!v) $emit('close') }">
    <q-card v-if="entry" class="wp-form-card" style="width: 760px; max-width: 96vw">
      <div class="wp-form-head">
        <div class="wp-form-title">{{ entry.action }}</div>
        <q-btn flat round dense icon="close" class="wp-form-close" aria-label="Close" v-close-popup />
      </div>
      <q-card-section class="wp-form-body">
        <dl class="wp-audit-facts">
          <template v-for="f in facts" :key="f.label"><dt>{{ f.label }}</dt><dd>{{ f.value }}</dd></template>
        </dl>
        <div class="row items-center q-mt-md q-mb-xs">
          <div class="text-weight-bold">Developer Information</div>
          <q-space />
          <q-btn v-if="developer" flat dense no-caps size="sm" color="primary" icon="content_copy" label="Copy" @click="copy" />
        </div>
        <q-skeleton v-if="loading" type="rect" height="160px" />
        <div v-else-if="failed" class="text-negative">The developer information couldn’t be loaded.</div>
        <pre v-else class="wp-audit-json">{{ developer || 'Nothing was recorded.' }}</pre>
      </q-card-section>
    </q-card>
  </q-dialog>
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import { copyToClipboard, useQuasar } from 'quasar'
import { api } from '../services/api.js'
import { fmtDateSeconds } from '../utils/lib.js'
import { auditArea } from '../constants/auditAreas.js'

const props = defineProps({ entry: { type: Object, default: null } })
defineEmits(['close'])
const $q = useQuasar()
const developer = ref('')
const loading = ref(false)
const failed = ref(false)

const facts = computed(() => {
  const e = props.entry
  return [
    { label: 'Result', value: e.succeeded ? 'Succeeded' : 'Failed' },
    { label: 'Date & Time', value: fmtDateSeconds(e.createdUtc) },
    e.count > 1 && { label: 'Repeated', value: `${e.count} times, last at ${fmtDateSeconds(e.lastUtc)}` },
    { label: 'Company', value: e.companyName || '—' },
    { label: 'User', value: [e.userName, e.userEmail].filter(Boolean).join(' · ') || '—' },
    e.ipAddress && { label: 'IP Address', value: e.ipAddress },
    { label: 'Area', value: auditArea(e.area).label },
    e.subject && { label: 'Item', value: e.subject },
    e.shirtId && { label: 'Shirt ID', value: e.shirtId },
    e.outcome && { label: 'Detail', value: e.outcome },
  ].filter(Boolean)
})

const pretty = (json) => { try { return JSON.stringify(JSON.parse(json), null, 2) } catch { return json } }
watch(() => props.entry?.id, async (id) => {
  developer.value = ''
  failed.value = false
  if (!id) return
  loading.value = true
  try {
    const d = await api.get(`/api/admin/audit-log/${id}`)
    if (props.entry?.id === id) developer.value = d.developerInformation ? pretty(d.developerInformation) : ''
  } catch { failed.value = true } finally { loading.value = false }
}, { immediate: true })

async function copy() {
  try { await copyToClipboard(developer.value); $q.notify({ type: 'positive', message: 'Copied' }) } catch { $q.notify({ type: 'negative', message: 'Couldn’t copy that.' }) }
}
</script>

<style scoped>
.wp-audit-facts { display: grid; grid-template-columns: 120px minmax(0, 1fr); gap: 8px 16px; margin: 0; font-size: 14px; }
.wp-audit-facts dt { color: var(--wp-muted); }
.wp-audit-facts dd { margin: 0; overflow-wrap: anywhere; }
.wp-audit-json {
  max-height: 360px; overflow: auto; margin: 0; padding: 12px 14px; border-radius: 8px; background: var(--wp-surface-2);
  font-family: 'JetBrains Mono', monospace; font-size: 12px; white-space: pre-wrap; overflow-wrap: anywhere;
}
</style>
