<template>
  <div class="column" style="gap: 16px">
    <!-- Spider job -->
    <q-card>
      <q-card-section>
        <div class="row items-center no-wrap q-mb-sm" style="gap: 8px">
          <q-icon name="travel_explore" size="22px" color="primary" />
          <div class="text-subtitle1 text-weight-medium">Shirt-Size Spider</div>
          <q-badge v-if="spider" :color="spider.running ? 'warning' : statusColor(spider.latestRun?.status)"
            :label="spider.running ? 'Running' : spider.latestRun ? spider.latestRun.status : 'Never run'" />
          <q-space />
          <template v-if="spider && !spider.running">
            <q-btn color="primary" unelevated icon="play_arrow" :label="spider.pagesTotal ? 'Resume' : 'Start'" :loading="busy" @click="start(false)">
              <q-tooltip>Carry on from the checkpoint: pages already read are not fetched again</q-tooltip>
            </q-btn>
            <q-btn flat icon="restart_alt" label="Restart From Scratch" :disable="busy" @click="confirmScratch">
              <q-tooltip>Fetch every page again. Records are updated in place, never duplicated.</q-tooltip>
            </q-btn>
          </template>
          <q-btn v-if="spider?.running" color="negative" unelevated icon="stop" label="Stop" :loading="busy" :disable="!spider.runningHere" @click="stop">
            <q-tooltip v-if="!spider.runningHere">Running in the console app: stop it there with Ctrl+C</q-tooltip>
          </q-btn>
        </div>
        <div class="text-caption text-grey-7 q-mb-sm">
          Reads the football shirts on mws.com (formerly matchwornshirt.com): player, size, team, competition, game and date. It keeps to
          robots.txt, waits {{ spider ? `${spider.minDelaySeconds}–${spider.maxDelaySeconds}` : 'several' }} seconds between requests, sends one fixed
          User-Agent, and stops if the site blocks it. Stopping is safe: the next run picks up at the next unread page.
        </div>
        <template v-if="spider">
          <div class="row items-center no-wrap q-mb-xs" style="gap: 12px">
            <q-linear-progress :value="progress" rounded size="10px" color="primary" track-color="grey-3" class="col" />
            <div class="text-caption text-grey-8 no-wrap">{{ nf.format(spider.pagesDone + spider.pagesSkipped) }} / {{ nf.format(spider.pagesTotal) }} pages</div>
          </div>
          <div class="text-caption text-grey-7 q-mb-sm">
            {{ nf.format(spider.pagesDone) }} football shirts read · {{ nf.format(spider.pagesSkipped) }} skipped (not football shirts, or no size) ·
            {{ nf.format(spider.pagesPending) }} to go · {{ nf.format(spider.pagesFailed) }} failed (tried again next run)
          </div>
          <q-input v-if="!spider.running" v-model.number="maxPages" type="number" min="0" outlined dense class="wp-field q-mb-sm" style="width: 220px"
            label="Page Limit (Optional)" hint="Stop after this many pages" />
          <template v-if="spider.latestRun">
            <div class="text-caption text-grey-8">
              Run #{{ spider.latestRun.runId }}{{ spider.latestRun.fromScratch ? ' (from scratch)' : '' }}, started {{ fmtDate(spider.latestRun.startedUtc) }}{{
                spider.latestRun.startedBy ? ` by ${spider.latestRun.startedBy}` : '' }}:
              {{ spider.latestRun.pagesFetched }} pages fetched · {{ spider.latestRun.recordsAdded }} added · {{ spider.latestRun.recordsUpdated }} updated ·
              {{ spider.latestRun.recordsUnchanged }} unchanged
            </div>
            <div v-if="spider.latestRun.stopReason" class="text-caption"
              :class="['Blocked', 'Failed'].includes(spider.latestRun.status) ? 'text-negative' : 'text-grey-8'">{{ spider.latestRun.stopReason }}</div>
            <div v-if="spider.latestRun.lastError && spider.latestRun.lastError !== spider.latestRun.stopReason" class="text-caption text-negative">
              Last error: {{ spider.latestRun.lastError }}
            </div>
            <q-expansion-item v-model="showLog" dense dense-toggle switch-toggle-side class="q-mt-xs text-caption"
              :label="spider.running ? 'Live Log' : 'Last Run Log'">
              <pre ref="logEl" class="wp-import-log">{{ spider.latestRun.log || 'Nothing yet.' }}</pre>
            </q-expansion-item>
          </template>
        </template>
        <q-skeleton v-else type="rect" height="60px" />
      </q-card-section>
    </q-card>

    <!-- Browse -->
    <q-card>
      <q-tabs v-model="view" inline-label no-caps align="left" active-color="primary" indicator-color="primary" class="text-grey-7">
        <q-tab name="sizes" icon="straighten" :label="`Sizes${count(summary?.records)}`" />
        <q-tab name="players" icon="person" :label="`Players${count(summary?.players)}`" />
        <q-tab name="sources" icon="source" :label="`Sources${count(summary?.sources)}`" />
        <q-tab name="runs" icon="history" :label="`Runs${count(summary?.runs)}`" />
        <q-tab name="pages" icon="checklist" :label="`Pages${count(summary?.pages)}`" />
        <q-space />
        <div class="row items-center q-pr-md text-caption text-grey-7" style="gap: 4px">
          <span>{{ summary ? `${nf.format(summary.teams)} clubs · ${nf.format(summary.countries)} countries · ${nf.format(summary.competitions)} competitions` : '' }}</span>
          <q-btn flat dense no-caps size="sm" color="primary" icon="list" label="Manage" @click="emit('lookups', 'ClubCountry')">
            <q-tooltip>Teams, countries and competitions are dropdown values</q-tooltip>
          </q-btn>
        </div>
      </q-tabs>
      <q-separator />

      <q-card-section class="row items-center" style="gap: 8px">
        <q-input class="wp-field" style="width: 280px; max-width: 100%" outlined dense clearable debounce="350" v-model="list.search"
          :placeholder="searchPlaceholder[view]">
          <template #prepend><q-icon name="search" /></template>
        </q-input>
        <q-btn-toggle v-if="view === 'pages'" v-model="pageStatus" no-caps unelevated dense toggle-color="primary" color="white" text-color="grey-7"
          :options="pageStatusOptions" />
        <q-chip v-for="f in activeFilters" :key="f.key" removable color="primary" text-color="white" dense @remove="clearFilter(f.key)">
          {{ f.label }}
        </q-chip>
        <q-space />
        <q-btn v-if="view === 'sizes'" outline color="primary" icon="download" label="Export CSV" :href="exportUrl">
          <q-tooltip>Every record matching the search and filters, not just this page</q-tooltip>
        </q-btn>
      </q-card-section>

      <q-table flat class="wp-table" :rows="list.rows" :columns="columns[view]" :row-key="rowKey[view]" :loading="list.loading"
        v-model:pagination="list.pagination" :rows-per-page-options="[10, 25, 50, 100]" binary-state-sort
        :no-data-label="list.search || activeFilters.length || (view === 'pages' && pageStatus) ? 'Nothing matches.' : noData[view]" @request="onRequest">
        <!-- sizes and players -->
        <template #body-cell-player="p">
          <q-td :props="p">
            <a v-if="view === 'sizes'" class="wp-link" @click="filterBy('playerId', p.row.playerId, p.row.player)">{{ p.row.player }}</a>
            <a v-else class="wp-link" @click="filterBy('playerId', p.row.playerId, p.row.name)">{{ p.row.name }}</a>
          </q-td>
        </template>
        <template #body-cell-size="p">
          <q-td :props="p"><q-badge color="grey-3" text-color="grey-9" class="text-weight-bold">{{ p.value }}</q-badge></q-td>
        </template>
        <template #body-cell-team="p">
          <q-td :props="p">
            <a v-if="p.row.teamId" class="wp-link" @click="filterBy('teamId', p.row.teamId, p.row.team)">{{ p.row.team }}</a>
            <span v-else class="text-grey-6">—</span>
            <div v-if="p.row.teamCountry" class="text-caption text-grey-7">{{ p.row.teamCountry }}</div>
          </q-td>
        </template>
        <template #body-cell-competition="p">
          <q-td :props="p">
            <a v-if="p.row.competitionId" class="wp-link" @click="filterBy('competitionId', p.row.competitionId, p.row.competition)">{{ p.row.competition }}</a>
            <span v-else class="text-grey-6">—</span>
            <div v-if="p.row.stage" class="text-caption text-grey-7">{{ p.row.stage }}</div>
          </q-td>
        </template>
        <template #body-cell-source="p">
          <q-td :props="p">
            <span>{{ p.row.source }}</span>
            <q-btn v-if="safeUrl(p.row.sourceUrl)" flat dense round size="xs" icon="open_in_new" :href="safeUrl(p.row.sourceUrl)" target="_blank" rel="noopener noreferrer">
              <q-tooltip>{{ p.row.sourceUrl }}</q-tooltip>
            </q-btn>
          </q-td>
        </template>
        <template #body-cell-sizeActions="p">
          <q-td :props="p" class="text-right">
            <q-btn flat dense size="sm" icon="delete" color="negative" @click="deleteSize(p.row)"><q-tooltip>Delete record</q-tooltip></q-btn>
          </q-td>
        </template>
        <template #body-cell-sizes="p">
          <q-td :props="p">
            <q-badge v-for="s in p.row.sizes" :key="s" color="grey-3" text-color="grey-9" class="q-mr-xs text-weight-bold">{{ s }}</q-badge>
          </q-td>
        </template>
        <template #body-cell-teams="p">
          <q-td :props="p" class="text-caption">{{ p.row.teams.join(', ') || '—' }}</q-td>
        </template>
        <!-- sources -->
        <template #body-cell-sourceName="p">
          <q-td :props="p">
            <a class="wp-link" @click="filterBy('sourceId', p.row.sourceId, p.row.name)">{{ p.row.name }}</a>
            <div v-if="p.row.baseUrl" class="text-caption text-grey-7">{{ p.row.baseUrl }}</div>
          </q-td>
        </template>
        <!-- runs -->
        <template #body-cell-status="p">
          <q-td :props="p">
            <q-badge :color="statusColor(p.row.status)" :label="p.row.status" />
            <q-badge v-if="p.row.fromScratch" color="grey-5" label="From scratch" class="q-ml-xs" />
          </q-td>
        </template>
        <template #body-cell-counts="p">
          <q-td :props="p" class="text-caption">
            {{ p.row.pagesFetched }} fetched · {{ p.row.recordsAdded }} added · {{ p.row.recordsUpdated }} updated · {{ p.row.recordsUnchanged }} unchanged ·
            {{ p.row.pagesSkipped }} skipped · {{ p.row.pagesFailed }} failed
            <div v-if="p.row.stopReason" class="text-grey-7 ellipsis" style="max-width: 420px">{{ p.row.stopReason }}</div>
          </q-td>
        </template>
        <template #body-cell-runActions="p">
          <q-td :props="p" class="text-right no-wrap">
            <q-btn flat dense size="sm" icon="article" @click="showRun(p.row)"><q-tooltip>Log</q-tooltip></q-btn>
            <q-btn flat dense size="sm" icon="filter_list" @click="filterBy('runId', p.row.runId, `Run #${p.row.runId}`)"><q-tooltip>Records it wrote</q-tooltip></q-btn>
          </q-td>
        </template>
        <!-- pages -->
        <template #body-cell-url="p">
          <q-td :props="p">
            <a :href="safeUrl(p.row.url)" target="_blank" rel="noopener noreferrer" class="wp-link ellipsis" style="display: inline-block; max-width: 460px">{{ shortUrl(p.row.url) }}</a>
          </q-td>
        </template>
        <template #body-cell-pageStatus="p">
          <q-td :props="p">
            <q-badge :color="pageColor(p.row.status)" :label="p.row.status" />
            <div v-if="p.row.note" class="text-caption text-grey-7 ellipsis" style="max-width: 320px">{{ p.row.note }}</div>
          </q-td>
        </template>
      </q-table>
    </q-card>

    <q-dialog v-model="logDialog">
      <q-card class="wp-form-card" style="width: 760px; max-width: 96vw">
        <div class="wp-form-head">
          <div class="wp-form-title">Run #{{ logItem?.runId }}{{ logItem ? ` · ${fmtDate(logItem.startedUtc)}` : '' }}</div>
          <q-btn flat round dense icon="close" class="wp-form-close" v-close-popup />
        </div>
        <q-card-section class="wp-form-body">
          <template v-if="logItem">
            <div class="row items-center q-mb-sm" style="gap: 8px">
              <q-badge :color="statusColor(logItem.status)" :label="logItem.status" />
              <span class="text-caption text-grey-8">
                {{ logItem.pagesFetched }} fetched · {{ logItem.recordsAdded }} added · {{ logItem.recordsUpdated }} updated · {{ logItem.recordsUnchanged }} unchanged ·
                {{ logItem.pagesSkipped }} skipped · {{ logItem.pagesFailed }} failed
              </span>
              <span class="text-caption text-grey-6">{{ logItem.startedBy }}</span>
            </div>
            <div v-if="logItem.stopReason" class="q-mb-sm">{{ logItem.stopReason }}</div>
            <div v-if="logItem.lastError" class="text-negative q-mb-sm">{{ logItem.lastError }}</div>
            <pre class="wp-import-log">{{ logItem.log || 'No log.' }}</pre>
          </template>
          <q-skeleton v-else type="rect" height="160px" />
        </q-card-section>
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
import { ref, reactive, computed, watch, onMounted, onBeforeUnmount, nextTick } from 'vue'
import { useQuasar } from 'quasar'
import { api, fmtDate, dialogButtons } from '../lib.js'

