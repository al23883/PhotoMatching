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
      <template #body-cell-grade="props">
        <q-td :props="props"><GradeBadge v-if="props.row.issuedHeadline" :headline="props.row.issuedHeadline" /></q-td>
      </template>
      <template #body-cell-thumb="props">
        <q-td :props="props">
          <q-avatar size="50px" rounded class="wp-row-thumb">
            <img v-if="props.row.coverImageId" :src="apiUrl(`/api/shirt-images/${props.row.coverImageId}/file`)" />
            <q-icon v-else name="image" color="grey-5" />
          </q-avatar>
        </q-td>
      </template>
    </q-table>

    <!-- Grid view -->
    <div v-else class="row q-col-gutter-md">
      <div v-for="s in shown" :key="s.id" class="col-12 col-sm-6 col-md-4 col-lg-3 col-xl-2">
        <q-card class="cursor-pointer wp-stretch-in wp-shirt-card">
          <div class="wp-shirt-card-photo">
            <img v-if="s.coverImageId" :src="apiUrl(`/api/shirt-images/${s.coverImageId}/file`)" alt="" loading="lazy" />
            <q-icon v-else name="checkroom" size="64px" />
            <GradeBadge v-if="s.issuedHeadline" :headline="s.issuedHeadline" large class="wp-shirt-card-grade" />
          </div>
          <q-card-section>
            <div class="text-subtitle1 text-weight-medium ellipsis"><router-link :to="shirtPath(s)" class="wp-stretch">{{ s.title }}</router-link></div>
            <div class="text-caption text-grey-5 row items-center no-wrap">
              <ClubSwatch v-if="s.club" :club="s.club" :size="13" class="q-mr-xs" />
              {{ [s.club, s.season, s.playerName, s.squadNumber && `#${s.squadNumber}`].filter(Boolean).join(' · ') || 'No details yet' }}
            </div>
            <div class="q-mt-sm">
              <q-badge :color="statusOf(s).color">{{ statusOf(s).label }}</q-badge>
              <span class="text-caption text-grey-5 q-ml-sm">{{ s.issuedReference || `${s.imageCount} ${s.imageCount === 1 ? 'photo' : 'photos'}` }}</span>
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
import { splitHeadline } from '../constants/gradingGuide.js'
import GradeBadge from '../components/GradeBadge.vue'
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
  { name: 'thumb', label: '', field: 'coverImageId', align: 'left', style: 'width: 66px' },
  { name: 'title', label: 'Shirt', field: 'title', align: 'left', sortable: true, classes: 'text-weight-medium' },
  { name: 'club', label: 'Club / Country', field: 'club', align: 'left', sortable: true },
  { name: 'season', label: 'Season', field: 'season', align: 'left', sortable: true },
  { name: 'kit', label: 'Kit', field: 'kitType', align: 'left', sortable: true },
  { name: 'player', label: 'Player', field: 'playerName', align: 'left', sortable: true },
  { name: 'number', label: 'No.', field: 'squadNumber', align: 'left', sortable: true },
  { name: 'grade', label: 'Grade', field: (s) => gradeOrder(s.issuedHeadline), align: 'left', sortable: true },
  { name: 'status', label: 'Status', field: 'progress', align: 'left', sortable: true, sort: (a, b) => progressOrder(a) - progressOrder(b) },
]

// A phone has room for the photo, the name and the status; the rest is a tap away.
const PHONE_COLUMNS = ['thumb', 'title', 'grade', 'status']
// Highest grade first or last, with shirts not issued yet below them all.
function gradeOrder(headline) {
  const { grade } = splitHeadline(headline)
  return grade.includes('★') ? 11 : grade === 'A' ? 1 : Number(grade) || 0
}

const fpColor = (s) => ({ Ready: 'positive', Building: 'info', Failed: 'negative' }[s] || 'grey-7')
const fpLabel = (s) => ({ Ready: 'Ready', Building: 'Analysing…', Failed: 'Needs attention' }[s] || 'Not analysed yet')

// Until the API is restarted with this version it doesn't send the progress: show the analysis status as before.
const hasProgress = computed(() => shirts.value.some((s) => s.progress))
const statusOf = (s) => (s.progress ? progressOf(s) : { label: fpLabel(s.fingerprintStatus), color: fpColor(s.fingerprintStatus) })

const loaded = ref(false)
async function load() { shirts.value = await api.get('/api/shirts'); loaded.value = true }
onMounted(load)
</script>

<style scoped>
.wp-shirt-card { height: 100%; }
.wp-shirt-card-photo { position: relative; display: grid; place-items: center; height: 270px; overflow: hidden; border-radius: 15px 15px 0 0; background: linear-gradient(160deg, var(--wp-surface-2), color-mix(in srgb, var(--wp-lime) 14%, #fff));
  color: color-mix(in srgb, var(--wp-lime) 45%, #fff); }
.wp-shirt-card-photo img { width: 100%; height: 100%; object-fit: cover; transition: transform .45s cubic-bezier(.2, .8, .2, 1); }
.wp-shirt-card:hover .wp-shirt-card-photo img { transform: scale(1.05); }
.wp-shirt-card-grade { position: absolute; right: 12px; bottom: 12px; box-shadow: 0 6px 18px rgba(0, 0, 0, .35); }
@media (prefers-reduced-motion: reduce) { .wp-shirt-card-photo img { transition: none; } .wp-shirt-card:hover .wp-shirt-card-photo img { transform: none; } }
</style>
