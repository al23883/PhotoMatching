<template>
  <!--
    The last step of setup: the documents. First the authentication report (draft, sign off and issue, PDF), then the
    certificate of authenticity made from the report shown above it: the issued one, or the draft (which can't be
    downloaded). Issuing or re-issuing the report does both.
  -->
  <div class="wp-docs">
    <IssuedDocuments v-if="report?.issued" :report="report" :busy="busy" @download-certificate="download" @download-report="reportPage.downloadIssued()" />

    <!-- 1. Authentication report -->
    <q-card class="wp-ob-card q-mb-md">
      <q-card-section>
        <div class="wp-docs-head">
          <span class="wp-docs-num">1</span>
          <div class="col">
            <div class="wp-docs-title">Authentication report</div>
            <div class="wp-docs-sub">Filled from the grade and its evidence. A named person signs it off; issuing freezes it under its reference.</div>
          </div>
        </div>
        <ShirtReportPage ref="reportPage" :id="shirtId" embedded @loaded="onReport" @shown="(s) => (showing = s)" @issued="justIssued = true" />
      </q-card-section>
    </q-card>

    <!-- 2. Certificate of authenticity -->
    <q-card class="wp-ob-card">
      <q-card-section>
        <div class="wp-docs-head">
          <span class="wp-docs-num">2</span>
          <div class="col wp-docs-text">
            <div class="wp-docs-title">Certificate of authenticity</div>
            <div class="wp-docs-sub">{{ certSub }}</div>
          </div>
          <q-badge v-if="cert" class="wp-docs-tag" :color="isDraft ? 'orange-9' : 'positive'">{{ isDraft ? 'Draft' : `${cert.reference} · v.${cert.version}` }}</q-badge>
          <q-btn v-if="cert" color="primary" unelevated no-caps icon="picture_as_pdf" label="Download Certificate" :loading="busy" :disable="isDraft" @click="download">
            <q-tooltip v-if="isDraft">Issue the report first. That issues this certificate too.</q-tooltip>
          </q-btn>
        </div>

        <div v-if="!report" class="wp-docs-empty"><q-spinner size="20px" />Loading…</div>
        <div v-else-if="blocked" class="wp-docs-empty"><q-icon :name="blocked.icon" size="22px" />{{ blocked.text }}</div>
        <CertificatePreview v-else :branding="branding" :data="cert" />
      </q-card-section>
    </q-card>

    <IssuedDialog v-if="report?.issued" v-model="justIssued" :report="report" :certificate="issuedCert" :branding="branding" :busy="busy"
      @download-certificate="download" @download-report="reportPage.downloadIssued()" />

    <!-- The A4 landscape certificate used to make the PDF, under an overlay while it is captured -->
    <div v-if="busy" class="wp-pdf-overlay"><q-spinner-dots size="48px" color="primary" />Making the certificate…</div>
    <div v-if="busy" class="wp-pdf-stage" aria-hidden="true">
      <GradedCertificate ref="paperCert" :branding="branding" :data="issuedCert" />
    </div>
  </div>
</template>

<script setup>
import { apiUrl } from '../../stores/companyAddress.js'
import { ref, computed, nextTick } from 'vue'
import { useQuasar } from 'quasar'
import { loadPdf, pdfFailed } from '../../utils/loadPdf.js'
import ShirtReportPage from '../../pages/ShirtReportPage.vue'
import GradedCertificate from '../GradedCertificate.vue'
import CertificatePreview from '../CertificatePreview.vue'
import IssuedDialog from './IssuedDialog.vue'
import IssuedDocuments from './IssuedDocuments.vue'
import { certificateDownloaded } from '../../services/activity.js'
import { brandFromCompany, loadCompany } from '../../utils/branding.js'
import { certificateBlocked, certificateFromReport } from '../../utils/certificateDoc.js'

const props = defineProps({ shirtId: { type: Number, required: true } })
const emit = defineEmits(['changed'])
const $q = useQuasar()