const emit = defineEmits(['lookups'])
const $q = useQuasar()
const nf = new Intl.NumberFormat('en-GB')
const count = (n) => (n ? ` (${nf.format(n)})` : '')
const statusColor = (s) => ({ Completed: 'positive', Stopped: 'grey-7', Running: 'warning', Blocked: 'negative', Failed: 'negative' })[s] || 'grey'
const pageColor = (s) => ({ Done: 'positive', Skipped: 'grey-6', Failed: 'negative', Pending: 'blue-grey-4' })[s] || 'grey'
const safeUrl = (u) => (u && /^https?:\/\//i.test(u) ? u : null)
const shortUrl = (u) => (u || '').replace(/^https?:\/\/[^/]+/, '')

// ---- summary and spider job ----
const summary = ref(null)
const spider = ref(null)
const busy = ref(false)
const maxPages = ref(null)
const showLog = ref(false)
const logEl = ref(null)
const progress = computed(() => (spider.value?.pagesTotal ? (spider.value.pagesDone + spider.value.pagesSkipped) / spider.value.pagesTotal : 0))

async function loadSummary() { summary.value = await api.get('/api/admin/data/summary') }
async function loadSpider() {
  spider.value = await api.get('/api/admin/data/spider')
  await nextTick()
  if (logEl.value) logEl.value.scrollTop = logEl.value.scrollHeight
}

async function start(fromScratch) {
  busy.value = true
  try {
    await api.post('/api/admin/data/spider/start', { fromScratch, maxPages: maxPages.value || null })
    $q.notify({ type: 'positive', message: fromScratch ? 'Spider restarted from scratch' : 'Spider started' })
    showLog.value = true
    wasRunning = true
    setTimeout(loadSpider, 1500)
  } catch { /* api() already shows the error */ } finally { busy.value = false }
}
function confirmScratch() {
  $q.dialog({ title: 'Restart From Scratch?', message: 'Every page is fetched again, which takes hours at the polite pace. Records already collected are updated in place, not duplicated.',
    ...dialogButtons('Restart', 'restart_alt') }).onOk(() => start(true))
}
async function stop() {
  busy.value = true
  try {
    await api.post('/api/admin/data/spider/stop')
    $q.notify({ type: 'info', message: 'Stopping after the current request…' })
    setTimeout(loadSpider, 1500)
  } catch { /* api() already shows the error */ } finally { busy.value = false }
}

// While the spider runs, refresh its status (and the open list) every few seconds.
let timer = null
let wasRunning = false
async function poll() {
  try {
    await loadSpider()
    const running = !!spider.value?.running
    if (running || wasRunning) await Promise.all([loadSummary(), load()])
    wasRunning = running
  } catch { /* keep polling */ }
}

// ---- browse lists (paged and sorted on the server) ----
const view = ref('sizes')
const filters = ref({})   // { playerId: { id, label }, ... } for the sizes list
const pageStatus = ref(null)
const pageStatusOptions = [{ label: 'All', value: null }, { label: 'Pending', value: 'Pending' }, { label: 'Done', value: 'Done' },
  { label: 'Skipped', value: 'Skipped' }, { label: 'Failed', value: 'Failed' }]
const lists = Object.fromEntries(['sizes', 'players', 'sources', 'runs', 'pages'].map((v) => [v, reactive({
  rows: [], loading: false, search: '',
  pagination: { page: 1, rowsPerPage: 25, rowsNumber: 0, sortBy: null, descending: false },
})]))
const list = computed(() => lists[view.value])
const urls = { sizes: '/api/admin/data/sizes', players: '/api/admin/data/players', sources: '/api/admin/data/sources', runs: '/api/admin/data/runs', pages: '/api/admin/data/pages' }
const rowKey = { sizes: 'sizeId', players: 'playerId', sources: 'sourceId', runs: 'runId', pages: 'pageId' }
const searchPlaceholder = { sizes: 'Search player, team, competition, game, season', players: 'Search players', sources: 'Search sources', runs: 'Search', pages: 'Search URL or note' }
const noData = { sizes: 'No shirt sizes yet. Start the spider above.', players: 'No players yet.', sources: 'No sources yet.',
  runs: 'The spider has not run yet.', pages: 'No pages queued yet. Start the spider to read the sitemaps.' }

const fmtDay = (v) => (v ? new Date(v).toLocaleDateString('en-GB', { dateStyle: 'medium' }) : '—')
const columns = {
  sizes: [
    { name: 'player', label: 'Player', field: 'player', align: 'left', sortable: true },
    { name: 'size', label: 'Size', field: 'size', align: 'left', sortable: true },
    { name: 'team', label: 'Team', field: 'team', align: 'left', sortable: true },
    { name: 'competition', label: 'Competition', field: 'competition', align: 'left', sortable: true },
    { name: 'season', label: 'Season', field: 'season', align: 'left', sortable: true },
    { name: 'game', label: 'Game', field: 'game', align: 'left', sortable: true },
    { name: 'date', label: 'Date', field: 'date', align: 'left', sortable: true, format: fmtDay },
    { name: 'source', label: 'Source', field: 'source', align: 'left', sortable: true },
    { name: 'sizeActions', label: '', field: 'sizeId', align: 'right' },
  ],
  players: [
    { name: 'player', label: 'Player', field: 'name', align: 'left', sortable: true },
    { name: 'records', label: 'Records', field: 'records', align: 'right', sortable: true },
    { name: 'sizes', label: 'Sizes Seen', field: (r) => r.sizes.join(', '), align: 'left' },
    { name: 'teams', label: 'Teams', field: (r) => r.teams.join(', '), align: 'left' },
    { name: 'createdUtc', label: 'Added', field: 'createdUtc', align: 'left', sortable: true, format: (v) => fmtDate(v) },
  ],
  sources: [
    { name: 'sourceName', label: 'Source', field: 'name', align: 'left', sortable: true },
    { name: 'records', label: 'Records', field: 'records', align: 'right', sortable: true },
    { name: 'createdUtc', label: 'Added', field: 'createdUtc', align: 'left', format: (v) => fmtDate(v) },
  ],
  runs: [
    { name: 'runId', label: '#', field: 'runId', align: 'left' },
    { name: 'status', label: 'Status', field: 'status', align: 'left' },
    { name: 'counts', label: 'Result', field: 'pagesFetched', align: 'left' },
    { name: 'startedBy', label: 'By', field: 'startedBy', align: 'left' },
    { name: 'startedUtc', label: 'Started', field: 'startedUtc', align: 'left', format: (v) => fmtDate(v) },
    { name: 'finishedUtc', label: 'Finished', field: 'finishedUtc', align: 'left', format: (v) => (v ? fmtDate(v) : '—') },
    { name: 'runActions', label: '', field: 'runId', align: 'right' },
  ],
  pages: [
    { name: 'url', label: 'Page', field: 'url', align: 'left' },
    { name: 'pageStatus', label: 'Status', field: 'status', align: 'left', sortable: true },
    { name: 'attempts', label: 'Tries', field: 'attempts', align: 'right' },
    { name: 'lastModified', label: 'Changed', field: 'lastModified', align: 'left', format: fmtDay },
    { name: 'fetchedUtc', label: 'Fetched', field: 'fetchedUtc', align: 'left', sortable: true, format: (v) => (v ? fmtDate(v) : '—') },
  ],
}
// The server's sort names, where they differ from the column's name.
function sortKey(v, col) {
  if (col === 'player') return v === 'players' ? 'name' : 'player'
  return { sourceName: 'name', pageStatus: 'status' }[col] || col
}

async function load(v = view.value) {
  const l = lists[v]
  const p = l.pagination
  const qs = new URLSearchParams({ page: p.page, pageSize: p.rowsPerPage, descending: p.descending })
  if (p.sortBy) qs.set('sortBy', sortKey(v, p.sortBy))
  if (l.search) qs.set('search', l.search)
  if (v === 'sizes') for (const [k, f] of Object.entries(filters.value)) qs.set(k, f.id)
  if (v === 'pages' && pageStatus.value) qs.set('status', pageStatus.value)
  l.loading = true
  try {
    const r = await api.get(`${urls[v]}?${qs}`)
    l.rows = r.items
    p.rowsNumber = r.total
  } finally { l.loading = false }
}

function onRequest({ pagination }) {
  Object.assign(list.value.pagination, { page: pagination.page, rowsPerPage: pagination.rowsPerPage || 100, sortBy: pagination.sortBy, descending: pagination.descending })
  load()
}

// Clicking a player, team, competition, source or run shows its size records.
function filterBy(key, id, label) {
  filters.value = { ...filters.value, [key]: { id, label } }
  lists.sizes.pagination.page = 1
  if (view.value === 'sizes') load()
  else view.value = 'sizes'
}
function clearFilter(key) {
  const { [key]: _, ...rest } = filters.value
  filters.value = rest
  lists.sizes.pagination.page = 1
  load()
}
const filterNames = { playerId: 'Player', teamId: 'Team', competitionId: 'Competition', sourceId: 'Source', runId: 'Written by' }
const activeFilters = computed(() => (view.value !== 'sizes' ? [] : Object.entries(filters.value).map(([key, f]) => ({ key, label: `${filterNames[key]}: ${f.label}` }))))
const exportUrl = computed(() => {
  const qs = new URLSearchParams()
  if (lists.sizes.search) qs.set('search', lists.sizes.search)
  for (const [k, f] of Object.entries(filters.value)) qs.set(k, f.id)
  return `/api/admin/data/sizes/export?${qs}`
})

watch(view, () => load())
watch(pageStatus, () => { lists.pages.pagination.page = 1; load() })
for (const v of Object.keys(lists)) watch(() => lists[v].search, () => { lists[v].pagination.page = 1; if (view.value === v) load() })

function deleteSize(row) {
  $q.dialog({ title: 'Delete Record?', message: `Delete the ${row.size} shirt of ${row.player}${row.game ? ` (${row.game})` : ''}? The spider adds it back if it reads that page again.`,
    ...dialogButtons('Delete', 'delete', 'negative') })
    .onOk(async () => { await api.del(`/api/admin/data/sizes/${row.sizeId}`); await Promise.all([load(), loadSummary()]) })
}

const logDialog = ref(false)
const logItem = ref(null)
async function showRun(row) {
  logItem.value = null
  logDialog.value = true
  logItem.value = await api.get(`/api/admin/data/runs/${row.runId}`)
}

onMounted(() => { loadSummary(); loadSpider(); load(); timer = setInterval(poll, 5000) })
onBeforeUnmount(() => clearInterval(timer))
</script>

<style scoped>
.wp-link { cursor: pointer; color: var(--q-primary); text-decoration: none; }
.wp-link:hover { text-decoration: underline; }
.wp-import-log {
  max-height: 320px; overflow: auto; margin: 0; padding: 10px 12px; border-radius: 6px; background: rgba(0, 0, 0, 0.04);
  font-family: 'JetBrains Mono', monospace; font-size: 12px; white-space: pre-wrap;
}
</style>
