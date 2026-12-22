<template>
  <!--
    The last step of setup: the documents. First the authentication report (draft, sign off and issue, PDF), then the
    certificate of authenticity made from the issued report: same reference, grade, game and signature.
  -->
  <div class="wp-docs">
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
        <ShirtReportPage :id="shirtId" embedded @loaded="onReport" />
      </q-card-section>
    </q-card>

    <!-- 2. Certificate of authenticity -->
    <q-card class="wp-ob-card">
      <q-card-section>
        <div class="wp-docs-head">
          <span class="wp-docs-num">2</span>
          <div class="col">
            <div class="wp-docs-title">Certificate of authenticity</div>
            <div class="wp-docs-sub">Front and back, made from the issued report: the same reference, grade, game and signatories.</div>
          </div>
          <q-btn v-if="cert" color="primary" unelevated no-caps icon="picture_as_pdf" label="Download Certificate" :loading="busy" @click="download" />
        </div>

        <div v-if="!report" class="wp-docs-empty"><q-spinner size="20px" />Loading…</div>
        <div v-else-if="blocked" class="wp-docs-empty"><q-icon :name="blocked.icon" size="22px" />{{ blocked.text }}</div>
        <div v-else class="wp-docs-cert"><GradedCertificate :branding="branding" :data="cert" /></div>
      </q-card-section>
    </q-card>

    <!-- The A4 landscape certificate used to make the PDF, under an overlay while it is captured -->
    <div v-if="busy" class="wp-pdf-overlay"><q-spinner-dots size="48px" color="primary" />Making the certificate…</div>
    <div v-if="busy" class="wp-pdf-stage" aria-hidden="true">
      <GradedCertificate ref="paperCert" :branding="branding" :data="cert" />
    </div>
  </div>
</template>

<script setup>
import { apiUrl } from '../../stores/companyAddress.js'
import { ref, computed, nextTick } from 'vue'
import { useQuasar } from 'quasar'
import ShirtReportPage from '../../pages/ShirtReportPage.vue'
import GradedCertificate from '../GradedCertificate.vue'
import { certificateDownloaded } from '../../services/activity.js'
import { brandFromCompany, loadCompany } from '../../utils/branding.js'

// shirt: the shirt being set up (its photos give the certificate's picture).
const props = defineProps({ shirtId: { type: Number, required: true }, shirt: { type: Object, default: null } })
const emit = defineEmits(['changed'])
const $q = useQuasar()

const report = ref(null)
const branding = ref(null)
async function onReport(r) {
  report.value = r
  emit('changed', r)
  if (!branding.value) {
    try { branding.value = await brandFromCompany(await loadCompany()) } catch { branding.value = await brandFromCompany(null) }
  }
}

const issued = computed(() => report.value?.issued || null)
// A field of the issued report, by label (older reports used other labels, tried in turn). '–' counts as blank.
const field = (...labels) => {
  for (const l of labels) { const v = issued.value?.summary?.find((f) => f.label === l)?.value; if (v && v !== '–') return v }
  return ''
}
// Why there's no certificate yet (or ever, for this shirt).
const blocked = computed(() => {
  if (!issued.value) return { icon: 'approval', text: 'Sign off and issue the report above first: the certificate carries its reference and signature.' }
  if (issued.value.kind === 'QuickOpinion') return { icon: 'block', text: 'A quick opinion is a written opinion only: it has no certificate of authenticity.' }
  if (issued.value.passed === false) return { icon: 'block', text: 'This item failed authentication: only items that pass are graded and given a certificate.' }
  if (!issued.value.grade) return { icon: 'block', text: 'The issued report has no grade, so no certificate can be made.' }
  return null
})

