<template>
  <div class="page">
    <Breadcrumbs :items="[{ label: 'Results' }]" />
    <PageHeader icon="fact_check" title="Results"
      subtitle="Every photo-library search you've run. Open one to see the games it found and the evidence." />

    <PageSkeleton v-if="!loaded" variant="table" bare />
    <EmptyState v-else-if="!runs.length" icon="fact_check" title="No Results Yet"
      text="Open a shirt and choose Search Library to search a photo library for the games it was worn in. Each search shows up here with its results.">
      <q-btn color="primary" unelevated icon="checkroom" label="Go To Shirts" :to="companyPath('/shirts')" />
    </EmptyState>

    <!-- Compact list: the shirt first, then status and matches. Everything else is in the details popup. -->
    <template v-else>
    <ListFilters v-model="filters" placeholder="Search shirt or results number" :statuses="STATUSES" :shown="shown.length" :total="runs.length" />
    <EmptyState v-if="!shown.length" icon="search_off" title="No Results Match" text="Try fewer words, or a different status.">
      <q-btn outline color="primary" icon="close" label="Clear Filters" @click="clear" />
    </EmptyState>
    <q-table v-else :wrap-cells="$q.screen.lt.sm" :visible-columns="$q.screen.lt.sm ? PHONE_COLUMNS : columns.map((c) => c.name)" :rows="shown" :columns="columns" row-key="id" flat bordered class="wp-table wp-table--links"
             :pagination="{ rowsPerPage: 10 }" :rows-per-page-options="[10, 25, 50, 0]">
      <template #body-cell-thumb="p">
        <q-td :props="p" style="width: 56px">
          <router-link :to="companyPath(`/shirts/${p.row.shirtId}/setup/details`)" class="wp-above" :aria-label="`Open the shirt: ${p.row.shirtTitle}`">
            <q-avatar size="40px" rounded class="wp-row-thumb">
              <img v-if="p.row.shirtCoverImageId" :src="apiUrl(`/api/shirt-images/${p.row.shirtCoverImageId}/file`)" />
              <q-icon v-else name="checkroom" color="grey-5" />
            </q-avatar>
            <q-tooltip>Open the shirt</q-tooltip>
          </router-link>
        </q-td>
      </template>
      <template #body-cell-shirt="p">
        <q-td :props="p">
          <router-link :to="companyPath(`/shirts/${p.row.shirtId}/setup/details`)" class="wp-runs-shirt wp-above">{{ p.row.shirtTitle }}</router-link>
          <div class="text-caption text-grey-7"><router-link :to="companyPath(`/results/${p.row.id}`)" class="wp-stretch">Results #{{ p.row.id }}</router-link> · {{ fmtDay(p.row.createdUtc) }}</div>
        </q-td>
      </template>
      <template #body-cell-status="p">
        <q-td :props="p">
          <q-badge :color="statusColor(p.value)">{{ p.value }}</q-badge>
          <q-spinner-dots v-if="!finished(p.row)" color="primary" size="16px" class="q-ml-xs" />
        </q-td>
      </template>
      <template #body-cell-matches="p">
        <q-td :props="p">
          <span v-if="finished(p.row)" :class="p.value ? 'text-weight-bold text-primary' : 'text-grey-6'">{{ p.value }}</span>
          <span v-else class="text-grey-5">—</span>
        </q-td>
      </template>
      <template #body-cell-actions="p">
        <q-td :props="p" class="text-right no-wrap">
          <DetailsButton class="q-mr-xs wp-above" @click="details = p.row" />
          <q-btn flat round dense size="sm" icon="chevron_right" color="primary" class="wp-above" aria-label="Open the results" :to="companyPath(`/results/${p.row.id}`)"><q-tooltip>Open the results</q-tooltip></q-btn>
        </q-td>
      </template>
    </q-table>
    </template>

    <!-- Details popup -->
    <q-dialog :model-value="!!details" @update:model-value="(v) => { if (!v) details = null }">
      <q-card v-if="details" class="wp-form-card" style="width: 480px; max-width: 94vw">
        <div class="wp-form-head">
          <div class="row items-center no-wrap" style="gap: 12px; min-width: 0">
            <q-avatar size="56px" rounded class="wp-row-thumb">
              <img v-if="details.shirtCoverImageId" :src="apiUrl(`/api/shirt-images/${details.shirtCoverImageId}/file`)" />
              <q-icon v-else name="checkroom" color="grey-5" />
            </q-avatar>
            <div style="min-width: 0">
              <div class="wp-form-title ellipsis">{{ details.shirtTitle }}</div>
              <div class="wp-form-sub">Results #{{ details.id }}<span v-if="details.shirtDetails"> · {{ details.shirtDetails }}</span></div>
            </div>
          </div>
          <q-btn flat round dense icon="close" class="wp-form-close" v-close-popup />
        </div>
        <q-card-section class="wp-form-body">
          <div class="row items-center q-mb-md">
            <q-badge :color="statusColor(details.status)" class="q-mr-sm">{{ details.status }}</q-badge>
            <!-- The status message only adds something while a search is running or if it failed (not "Finished."). -->
            <span v-if="details.status !== 'Completed'" class="text-caption text-grey-7">{{ details.statusMessage }}</span>
          </div>
          <div class="wp-runs-facts">
            <div><span>Photos searched</span><b>{{ details.totalImages }}</b></div>
            <div><span>Possible sightings</span><b>{{ details.candidateCount }}</b></div>
            <div><span>Matches and probable matches</span><b>{{ details.matches }}</b></div>
            <div><span>Started</span><b>{{ fmtDate(details.createdUtc) }}</b></div>
            <div v-if="details.finishedUtc"><span>Finished</span><b>{{ fmtDate(details.finishedUtc) }}</b></div>
            <div><span>Cost</span><b>{{ details.costUsd ? `$${Number(details.costUsd).toFixed(2)}` : '—' }}<span v-if="details.economy" class="text-weight-regular text-grey-7"> · economy</span></b></div>
          </div>
        </q-card-section>
        <div class="wp-form-actions">
          <q-btn flat icon="checkroom" label="Open Shirt" :to="companyPath(`/shirts/${details.shirtId}/setup/details`)" />
          <q-btn v-if="details.status === 'Completed'" flat icon="edit_note" label="Report Builder" :to="companyPath(`/results/${details.id}/builder`)" />
          <q-btn color="primary" unelevated icon="fact_check" label="Open Results" :to="companyPath(`/results/${details.id}`)" />
        </div>
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
import { companyPath, apiUrl } from '../stores/companyAddress.js'
import { computed, ref, onMounted, onUnmounted } from 'vue'
import DetailsButton from '../components/DetailsButton.vue'
import ListFilters from '../components/ListFilters.vue'
import { useListFilters, matchesSearch } from '../composables/listFilters.js'
import { api } from '../services/api.js'
import { fmtDate } from '../utils/lib.js'

