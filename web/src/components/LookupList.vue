<!-- One kind of dropdown value on the Data Management pages: search, add, edit and delete. "kind" is the page slug (kit-types...). -->
<template>
  <div>
    <q-card>
      <q-card-section class="row items-center" style="gap: 8px">
        <q-input class="wp-field wp-data-search" outlined dense clearable v-model="search" :placeholder="`Search ${info.label.toLowerCase()}`">
          <template #prepend><q-icon name="search" /></template>
        </q-input>
        <span class="text-caption text-grey-6">{{ rows.length }} {{ rows.length === 1 ? 'value' : 'values' }}</span>
        <q-space />
        <q-btn color="primary" unelevated icon="add" :label="`Add ${info.single}`" @click="edit()" />
      </q-card-section>
      <q-table flat class="wp-table" :rows="rows" :columns="columns" row-key="id" :filter="search" :loading="loading"
        :pagination="{ rowsPerPage: 25 }" :rows-per-page-options="[10, 25, 50, 0]" no-results-label="No values match your search.">
        <template #body-cell-swatch="p">
          <q-td :props="p">
            <span v-if="p.row.color1" class="wp-club-swatch" style="width:18px;height:18px"
              :style="{ background: `linear-gradient(135deg, ${p.row.color1} 0 50%, ${p.row.color2 || p.row.color1} 50% 100%)` }"></span>
          </q-td>
        </template>
        <template #body-cell-colours="p">
          <q-td :props="p" class="text-caption text-grey-7" style="font-family: 'JetBrains Mono', monospace">
            {{ [p.row.color1, p.row.color2].filter(Boolean).join(' / ') || '—' }}
          </q-td>
        </template>
        <template #body-cell-used="p">
          <q-td :props="p"><span :class="p.value ? '' : 'text-grey-6'">{{ p.value }}</span></q-td>
        </template>
        <template #body-cell-sizeRecords="p">
          <q-td :props="p"><span :class="p.value ? '' : 'text-grey-6'">{{ p.value }}</span></q-td>
        </template>
        <template #body-cell-country="p">
          <q-td :props="p"><span :class="p.value ? '' : 'text-grey-6'">{{ p.value || '—' }}</span></q-td>
        </template>
        <template #body-cell-actions="p">
          <q-td :props="p" class="text-right no-wrap">
            <q-btn flat dense size="sm" icon="edit" @click="edit(p.row)"><q-tooltip>Edit</q-tooltip></q-btn>
            <q-btn flat dense size="sm" icon="delete" color="negative" @click="remove(p.row)"><q-tooltip>Delete</q-tooltip></q-btn>
          </q-td>
        </template>
      </q-table>
    </q-card>

    <!-- Add / edit a value -->
    <q-dialog v-model="dialog">
      <q-card class="wp-form-card" style="width: 420px; max-width: 94vw">
        <div class="wp-form-head">
          <div class="wp-form-title">{{ form.id ? `Edit ${info.single}` : `Add ${info.single}` }}</div>
          <q-btn flat round dense icon="close" class="wp-form-close" v-close-popup />
        </div>
        <q-card-section class="wp-form-body column" style="gap: 12px">
          <q-input class="wp-field" outlined v-model="form.value" label="Name" autofocus />
          <q-checkbox v-if="kind === 'ClubCountry'" v-model="form.isCountry" color="primary" label="This is a national team (country)" />
          <q-select v-if="kind === 'Competition' || (kind === 'ClubCountry' && !form.isCountry)" v-model="form.countryId" class="wp-field" outlined
            emit-value map-options clearable use-input input-debounce="0" label="Country (Optional)" :options="countryOptions"
            @filter="filterCountries" hint="A country from Clubs & Countries" />
          <div v-if="kind === 'ClubCountry'" class="row no-wrap" style="gap: 12px">
            <q-input class="col wp-field" outlined v-model="form.color1" label="Primary Colour" placeholder="#15502F" />
            <q-input class="col wp-field" outlined v-model="form.color2" label="Secondary Colour" placeholder="#FFFFFF" />
          </div>
        </q-card-section>
        <div class="wp-form-actions">
          <q-btn flat icon="close" label="Cancel" v-close-popup />
          <q-btn color="primary" unelevated :icon="form.id ? 'save' : 'add'" :label="form.id ? 'Save' : 'Add'" :disable="!form.value" @click="save" />
        </div>
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
import { ref, computed, watch, inject, onMounted } from 'vue'
import { useQuasar } from 'quasar'
import { api, dialogButtons } from '../lib.js'
import { loadLookups } from '../lookups.js'
import { dataKinds, dataKindBySlug } from '../dataKinds.js'