// The certificate's facts, all from the issued report, so the certificate, the report and the verify page agree.
const cert = computed(() => {
  if (blocked.value) return null
  const r = issued.value
  const seasonKit = field('Season and kit') || [[field('Season'), field('Kit')].filter(Boolean).join(' '), field('Sleeve')].filter(Boolean).join(', ')
  const nameNo = field('Name and number', 'Name and number on back')
  const sigOk = /^Authentic/i.test(r.signature || '')
  const tpl = branding.value?.report || {}
  return {
    grade: r.grade, gradeName: r.gradeName || '', gradeSummary: r.gradeSummary || '', signatureGrade: !!r.signatureGrade,
    signatureBadge: sigOk && !r.signatureGrade ? 'Authentic' : '',
    player: field('Player') || report.value.shirtTitle,
    shirtLine: [field('Club', 'Club or country'), ...seasonKit.split(',').map((x) => x.trim()), nameNo && !/^none/i.test(nameNo) ? nameNo.toUpperCase() : ''],
    matchedGame: /^not matched|^none/i.test(field('Matched game')) ? '' : field('Matched game'),
    matchDate: field('Match date'),
    signature: r.signatureGrade ? 'Authentic' : sigOk ? 'Authentic' : r.signature && r.signature !== 'No signature' ? r.signature : 'Not signed',
    issuedOn: report.value.issuedUtc, reference: report.value.reference, version: report.value.issue, verifyUrl: field('Verify online'),
    signers: [
      { name: report.value.signerName || field('Authenticated by'), role: report.value.signerRole || '',
        image: report.value.hasSignature ? apiUrl(`/api/shirts/${props.shirtId}/report/signature?v=${report.value.issue}`) : '' },
      ...(tpl.coSignerName ? [{ name: tpl.coSignerName, role: tpl.coSignerRole || '' }] : []),
    ],
    imageUrl: imageId.value ? apiUrl(`/api/shirt-images/${imageId.value}/file`) : '',
  }
})
// The shirt's photo: the one the report used, else the main photo, the front, or the first.
const imageId = computed(() => {
  if (issued.value?.shirtImageId) return issued.value.shirtImageId
  const imgs = props.shirt?.images || []
  return (imgs.find((i) => i.isDefault) || imgs.find((i) => i.view === 'Front') || imgs[0])?.id ?? null
})

const busy = ref(false)
const paperCert = ref(null)
async function download() {
  busy.value = true
  try {
    const { imagesReady, certificatePagesPdf, fileName } = await import('../../utils/pdf.js')
    await nextTick()
    await imagesReady(document.querySelector('.wp-docs .wp-pdf-stage'))
    const pdf = await certificatePagesPdf(paperCert.value.pages(), branding.value?.certificate?.paperColor)
    pdf.save(`${fileName(report.value.shirtTitle)} - Certificate Of Authenticity ${cert.value.reference} v${cert.value.version}.pdf`)
    certificateDownloaded(props.shirtId)
    $q.notify({ type: 'positive', icon: 'download_done', message: 'Downloaded the certificate as a PDF.' })
  } catch (e) {
    $q.notify({ type: 'negative', message: `Couldn't make the certificate: ${e.message}` })
  } finally { busy.value = false }
}
</script>

<style scoped>
.wp-docs-head { display: flex; align-items: center; gap: 16px; margin-bottom: 20px; }
.wp-docs-num { flex: none; width: 42px; height: 42px; border-radius: 50%; display: grid; place-items: center; font-weight: 700; font-size: 18px;
  border: 2px solid var(--q-primary); color: var(--q-primary); }
.wp-docs-title { font-family: var(--wp-display); font-size: 20px; font-weight: 700; line-height: 1.2; }
.wp-docs-sub { margin-top: 2px; font-size: 14px; line-height: 1.45; color: var(--wp-muted); }
.wp-docs-empty { display: flex; align-items: center; gap: 10px; padding: 24px; border: 1.5px dashed var(--wp-line-strong); border-radius: 12px; background: var(--wp-surface-2);
  color: var(--wp-muted); font-size: 14px; }
/* The certificate is laid out at full A4 size, shown scaled down to fit the card. */
.wp-docs-cert { overflow: hidden; height: calc((794px * 2 + 24px) * 0.6); }
.wp-docs-cert > * { transform: scale(0.6); transform-origin: top left; width: 1123px; }
.wp-pdf-stage { position: absolute; left: 0; top: 0; width: 1200px; pointer-events: none; z-index: 0; }
.wp-pdf-overlay { position: fixed; inset: 0; z-index: 7000; background: var(--wp-bg, #F4F7F5); display: flex; flex-direction: column;
  align-items: center; justify-content: center; gap: 14px; font-weight: 600; color: var(--q-primary); }
</style>
