<template>
  <!--
    Public verification (grading spec section 10): anyone can enter a report reference and see the issued report:
    grade, result, evidence photos and sign-off. No sign-in needed. Re-grades show the current issue and the history.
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
        <div class="text-weight-bold">{{ v.reference }} is a genuine report issued by {{ v.companyName }}.</div>
        <div>{{ v.report.headline }} · issued {{ fmtDay(v.issuedUtc) }} · version {{ v.issue }}<span v-if="v.issue > 1">, which replaces the earlier ones</span>.</div>
      </q-banner>

      <q-list v-if="v.history.length > 1" bordered separator dense class="rounded-borders q-mt-md bg-white">
        <q-item-label header>History of this reference</q-item-label>
        <q-item v-for="h in v.history" :key="h.issue">
          <q-item-section>
            <q-item-label>Version {{ h.issue }}: {{ h.headline }}</q-item-label>
            <q-item-label caption>{{ fmtDay(h.issuedUtc) }} · {{ h.signerName }}{{ h.signerRole ? `, ${h.signerRole}` : '' }}</q-item-label>
          </q-item-section>
          <q-item-section side v-if="h.issue === v.issue"><q-badge color="positive">Current</q-badge></q-item-section>
        </q-item>
      </q-list>

      <div class="q-mt-lg wp-verify-doc">
        <AuthenticationReport :report="v.report" :version="v.issue" :company-name="v.companyName" shirt-title=""
          :logo-url="v.companyHasLogo ? `${base}/logo` : ''" :signature-url="`${base}/signature`"
          :signer-name="signer.name" :signer-role="signer.role" :photo-src="photoSrc" :branding="reportBranding(v)" />
      </div>
    </template>
  </div>
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import { useRouter } from 'vue-router'
import AuthenticationReport from '../components/AuthenticationReport.vue'
import { reportBranding } from '../utils/branding.js'
import { setTabTitle } from '../utils/lib.js'

const props = defineProps({ reference: { type: String, default: '' } })
const router = useRouter()
const entered = ref(props.reference || '')
const v = ref(null)
const loading = ref(false)
const notFound = ref(false)

const base = computed(() => `/api/verify/${encodeURIComponent(v.value?.reference || '')}`)
// An issued evidence photo: its whole crop, or (part) the close-up of one feature in it.
function photoSrc(n, side, mark, part) {
  const q = [mark && `mark=${mark.number}`, part && `part=${part.join(',')}`].filter(Boolean).join('&')
  return `${base.value}/photos/${n}/${side}${q ? `?${q}` : ''}`
}
const signer = computed(() => {
  const h = v.value?.history?.find((x) => x.issue === v.value.issue)
  return { name: h?.signerName || '', role: h?.signerRole || '' }
})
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
}

watch(() => props.reference, (r) => { entered.value = r || ''; load(r) }, { immediate: true })
</script>

<style scoped>
.wp-verify { max-width: 860px; margin: 0 auto; padding: 32px 16px 64px; }
.wp-verify-doc { overflow-x: auto; }
</style>
