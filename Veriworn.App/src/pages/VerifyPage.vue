<template>
  <!--
    Public verification (grading spec section 10): anyone can enter a report reference and see the issued report:
    its certificate of authenticity (when it has one), then the report with its grade, result, evidence photos and
    sign-off. This is the page the QR code on both documents opens. No sign-in needed. Re-grades show the current issue and the history.
  -->
  <div class="wp-verify">
    <div class="wp-verify-head">
      <div class="text-h5 text-weight-bold">Verify a report</div>
      <div class="text-body2 text-grey-7">Enter the reference printed on the report, the certificate or the hologram label.</div>
      <form class="row q-gutter-sm q-mt-sm items-start" @submit.prevent="go">
        <q-input v-model="entered" outlined dense label="Report reference" class="col" maxlength="40" autofocus />
        <q-btn type="submit" color="primary" unelevated icon="search" label="Verify" :disable="!entered.trim()" />
      </form>
      <router-link to="/grading-guide" class="text-caption">How grading works</router-link>
    </div>

    <q-spinner-dots v-if="loading" color="primary" size="40px" class="q-mt-lg" />
    <q-banner v-else-if="notFound" rounded class="bg-red-1 text-red-10 q-mt-lg">
      <template #avatar><q-icon name="gpp_bad" /></template>
      No issued report has the reference {{ reference }}. Check it against the report, or contact the company that issued it.
    </q-banner>

    <template v-else-if="v">
      <q-banner rounded class="bg-green-1 text-green-10 q-mt-lg">
        <template #avatar><q-icon name="verified" /></template>
        <div class="text-weight-bold">{{ v.reference }} is a genuine report{{ cert ? ' and certificate' : '' }} issued by {{ v.companyName }}.</div>
        <div>{{ v.report.headline }} · issued {{ fmtDay(v.issuedUtc) }} · v.{{ v.issue }}<span v-if="v.issue > 1">, which replaces the earlier ones</span>.</div>
      </q-banner>

      <VerifyDownloads :v="v" :certificate="!!cert" :busy="making" @download="download" @view="(kind) => goTo(kind === 'certificate' ? certEl : reportEl)" />
      <VersionPdf ref="pdf" />

      <section v-if="cert" ref="certEl" class="wp-verify-wide">
        <h2 class="wp-verify-title">Certificate of authenticity</h2>
        <CertificatePreview :branding="certBranding" :data="cert" />
      </section>

      <section ref="reportEl">
        <h2 class="wp-verify-title">Authentication report</h2>
        <!-- A4 pages, scaled down whole on a phone (pinch to zoom in) rather than cut off at the sides -->
        <div ref="docBox" class="wp-verify-doc"><div :style="docZoom < 1 ? { zoom: docZoom, width: '794px' } : null">
        <AuthenticationReport :report="v.report" :version="v.issue" :company-name="v.companyName" shirt-title=""
          :logo-url="v.companyHasLogo ? `${base}/logo` : ''" :signature-url="`${base}/signature`"
          :signer-name="signer.name" :signer-role="signer.role" :photo-src="photoSrc" :branding="reportBranding(v)" />
        </div></div>
      </section>

      <VerifyHistory v-if="v.history.length > 1" :key="v.reference" :v="v" />
    </template>
  </div>
</template>

<script setup>
import { ref, computed, watch, nextTick, onBeforeUnmount } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import AuthenticationReport from '../components/AuthenticationReport.vue'
import CertificatePreview from '../components/CertificatePreview.vue'
import VerifyDownloads from '../components/VerifyDownloads.vue'
import VerifyHistory from '../components/VerifyHistory.vue'
import VersionPdf from '../components/VersionPdf.vue'
import { reportBranding } from '../utils/branding.js'
import { versionBranding, versionCertificate, versionPhotoSrc, versionSigner } from '../utils/issuedVersion.js'
import { setTabTitle } from '../utils/lib.js'

const props = defineProps({ reference: { type: String, default: '' } })
const router = useRouter()
const route = useRoute()
const entered = ref(props.reference || '')
const v = ref(null)
const loading = ref(false)
const notFound = ref(false)

const base = computed(() => `/api/verify/${encodeURIComponent(v.value?.reference || '')}`)
const photoSrc = computed(() => versionPhotoSrc(base.value))
const signer = computed(() => versionSigner(v.value))
// The certificate issued with this report, from the same facts.
const certBranding = computed(() => versionBranding(v.value, `${base.value}/logo`))
const cert = computed(() => (v.value ? versionCertificate(v.value, base.value) : null))
// The documents as PDFs, for anyone who can see this page.
const pdf = ref(null)
const making = ref(false)
async function download(kind) {
  making.value = true
  const player = v.value.report.summary?.find((f) => f.label === 'Player')?.value
  try {
    await pdf.value.download({ v: v.value, kind, base: base.value, logoUrl: `${base.value}/logo`, title: player && player !== '–' ? player : v.value.companyName })
  } finally { making.value = false }
}
const certEl = ref(null)
const reportEl = ref(null)
// To a document's heading, clear of the bar fixed to the top of the page.
function goTo(section, behavior = 'smooth') {
  const title = section?.querySelector('.wp-verify-title')
  if (!title) return
  const go = () => {
    const bar = document.querySelector('.q-header')?.getBoundingClientRect().bottom || 0
    window.scrollTo({ top: window.scrollY + title.getBoundingClientRect().top - bar - 16, behavior })
  }
  go()
  setTimeout(go, 700) // the page moves up a little as it leaves the top: settle on the heading
}
const docBox = ref(null)
const docZoom = ref(1)
const sizes = new ResizeObserver(([e]) => { if (e.contentRect.width) docZoom.value = Math.min(1, e.contentRect.width / 794) })
watch(docBox, (el) => { sizes.disconnect(); if (el) sizes.observe(el) })
onBeforeUnmount(() => sizes.disconnect())
const fmtDay = (d) => new Date(d).toLocaleDateString('en-GB', { day: 'numeric', month: 'long', year: 'numeric' })

function go() {
  const r = entered.value.trim().toUpperCase()
  if (r) router.push(`/verify/${encodeURIComponent(r)}`)
}

// A plain fetch, not the app's api helper: this page is public, and a failed lookup must not send anyone to sign in.
async function load(ref) {
  v.value = null
  notFound.value = false
  if (!ref) return
  loading.value = true
  try {
    const res = await fetch(`/api/verify/${encodeURIComponent(ref)}`)
    if (res.ok) { v.value = await res.json(); setTabTitle(`Verify ${v.value.reference}`) } else notFound.value = true
  } catch { notFound.value = true } finally { loading.value = false }
  // A link to one of the two documents (#certificate or #report) opens at it (a tab opened in the background can't scroll smoothly).
  await nextTick()
  if (v.value) goTo({ '#certificate': certEl.value, '#report': reportEl.value }[route.hash], 'instant')
}

watch(() => props.reference, (r) => { entered.value = r || ''; load(r) }, { immediate: true })
</script>

<style scoped>
.wp-verify { max-width: 860px; margin: 0 auto; padding: 32px 16px 64px; }
.wp-verify-doc { overflow: hidden; }
.wp-verify-title { margin: 32px 0 12px; font-size: 20px; font-weight: 700; line-height: 1.3; }
/* The certificate is wider than the rest on a large screen, so its front and back fit side by side */
.wp-verify-wide { --wide: min(1300px, 100vw - 64px); width: max(100%, var(--wide)); margin-left: calc((100% - max(100%, var(--wide))) / 2); }
</style>
