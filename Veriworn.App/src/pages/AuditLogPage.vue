<template>
  <!-- Administration > Audit Log: what people have done on the site, newest first. Paged, sorted and filtered on the server. -->
  <div class="page">
    <PageHeader icon="manage_history" title="Audit Log" tab-title="Administration · Audit Log"
      subtitle="Who did what, for which company, and when. Click a line for its details and the developer information.">
      <q-btn outline color="primary" icon="refresh" label="Refresh" :loading="loading" @click="load" />
    </PageHeader>

    <q-card>
      <q-card-section class="wp-audit-filters">
        <q-input class="wp-field wp-audit-search" outlined dense clearable debounce="350" v-model="filters.search" placeholder="Search user, company, action, shirt or IP">
          <template #prepend><q-icon name="search" /></template>
        </q-input>
        <q-select class="wp-field" outlined dense clearable emit-value map-options options-dense v-model="filters.companyId" :options="companies" label="Company" />
        <q-select class="wp-field" outlined dense clearable emit-value map-options options-dense v-model="filters.area" :options="auditAreas" label="Area" />
        <q-input class="wp-field" outlined dense clearable stack-label type="date" v-model="filters.from" label="From" />
        <q-input class="wp-field" outlined dense clearable stack-label type="date" v-model="filters.to" label="To" />
        <div class="wp-audit-toggles">
          <q-toggle v-model="filters.failedOnly" label="Failed Only" />
          <q-toggle v-model="filters.hidePageViews" label="Hide Page Views" />
        </div>
      </q-card-section>

      <q-table flat class="wp-table wp-table--click" :rows="rows" :columns="columns" row-key="id" :loading="loading" v-model:pagination="pagination"
        :rows-per-page-options="[25, 50, 100]" binary-state-sort :no-data-label="filtered ? 'Nothing matches.' : 'Nothing has been recorded yet.'"
        @request="onRequest" @row-click="(e, row) => (selected = row)">
        <template #body-cell-user="p">
          <q-td :props="p">
            <div>{{ p.row.userName || p.row.userEmail || '—' }}</div>
            <div v-if="p.row.userName" class="text-caption text-grey-7">{{ p.row.userEmail }}</div>
          </q-td>
        </template>
        <template #body-cell-action="p">
          <q-td :props="p">
            <div class="text-weight-medium">
              {{ p.row.action }}
              <q-badge v-if="!p.row.succeeded" color="negative" class="q-ml-xs">Failed</q-badge>
              <q-badge v-if="p.row.count > 1" color="grey-7" class="q-ml-xs">×{{ p.row.count }}<q-tooltip>Done {{ p.row.count }} times in a row, last at {{ fmtDateSeconds(p.row.lastUtc) }}</q-tooltip></q-badge>
            </div>
            <div v-if="p.row.subject || p.row.outcome" class="text-caption text-grey-7">{{ [p.row.subject, p.row.outcome].filter(Boolean).join(' · ') }}</div>
          </q-td>
        </template>
        <template #body-cell-area="p">
          <q-td :props="p" class="no-wrap"><q-icon :name="auditArea(p.row.area).icon" size="18px" color="grey-7" class="q-mr-xs" />{{ auditArea(p.row.area).label }}</q-td>
        </template>
        <template #body-cell-open="p">
          <q-td :props="p"><q-btn flat dense round size="sm" color="grey-8" icon="info" :aria-label="`Details of ${p.row.action}`" @click.stop="selected = p.row"><q-tooltip>Details</q-tooltip></q-btn></q-td>
        </template>
      </q-table>
    </q-card>

    <AuditDetailsDialog :entry="selected" @close="selected = null" />
  </div>
</template>

<script setup>
import { ref, reactive, computed, watch, onMounted } from 'vue'
import { api } from '../services/api.js'
import { alphabetical, fmtDateSeconds } from '../utils/lib.js'
import { auditAreas, auditArea } from '../constants/auditAreas.js'
import AuditDetailsDialog from '../components/AuditDetailsDialog.vue'

const rows = ref([])
const loading = ref(false)
const selected = ref(null) // the entry whose details are open
const companies = ref([])
const filters = reactive({ search: '', companyId: null, area: null, from: '', to: '', failedOnly: false, hidePageViews: false })
const filtered = computed(() => Object.values(filters).some(Boolean))
const pagination = ref({ page: 1, rowsPerPage: 25, rowsNumber: 0, sortBy: 'createdUtc', descending: true })
const columns = [
  { name: 'createdUtc', label: 'Date & Time', field: 'createdUtc', align: 'left', sortable: true, format: fmtDateSeconds },
  { name: 'company', label: 'Company', field: (r) => r.companyName || '—', align: 'left', sortable: true },
  { name: 'user', label: 'User', field: 'userEmail', align: 'left', sortable: true },
  { name: 'action', label: 'Action', field: 'action', align: 'left', sortable: true, style: 'white-space: normal; min-width: 260px' },
  { name: 'area', label: 'Area', field: 'area', align: 'left', sortable: true },
  { name: 'ipAddress', label: 'IP Address', field: (r) => r.ipAddress || '—', align: 'left', sortable: true },
  { name: 'open', label: '', field: 'id', align: 'right', style: 'width: 48px' },
]

// A day as picked is the person's own day; the server works in UTC. "To" includes the whole of its day.
function dayStart(day, plus = 0) {
  const [y, m, d] = day.split('-').map(Number)
  return new Date(y, m - 1, d + plus).toISOString()
}

let seq = 0
async function load() {
  const p = pagination.value
  const qs = new URLSearchParams({ page: p.page, pageSize: p.rowsPerPage, descending: p.descending })
  if (p.sortBy) qs.set('sortBy', p.sortBy)
  for (const k of ['search', 'companyId', 'area', 'failedOnly', 'hidePageViews']) if (filters[k]) qs.set(k, filters[k])
  if (filters.from) qs.set('from', dayStart(filters.from))
  if (filters.to) qs.set('to', dayStart(filters.to, 1))
  const mine = ++seq
  loading.value = true
  try {
    const r = await api.get(`/api/admin/audit-log?${qs}`)
    // A slower answer to an earlier search never replaces a newer one.
    if (mine !== seq) return
    rows.value = r.items
    p.rowsNumber = r.total
  } catch { /* api() already shows the error */ } finally { if (mine === seq) loading.value = false }
}
function onRequest({ pagination: p }) {
  Object.assign(pagination.value, { page: p.page, rowsPerPage: p.rowsPerPage, sortBy: p.sortBy, descending: p.descending })
  load()
}
watch(filters, () => { pagination.value.page = 1; load() })

onMounted(async () => {
  load()
  try { companies.value = alphabetical((await api.get('/api/admin/companies')).map((c) => ({ value: c.id, label: c.name }))) } catch { /* the other filters still work */ }
})
</script>

<style scoped>
.wp-audit-filters { display: flex; flex-wrap: wrap; align-items: center; gap: 12px; }
.wp-audit-filters .wp-field { flex: 1 1 150px; min-width: 0; }
.wp-audit-toggles { display: flex; flex-wrap: wrap; gap: 4px 16px; flex: 1 1 100%; margin-left: -8px; }
.wp-audit-filters .wp-audit-search { flex: 2 1 240px; }
</style>
