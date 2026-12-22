<template>
  <!-- The certificate of authenticity as its own document: one landscape page, downloaded as its own PDF. -->
  <div class="page" v-if="run && b">
    <Breadcrumbs :items="[{ label: 'Results', to: companyPath('/results') }, { label: `Results #${run.id}`, to: companyPath(`/results/${run.id}`) },
      { label: 'Report Builder', to: companyPath(`/results/${run.id}/builder`) }, { label: 'Certificate' }]" />
    <PageHeader :back="companyPath(`/results/${run.id}/builder`)" :eyebrow="`Results #${run.id}`" icon="workspace_premium" title="Certificate Of Authenticity"
      :tab-title="`Certificate · Results #${run.id}`"
      subtitle="One landscape page, downloaded as its own PDF. Edit its wording in the report builder.">
      <q-btn flat icon="edit" label="Edit In Report Builder" color="grey-8" class="q-mr-sm" :to="companyPath(`/results/${run.id}/builder`)" />
      <q-btn color="primary" unelevated icon="picture_as_pdf" label="Download PDF" :disable="!b.certificate?.issue || issues.length > 0"
        :loading="busy" @click="download">
        <q-tooltip v-if="issues.length">Fix the {{ issues.length }} item{{ issues.length === 1 ? '' : 's' }} listed below in the report builder first</q-tooltip>
      </q-btn>
    </PageHeader>

    <q-banner v-if="b.certificate?.issue && issues.length" rounded class="q-mb-md bg-red-1 text-red-10">
      <template #avatar><q-icon name="rule" /></template>
      <div class="text-weight-bold">Fix these in the report builder before downloading:</div>
      <div v-for="(i, n) in issues" :key="n">• {{ i.message }}</div>
      <template #action><q-btn flat color="primary" icon="edit_note" label="Open Report Builder" :to="companyPath(`/results/${run.id}/builder`)" /></template>
    </q-banner>

    <CertificateOfAuthenticity v-if="b.certificate?.issue" :branding="b.branding" :cert="b.certificate" :title="b.title" :subtitle="b.subtitle"
      :signature="b.signature" :image-id="certificateImageId(run)" :report-ref="reportRef(run, b)" :version="version" />

    <q-card v-else>
      <q-card-section class="text-center q-pa-xl">
        <q-icon name="workspace_premium" size="48px" color="grey-5" />
        <div class="text-subtitle1 q-mt-sm">No certificate has been issued for this report yet.</div>
        <div class="text-body2 text-grey-7 q-mb-md">Tick “Issue A Certificate Of Authenticity” in the report builder.</div>
        <q-btn color="primary" unelevated icon="edit_note" label="Open Report Builder" :to="companyPath(`/results/${run.id}/builder`)" />
      </q-card-section>
    </q-card>

    <!-- A4 landscape layout used to make the PDF, hidden under an overlay while it is captured -->
    <div v-if="busy" class="wp-pdf-overlay"><q-spinner-dots size="48px" color="primary" />Making the certificate…</div>
    <div v-if="busy" class="wp-pdf-stage" aria-hidden="true">
      <CertificateOfAuthenticity ref="paperCert" paper :branding="b.branding" :cert="b.certificate" :title="b.title" :subtitle="b.subtitle"
        :signature="b.signature" :image-id="certificateImageId(run)" :report-ref="reportRef(run, b)" :version="version" />
    </div>
  </div>
  <PageSkeleton v-else />
</template>

<script setup>
import { companyPath } from '../stores/companyAddress.js'
import { ref, computed, nextTick, onMounted } from 'vue'
import { useQuasar } from 'quasar'
import { api } from '../services/api.js'
import { certificateDownloaded } from '../services/activity.js'
import { numberFeatures, runFeatureIds } from '../utils/lib.js'
import { loadBuilder, validateBuilder, certificateImageId, reportRef, loadRunCompany } from '../utils/reportDoc.js'
import CertificateOfAuthenticity from '../components/CertificateOfAuthenticity.vue'

const props = defineProps({ id: String })
const $q = useQuasar()
const run = ref(null)
const b = ref(null)
const busy = ref(false)
const paperCert = ref(null)
// The issued report's version, as in the report builder: none while the report is a draft or has changed since it was issued.
const version = ref(0)

// The certificate's own checks, plus the signature it carries.
const issues = computed(() => validateBuilder(b.value, run.value)
  .filter((i) => i.doc === 'certificate' || ['sigName', 'sigDate', 'sigImage'].includes(i.field)))

async function download() {
  busy.value = true
  try {
    // The PDF libraries are big, so they are only loaded when needed.
    const { imagesReady, certificatePdf, fileName } = await import('../utils/pdf.js')
    await nextTick()
    await imagesReady(document.querySelector('.wp-pdf-stage'))
    const pdf = await certificatePdf(paperCert.value.card, b.value.branding?.certificate?.paperColor)
    pdf.save(`${fileName(b.value.title)} - Certificate Of Authenticity ${b.value.certificate.number}.pdf`)
    certificateDownloaded(run.value.shirt.id)
    $q.notify({ type: 'positive', icon: 'download_done', message: 'Downloaded the certificate as a PDF.' })
  } catch (e) {
    $q.notify({ type: 'negative', message: `Couldn't make the certificate: ${e.message}` })
  } finally { busy.value = false }
}

onMounted(async () => {
  const loaded = await api.get(`/api/runs/${props.id}`)
  numberFeatures(runFeatureIds(loaded))
  run.value = loaded
  b.value = (await loadBuilder(run.value, null, await loadRunCompany(run.value))).b
  const report = await api.get(`/api/shirts/${loaded.shirt.id}/report`).catch(() => null)
  if (report?.issued && !report.draftDiffersFromIssued) version.value = report.issue
})
</script>

<style scoped>
/* The A4 layouts sit at the top-left of the page, under a full-screen overlay, while the PDF is captured. */
.wp-pdf-stage { position: absolute; left: 0; top: 0; width: 1200px; pointer-events: none; z-index: 0; }
.wp-pdf-overlay { position: fixed; inset: 0; z-index: 7000; background: var(--wp-bg, #F4F7F5); display: flex; flex-direction: column;
  align-items: center; justify-content: center; gap: 14px; font-weight: 600; color: var(--q-primary); }
</style>
