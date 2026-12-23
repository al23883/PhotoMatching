<template>
  <!-- The versions of a shirt's report that have since been replaced, each with its certificate and report as PDFs. -->
  <q-expansion-item class="wp-prev" icon="history" :label="`Previous versions (${versions.length})`" caption="Download a certificate or report as it was issued before">
    <div class="wp-prev-note">Their QR codes open the latest version, v.{{ report.issue }}, with the history below it.</div>
    <div v-for="h in versions" :key="h.issue" class="wp-prev-row">
      <div class="wp-prev-text">
        <div class="wp-prev-label">v.{{ h.issue }} · {{ h.headline }}</div>
        <div>{{ fmtDate(h.issuedUtc) }} by {{ h.signerName }}{{ h.signerRole ? `, ${h.signerRole}` : '' }}</div>
      </div>
      <div class="wp-prev-actions">
        <q-btn v-if="h.kind !== 'QuickOpinion'" color="primary" unelevated dense no-caps class="q-px-sm" icon="workspace_premium" label="Certificate PDF" :aria-label="`Download the v.${h.issue} certificate`"
          :disable="!!making" @click="download(h.issue, 'certificate')" />
        <q-btn color="primary" unelevated dense no-caps class="q-px-sm" icon="description" label="Report PDF" :aria-label="`Download the v.${h.issue} report`" :disable="!!making" @click="download(h.issue, 'report')" />
      </div>
    </div>
  </q-expansion-item>

  <VersionPdf ref="pdf" />
</template>

<script setup>
import { ref, computed } from 'vue'
import { useQuasar } from 'quasar'
import VersionPdf from '../VersionPdf.vue'
import { api } from '../../services/api.js'
import { certificateDownloaded, reportDownloaded } from '../../services/activity.js'
import { apiUrl } from '../../stores/companyAddress.js'
import { fmtDate } from '../../utils/lib.js'

// report: the shirt's report from the API, with its history (newest first).
const props = defineProps({ report: { type: Object, required: true } })
const $q = useQuasar()
const versions = computed(() => props.report.history.filter((h) => h.issue !== props.report.issue))

const pdf = ref(null)
const making = ref(false)
async function download(issue, kind) {
  if (making.value) return
  making.value = true
  try {
    const path = `/api/shirts/${props.report.shirtId}/report/versions/${issue}`
    const v = await api.get(path)
    if (await pdf.value.download({ v, kind, base: apiUrl(path), logoUrl: apiUrl('/api/settings/logo'), title: props.report.shirtTitle }))
      (kind === 'certificate' ? certificateDownloaded : reportDownloaded)(props.report.shirtId)
  } catch (e) {
    $q.notify({ type: 'negative', message: e.message })
  } finally { making.value = false }
}
</script>

<style scoped>
.wp-prev { margin-top: 10px; border-radius: 10px; background: #fff; overflow: hidden; }
.wp-prev-note { padding: 8px 14px; border-top: 1px solid #C8E6C9; font-size: 13px; }
.wp-prev-row { display: flex; align-items: center; flex-wrap: wrap; gap: 4px 12px; padding: 10px 14px; border-top: 1px solid #C8E6C9; }
.wp-prev-text { flex: 1 1 200px; min-width: 0; }
.wp-prev-label { font-weight: 600; }
.wp-prev-actions { display: flex; flex-wrap: wrap; gap: 8px; }
</style>
