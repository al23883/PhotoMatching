<template>
  <!-- What has been issued for a shirt, at the top of the Documents step: every link to its certificate and report. -->
  <section class="wp-issued" aria-label="Issued documents">
    <div class="wp-issued-head">
      <q-icon name="verified" size="30px" />
      <div class="col">
        <div class="wp-issued-title">Issued as {{ report.reference }} · v.{{ report.issue }}</div>
        <div>{{ fmtDate(report.issuedUtc) }} by {{ report.signerName }}{{ report.signerRole ? `, ${report.signerRole}` : '' }}.
          Photos analysed: {{ report.issued.imagesAnalysed }} · photos shown (to license): {{ report.issued.imagesLicensed }}.</div>
        <div v-if="report.reviewNote">Review decision: {{ report.reviewNote }}</div>
      </div>
    </div>
    <div v-if="report.draftDiffersFromIssued" class="wp-issued-changed"><q-icon name="edit_note" size="20px" />
      <span>The draft below has changed since this was issued. These links still show v.{{ report.issue }} until you re-issue.</span></div>

    <div class="wp-issued-links">
      <div v-for="l in links" :key="l.key" class="wp-issued-link">
        <q-icon :name="l.icon" size="22px" class="wp-issued-icon" />
        <div class="wp-issued-text">
          <div class="wp-issued-label">{{ l.label }}</div>
          <a :href="l.url" target="_blank" rel="noopener">{{ l.url.replace(/^https?:\/\//, '') }}</a>
        </div>
        <div class="wp-issued-actions">
          <q-btn flat dense no-caps icon="content_copy" label="Copy Link" :aria-label="`Copy the link: ${l.label}`" @click="copy(l)" />
          <q-btn v-if="l.download" color="primary" unelevated dense no-caps class="q-px-sm" icon="picture_as_pdf" label="Download PDF" :aria-label="`Download the PDF: ${l.label}`" :loading="busy" @click="$emit(l.download)" />
        </div>
      </div>
    </div>
    <PreviousVersions v-if="report.history.length > 1" :report="report" />
  </section>
</template>

<script setup>
import { computed } from 'vue'
import { copyToClipboard, useQuasar } from 'quasar'
import PreviousVersions from './PreviousVersions.vue'
import { fmtDate } from '../../utils/lib.js'
import { certificateBlocked } from '../../utils/certificateDoc.js'

// report: the shirt's report from the API, with an issued version. busy: a PDF is being made.
const props = defineProps({ report: { type: Object, required: true }, busy: Boolean })
defineEmits(['downloadCertificate', 'downloadReport'])
const $q = useQuasar()

// The address in the QR code, so the links and the code always open the same page.
const page = computed(() => {
  const printed = props.report.issued.summary?.find((f) => f.label === 'Verify online')?.value
  return /^https?:\/\//i.test(printed || '') ? printed : `${window.location.origin}/verify/${encodeURIComponent(props.report.reference)}`
})
const links = computed(() => {
  const report = { key: 'report', icon: 'description', label: 'Authentication report', url: `${page.value}#report`, download: 'downloadReport' }
  if (certificateBlocked(props.report.issued)) return [report]
  return [
    { key: 'both', icon: 'qr_code_2', label: 'Certificate and report together (the page the QR code opens)', url: page.value },
    { key: 'certificate', icon: 'workspace_premium', label: 'Certificate of authenticity', url: `${page.value}#certificate`, download: 'downloadCertificate' },
    report,
  ]
})
async function copy(l) {
  try { await copyToClipboard(l.url); $q.notify({ type: 'positive', icon: 'content_copy', message: 'Link copied.' }) }
  catch { $q.notify({ type: 'negative', message: 'Couldn’t copy the link. Select it and copy it instead.' }) }
}
</script>

<style scoped>
.wp-issued { margin-bottom: 16px; padding: 18px 20px; border: 1px solid #A5D6A7; border-radius: 12px; background: #E8F5E9; color: #1B5E20; font-size: 14px; line-height: 1.5; }
.wp-issued-head { display: flex; align-items: flex-start; gap: 14px; }
.wp-issued-title { font-size: 17px; font-weight: 700; line-height: 1.3; overflow-wrap: anywhere; }
.wp-issued-changed { display: flex; align-items: flex-start; gap: 8px; margin-top: 12px; padding: 8px 12px; border-radius: 8px; background: #FFF3E0; color: #8A3C00; font-weight: 600; }
.wp-issued-links { margin-top: 14px; border-radius: 10px; background: #fff; }
.wp-issued-link { display: flex; align-items: center; flex-wrap: wrap; gap: 4px 12px; padding: 10px 14px; }
.wp-issued-link + .wp-issued-link { border-top: 1px solid #C8E6C9; }
.wp-issued-text { flex: 1 1 200px; min-width: 0; }
.wp-issued-label { font-weight: 600; }
.wp-issued-text a { color: #1B5E20; overflow-wrap: anywhere; }
.wp-issued-actions { display: flex; flex-wrap: wrap; gap: 8px; }
</style>
