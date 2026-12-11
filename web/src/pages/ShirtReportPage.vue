<template>
  <!--
    A shirt's authentication report (grading spec section 5). The draft is always rebuilt from the current grading
    answers and photos; signing off freezes it as the issued report, under a reference that never changes.
  -->
  <div :class="embedded ? 'wp-rep-embedded' : 'page'" v-if="r">
    <template v-if="!embedded">
      <Breadcrumbs :items="[{ label: 'Shirts', to: '/' }, { label: r.shirtTitle, to: `/shirts/${id}` }, { label: 'Authentication Report' }]" />
      <PageHeader :back="`/shirts/${id}`" eyebrow="Authentication report" icon="verified" :title="r.shirtTitle"
        :tab-title="`Report · ${r.shirtTitle}`"
        subtitle="Fixed layout and wording, filled only from the grade and its evidence. A named person signs it off before it is issued.">
        <q-btn-toggle v-if="r.issued" v-model="show" class="q-mr-sm" unelevated toggle-color="primary"
          :options="[{ label: 'Issued', value: 'issued' }, { label: 'Current draft', value: 'draft' }]" />
        <q-btn flat color="grey-8" icon="picture_as_pdf" label="Download PDF" class="q-mr-sm" :loading="busy" @click="download" />
        <q-btn color="primary" unelevated icon="approval" :label="r.issued ? 'Re-issue' : 'Sign Off & Issue'"
          :disable="r.blockers.length > 0" @click="openIssue" />
      </PageHeader>
    </template>
    <!-- Inside the setup flow: the same actions in a bar above the report -->
    <div v-else class="wp-rep-bar">
      <q-btn-toggle v-if="r.issued" v-model="show" unelevated toggle-color="primary"
        :options="[{ label: 'Issued', value: 'issued' }, { label: 'Current draft', value: 'draft' }]" />
      <q-space />
      <q-btn flat color="grey-8" icon="picture_as_pdf" label="Download PDF" :loading="busy" @click="download" />
      <q-btn color="primary" unelevated icon="approval" :label="r.issued ? 'Re-issue' : 'Sign Off & Issue'"
        :disable="r.blockers.length > 0" @click="openIssue" />
    </div>

    <q-banner v-if="r.blockers.length" rounded class="q-mb-md bg-orange-1 text-orange-10">
      <template #avatar><q-icon name="rule" /></template>
      <div v-for="(b, n) in r.blockers" :key="n">{{ b }}</div>
      <template v-if="!embedded" #action><q-btn flat color="primary" label="Open Grading" :to="`/shirts/${id}`" /></template>
    </q-banner>
    <q-banner v-if="r.reviewReasons.length" rounded class="q-mb-md bg-amber-1 text-amber-10">
      <template #avatar><q-icon name="flag" /></template>
      <div class="text-weight-bold">Needs human review before it is issued:</div>
      <div v-for="(x, n) in r.reviewReasons" :key="n">• {{ x }}</div>
    </q-banner>
    <q-banner v-if="r.issued" rounded class="q-mb-md bg-green-1 text-green-10">
      <template #avatar><q-icon name="verified" /></template>
      Issued as {{ r.reference }}{{ r.issue > 1 ? ` (issue ${r.issue})` : '' }} on {{ fmtDate(r.issuedUtc) }} by {{ r.signerName }}, {{ r.signerRole }}.
      Photos analysed: {{ r.issued.imagesAnalysed }} · photos shown (to license): {{ r.issued.imagesLicensed }}.
      <span v-if="r.draftDiffersFromIssued" class="text-weight-bold"> The current draft differs from the issued report.</span>
      <div v-if="r.reviewNote" class="q-mt-xs">Review decision: {{ r.reviewNote }}</div>
      <div class="q-mt-xs">Verify online: <router-link :to="`/verify/${r.reference}`" target="_blank">/verify/{{ r.reference }}</router-link></div>
    </q-banner>
    <div v-else class="text-caption text-grey-7 q-mb-md">
      Draft. Photos analysed: {{ r.draft.imagesAnalysed }} · photos shown (to license): {{ r.draft.imagesLicensed }}.
    </div>

    <q-expansion-item v-if="r.history.length > 1" dense icon="history" :label="`Re-grade history (${r.history.length} issues under ${r.reference})`" class="q-mb-md bg-white rounded-borders">
      <q-list dense separator>
        <q-item v-for="h in r.history" :key="h.issue">
          <q-item-section><q-item-label>Issue {{ h.issue }}: {{ h.headline }}</q-item-label>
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
            <q-btn flat dense no-caps icon="picture_as_pdf" label="Download PDF" :loading="busy" @click="download" />
            <q-btn flat dense round icon="close" v-close-popup />
          </q-bar>
          <q-card-section class="wp-rep-preview-body"><AuthenticationReport ref="doc" v-bind="docProps" /></q-card-section>
        </q-card>
      </q-dialog>
      <div v-if="staging" class="wp-pdf-stage" aria-hidden="true"><AuthenticationReport ref="doc" v-bind="docProps" /></div>
    </template>

    <q-dialog v-model="issueDialog">
      <q-card style="width: 520px; max-width: 92vw">
        <q-card-section class="text-h6">{{ r.issued ? 'Re-issue' : 'Sign off and issue' }}</q-card-section>
        <q-card-section class="q-gutter-md">
          <div class="text-body2">
            {{ r.draft.headline }}{{ r.draft.gradeName ? ` · ${r.draft.gradeName}` : '' }}. Once issued, the report is frozen{{ r.reference ? ` and keeps reference ${r.reference}` : ' and given its reference' }}.
          </div>
          <q-select v-model="form.signatureId" :options="sigOptions" emit-value map-options outlined dense label="Signature"
            :hint="sigOptions.length ? 'Your saved signature, with your full name and role' : 'Add a signature in My Profile first'" />
          <template v-if="r.reviewReasons.length">
            <q-checkbox v-model="form.reviewConfirmed" label="I have reviewed the points flagged for human review" />
            <q-input v-model="form.reviewNote" outlined autogrow label="What was decided" maxlength="2000" />
          </template>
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
import { ref, computed, nextTick, onMounted } from 'vue'
import { useQuasar } from 'quasar'
import { api, fmtDate } from '../lib.js'
import Breadcrumbs from '../components/Breadcrumbs.vue'
import PageHeader from '../components/PageHeader.vue'
import PageSkeleton from '../components/PageSkeleton.vue'
import AuthenticationReport from '../components/AuthenticationReport.vue'

