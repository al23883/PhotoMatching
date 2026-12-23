<template>
  <div class="page">
    <Breadcrumbs :items="[{ label: 'Shirts' }]" />
    <PageHeader icon="checkroom" title="Shirts"
      subtitle="Every shirt you're photo-matching. Open one to add photos, or to search for the games it was worn in.">
      <q-btn-toggle v-if="shirts.length" v-model="view" class="wp-view-toggle" unelevated no-caps toggle-color="primary"
        color="white" text-color="grey-7" :options="[
          { value: 'table', slot: 'table' },
          { value: 'grid', slot: 'grid' } ]">
        <template #table><q-icon name="view_list" /><q-tooltip>Table</q-tooltip></template>
        <template #grid><q-icon name="grid_view" /><q-tooltip>Grid</q-tooltip></template>
      </q-btn-toggle>
      <q-btn color="primary" unelevated icon="add" label="New Shirt" :to="companyPath('/shirts/new')" />
    </PageHeader>

    <PageSkeleton v-if="!loaded" variant="table" bare />
    <EmptyState v-else-if="!shirts.length" icon="checkroom" title="Add Your First Shirt"
      text="Add the shirt you want to photo-match, then upload photos of it from every side: front, back, both sides, sleeves and collar.">
      <q-btn color="primary" unelevated icon="add" label="New Shirt" :to="companyPath('/shirts/new')" />
    </EmptyState>

    <template v-else>
    <ListFilters v-model="filters" placeholder="Search player, club, season or number" :statuses="hasProgress ? progressOptions : []" :shown="shown.length" :total="shirts.length" />

    <EmptyState v-if="!shown.length" icon="search_off" title="No Shirts Match" text="Try fewer words, or a different status.">
      <q-btn outline color="primary" icon="close" label="Clear Filters" @click="clear" />
    </EmptyState>

    <!-- Table view (default). The shirt's name is a link that covers its whole line, so it opens in a new tab like any other. -->
    <q-table v-else-if="view === 'table'" class="wp-table wp-table--links" flat bordered :rows="shown" :columns="columns" row-key="id"
      :pagination="{ rowsPerPage: 10 }" :rows-per-page-options="[10, 25, 50, 0]"
      :visible-columns="$q.screen.lt.sm ? PHONE_COLUMNS : columns.map((c) => c.name)" :wrap-cells="$q.screen.lt.sm">
      <template #body-cell-title="props">
        <q-td :props="props"><router-link :to="shirtPath(props.row)" class="wp-stretch">{{ props.row.title }}</router-link></q-td>
      </template>
      <template #body-cell-club="props">
        <q-td :props="props">
          <div class="row items-center no-wrap">
            <ClubSwatch :club="props.row.club" class="q-mr-sm" />
            <span>{{ props.row.club || '—' }}</span>
          </div>
        </q-td>
      </template>
      <template #body-cell-number="props">
        <q-td :props="props">{{ props.row.squadNumber ? `#${props.row.squadNumber}` : '—' }}</q-td>
      </template>
      <template #body-cell-status="props">
        <q-td :props="props"><q-badge :color="statusOf(props.row).color">{{ statusOf(props.row).label }}</q-badge></q-td>
      </template>
      <template #body-cell-thumb="props">
        <q-td :props="props">
          <q-avatar size="42px" rounded class="wp-row-thumb">
            <img v-if="props.row.coverImageId" :src="apiUrl(`/api/shirt-images/${props.row.coverImageId}/file`)" />
            <q-icon v-else name="image" color="grey-5" />
          </q-avatar>
        </q-td>
      </template>
    </q-table>

    <!-- Grid view -->
    <div v-else class="row q-col-gutter-md">
      <div v-for="s in shown" :key="s.id" class="col-12 col-sm-6 col-md-4 col-lg-3 col-xl-2">
        <q-card class="cursor-pointer wp-stretch-in">
          <img v-if="s.coverImageId" :src="apiUrl(`/api/shirt-images/${s.coverImageId}/file`)" class="thumb" />
          <div v-else class="thumb flex flex-center text-grey-6"><q-icon name="image" size="48px" /></div>
          <q-card-section>
            <div class="text-subtitle1 text-weight-medium ellipsis"><router-link :to="shirtPath(s)" class="wp-stretch">{{ s.title }}</router-link></div>
            <div class="text-caption text-grey-5 row items-center no-wrap">
              <ClubSwatch v-if="s.club" :club="s.club" :size="13" class="q-mr-xs" />
              {{ [s.club, s.season, s.playerName, s.squadNumber && `#${s.squadNumber}`].filter(Boolean).join(' · ') || 'No details yet' }}
            </div>
            <div class="q-mt-sm">
              <q-badge :color="statusOf(s).color">{{ statusOf(s).label }}</q-badge>
              <span class="text-caption text-grey-5 q-ml-sm">{{ s.imageCount }} photos · {{ s.featureCount }} features</span>
            </div>
          </q-card-section>
        </q-card>
      </div>
    </div>
    </template>
  </div>
