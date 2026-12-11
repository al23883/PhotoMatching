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
            <div class="wp-docs-sub">One landscape page, made from the issued report: the same reference, grade, game and signature.</div>
          </div>
          <q-btn v-if="cert" color="primary" unelevated no-caps icon="picture_as_pdf" label="Download Certificate" :loading="busy" @click="download" />
        </div>

        <div v-if="!report" class="wp-docs-empty"><q-spinner size="20px" />Loading…</div>
        <div v-else-if="blocked" class="wp-docs-empty"><q-icon :name="blocked.icon" size="22px" />{{ blocked.text }}</div>
        <CertificateOfAuthenticity v-else :branding="branding" :cert="cert" :title="report.shirtTitle" :subtitle="subtitle"
          :signature="signature" :image-id="imageId" :report-ref="report.reference" />
      </q-card-section>
    </q-card>

    <!-- The A4 landscape certificate used to make the PDF, under an overlay while it is captured -->
    <div v-if="busy" class="wp-pdf-overlay"><q-spinner-dots size="48px" color="primary" />Making the certificate…</div>
    <div v-if="busy" class="wp-pdf-stage" aria-hidden="true">
      <CertificateOfAuthenticity ref="paperCert" paper :branding="branding" :cert="cert" :title="report.shirtTitle" :subtitle="subtitle"
        :signature="signature" :image-id="imageId" :report-ref="report.reference" />
    </div>
  </div>
</template>

<script setup>
import { ref, computed, nextTick } from 'vue'
import { useQuasar } from 'quasar'
import ShirtReportPage from '../../pages/ShirtReportPage.vue'
import CertificateOfAuthenticity from '../CertificateOfAuthenticity.vue'
import { brandFromCompany, loadCompany } from '../../branding.js'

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
    try { branding.value = await brandFromCompany(await loadCompany(r.companyId)) } catch { branding.value = await brandFromCompany(null) }
  }
}

const issued = computed(() => report.value?.issued || null)
const field = (label) => issued.value?.summary?.find((f) => f.label === label)?.value || ''
// Why there's no certificate yet (or ever, for this shirt).
const blocked = computed(() => {
  if (!issued.value) return { icon: 'approval', text: 'Sign off and issue the report above first: the certificate carries its reference and signature.' }
  if (issued.value.kind === 'QuickOpinion') return { icon: 'block', text: 'A quick opinion is a written opinion only: it has no certificate of authenticity.' }
  if (!issued.value.grade) return { icon: 'block', text: 'The issued report has no grade, so no certificate can be made.' }
  if (issued.value.passed === false) return { icon: 'block', text: `Grade ${issued.value.grade} is not a pass, so no certificate of authenticity is issued.` }
  return null
})

const cert = computed(() => {
  if (blocked.value) return null
  const game = field('Matched game')
  const date = field('Match date')
  return {
    number: `COA-${report.value.reference}`,
    issuedOn: report.value.issuedUtc,
    game: game && game !== 'None' ? `${game}${date && date !== 'None' ? `\n${date}` : ''}` : '',
    statement: `Grade ${issued.value.grade}${issued.value.gradeName ? ` · ${issued.value.gradeName}` : ''}. ${issued.value.sentence}`,
  }
})
const subtitle = computed(() => [field('Club or country'), field('Season'), field('Kit')].filter((x) => x && x !== 'Not confirmed').join(' · '))
const signature = computed(() => ({
  include: !!report.value?.hasSignature,
  image: report.value?.hasSignature ? `/api/shirts/${props.shirtId}/report/signature?v=${report.value.issue}` : '',
  name: report.value?.signerName || '', role: report.value?.signerRole || '',
}))
const imageId = computed(() => {
  const imgs = props.shirt?.images || []
  return (imgs.find((i) => i.isDefault) || imgs.find((i) => i.view === 'Front') || imgs[0])?.id ?? null
})

const busy = ref(false)
const paperCert = ref(null)
async function download() {
  busy.value = true
  try {
    const { imagesReady, certificatePdf, fileName } = await import('../../pdf.js')
    await nextTick()
    await imagesReady(document.querySelector('.wp-docs .wp-pdf-stage'))
    const pdf = await certificatePdf(paperCert.value.card, branding.value?.certificate?.paperColor)
    pdf.save(`${fileName(report.value.shirtTitle)} - Certificate Of Authenticity ${cert.value.number}.pdf`)
    $q.notify({ type: 'positive', icon: 'download_done', message: 'Downloaded the certificate as a PDF.' })
  } catch (e) {
    $q.notify({ type: 'negative', message: `Couldn't make the certificate: ${e.message}` })
  } finally { busy.value = false }
}
</script>

<style scoped>
.wp-docs-head { display: flex; align-items: center; gap: 12px; margin-bottom: 14px; }
.wp-docs-num { flex: none; width: 30px; height: 30px; border-radius: 50%; display: grid; place-items: center; font-weight: 700; font-size: 14px;
  border: 2px solid var(--q-primary); color: var(--q-primary); }
.wp-docs-title { font-size: 17px; font-weight: 700; line-height: 1.2; }
.wp-docs-sub { font-size: 12.5px; color: var(--wp-muted); }
.wp-docs-empty { display: flex; align-items: center; gap: 10px; padding: 24px; border: 1px dashed var(--wp-line); border-radius: 12px;
  color: var(--wp-muted); font-size: 14px; }
.wp-pdf-stage { position: absolute; left: 0; top: 0; width: 1200px; pointer-events: none; z-index: 0; }
.wp-pdf-overlay { position: fixed; inset: 0; z-index: 7000; background: var(--wp-bg, #F3EFE2); display: flex; flex-direction: column;
  align-items: center; justify-content: center; gap: 14px; font-weight: 600; color: var(--q-primary); }
</style>
