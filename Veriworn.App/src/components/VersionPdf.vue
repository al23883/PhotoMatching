<template>
  <!-- Makes the certificate or report of one issued version as a PDF: laid out under an overlay while it is captured. In
       the page's body, so it takes none of the text styles of where it is used. Call download(). -->
  <Teleport to="body">
    <template v-if="job">
      <div class="wp-pdf-overlay"><q-spinner-dots size="48px" color="primary" />Making the {{ job.kind }}…</div>
      <div ref="stage" class="wp-pdf-stage" aria-hidden="true">
        <GradedCertificate v-if="job.kind === 'certificate'" ref="doc" :branding="versionBranding(job.v, job.logoUrl)" :data="versionCertificate(job.v, job.base, job.title)" />
        <AuthenticationReport v-else ref="doc" :report="job.v.report" :version="job.v.issue" :shirt-title="job.title" :company-name="job.v.companyName"
          :logo-url="job.v.companyHasLogo ? job.logoUrl : ''" :signature-url="job.v.hasSignature ? `${job.base}/signature` : ''"
          :signer-name="versionSigner(job.v).name" :signer-role="versionSigner(job.v).role" :photo-src="versionPhotoSrc(job.base)" :branding="reportBranding(job.v)" />
      </div>
    </template>
  </Teleport>
</template>

<script setup>
import { shallowRef, ref, nextTick } from 'vue'
import { useQuasar } from 'quasar'
import { loadPdf, pdfFailed } from '../utils/loadPdf.js'
import AuthenticationReport from './AuthenticationReport.vue'
import GradedCertificate from './GradedCertificate.vue'
import { reportBranding } from '../utils/branding.js'
import { versionBranding, versionCertificate, versionPhotoSrc, versionSigner } from '../utils/issuedVersion.js'

const $q = useQuasar()
const job = shallowRef(null)
const doc = ref(null)
const stage = ref(null)

/**
 * Downloads one document; true when it worked. v: the version as issued (ApiVerifyResponse). kind: 'certificate' or
 * 'report'. base: the address its photos and signature are under. title: the shirt, for the file's name.
 */
async function download({ v, kind, base, logoUrl, title }) {
  if (job.value) return false
  try {
    if (kind === 'certificate' && !versionCertificate(v, base)) throw new Error(`v.${v.issue} was issued without one.`)
    job.value = { v, kind, base, logoUrl, title }
    const { documentReady, pagesPdf, certificatePagesPdf, fileName } = await loadPdf()
    await nextTick()
    await documentReady(stage.value)
    const pages = doc.value.pages()
    const pdf = kind === 'certificate' ? await certificatePagesPdf(pages, reportBranding(v).certificate?.paperColor) : await pagesPdf(pages, null)
    pdf.save(`${fileName(title)} - ${kind === 'certificate' ? 'Certificate Of Authenticity' : 'Authentication Report'} ${v.reference} v${v.issue}.pdf`)
    $q.notify({ type: 'positive', icon: 'download_done', message: `Downloaded the v.${v.issue} ${kind} as a PDF.` })
    return true
  } catch (e) {
    pdfFailed(e, `Couldn't make the ${kind}`)
    return false
  } finally { job.value = null }
}
defineExpose({ download })
</script>

<style scoped>
.wp-pdf-stage { position: absolute; left: 0; top: 0; width: 1200px; pointer-events: none; z-index: 0; }
.wp-pdf-overlay { position: fixed; inset: 0; z-index: 7000; background: var(--wp-bg, #F4F7F5); display: flex; flex-direction: column;
  align-items: center; justify-content: center; gap: 14px; font-weight: 600; color: var(--q-primary); }
</style>
