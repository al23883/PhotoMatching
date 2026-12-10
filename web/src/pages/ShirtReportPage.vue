<template>
  <!--
    A shirt's authentication report (grading spec section 5). The draft is always rebuilt from the current grading
    answers and photos; signing off freezes it as the issued report, under a reference that never changes.
  -->
  <div class="page" v-if="r">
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

    <q-banner v-if="r.blockers.length" rounded class="q-mb-md bg-orange-1 text-orange-10">
      <template #avatar><q-icon name="rule" /></template>
      <div v-for="(b, n) in r.blockers" :key="n">{{ b }}</div>
      <template #action><q-btn flat color="primary" label="Open Grading" :to="`/shirts/${id}`" /></template>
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

    <AuthenticationReport ref="doc" :report="shown" :shirt-title="r.shirtTitle" :company-name="r.companyName"
      :logo-url="r.companyHasLogo ? `/api/companies/${r.companyId}/logo` : ''"
      :signature-url="show === 'issued' && r.hasSignature ? `/api/shirts/${id}/report/signature?v=${r.issue}` : ''"
      :signer-name="show === 'issued' ? r.signerName : ''" :signer-role="show === 'issued' ? r.signerRole : ''" />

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
import { ref, computed, onMounted } from 'vue'
import { useQuasar } from 'quasar'
import { api, fmtDate } from '../lib.js'
import Breadcrumbs from '../components/Breadcrumbs.vue'
import PageHeader from '../components/PageHeader.vue'
import PageSkeleton from '../components/PageSkeleton.vue'
import AuthenticationReport from '../components/AuthenticationReport.vue'

const props = defineProps({ id: { type: [String, Number], required: true } })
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
const sigOptions = computed(() => signatures.value.map((s) => ({
  value: s.id, label: `${s.label}${s.signerName ? ` · ${s.signerName}` : ''}${s.signerRole ? `, ${s.signerRole}` : ''}`,
})))
const canIssue = computed(() => form.value.signatureId != null
  && (!r.value.reviewReasons.length || (form.value.reviewConfirmed && form.value.reviewNote.trim())))

async function load() {
  r.value = await api.get(`/api/shirts/${props.id}/report`)
  show.value = r.value.issued ? 'issued' : 'draft'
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
    const pages = doc.value.pages()
    for (const p of pages) await imagesReady(p)
    const ref = shown.value.summary.find((f) => f.label === 'Report reference')?.value
    const pdf = await pagesPdf(pages, `${r.value.companyName} · Authentication report ${r.value.issued && show.value === 'issued' ? r.value.reference : '(draft)'}`)
    pdf.save(`${fileName(r.value.shirtTitle)} - Authentication Report${show.value === 'issued' && ref ? ` ${ref}` : ' (draft)'}.pdf`)
  } catch (e) {
    $q.notify({ type: 'negative', message: `Couldn't make the PDF: ${e.message}` })
  } finally { busy.value = false }
}

onMounted(load)
</script>

<style scoped>
.wp-pdf-overlay { position: fixed; inset: 0; z-index: 7000; background: var(--wp-bg, #F3EFE2); display: flex; flex-direction: column;
  align-items: center; justify-content: center; gap: 14px; font-weight: 600; color: var(--q-primary); }
</style>