const props = defineProps({ kind: { type: String, required: true } })
const $q = useQuasar()
// The counts in the Administration side menu.
const refreshAdminCounts = inject('refreshAdminCounts', () => {})

// The route passes the page's slug (/data/kit-types); unknown slugs show the first kind.
const info = computed(() => dataKindBySlug(props.kind) || dataKinds[0])
const kind = computed(() => info.value.value)

const all = ref([])
const loading = ref(false)
const search = ref('')
const dialog = ref(false)
const form = ref({})

const rows = computed(() => all.value.filter((l) => l.kind === kind.value))
const isClub = computed(() => kind.value === 'ClubCountry')
const hasCountry = computed(() => kind.value === 'ClubCountry' || kind.value === 'Competition')
const columns = computed(() => [
  ...(isClub.value ? [{ name: 'swatch', label: '', field: 'color1', align: 'left', style: 'width: 40px' }] : []),
  { name: 'value', label: 'Name', field: 'value', align: 'left', sortable: true },
  ...(isClub.value ? [{ name: 'type', label: 'Type', field: (r) => (r.isCountry ? 'Country' : 'Club'), align: 'left', sortable: true }] : []),
  ...(isClub.value ? [{ name: 'colours', label: 'Colours', field: (r) => `${r.color1 || ''} ${r.color2 || ''}`, align: 'left' }] : []),
  ...(hasCountry.value ? [{ name: 'country', label: 'Country', field: 'country', align: 'left', sortable: true }] : []),
  ...(kind.value === 'Competition' ? [] : [{ name: 'used', label: 'Shirts Using It', field: 'used', align: 'right', sortable: true }]),
  ...(hasCountry.value ? [{ name: 'sizeRecords', label: 'Size Records', field: 'sizeRecords', align: 'right', sortable: true }] : []),
  { name: 'actions', label: '', field: 'id', align: 'right' },
])

// Countries for the country picker: club-and-country values marked as a country, never the value being edited.
const allCountries = computed(() => all.value.filter((l) => l.kind === 'ClubCountry' && l.isCountry && l.id !== form.value.id)
  .map((l) => ({ label: l.value, value: l.id })).sort((a, b) => a.label.localeCompare(b.label)))
const countryFilter = ref('')
const countryOptions = computed(() => allCountries.value.filter((c) => c.label.toLowerCase().includes(countryFilter.value)))
function filterCountries(val, update) { update(() => { countryFilter.value = (val || '').toLowerCase() }) }

async function load() {
  loading.value = true
  try { all.value = await api.get('/api/admin/lookups') } finally { loading.value = false }
}

function edit(row) {
  form.value = row ? { ...row } : { value: '', color1: '', color2: '', isCountry: false, countryId: null }
  dialog.value = true
}
async function save() {
  const f = form.value
  const body = { kind: kind.value, value: f.value, color1: f.color1, color2: f.color2, isCountry: !!f.isCountry, countryId: f.countryId || null }
  if (f.id) await api.put(`/api/admin/lookups/${f.id}`, body)
  else await api.post('/api/admin/lookups', body)
  dialog.value = false
  await load()
  await loadLookups(true)
  refreshAdminCounts()
}
function remove(row) {
  if (row.sizeRecords) {
    $q.notify({ type: 'warning', message: `${row.sizeRecords} player shirt-size record(s) use “${row.value}”, so it can't be deleted.` })
    return
  }
  const usedMsg = row.used ? ` ${row.used} shirt(s) use it; they keep their text but it won't be offered in the dropdown.` : ''
  $q.dialog({ title: `Delete ${info.value.single}?`, message: `Remove “${row.value}” from the dropdown?${usedMsg}`, ...dialogButtons('Delete', 'delete', 'negative') })
    .onOk(async () => { await api.del(`/api/admin/lookups/${row.id}`); await load(); await loadLookups(true); refreshAdminCounts() })
}

// Moving between the Data Management pages keeps this page; clear the search for the new list.
watch(() => props.kind, () => { search.value = '' })
onMounted(load)
</script>

<style scoped>
.wp-data-search { width: 260px; max-width: 100%; }
</style>