</template>

<script setup>
import { companyPath, apiUrl } from '../stores/companyAddress.js'
import { computed, ref, watch, onMounted } from 'vue'
import { api } from '../services/api.js'
import { useListFilters, matchesSearch } from '../composables/listFilters.js'
import { progressOf, progressOptions, progressOrder, shirtPath } from '../constants/shirtProgress.js'
import ClubSwatch from '../components/ClubSwatch.vue'
import ListFilters from '../components/ListFilters.vue'

const shirts = ref([])
const { filters, clear } = useListFilters('shirts')
const shown = computed(() => shirts.value.filter((s) => (!filters.status || s.progress === filters.status)
  && matchesSearch(filters.search, [s.title, s.club, s.season, s.kitType, s.playerName, s.squadNumber && `#${s.squadNumber}`])))

// Grid or table view, remembered across visits. Table is the default.
const view = ref(localStorage.getItem('wp-shirts-view') || 'table')
watch(view, (v) => localStorage.setItem('wp-shirts-view', v))
const columns = [
  { name: 'thumb', label: '', field: 'coverImageId', align: 'left', style: 'width: 58px' },
  { name: 'title', label: 'Shirt', field: 'title', align: 'left', sortable: true, classes: 'text-weight-medium' },
  { name: 'club', label: 'Club / Country', field: 'club', align: 'left', sortable: true },
  { name: 'season', label: 'Season', field: 'season', align: 'left', sortable: true },
  { name: 'kit', label: 'Kit', field: 'kitType', align: 'left', sortable: true },
  { name: 'player', label: 'Player', field: 'playerName', align: 'left', sortable: true },
  { name: 'number', label: 'No.', field: 'squadNumber', align: 'left', sortable: true },
  { name: 'status', label: 'Status', field: 'progress', align: 'left', sortable: true, sort: (a, b) => progressOrder(a) - progressOrder(b) },
]

// A phone has room for the photo, the name and the status; the rest is a tap away.
const PHONE_COLUMNS = ['thumb', 'title', 'status']

const fpColor = (s) => ({ Ready: 'positive', Building: 'info', Failed: 'negative' }[s] || 'grey-7')
const fpLabel = (s) => ({ Ready: 'Ready', Building: 'Analysing…', Failed: 'Needs attention' }[s] || 'Not analysed yet')

// Until the API is restarted with this version it doesn't send the progress: show the analysis status as before.
const hasProgress = computed(() => shirts.value.some((s) => s.progress))
const statusOf = (s) => (s.progress ? progressOf(s) : { label: fpLabel(s.fingerprintStatus), color: fpColor(s.fingerprintStatus) })

const loaded = ref(false)
async function load() { shirts.value = await api.get('/api/shirts'); loaded.value = true }
onMounted(load)
</script>
