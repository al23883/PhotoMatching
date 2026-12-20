<!-- The Players page of Data Management: players named on shirt-size records. Paged on the server, as there can be thousands. -->
<template>
  <div>
    <q-card>
      <q-card-section class="row items-center" style="gap: 8px">
        <q-input class="wp-field wp-data-search" outlined dense clearable v-model="search" placeholder="Search players" debounce="300"
          @update:model-value="reload">
          <template #prepend><q-icon name="search" /></template>
        </q-input>
        <span class="text-caption text-grey-6">{{ nf.format(pagination.rowsNumber) }} {{ pagination.rowsNumber === 1 ? 'player' : 'players' }}</span>
        <q-space />
        <q-btn color="primary" unelevated icon="add" label="Add Player" @click="edit()" />
      </q-card-section>
      <q-table flat class="wp-table" :rows="rows" :columns="columns" row-key="playerId" :loading="loading" v-model:pagination="pagination"
        :rows-per-page-options="[10, 25, 50, 100]" binary-state-sort @request="onRequest"
        :no-data-label="search ? 'No players match your search.' : 'No players yet. The shirt-size spider adds them, or add one here.'">
        <template #body-cell-records="p">
          <q-td :props="p">
            <!-- Opens this player's records under Shirt Sizes -->
            <router-link v-if="p.value" class="wp-link" :to="{ path: '/admin/shirt-sizes/records', query: { playerId: p.row.playerId, player: p.row.name } }">
              {{ p.value }}
            </router-link>
            <span v-else class="text-grey-6">0</span>
          </q-td>
        </template>
        <template #body-cell-sizes="p">
          <q-td :props="p">
            <q-badge v-for="s in p.row.sizes" :key="s" color="grey-7" text-color="white" class="text-weight-bold q-mr-xs">{{ s }}</q-badge>
            <span v-if="!p.row.sizes.length" class="text-grey-6">—</span>
          </q-td>
        </template>
        <template #body-cell-teams="p">
          <q-td :props="p" class="wp-player-teams"><span :class="p.value ? '' : 'text-grey-6'">{{ p.value || '—' }}</span></q-td>
        </template>
        <template #body-cell-actions="p">
          <q-td :props="p" class="text-right no-wrap">
            <q-btn flat dense size="sm" icon="edit" @click="edit(p.row)"><q-tooltip>Rename</q-tooltip></q-btn>
            <q-btn flat dense size="sm" icon="delete" color="negative" @click="remove(p.row)"><q-tooltip>Delete</q-tooltip></q-btn>
          </q-td>
        </template>
      </q-table>
    </q-card>

    <!-- Add / rename a player -->
    <q-dialog v-model="dialog">
      <q-card class="wp-form-card" style="width: 420px; max-width: 94vw">
        <div class="wp-form-head">
          <div class="wp-form-title">{{ form.playerId ? 'Rename Player' : 'Add Player' }}</div>
          <q-btn flat round dense icon="close" class="wp-form-close" v-close-popup />
        </div>
        <q-card-section class="wp-form-body column" style="gap: 12px">
          <q-input class="wp-field" outlined v-model="form.name" label="Name" autofocus maxlength="150" @keyup.enter="form.name && save()" />
        </q-card-section>
        <div class="wp-form-actions">
          <q-btn flat icon="close" label="Cancel" v-close-popup />
          <q-btn color="primary" unelevated :icon="form.playerId ? 'save' : 'add'" :label="form.playerId ? 'Save' : 'Add'" :disable="!form.name?.trim()"
            :loading="saving" @click="save" />
        </div>
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
import { ref, inject, onMounted } from 'vue'
import { useQuasar } from 'quasar'
import { api } from '../services/api.js'
import { fmtDate, dialogButtons } from '../utils/lib.js'

const $q = useQuasar()
const refreshAdminCounts = inject('refreshAdminCounts', () => {})
const nf = new Intl.NumberFormat('en-GB')

const rows = ref([])
const loading = ref(false)
const search = ref('')
const pagination = ref({ page: 1, rowsPerPage: 25, rowsNumber: 0, sortBy: 'name', descending: false })
const dialog = ref(false)
const form = ref({})
const saving = ref(false)

const columns = [
  { name: 'name', label: 'Player', field: 'name', align: 'left', sortable: true },
  { name: 'records', label: 'Size Records', field: 'records', align: 'right', sortable: true },
  { name: 'sizes', label: 'Sizes Seen', field: 'sizes', align: 'left' },
  { name: 'teams', label: 'Teams', field: (r) => r.teams.join(', '), align: 'left' },
  { name: 'createdUtc', label: 'Added', field: 'createdUtc', align: 'left', sortable: true, format: (v) => fmtDate(v) },
  { name: 'actions', label: '', field: 'playerId', align: 'right' },
]

async function load() {
  const p = pagination.value
  const qs = new URLSearchParams({ page: p.page, pageSize: p.rowsPerPage, descending: p.descending })
  if (p.sortBy) qs.set('sortBy', p.sortBy)
  if (search.value) qs.set('search', search.value)
  loading.value = true
  try {
    const r = await api.get(`/api/admin/data/players?${qs}`)
    rows.value = r.items
    p.rowsNumber = r.total
  } finally { loading.value = false }
}
function onRequest({ pagination: next }) {
  Object.assign(pagination.value, { page: next.page, rowsPerPage: next.rowsPerPage || 100, sortBy: next.sortBy, descending: next.descending })
  load()
}
function reload() { pagination.value.page = 1; load() }

function edit(row) {
  form.value = row ? { playerId: row.playerId, name: row.name } : { name: '' }
  dialog.value = true
}
async function save() {
  saving.value = true
  try {
    const f = form.value
    if (f.playerId) await api.put(`/api/admin/data/players/${f.playerId}`, { name: f.name })
    else await api.post('/api/admin/data/players', { name: f.name })
    $q.notify({ type: 'positive', message: f.playerId ? 'Player renamed' : `Added ${f.name.trim()}` })
    dialog.value = false
    await load()
    refreshAdminCounts()
  } catch { /* api() already shows the error */ } finally { saving.value = false }
}
function remove(row) {
  if (row.records) {
    $q.notify({ type: 'warning', message: `${row.records} player shirt-size record(s) name “${row.name}”, so they can't be deleted.` })
    return
  }
  $q.dialog({ title: 'Delete Player?', message: `Delete “${row.name}”?`, ...dialogButtons('Delete', 'delete', 'negative') })
    .onOk(async () => { await api.del(`/api/admin/data/players/${row.playerId}`); await load(); refreshAdminCounts() })
}

onMounted(load)
</script>

<style scoped>
.wp-data-search { width: 260px; max-width: 100%; }
.wp-player-teams { white-space: normal; max-width: 360px; }
.wp-link { color: var(--q-primary); text-decoration: none; font-weight: 600; }
.wp-link:hover { text-decoration: underline; }
</style>
