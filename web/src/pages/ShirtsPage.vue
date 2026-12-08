<template>
  <div class="page">
    <Breadcrumbs :items="[{ label: 'Shirts' }]" />
    <PageHeader eyebrow="Collection" icon="checkroom" title="Shirts"
      subtitle="Every shirt you're photo-matching. Open one to add photos, or to search for the games it was worn in.">
      <q-btn-toggle v-if="shirts.length" v-model="view" class="wp-view-toggle" unelevated no-caps toggle-color="primary"
        color="white" text-color="grey-7" :options="[
          { value: 'table', slot: 'table' },
          { value: 'grid', slot: 'grid' } ]">
        <template #table><q-icon name="view_list" /><q-tooltip>Table</q-tooltip></template>
        <template #grid><q-icon name="grid_view" /><q-tooltip>Grid</q-tooltip></template>
      </q-btn-toggle>
      <q-btn color="primary" unelevated icon="add" label="New Shirt" @click="dialog = true" />
    </PageHeader>

    <PageSkeleton v-if="!loaded" variant="table" bare />
    <EmptyState v-else-if="!shirts.length" icon="checkroom" title="Add Your First Shirt"
      text="Add the shirt you want to photo-match, then upload photos of it from every side: front, back, both sides, sleeves and collar.">
      <q-btn color="primary" unelevated icon="add" label="New Shirt" @click="dialog = true" />
    </EmptyState>

    <!-- Table view (default) -->
    <q-table v-else-if="view === 'table'" class="wp-table wp-table--click" flat bordered :rows="shirts" :columns="columns" row-key="id"
      :pagination="{ rowsPerPage: 10 }" :rows-per-page-options="[10, 25, 50, 0]"
      @row-click="(e, row) => $router.push(`/shirts/${row.id}`)">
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
        <q-td :props="props"><q-badge :color="fpColor(props.row.fingerprintStatus)">{{ fpLabel(props.row.fingerprintStatus) }}</q-badge></q-td>
      </template>
      <template #body-cell-thumb="props">
        <q-td :props="props">
          <q-avatar size="42px" rounded class="wp-row-thumb">
            <img v-if="props.row.coverImageId" :src="`/api/shirt-images/${props.row.coverImageId}/file`" />
            <q-icon v-else name="image" color="grey-5" />
          </q-avatar>
        </q-td>
      </template>
    </q-table>

    <!-- Grid view -->
    <div v-else class="row q-col-gutter-md">
      <div v-for="s in shirts" :key="s.id" class="col-12 col-sm-6 col-md-4 col-lg-3 col-xl-2">
        <q-card class="cursor-pointer" @click="$router.push(`/shirts/${s.id}`)">
          <img v-if="s.coverImageId" :src="`/api/shirt-images/${s.coverImageId}/file`" class="thumb" />
          <div v-else class="thumb flex flex-center text-grey-6"><q-icon name="image" size="48px" /></div>
          <q-card-section>
            <div class="text-subtitle1 text-weight-medium ellipsis">{{ s.title }}</div>
            <div class="text-caption text-grey-5 row items-center no-wrap">
              <ClubSwatch v-if="s.club" :club="s.club" :size="13" class="q-mr-xs" />
              {{ [s.club, s.season, s.playerName, s.squadNumber && `#${s.squadNumber}`].filter(Boolean).join(' · ') || 'No details yet' }}
            </div>
            <div class="q-mt-sm">
              <q-badge :color="fpColor(s.fingerprintStatus)">{{ fpLabel(s.fingerprintStatus) }}</q-badge>
              <span class="text-caption text-grey-5 q-ml-sm">{{ s.imageCount }} photos · {{ s.featureCount }} features</span>
            </div>
          </q-card-section>
        </q-card>
      </div>
    </div>

    <q-dialog v-model="dialog" @hide="resetDialog">
      <q-card class="wp-form-card" style="width: 680px; max-width: 94vw">
        <div class="wp-form-head">
          <div>
            <div class="wp-form-title">New Shirt</div>
            <div class="wp-form-sub">Pick what you know — the rest is read from the photos.</div>
          </div>
          <q-btn flat round dense icon="close" class="wp-form-close" v-close-popup />
        </div>

        <q-card-section class="wp-form-body">
          <!-- Club or national team: drives which list the dropdown below offers -->
          <q-checkbox v-model="form.isCountry" color="primary" class="q-mb-sm wp-country-check"
            label="This is a national team (country) shirt" @update:model-value="clubOrCountryChanged" />
          <div class="row q-col-gutter-md">
            <q-select class="col-12 col-sm-7 wp-field" outlined v-model="form.club" :label="form.isCountry ? 'Country' : 'Club'"
              use-input input-debounce="0" :options="clubOptions" @filter="filterClubs"
              new-value-mode="add-unique" fill-input hide-selected clearable autofocus
              :hint="form.isCountry ? 'Type to search the national teams' : 'Type to search or add your own'">
              <template #prepend><ClubSwatch v-if="form.club" :club="form.club" /></template>
              <template #option="scope">
                <q-item v-bind="scope.itemProps">
                  <q-item-section avatar style="min-width: 0"><ClubSwatch :club="scope.opt" /></q-item-section>
                  <q-item-section>{{ scope.opt }}</q-item-section>
                </q-item>
              </template>
            </q-select>
            <q-select class="col-6 col-sm-5 wp-field" outlined v-model="form.season" label="Season"
              :options="seasons" clearable options-dense />
            <q-select class="col-6 col-sm-6 wp-field" outlined v-model="form.kitType" label="Kit"
              :options="lookups.kitTypes" clearable />
            <q-select class="col-6 col-sm-6 wp-field" outlined v-model="form.manufacturer" label="Manufacturer"
              use-input input-debounce="0" :options="mfrOptions" @filter="filterMfr"
              new-value-mode="add-unique" fill-input hide-selected clearable />
            <q-input class="col-6 col-sm-6 wp-field" outlined v-model="form.playerName" label="Player" />
            <q-input class="col-3 col-sm-3 wp-field" outlined v-model="form.squadNumber" label="No." />
            <q-input class="col-3 col-sm-3 wp-field" outlined v-model="form.nameOnBack" label="Nameset" />
          </div>

          <q-input class="wp-field q-mt-md" outlined v-model="form.title" label="Title"
            :placeholder="autoTitle" stack-label hint="Leave blank to use the title built from the details above" />

          <div class="q-mt-md">
            <div class="text-caption text-weight-medium text-grey-8 q-mb-xs">Photos Of The Shirt</div>
            <div class="row items-center q-gutter-sm q-mb-sm">
              <q-select dense outlined v-model="photoView" :options="views" :option-label="viewLabel" label="View" style="width: 190px" options-dense />
              <q-btn outline color="primary" icon="add_photo_alternate" label="Add Photos" @click="shirtPhotoInput.click()" />
              <input ref="shirtPhotoInput" type="file" accept="image/*" multiple hidden @change="addPhotos" />
            </div>
            <div class="text-caption text-grey-5 q-mb-sm">Front, back, both sides and close-ups (collar, club badge, manufacturer logo, sponsor, each sleeve) work best. Click a photo to crop it. You can add more or change views later.</div>
            <PhotoCropper :file="cropIndex !== null ? photos[cropIndex]?.file : null" title="Crop Shirt Photo" @done="cropped" @cancel="cropIndex = null" />
            <div v-if="photos.length" class="row q-gutter-xs">
              <div v-for="(p, i) in photos" :key="i" class="wp-newphoto">
                <img :src="p.url" style="cursor: pointer" @click="cropIndex = i" />
                <q-btn round dense flat size="xs" icon="crop" class="wp-newphoto-crop" @click="cropIndex = i"><q-tooltip>Crop</q-tooltip></q-btn>
                <button type="button" class="wp-newphoto-view wp-newphoto-view--pick">
                  <span class="ellipsis">{{ viewLabel(p.view) }}</span><q-icon name="arrow_drop_down" size="14px" />
                  <q-tooltip>Change view</q-tooltip>
                  <q-menu anchor="bottom left" self="top left">
                    <q-list dense style="min-width: 160px">
                      <q-item v-for="v in views" :key="v" clickable v-close-popup :active="p.view === v" active-class="text-primary" @click="p.view = v">
                        <q-item-section>{{ viewLabel(v) }}</q-item-section>
                      </q-item>
                    </q-list>
                  </q-menu>
                </button>
                <q-btn round dense flat size="xs" icon="close" class="wp-newphoto-x" @click="removePhoto(i)" />
              </div>
            </div>
          </div>

          <q-select class="wp-field q-mt-md" outlined v-model="form.matchOn" :options="matchTargets"
            multiple emit-value map-options use-chips options-dense label="What Should The Analyser Match On?"
            hint="Optional — leave empty to weigh every kind of detail evenly">
            <template #selected-item="scope">
              <q-chip dense removable color="primary" text-color="white" class="wp-match-chip"
                @remove="scope.removeAtIndex(scope.index)">{{ scope.opt.label }}</q-chip>
            </template>
          </q-select>

          <q-input class="wp-field q-mt-md" outlined v-model="form.notes" label="Notes / Provenance" type="textarea" autogrow />
        </q-card-section>

        <div class="wp-form-actions">
          <q-btn flat icon="close" label="Cancel" v-close-popup :disable="creating" />
          <q-btn color="primary" unelevated :label="creating ? 'Creating…' : 'Create Shirt'" icon="add" :loading="creating" @click="create" />
        </div>
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
import { ref, computed, watch, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { api, matchTargets, seasons, views, viewLabel } from '../lib.js'
import { lookups, clubOrCountryOptions } from '../lookups.js'
import ClubSwatch from '../components/ClubSwatch.vue'
import PhotoCropper from '../components/PhotoCropper.vue'

const router = useRouter()
const shirts = ref([])
const dialog = ref(false)

// Grid or table view, remembered across visits. Table is the default.
const view = ref(localStorage.getItem('wp-shirts-view') || 'table')
watch(view, (v) => localStorage.setItem('wp-shirts-view', v))
const columns = [
  { name: 'thumb', label: '', field: 'coverImageId', align: 'left', style: 'width: 58px' },
  { name: 'title', label: 'Shirt', field: 'title', align: 'left', sortable: true },
  { name: 'club', label: 'Club / Country', field: 'club', align: 'left', sortable: true },
  { name: 'season', label: 'Season', field: 'season', align: 'left', sortable: true },
  { name: 'kit', label: 'Kit', field: 'kitType', align: 'left', sortable: true },
  { name: 'player', label: 'Player', field: 'playerName', align: 'left', sortable: true },
  { name: 'number', label: 'No.', field: 'squadNumber', align: 'left', sortable: true },
  { name: 'status', label: 'Status', field: 'fingerprintStatus', align: 'left', sortable: true },
]
const blank = () => ({ title: '', club: '', isCountry: false, season: '', kitType: '', manufacturer: '', playerName: '', squadNumber: '', nameOnBack: '', notes: '', matchOn: [] })
const form = ref(blank())

// Reference photos chosen in the dialog (uploaded after the shirt is created).
const photoView = ref('Front')
const photos = ref([])
const shirtPhotoInput = ref(null)
const creating = ref(false)
function addPhotos(e) {
  for (const file of e.target.files) photos.value.push({ file, url: URL.createObjectURL(file), view: photoView.value })
  e.target.value = ''
}
const cropIndex = ref(null)
function cropped(file) {
  const p = photos.value[cropIndex.value]
  if (p && file !== p.file) {
    URL.revokeObjectURL(p.url)
    Object.assign(p, { file, url: URL.createObjectURL(file) })
  }
  cropIndex.value = null
}
function removePhoto(i) {
  URL.revokeObjectURL(photos.value[i].url)
  photos.value.splice(i, 1)
}
function resetDialog() {
  form.value = blank()
  photos.value.forEach((p) => URL.revokeObjectURL(p.url))
  photos.value = []
  photoView.value = 'Front'
}

const clubOptions = ref([])
function filterClubs(val, update) {
  update(() => {
    const n = (val || '').toLowerCase()
    const all = clubOrCountryOptions(form.value.isCountry)
    clubOptions.value = n ? all.filter((c) => c.toLowerCase().includes(n)) : all
  })
}
// Switching between club and country clears a pick that isn't in the other list.
function clubOrCountryChanged(isCountry) {
  if (form.value.club && !clubOrCountryOptions(isCountry).includes(form.value.club)) form.value.club = ''
}
const mfrOptions = ref([])
function filterMfr(val, update) {
  update(() => {
    const n = (val || '').toLowerCase()
    mfrOptions.value = n ? lookups.manufacturers.filter((m) => m.toLowerCase().includes(n)) : lookups.manufacturers
  })
}

// A readable title assembled from the details, used when the user doesn't type one.
const autoTitle = computed(() => {
  const lead = [form.value.season, form.value.club, form.value.kitType].filter(Boolean).join(' ')
  const who = [form.value.playerName, form.value.squadNumber && `#${form.value.squadNumber}`].filter(Boolean).join(' ')
  return [lead, who].filter(Boolean).join(' — ')
})

const fpColor = (s) => ({ Ready: 'positive', Building: 'info', Failed: 'negative' }[s] || 'grey-6')
const fpLabel = (s) => ({ Ready: 'Ready', Building: 'Analysing…', Failed: 'Needs attention' }[s] || 'Not analysed yet')

const loaded = ref(false)
async function load() { shirts.value = await api.get('/api/shirts'); loaded.value = true }
async function create() {
  creating.value = true
  try {
    const payload = { ...form.value, title: form.value.title?.trim() || autoTitle.value }
    const { id } = await api.post('/api/shirts', payload)
    // Upload the chosen photos, grouped by the view each was tagged with.
    const byView = {}
    for (const p of photos.value) (byView[p.view] ??= []).push(p.file)
    for (const [view, files] of Object.entries(byView)) {
      const fd = new FormData()
      fd.append('view', view)
      files.forEach((f) => fd.append('files', f))
      await api.upload(`/api/shirts/${id}/images`, fd)
    }
    dialog.value = false
    // Straight on to "Find where it was worn" when the shirt has photos to search with.
    router.push({ path: `/shirts/${id}`, query: photos.value.length ? { find: '1' } : {} })
  } finally {
    creating.value = false
  }
}
onMounted(load)
</script>
