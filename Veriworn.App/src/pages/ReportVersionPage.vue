<template>
  <!-- Administration > Issued Reports > one version of a report with its contents as issued, including replaced ones. The branding is today's. -->
  <div class="page">
    <PageHeader back="/admin/issued-reports" icon="history" :title="`${reference} · Version ${version}`"
      :tab-title="`Administration · ${reference} Version ${version}`" subtitle="The report’s contents as they were issued, shown in the company’s current branding.">
      <q-select v-if="versions.length > 1" :model-value="Number(version)" :options="versions" class="wp-field wp-version-pick" outlined dense emit-value map-options
        label="Version" @update:model-value="(n) => $router.replace(`/admin/issued-reports/${reference}/${n}`)" />
    </PageHeader>

    <EmptyState v-if="missing" icon="search_off" title="Version Not Found" text="This version can’t be opened. Its shirt may have been deleted since it was issued." />
    <PageSkeleton v-else-if="!v" bare />
    <template v-else>
      <q-banner rounded class="q-mb-md" :class="isLatest ? 'bg-green-1 text-green-10' : 'bg-amber-1 text-brown-10'">
        <template #avatar><q-icon :name="isLatest ? 'verified' : 'history'" /></template>
        <div class="text-weight-bold">{{ isLatest ? 'This is the latest version.' : `This version has been replaced. The latest is version ${latest}.` }}</div>
        <div>{{ v.report.headline }} · issued {{ fmtDate(signed?.issuedUtc || v.issuedUtc) }} · signed by {{ signed?.signerName }}{{ signed?.signerRole ? `, ${signed.signerRole}` : '' }}</div>
        <div v-if="!v.hasSignature" class="q-mt-xs">The signature picture for this version wasn’t kept, so the signer’s name is typed in its place.</div>
      </q-banner>
      <div class="wp-version-doc">
        <AuthenticationReport :report="v.report" :version="v.issue" :company-name="v.companyName" :logo-url="v.companyHasLogo ? `${base}/logo` : ''"
          :signature-url="v.hasSignature ? `${base}/signature` : ''" :signer-name="signed?.signerName || ''" :signer-role="signed?.signerRole || ''"
          :photo-src="photoSrc" :branding="reportBranding(v)" />
      </div>
    </template>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { api } from '../services/api.js'
import { reportBranding } from '../utils/branding.js'
import { fmtDate } from '../utils/lib.js'
import AuthenticationReport from '../components/AuthenticationReport.vue'

const props = defineProps({ reference: { type: String, required: true }, version: { type: String, required: true } })
const v = ref(null)
const missing = ref(false)
const base = `/api/admin/issued-reports/${encodeURIComponent(props.reference)}/versions/${props.version}`

const latest = computed(() => Math.max(...v.value.history.map((h) => h.issue)))
const isLatest = computed(() => v.value.issue === latest.value)
const signed = computed(() => v.value.history.find((h) => h.issue === v.value.issue))
const versions = computed(() => (v.value?.history || []).map((h) => ({ value: h.issue, label: `Version ${h.issue}` })))

// The evidence photos as this version showed them (as on the public verify page).
function photoSrc(n, side, mark, part) {
  const q = [mark && `mark=${mark.number}`, part && `part=${part.join(',')}`].filter(Boolean).join('&')
  return `${base}/photos/${n}/${side}${q ? `?${q}` : ''}`
}

onMounted(async () => { try { v.value = await api.get(base) } catch { missing.value = true } })
</script>

<style scoped>
.wp-version-pick { width: 150px; }
.wp-version-doc { overflow-x: auto; }
</style>
