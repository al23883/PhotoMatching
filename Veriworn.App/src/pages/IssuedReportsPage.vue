<template>
  <!-- Administration > Issued Reports: a row per shirt, which opens to a grid of every version issued for it. -->
  <div class="page">
    <PageHeader icon="verified" title="Issued Reports" tab-title="Administration · Issued Reports"
      subtitle="Every report that has been signed off and issued. Click a shirt to see its versions, then open any of them as it was issued." />

    <PageSkeleton v-if="!loaded" variant="table" bare />
    <EmptyState v-else-if="!reports.length" icon="verified" title="No Reports Issued Yet" text="A report appears here as soon as it is signed off and issued." />
    <q-card v-else>
      <q-card-section>
        <q-input class="wp-field wp-issued-search" outlined dense clearable v-model="search" placeholder="Search shirt, company, reference or signer">
          <template #prepend><q-icon name="search" /></template>
        </q-input>
      </q-card-section>
      <q-table flat class="wp-table wp-table--click" :rows="reports" :columns="columns" row-key="reference" v-model:expanded="expanded"
        :filter="search" :filter-method="match" :pagination="{ rowsPerPage: 25, sortBy: 'lastIssuedUtc', descending: true }"
        :rows-per-page-options="[10, 25, 50, 0]" no-results-label="No issued reports match your search.">
        <template #body="p">
          <q-tr :props="p" @click="p.expand = !p.expand">
            <q-td v-for="c in p.cols" :key="c.name" :props="p">
              <q-btn v-if="c.name === 'open'" flat dense round size="sm" :icon="p.expand ? 'expand_less' : 'expand_more'" :aria-expanded="p.expand"
                :aria-label="`${p.expand ? 'Hide' : 'Show'} the versions of ${p.row.reference}`" @click.stop="p.expand = !p.expand" />
              <template v-else-if="c.name === 'shirt'">
                <div class="row items-center no-wrap">
                  <q-avatar size="42px" rounded class="wp-row-thumb q-mr-md">
                    <img v-if="p.row.hasPhoto" :src="`/api/admin/issued-reports/${p.row.shirtId}/photo`" loading="lazy" alt="" />
                    <q-icon v-else name="checkroom" color="grey-5" />
                  </q-avatar>
                  <div>
                    <div class="text-weight-medium">{{ shirtName(p.row) }}</div>
                    <div class="text-caption text-grey-7">Shirt ID {{ p.row.shirtId }}</div>
                  </div>
                </div>
              </template>
              <q-btn v-else-if="c.name === 'view'" v-show="p.row.shirtTitle" flat dense round size="sm" color="grey-8" icon="open_in_new"
                :aria-label="`Open the latest version of ${p.row.reference}`" :href="`/verify/${p.row.reference}`" target="_blank" @click.stop><q-tooltip>Open The Latest Version</q-tooltip></q-btn>
              <template v-else>{{ c.value }}</template>
            </q-td>
          </q-tr>
          <tr v-if="p.expand" class="wp-issued-child">
            <td :colspan="p.cols.length">
              <q-table flat bordered dense hide-bottom class="wp-table" :class="{ 'wp-table--click': p.row.shirtTitle }" :rows="p.row.versions" :columns="versionColumns" row-key="version" :pagination="{ rowsPerPage: 0 }"
                @row-click="(e, v) => p.row.shirtTitle && $router.push(versionPath(p.row, v))">
                <template #body-cell-version="v">
                  <q-td :props="v">Version {{ v.value }}<q-badge v-if="v.value === p.row.latestVersion" color="positive" class="q-ml-sm">Latest</q-badge></q-td>
                </template>
                <template #body-cell-open="v">
                  <q-td :props="v"><q-btn v-if="p.row.shirtTitle" flat dense no-caps size="sm" color="grey-8" icon="visibility" label="Open"
                    :aria-label="`Open version ${v.row.version} of ${p.row.reference}`" :to="versionPath(p.row, v.row)" @click.stop /></q-td>
                </template>
              </q-table>
            </td>
          </tr>
        </template>
      </q-table>
    </q-card>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { api } from '../services/api.js'
import { fmtDate } from '../utils/lib.js'

const reports = ref([])
const loaded = ref(false)
const expanded = ref([])
const search = ref('')

// A deleted shirt's report went with it: only its line in the log is left, so there is nothing to open.
const versionPath = (r, v) => `/admin/issued-reports/${r.reference}/${v.version}`
const shirtName = (r) => r.shirtTitle || 'Deleted shirt'
const columns = [
  { name: 'open', label: '', field: 'reference', align: 'left', style: 'width: 48px' },
  { name: 'shirt', label: 'Shirt', field: shirtName, align: 'left', sortable: true, style: 'white-space: normal; min-width: 260px' },
  { name: 'reference', label: 'Reference', field: 'reference', align: 'left', sortable: true },
  { name: 'company', label: 'Company', field: (r) => r.companyName || 'Deleted company', align: 'left', sortable: true },
  { name: 'latestVersion', label: 'Version', field: 'latestVersion', align: 'right', sortable: true },
  { name: 'lastIssuedUtc', label: 'Last Issued', field: 'lastIssuedUtc', align: 'left', sortable: true, format: (v) => fmtDate(v) },
  { name: 'view', label: '', field: 'reference', align: 'right', style: 'width: 48px' },
]
const versionColumns = [
  { name: 'version', label: 'Version', field: 'version', align: 'left', sortable: true },
  { name: 'issuedUtc', label: 'Issued', field: 'issuedUtc', align: 'left', sortable: true, format: (v) => fmtDate(v) },
  { name: 'result', label: 'Result', field: (v) => v.result || '—', align: 'left' },
  { name: 'signerName', label: 'Signed By', field: 'signerName', align: 'left', sortable: true },
  { name: 'issuedBy', label: 'Account', field: (v) => v.issuedBy || '—', align: 'left', sortable: true },
  { name: 'open', label: '', field: 'version', align: 'right' },
]
function match(rows, term) {
  const t = (term || '').trim().toLowerCase()
  return rows.filter((r) => [shirtName(r), r.companyName, r.reference, String(r.shirtId), ...r.versions.flatMap((v) => [v.signerName, v.issuedBy])]
    .some((v) => (v || '').toLowerCase().includes(t)))
}

onMounted(async () => { reports.value = await api.get('/api/admin/issued-reports'); loaded.value = true })
</script>

<style scoped>
.wp-issued-search { width: 380px; max-width: 100%; }
.wp-issued-child > td { height: auto; padding: 6px 16px 18px 64px; background: var(--wp-surface-2); cursor: default; white-space: normal; }
.wp-issued-child :deep(.wp-table:not(.wp-table--click) tbody tr) { cursor: default; }
.wp-issued-child :deep(.q-table td) { height: 42px; }
@media (max-width: 599px) { .wp-issued-child > td { padding-left: 16px; } }
</style>
