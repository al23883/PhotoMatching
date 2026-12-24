<template>
  <!--
    A shirt's authentication report (grading spec section 5). The draft is always rebuilt from the current grading
    answers and photos; signing off freezes it as the issued report, under a reference that never changes.
  -->
  <div :class="embedded ? 'wp-rep-embedded' : 'page'" v-if="r">
    <template v-if="!embedded">
      <Breadcrumbs :items="[{ label: 'Shirts', to: companyPath('/shirts') }, { label: r.shirtTitle, to: companyPath(`/shirts/${id}`) }, { label: 'Authentication Report' }]" />
      <PageHeader :back="companyPath(`/shirts/${id}`)" icon="verified" :title="r.shirtTitle"
        :tab-title="`Report · ${r.shirtTitle}`"
        subtitle="Fixed layout and wording, filled only from the grade and its evidence. A named person signs it off before it is issued.">
        <q-btn-toggle v-if="r.issued" v-model="show" class="q-mr-sm" unelevated toggle-color="primary"
          :options="[{ label: 'Issued', value: 'issued' }, { label: 'Current draft', value: 'draft' }]" />
        <q-btn color="primary" unelevated icon="picture_as_pdf" label="Download PDF" class="q-mr-sm" :loading="busy" :disable="!canDownload" @click="download"><q-tooltip v-if="!canDownload">Sign off and issue the report first. Only the issued report can be downloaded.</q-tooltip></q-btn>
        <q-btn color="primary" unelevated icon="approval" :label="issueLabel"
          :disable="cantIssue" @click="openIssue"><q-tooltip v-if="r.hologramMissing">Fill in where the hologram goes on the shirt first.</q-tooltip></q-btn>
      </PageHeader>
    </template>
    <!-- Inside the setup flow: the same actions in a bar above the report -->
    <div v-else class="wp-rep-bar">
      <q-btn-toggle v-if="r.issued" v-model="show" unelevated toggle-color="primary"
        :options="[{ label: 'Issued', value: 'issued' }, { label: 'Current draft', value: 'draft' }]" />
      <q-space />
      <q-btn color="primary" unelevated icon="picture_as_pdf" label="Download PDF" :loading="busy" :disable="!canDownload" @click="download"><q-tooltip v-if="!canDownload">Sign off and issue the report first. Only the issued report can be downloaded.</q-tooltip></q-btn>
      <q-btn color="primary" unelevated icon="approval" :label="issueLabel"
        :disable="cantIssue" @click="openIssue"><q-tooltip v-if="r.hologramMissing">Fill in where the hologram goes on the shirt first.</q-tooltip></q-btn>
    </div>

    <q-banner v-if="r.blockers.length" rounded class="q-mb-md bg-orange-1 text-orange-10">
      <template #avatar><q-icon name="rule" /></template>
      <div v-for="(b, n) in r.blockers" :key="n">{{ b }}</div>
      <template v-if="!embedded" #action><q-btn flat color="primary" label="Open Grading" :to="companyPath(`/shirts/${id}`)" /></template>
    </q-banner>
    <HologramLocation v-if="r.draft.kind !== 'QuickOpinion'" ref="hologram" class="q-mb-md" :shirt-id="id" :location="r.hologramLocation || ''"
      :documents="withCertificate ? 'the report and certificate' : 'the report'" @saved="hologramSaved" />

    <!-- How the draft shows its matched photos: the photos themselves, or a link to each (entered here) instead -->
    <div v-if="r.draft.kind !== 'QuickOpinion' && !r.draft.manual && shown === r.draft" class="wp-rep-opts q-mb-md">
      <div class="wp-rep-opts-head">
        <q-icon name="photo_library" size="22px" color="primary" />
        <div class="col" style="min-width: 0">
          <div class="text-weight-bold">Matched photos in the report</div>
          <div class="text-caption text-grey-7">{{ opts.links
            ? 'A link to each matched photo is listed instead of the photo, so no photo is reproduced (or needs a licence).'
            : 'The matched photos are shown beside your shirt, with the matching details circled.' }}</div>
        </div>
        <q-btn-toggle v-model="opts.links" no-caps unelevated toggle-color="primary" :disable="savingOpts"
          :options="[{ label: 'Show Photos', value: false, icon: 'image' }, { label: 'Show Links', value: true, icon: 'link' }]"
          @update:model-value="saveOptions" />
      </div>
      <div v-if="opts.links" class="wp-rep-links">
        <div v-if="!r.draft.evidence.length" class="text-caption text-grey-7">This report has no matched photos to link to.</div>
        <div v-for="(e, n) in r.draft.evidence" :key="e.comparisonId" class="wp-rep-link">
          <img :src="thumb(e)" class="wp-rep-link-thumb" alt="" />
          <div class="col" style="min-width: 0">
            <div class="text-weight-medium q-mb-xs">Photo {{ n + 1 }} · {{ e.game }}{{ e.credit ? ` · ${e.credit}` : '' }}</div>
            <q-input v-model="opts.urls[e.sourceImageId]" outlined type="url" placeholder="http:// or https://… where this photo can be seen"
              :rules="[(v) => isUrl(v) || 'Enter a web address, e.g. https://… or http://…']" lazy-rules
              @blur="saveOptions" @keyup.enter="saveOptions">
              <template #prepend><q-icon name="link" /></template>
            </q-input>
          </div>
        </div>
      </div>
    </div>

    <!-- In the setup flow this is its own section above the report (IssuedDocuments) -->
    <q-banner v-if="r.issued && !embedded" rounded class="q-mb-md bg-green-1 text-green-10">
      <template #avatar><q-icon name="verified" /></template>
      Issued as {{ r.reference }}, v.{{ r.issue }}, on {{ fmtDate(r.issuedUtc) }} by {{ r.signerName }}, {{ r.signerRole }}.
      Photos analysed: {{ r.issued.imagesAnalysed }} · photos shown (to license): {{ r.issued.imagesLicensed }}.
      <span v-if="r.draftDiffersFromIssued" class="text-weight-bold"> The current draft has changed since it was issued (photos, confirmed details or the hologram's place): it is shown below. Re-issue to update the issued report{{ withCertificate ? ' and its certificate' : '' }}.</span>
      <div v-if="r.reviewNote" class="q-mt-xs">Review decision: {{ r.reviewNote }}</div>
      <div class="q-mt-xs">Verify online: <router-link :to="`/verify/${r.reference}`" target="_blank">/verify/{{ r.reference }}</router-link></div>
    </q-banner>
    <div v-else-if="!r.issued" class="text-caption text-grey-7 q-mb-md">
      Draft. Photos analysed: {{ r.draft.imagesAnalysed }} · photos shown (to license): {{ r.draft.imagesLicensed }}.
    </div>

    <q-expansion-item v-if="r.history.length > 1 && !embedded" dense icon="history" :label="`Version history (${r.history.length} versions of ${r.reference})`" class="q-mb-md bg-white rounded-borders">
      <q-list dense separator>
        <q-item v-for="h in r.history" :key="h.issue">
          <q-item-section><q-item-label>v.{{ h.issue }}: {{ h.headline }}</q-item-label>
            <q-item-label caption>{{ fmtDate(h.issuedUtc) }} · {{ h.signerName }}{{ h.signerRole ? `, ${h.signerRole}` : '' }}</q-item-label></q-item-section>
        </q-item>
      </q-list>
    </q-expansion-item>

    <!-- The report itself: on its own page it's shown in full; inside the setup flow only when previewed (or while the
         PDF is made, out of sight under the overlay) -->
    <AuthenticationReport v-if="!embedded" ref="doc" v-bind="docProps" />
    <template v-else>
      <div class="wp-rep-card">
        <div class="wp-rep-medal" :class="shown.passed === false ? 'is-fail' : ''">{{ shown.grade ?? '–' }}</div>
        <div class="col" style="min-width: 0">
          <div class="wp-rep-name">{{ shown.headline || shown.gradeName || 'Not graded yet' }}</div>
          <div class="wp-rep-meta">{{ r.issued && show === 'issued' ? `Issued ${r.reference}` : 'Draft, not issued yet' }} · {{ shown.imagesAnalysed }} photos analysed</div>
        </div>
        <q-btn outline color="primary" no-caps icon="visibility" label="Preview Report" @click="previewOpen = true" />
      </div>
      <q-dialog v-model="previewOpen" maximized transition-show="slide-up" transition-hide="slide-down">
        <q-card class="wp-rep-preview">
          <q-bar class="wp-rep-preview-bar">
            <q-icon name="verified" /><div class="q-ml-sm">Authentication report{{ r.issued && show === 'issued' ? ` · ${r.reference}` : ' · draft' }}</div>
            <q-space />
            <q-btn color="primary" unelevated dense no-caps class="q-px-sm q-mr-sm" icon="picture_as_pdf" label="Download PDF" :loading="busy" :disable="!canDownload" @click="download"><q-tooltip v-if="!canDownload">Sign off and issue the report first. Only the issued report can be downloaded.</q-tooltip></q-btn>
            <q-btn flat dense round icon="close" v-close-popup />
          </q-bar>
          <q-card-section class="wp-rep-preview-body"><AuthenticationReport ref="doc" v-bind="docProps" /></q-card-section>
        </q-card>
      </q-dialog>
      <div v-if="staging" class="wp-pdf-stage" aria-hidden="true"><AuthenticationReport ref="doc" v-bind="docProps" /></div>
    </template>

    <q-dialog v-model="issueDialog">
      <q-card style="width: 520px; max-width: 92vw">
        <q-card-section class="text-h6">{{ r.issued ? 'Re-issue' : 'Sign off and issue' }}{{ withCertificate ? ' the report and certificate' : '' }}</q-card-section>
        <q-card-section class="q-gutter-md">
          <div class="text-body2">
            {{ r.draft.headline }}{{ r.draft.gradeName ? ` · ${r.draft.gradeName}` : '' }}. Once issued, the report is frozen{{ r.reference ? ` and keeps reference ${r.reference}` : ' and given its reference' }}.
            <template v-if="withCertificate">The certificate is issued with it, under the same reference and version.</template>
          </div>
          <q-select v-model="form.signatureId" :options="sigOptions" emit-value map-options outlined label="Signature"
            :hint="sigOptions.length ? 'Your saved signature, with your full name and role' : 'Add a signature in My Profile first'" />
        </q-card-section>
        <q-card-actions align="right">
          <q-btn flat label="Cancel" v-close-popup />
          <q-btn color="primary" unelevated icon="approval" label="Issue" :loading="issuing" :disable="!canIssue" @click="issue" />
        </q-card-actions>
      </q-card>
    </q-dialog>

    <div v-if="busy" class="wp-pdf-overlay"><q-spinner-dots size="48px" color="primary" />Making the PDF…</div>
  </div>
  <PageSkeleton v-else />