const runs = ref([])
const loaded = ref(false)
const STATUSES = [{ value: 'Completed', label: 'Completed' }, { value: 'Failed', label: 'Failed' }, { value: 'InProgress', label: 'In progress' }]
const { filters, clear } = useListFilters('results')
const shown = computed(() => runs.value.filter((r) => (!filters.status || filters.status === (finished(r) ? r.status : 'InProgress'))
  && matchesSearch(filters.search, [r.shirtTitle, r.shirtDetails, `#${r.id}`])))
const details = ref(null)
// A phone has room for the photo, the shirt and the status; the rest is a tap away.
const PHONE_COLUMNS = ['thumb', 'shirt', 'status']
const columns = [
  { name: 'thumb', label: '', field: 'shirtCoverImageId', align: 'left' },
  { name: 'shirt', label: 'Shirt', field: 'shirtTitle', align: 'left', sortable: true },
  { name: 'status', label: 'Status', field: 'status', align: 'left', sortable: true },
  { name: 'matches', label: 'Matches', field: 'matches', align: 'center', sortable: true },
  { name: 'actions', label: '', field: 'id', align: 'right' },
]
const statusColor = (s) => ({ Completed: 'positive', Failed: 'negative', Queued: 'grey-7' }[s] || 'info')
const finished = (r) => r.status === 'Completed' || r.status === 'Failed'
const fmtDay = (d) => (d ? new Date(d).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' }) : '')

let timer
async function load() {
  runs.value = await api.get('/api/runs')
  loaded.value = true
  // Keep an open popup up to date while a search is still running.
  if (details.value) details.value = runs.value.find((r) => r.id === details.value.id) || details.value
}
onMounted(() => { load(); timer = setInterval(load, 5000) })
onUnmounted(() => clearInterval(timer))
</script>

<style scoped>
.wp-runs-shirt { font-weight: 600; color: var(--wp-text); text-decoration: none; }
.wp-runs-shirt:hover { color: var(--q-primary); text-decoration: underline; }
.wp-runs-facts { display: flex; flex-direction: column; }
.wp-runs-facts > div { display: flex; justify-content: space-between; gap: 16px; padding: 8px 0; border-bottom: 1px solid var(--wp-line); font-size: 14px; }
.wp-runs-facts > div:last-child { border-bottom: none; }
.wp-runs-facts span:first-child { color: var(--wp-muted); }
.wp-runs-facts b { text-align: right; font-weight: 400; color: var(--wp-text); }
</style>