const report = ref(null)
const branding = ref(null)
const showing = ref('draft') // which report is on screen: 'issued' or 'draft'
async function onReport(r) {
  report.value = r
  emit('changed', r)
  if (!branding.value) {
    try { branding.value = await brandFromCompany(await loadCompany()) } catch { branding.value = await brandFromCompany(null) }
  }
}

// The certificate goes with the report on screen, so the two always say the same.
const isDraft = computed(() => !(showing.value === 'issued' && report.value?.issued))
const shown = computed(() => (isDraft.value ? report.value?.draft : report.value.issued))
const blocked = computed(() => certificateBlocked(shown.value))
const certSub = computed(() => {
  if (!report.value || blocked.value || !isDraft.value) return 'Front and back, made from the report above: the same reference, version, grade, game and signatories.'
  return report.value.issued
    ? `This goes with the draft above. Re-issue to update both. Until then, v.${report.value.issue} is the one customers see.`
    : 'This goes with the draft above. Signing off and issuing the report issues both together.'
})
const certOf = (doc, version) => {
  const r = report.value
  if (certificateBlocked(doc)) return null
  return certificateFromReport(doc, {
    title: r.shirtTitle, reference: r.reference, version, issuedOn: r.issuedUtc,
    signerName: r.signerName, signerRole: r.signerRole, template: branding.value?.report,
    signatureUrl: r.hasSignature ? apiUrl(`/api/shirts/${props.shirtId}/report/signature?v=${r.issue}`) : '',
  })
}
const cert = computed(() => certOf(shown.value, isDraft.value ? 0 : report.value?.issue))
// The one that can be downloaded, whichever is on screen.
const issuedCert = computed(() => (report.value?.issued ? certOf(report.value.issued, report.value.issue) : null))
const reportPage = ref(null)
const justIssued = ref(false)

const busy = ref(false)
const paperCert = ref(null)
async function download() {
  if (!issuedCert.value) return
  busy.value = true
  try {
    const { imagesReady, certificatePagesPdf, fileName } = await loadPdf()
    await nextTick()
    await imagesReady(document.querySelector('.wp-docs .wp-pdf-stage'))
    const pdf = await certificatePagesPdf(paperCert.value.pages(), branding.value?.certificate?.paperColor)
    pdf.save(`${fileName(report.value.shirtTitle)} - Certificate Of Authenticity ${issuedCert.value.reference} v${issuedCert.value.version}.pdf`)
    certificateDownloaded(props.shirtId)
    $q.notify({ type: 'positive', icon: 'download_done', message: 'Downloaded the certificate as a PDF.' })
  } catch (e) {
    pdfFailed(e, "Couldn't make the certificate")
  } finally { busy.value = false }
}
</script>

<style scoped>
.wp-docs-head { display: flex; flex-wrap: wrap; align-items: center; gap: 16px; margin-bottom: 20px; }
.wp-docs-num { flex: none; width: 42px; height: 42px; border-radius: 50%; display: grid; place-items: center; font-weight: 700; font-size: 18px;
  border: 2px solid var(--q-primary); color: var(--q-primary); }
.wp-docs-text { min-width: 200px; }
.wp-docs-title { font-family: var(--wp-display); font-size: 20px; font-weight: 700; line-height: 1.2; }
.wp-docs-sub { margin-top: 2px; font-size: 14px; line-height: 1.45; color: var(--wp-muted); }
.wp-docs-tag { flex: none; padding: 5px 10px; font-size: 12.5px; }
.wp-docs-empty { display: flex; align-items: center; gap: 10px; padding: 24px; border: 1.5px dashed var(--wp-line-strong); border-radius: 12px; background: var(--wp-surface-2);
  color: var(--wp-muted); font-size: 14px; }
.wp-pdf-stage { position: absolute; left: 0; top: 0; width: 1200px; pointer-events: none; z-index: 0; }
.wp-pdf-overlay { position: fixed; inset: 0; z-index: 7000; background: var(--wp-bg, #F4F7F5); display: flex; flex-direction: column;
  align-items: center; justify-content: center; gap: 14px; font-weight: 600; color: var(--q-primary); }
</style>