</template>

<script setup>
import { companyPath, apiUrl } from '../stores/companyAddress.js'
import { ref, computed, watch, nextTick, onMounted } from 'vue'
import { useQuasar } from 'quasar'
import { loadPdf, pdfFailed } from '../utils/loadPdf.js'
import { api } from '../services/api.js'
import { reportDownloaded } from '../services/activity.js'
import { alphabetical, fmtDate } from '../utils/lib.js'
import Breadcrumbs from '../components/Breadcrumbs.vue'
import PageHeader from '../components/PageHeader.vue'
import PageSkeleton from '../components/PageSkeleton.vue'
import HologramLocation from '../components/HologramLocation.vue'
import AuthenticationReport from '../components/AuthenticationReport.vue'
import { reportBranding } from '../utils/branding.js'
import { certificateBlocked } from '../utils/certificateDoc.js'

// embedded: inside the setup flow (no breadcrumbs or page header; the actions sit in a bar). Emits loaded with the report,
// shown ('issued' or 'draft') with which one is on screen, for the certificate below it, and issued once it has been signed off.
const props = defineProps({ id: { type: [String, Number], required: true }, embedded: Boolean })
const emit = defineEmits(['loaded', 'shown', 'issued'])
const $q = useQuasar()
const r = ref(null)
const show = ref('draft')
watch(show, (s) => emit('shown', s), { immediate: true })
const doc = ref(null)
const busy = ref(false)
const issueDialog = ref(false)
const issuing = ref(false)
const signatures = ref([])
const form = ref({ signatureId: null, reviewConfirmed: false, reviewNote: '' })