// embedded: inside the setup flow (no breadcrumbs or page header; the actions sit in a bar). Emits loaded with the report.
const props = defineProps({ id: { type: [String, Number], required: true }, embedded: Boolean })
const emit = defineEmits(["loaded"])
const $q = useQuasar()
const r = ref(null)
const show = ref('draft')
const doc = ref(null)
const busy = ref(false)
const issueDialog = ref(false)
const issuing = ref(false)
const signatures = ref([])
const form = ref({ signatureId: null, reviewConfirmed: false, reviewNote: '' })

const shown = computed(() => (show.value === 'issued' && r.value.issued) || r.value.draft)
const docProps = computed(() => ({ report: shown.value, shirtTitle: r.value.shirtTitle, companyName: r.value.companyName,
  logoUrl: r.value.companyHasLogo ? `/api/companies/${r.value.companyId}/logo` : '',
  signatureUrl: show.value === 'issued' && r.value.hasSignature ? `/api/shirts/${props.id}/report/signature?v=${r.value.issue}` : '',
  signerName: show.value === 'issued' ? r.value.signerName : '', signerRole: show.value === 'issued' ? r.value.signerRole : '' }))
const previewOpen = ref(false)
const staging = ref(false) // inside the setup flow, the report is rendered out of sight while its PDF is made
const sigOptions = computed(() => signatures.value.map((s) => ({
  value: s.id, label: `${s.label}${s.signerName ? ` · ${s.signerName}` : ''}${s.signerRole ? `, ${s.signerRole}` : ''}`,
})))
const canIssue = computed(() => form.value.signatureId != null
  && (!r.value.reviewReasons.length || (form.value.reviewConfirmed && form.value.reviewNote.trim())))

async function load() {
  r.value = await api.get(`/api/shirts/${props.id}/report`)
  show.value = r.value.issued ? 'issued' : 'draft'
  emit('loaded', r.value)
}

async function openIssue() {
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
    $q.notify({ type: 'positive', icon: 'verified', message: `Issued as ${r.value.reference}.` })
  } catch (e) {
    $q.notify({ type: 'negative', message: e.message })
  } finally { issuing.value = false }
}

async function download() {
  busy.value = true
  try {
    const { imagesReady, pagesPdf, fileName } = await import('../pdf.js')
    if (props.embedded && !previewOpen.value) { staging.value = true; await nextTick() }
    const pages = doc.value.pages()
    for (const p of pages) await imagesReady(p)
    const ref = shown.value.summary.find((f) => f.label === 'Report reference')?.value
    const pdf = await pagesPdf(pages, `${r.value.companyName} · Authentication report ${r.value.issued && show.value === 'issued' ? r.value.reference : '(draft)'}`)
    pdf.save(`${fileName(r.value.shirtTitle)} - Authentication Report${show.value === 'issued' && ref ? ` ${ref}` : ' (draft)'}.pdf`)
  } catch (e) {
    $q.notify({ type: 'negative', message: `Couldn't make the PDF: ${e.message}` })
  } finally { busy.value = false; staging.value = false }
}

onMounted(load)
</script>

<style scoped>
.wp-rep-card { display: flex; align-items: center; gap: 16px; padding: 14px 18px; border: 1px solid var(--wp-line); border-radius: 12px; background: var(--wp-surface); }
.wp-rep-medal { flex: none; width: 56px; height: 56px; border-radius: 50%; display: grid; place-items: center; background: var(--q-primary); color: #fff;
  font-family: var(--wp-display, inherit); font-weight: 800; font-size: 22px; }
.wp-rep-medal.is-fail { background: #B3261E; }
.wp-rep-name { font-size: 16px; font-weight: 700; }
.wp-rep-meta { font-size: 12.5px; color: var(--wp-muted); }
.wp-rep-preview { background: #E9E6DD; }
.wp-rep-preview-bar { height: 48px; background: var(--wp-surface); border-bottom: 1px solid var(--wp-line); font-weight: 600; }
.wp-rep-preview-body { height: calc(100% - 48px); overflow: auto; padding: 24px; }
.wp-pdf-stage { position: absolute; left: 0; top: 0; width: 900px; pointer-events: none; z-index: 0; }
.wp-rep-bar { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; margin-bottom: 12px; }
.wp-pdf-overlay { position: fixed; inset: 0; z-index: 7000; background: var(--wp-bg, #F3EFE2); display: flex; flex-direction: column;
  align-items: center; justify-content: center; gap: 14px; font-weight: 600; color: var(--q-primary); }
</style>