const shown = computed(() => (show.value === 'issued' && r.value.issued) || r.value.draft)
const docProps = computed(() => ({ report: shown.value, version: show.value === 'issued' ? r.value.issue : 0, shirtTitle: r.value.shirtTitle, companyName: r.value.companyName,
  logoUrl: r.value.companyHasLogo ? apiUrl('/api/settings/logo') : '',
  signatureUrl: show.value === 'issued' && r.value.hasSignature ? apiUrl(`/api/shirts/${props.id}/report/signature?v=${r.value.issue}`) : '',
  signerName: show.value === 'issued' ? r.value.signerName : '', signerRole: show.value === 'issued' ? r.value.signerRole : '',
  branding: reportBranding(r.value) }))
// Issuing the report issues its certificate too, when it has one.
const withCertificate = computed(() => !certificateBlocked(r.value?.draft))
const issueLabel = computed(() => (r.value.issued ? 'Re-issue' : 'Sign Off & Issue') + (withCertificate.value ? ' Both' : ''))
const cantIssue = computed(() => r.value.blockers.length > 0 || r.value.hologramMissing)
const hologram = ref(null)
// A change to an issued report shows the draft, ready to re-issue.
function hologramSaved(report) {
  r.value = report
  if (report.draftDiffersFromIssued) show.value = 'draft'
  emit('loaded', report)
}
const previewOpen = ref(false)
const staging = ref(false) // inside the setup flow, the report is rendered out of sight while its PDF is made
const sigOptions = computed(() => alphabetical(signatures.value.map((s) => ({
  value: s.id, label: `${s.label}${s.signerName ? ` · ${s.signerName}` : ''}${s.signerRole ? `, ${s.signerRole}` : ''}`,
}))))
const canIssue = computed(() => form.value.signatureId != null)

async function load() {
  r.value = await api.get(`/api/shirts/${props.id}/report`)
  // The latest details (every photo, every confirmed detail) show by default; the issued copy only when nothing has changed.
  show.value = r.value.issued && !r.value.draftDiffersFromIssued ? 'issued' : 'draft'
  readOptions()
  emit('loaded', r.value)
}

// The report's photo setting: show the matched photos, or list a link to each instead (the links entered here).
const opts = ref({ links: false, urls: {} })
const savingOpts = ref(false)
// A link: http:// or https://. One typed without either (www.example.com/photo) is taken as https://.
const withScheme = (v) => { const t = String(v || '').trim(); return !t || /^https?:\/\//i.test(t) ? t : `https://${t.replace(/^\/+/, '')}` }
// Any http:// or https:// address with a host: localhost, an IP address and a port are all fine.
const isUrl = (v) => {
  const t = withScheme(v)
  if (!t) return true
  try { const u = new URL(t); return (u.protocol === 'http:' || u.protocol === 'https:') && !!u.hostname && !/\s/.test(t) } catch { return false }
}
const thumb = (e) => apiUrl(`/api/crop?kind=source&id=${e.sourceImageId}&box=${(e.matchCrop || [0, 0, 1000, 1000]).join(',')}`)
function readOptions() {
  const d = r.value.draft
  opts.value = { links: !!d.photosAsLinks, urls: Object.fromEntries((d.evidence || []).map((e) => [e.sourceImageId, e.url || ''])) }
}
async function saveOptions() {
  const d = r.value.draft
  const links = (d.evidence || []).map((e) => ({ sourceImageId: e.sourceImageId, url: withScheme(opts.value.urls[e.sourceImageId]) }))
  if (links.some((l) => !isUrl(l.url))) return
  for (const l of links) opts.value.urls[l.sourceImageId] = l.url
  const same = opts.value.links === !!d.photosAsLinks && links.every((l) => l.url === ((d.evidence.find((e) => e.sourceImageId === l.sourceImageId)?.url) || ''))
  if (same) return
  savingOpts.value = true
  try {
    r.value = await api.put(`/api/shirts/${props.id}/report/options`, { photosAsLinks: opts.value.links, links })
    emit('loaded', r.value)
  } catch (e) {
    $q.notify({ type: 'negative', message: e.message })
    readOptions()
  } finally { savingOpts.value = false }
}

async function openIssue() {
  // Anything just typed for the hologram is saved first; the report can't be issued without it.
  if (hologram.value && !(await hologram.value.save())) return
  if (cantIssue.value) return
  signatures.value = (await api.get('/api/profile')).signatures || []
  form.value = { signatureId: (signatures.value.find((s) => s.isDefault) || signatures.value[0])?.id ?? null, reviewConfirmed: false, reviewNote: '' }
  issueDialog.value = true
}

async function issue() {
  issuing.value = true
  try {
    r.value = await api.post(`/api/shirts/${props.id}/report/issue`, { ...form.value, baseUrl: window.location.origin })
    show.value = 'issued'
    emit('loaded', r.value)
    issueDialog.value = false
    if (props.embedded) emit('issued')
    else $q.notify({ type: 'positive', icon: 'verified', message: `${certificateBlocked(r.value.issued) ? 'Report' : 'Report and certificate'} issued as ${r.value.reference}, v.${r.value.issue}.` })
  } catch (e) {
    $q.notify({ type: 'negative', message: e.message })
  } finally { issuing.value = false }
}

// Only a signed-off (issued) report can be downloaded, and only as issued: never the draft.
const canDownload = computed(() => !!r.value?.issued && show.value === 'issued')
async function download() {
  if (!canDownload.value) return
  busy.value = true
  try {
    const { imagesReady, pagesPdf, fileName } = await loadPdf()
    if (props.embedded && !previewOpen.value) { staging.value = true; await nextTick() }
    const pages = doc.value.pages()
    for (const p of pages) await imagesReady(p)
    const ref = shown.value.summary.find((f) => f.label === 'Report reference')?.value
    // The report prints its own footer (company, website, reference and page numbers) on every page.
    const pdf = await pagesPdf(pages, null)
    pdf.save(`${fileName(r.value.shirtTitle)} - Authentication Report${show.value === 'issued' && ref ? ` ${ref} v${r.value.issue}` : ' (draft)'}.pdf`)
    reportDownloaded(props.id)
  } catch (e) {
    pdfFailed(e, "Couldn't make the PDF")
  } finally { busy.value = false; staging.value = false }
}

// Downloads the issued report even while the draft is on screen, then goes back to what was showing.
async function downloadIssued() {
  if (!r.value?.issued || busy.value) return
  const was = show.value
  show.value = 'issued'
  await nextTick()
  try { await download() } finally { show.value = was }
}
defineExpose({ downloadIssued })

onMounted(load)
</script>

<style scoped>
.wp-rep-card { display: flex; align-items: center; gap: 16px; padding: 14px 18px; border: 1px solid var(--wp-line); border-radius: 12px; background: var(--wp-surface); }
.wp-rep-medal { flex: none; width: 56px; height: 56px; border-radius: 50%; display: grid; place-items: center; background: var(--wp-fill); color: var(--wp-ink);
  font-family: var(--wp-display, inherit); font-weight: 800; font-size: 22px; }
.wp-rep-medal.is-fail { background: #B3261E; }
.wp-rep-name { font-size: 16px; font-weight: 700; }
.wp-rep-meta { font-size: 12.5px; color: var(--wp-muted); }
.wp-rep-preview { background: #E3E9E6; }
.wp-rep-preview-bar { height: 48px; background: var(--wp-surface); border-bottom: 1px solid var(--wp-line); font-weight: 600; }
.wp-rep-preview-body { height: calc(100% - 48px); overflow: auto; padding: 24px; }
.wp-pdf-stage { position: absolute; left: 0; top: 0; width: 900px; pointer-events: none; z-index: 0; }
.wp-rep-opts { border: 1px solid var(--wp-line); border-radius: 12px; background: var(--wp-surface); padding: 12px 16px; }
.wp-rep-opts-head { display: flex; align-items: center; gap: 12px; flex-wrap: wrap; }
.wp-rep-links { margin-top: 12px; display: flex; flex-direction: column; gap: 10px; }
.wp-rep-link { display: flex; align-items: flex-start; gap: 12px; }
.wp-rep-link-thumb { flex: none; width: 72px; height: 72px; object-fit: cover; border-radius: 8px; background: var(--wp-surface-2); }
.wp-rep-bar { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; margin-bottom: 12px; }
.wp-pdf-overlay { position: fixed; inset: 0; z-index: 7000; background: var(--wp-bg, #F4F7F5); display: flex; flex-direction: column;
  align-items: center; justify-content: center; gap: 14px; font-weight: 600; color: var(--q-primary); }
</style>
