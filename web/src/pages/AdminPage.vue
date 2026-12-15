<template>
  <div class="page">
    <Breadcrumbs :items="[{ label: 'Admin', to: '/admin' }, { label: tabLabels[tab] }]" />
    <PageHeader eyebrow="Admin" icon="admin_panel_settings" :title="tabLabels[tab]" :tab-title="`Admin · ${tabLabels[tab]}`"
      :subtitle="tabSubs[tab]" />

    <q-tabs v-model="tab" inline-label class="q-mb-md wp-tabs-dark" align="left" active-color="primary" indicator-color="primary" no-caps>
      <q-tab name="overview" icon="insights" label="Overview" />
      <q-tab name="users" icon="group" :label="`Users${users.length ? ` (${users.length})` : ''}`" />
      <q-tab name="companies" icon="business" :label="`Companies${companies.length ? ` (${companies.length})` : ''}`" />
      <q-tab name="lookups" icon="list" label="Dropdown Values" />
      <q-tab name="data" icon="dataset" label="Data" />
    </q-tabs>

    <q-tab-panels v-model="tab" animated class="bg-transparent">
      <!-- Overview -->
      <q-tab-panel name="overview" class="q-pa-none">
        <div v-if="overview" class="wp-admin-stats">
          <q-card v-for="s in stats" :key="s.label" class="wp-admin-stat" :class="{ 'cursor-pointer': s.tab }" @click="s.tab && (tab = s.tab)">
            <q-card-section>
              <div class="row items-center no-wrap">
                <q-icon :name="s.icon" size="22px" color="primary" class="q-mr-sm" />
                <div class="wp-eyebrow">{{ s.label }}</div>
              </div>
              <div class="wp-admin-stat-value">{{ s.value }}</div>
              <div class="text-caption text-grey-7">{{ s.sub }}</div>
            </q-card-section>
          </q-card>
        </div>
        <div v-else class="wp-admin-stats">
          <q-card v-for="n in 6" :key="n" class="wp-admin-stat q-pa-md">
            <q-skeleton type="text" width="50%" />
            <q-skeleton type="text" width="40%" height="44px" />
            <q-skeleton type="text" width="70%" />
          </q-card>
        </div>
      </q-tab-panel>

      <!-- Users -->
      <q-tab-panel name="users" class="q-pa-none">
        <q-card>
          <q-card-section class="row items-center" style="gap: 8px">
            <q-input class="wp-field wp-admin-search" outlined dense clearable v-model="userSearch" placeholder="Search users">
              <template #prepend><q-icon name="search" /></template>
            </q-input>
            <q-space />
            <q-btn color="primary" unelevated icon="person_add" label="Add User" @click="editUser()" />
          </q-card-section>
          <q-table flat class="wp-table" :rows="users" :columns="userCols" row-key="id" :filter="userSearch" :filter-method="filterUsers"
            :pagination="{ rowsPerPage: 10, sortBy: 'name' }" :rows-per-page-options="[10, 25, 50, 0]"
            no-results-label="No users match your search." no-data-label="No users yet.">
            <template #body-cell-name="p">
              <q-td :props="p">
                <div class="row items-center no-wrap">
                  <q-avatar size="32px" color="primary" text-color="white" class="q-mr-sm text-weight-bold">{{ initials(p.row) }}</q-avatar>
                  <div style="min-width: 0">
                    <div class="text-weight-medium ellipsis">
                      {{ p.row.displayName || '—' }}
                      <q-badge v-if="p.row.id === auth.user?.id" color="grey-3" text-color="grey-8" class="q-ml-xs">You</q-badge>
                    </div>
                    <div class="text-caption text-grey-7 ellipsis">{{ p.row.email }}</div>
                  </div>
                </div>
              </q-td>
            </template>
            <template #body-cell-isAdmin="p">
              <q-td :props="p">
                <q-toggle :model-value="p.row.isAdmin" color="primary" :disable="p.row.id === auth.user?.id"
                  @update:model-value="(v) => setAdmin(p.row, v)">
                  <q-tooltip v-if="p.row.id === auth.user?.id">You can't remove your own admin rights</q-tooltip>
                </q-toggle>
              </q-td>
            </template>
            <template #body-cell-status="p">
              <q-td :props="p">
                <q-badge v-if="p.row.isLocked" color="negative" label="Locked" />
                <q-badge v-else color="positive" label="Active" />
                <div v-if="p.row.accessFailedCount" class="text-caption text-grey-7">{{ p.row.accessFailedCount }} failed sign-in{{ p.row.accessFailedCount === 1 ? '' : 's' }}</div>
              </q-td>
            </template>
            <template #body-cell-companies="p">
              <q-td :props="p">
                <q-chip v-for="c in p.row.companies" :key="c.id" dense square size="sm" clickable @click="$router.push(`/company/${c.id}`)">
                  {{ c.name }}<span v-if="c.role !== 'Member'" class="text-grey-6 q-ml-xs">· {{ c.role }}</span>
                </q-chip>
                <span v-if="!p.row.companies.length" class="text-negative text-caption">None</span>
              </q-td>
            </template>
            <template #body-cell-tokens="p">
              <q-td :props="p">{{ compact(p.value) }}</q-td>
            </template>
            <template #body-cell-lastActiveUtc="p">
              <q-td :props="p"><span :class="p.value ? '' : 'text-grey-6'">{{ p.value ? fmtDate(p.value) : 'Never' }}</span></q-td>
            </template>
            <template #body-cell-actions="p">
              <q-td :props="p" class="text-right no-wrap">
                <q-btn flat dense size="sm" icon="edit" @click="editUser(p.row)"><q-tooltip>Edit</q-tooltip></q-btn>
                <q-btn flat dense size="sm" icon="password" @click="resetPw(p.row)"><q-tooltip>Set password</q-tooltip></q-btn>
                <q-btn flat dense size="sm" :icon="p.row.isLocked ? 'lock_open' : 'lock'" :disable="p.row.id === auth.user?.id"
                  @click="setLocked(p.row, !p.row.isLocked)"><q-tooltip>{{ p.row.isLocked ? 'Unlock' : 'Lock (block sign-in)' }}</q-tooltip></q-btn>
                <q-btn flat dense size="sm" icon="delete" color="negative" :disable="p.row.id === auth.user?.id"
                  @click="delUser(p.row)"><q-tooltip>Delete</q-tooltip></q-btn>
              </q-td>
            </template>
          </q-table>
        </q-card>
      </q-tab-panel>

      <!-- Companies -->
      <q-tab-panel name="companies" class="q-pa-none">
        <q-card>
          <q-card-section class="row items-center" style="gap: 8px">
            <q-input class="wp-field wp-admin-search" outlined dense clearable v-model="companySearch" placeholder="Search companies">
              <template #prepend><q-icon name="search" /></template>
            </q-input>
            <q-space />
            <q-btn color="primary" unelevated icon="add_business" label="Add Company" @click="addCompany" />
          </q-card-section>
          <q-table flat class="wp-table" :rows="companies" :columns="companyCols" row-key="id" :filter="companySearch"
            :pagination="{ rowsPerPage: 10, sortBy: 'name' }" :rows-per-page-options="[10, 25, 50, 0]"
            no-results-label="No companies match your search." no-data-label="No companies yet.">
            <template #body-cell-name="p">
              <q-td :props="p">
                <div class="row items-center no-wrap">
                  <span class="wp-admin-co-logo q-mr-sm">
                    <img v-if="p.row.hasLogo" :src="`/api/companies/${p.row.id}/logo?v=${p.row.logoVersion || ''}`" alt="" />
                    <q-icon v-else name="business" color="grey-7" />
                  </span>
                  <div style="min-width: 0">
                    <div class="text-weight-medium ellipsis">{{ p.row.name }}</div>
                    <div class="text-caption text-grey-7 ellipsis">{{ p.row.owners.join(', ') || 'No owner' }}</div>
                  </div>
                </div>
              </q-td>
            </template>
            <template #body-cell-actions="p">
              <q-td :props="p" class="text-right no-wrap">
                <q-btn flat dense size="sm" icon="tune" :to="`/company/${p.row.id}`"><q-tooltip>Settings, branding and members</q-tooltip></q-btn>
              </q-td>
            </template>
          </q-table>
        </q-card>
      </q-tab-panel>

      <!-- Dropdown values -->
      <q-tab-panel name="lookups" class="q-pa-none">
        <q-card>
          <q-card-section class="row items-center" style="gap: 8px">
            <q-btn-toggle v-model="kind" no-caps unelevated toggle-color="primary" color="white" text-color="grey-7" class="wp-view-toggle"
              :options="kinds.map((k) => ({ label: `${k.label} (${countOf(k.value)})`, value: k.value, icon: k.icon }))" />
            <q-input class="wp-field wp-admin-search" outlined dense clearable v-model="lookupSearch" placeholder="Search values">
              <template #prepend><q-icon name="search" /></template>
            </q-input>
            <q-space />
            <q-btn color="primary" unelevated icon="add" label="Add Value" @click="editLookup()" />
          </q-card-section>
          <q-table flat class="wp-table" :rows="filteredLookups" :columns="lookupCols" row-key="id" :filter="lookupSearch" :pagination="{ rowsPerPage: 10 }"
            no-results-label="No values match your search." :rows-per-page-options="[10, 25, 50, 0]">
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
                <q-btn flat dense size="sm" icon="edit" @click="editLookup(p.row)"><q-tooltip>Edit</q-tooltip></q-btn>
                <q-btn flat dense size="sm" icon="delete" color="negative" @click="delLookup(p.row)"><q-tooltip>Delete</q-tooltip></q-btn>
              </q-td>
            </template>
          </q-table>
        </q-card>
      </q-tab-panel>

      <!-- Player shirt-size data -->
      <q-tab-panel name="data" class="q-pa-none">
        <AdminDataPanel @lookups="(k) => { kind = k; tab = 'lookups' }" />
      </q-tab-panel>
    </q-tab-panels>

    <!-- Add / edit dropdown value -->
    <q-dialog v-model="dialog">
      <q-card class="wp-form-card" style="width: 420px; max-width: 94vw">
        <div class="wp-form-head">
          <div class="wp-form-title">{{ form.id ? 'Edit Value' : 'Add Value' }}</div>
          <q-btn flat round dense icon="close" class="wp-form-close" v-close-popup />
        </div>
        <q-card-section class="wp-form-body column" style="gap: 12px">
          <q-input class="wp-field" outlined v-model="form.value" label="Value" autofocus />
          <q-checkbox v-if="kind === 'ClubCountry'" v-model="form.isCountry" color="primary" label="This is a national team (country)" />
          <q-select v-if="kind === 'Competition' || (kind === 'ClubCountry' && !form.isCountry)" v-model="form.countryId" class="wp-field" outlined
            emit-value map-options clearable use-input input-debounce="0" label="Country (Optional)" :options="countryOptions"
            @filter="filterCountries" hint="A country from the Clubs & Countries values" />
          <div v-if="kind === 'ClubCountry'" class="row no-wrap" style="gap: 12px">
            <q-input class="col wp-field" outlined v-model="form.color1" label="Primary Colour" placeholder="#15502F" />
            <q-input class="col wp-field" outlined v-model="form.color2" label="Secondary Colour" placeholder="#FFFFFF" />
          </div>
        </q-card-section>
        <div class="wp-form-actions">
          <q-btn flat icon="close" label="Cancel" v-close-popup />
          <q-btn color="primary" unelevated :icon="form.id ? 'save' : 'add'" :label="form.id ? 'Save' : 'Add'" :disable="!form.value" @click="saveLookup" />
        </div>
      </q-card>
    </q-dialog>

    <!-- Add / edit user -->
    <q-dialog v-model="userDialog">
      <q-card class="wp-form-card" style="width: 440px; max-width: 94vw">
        <div class="wp-form-head">
          <div class="wp-form-title">{{ userForm.id ? 'Edit User' : 'Add User' }}</div>
          <q-btn flat round dense icon="close" class="wp-form-close" v-close-popup />
        </div>
        <q-form @submit.prevent="saveUser">
          <q-card-section class="wp-form-body column" style="gap: 12px">
            <q-input class="wp-field" outlined v-model="userForm.email" type="email" label="Email" autofocus
              :rules="[(v) => /.+@.+\..+/.test(v || '') || 'Enter a valid email']" hide-bottom-space />
            <q-input class="wp-field" outlined v-model="userForm.displayName" label="Display Name (Optional)" />
            <q-input v-if="!userForm.id" class="wp-field" outlined v-model="userForm.password" :type="showPw ? 'text' : 'password'" label="Password"
              hint="At least 8 characters" :rules="[(v) => (v || '').length >= 8 || 'At least 8 characters']">
              <template #append><q-icon :name="showPw ? 'visibility_off' : 'visibility'" class="cursor-pointer" @click="showPw = !showPw" /></template>
            </q-input>
            <q-toggle v-model="userForm.isAdmin" color="primary" label="Administrator" :disable="userForm.id === auth.user?.id" />
            <template v-if="!userForm.id">
              <q-select v-model="userForm.companyId" class="wp-field" outlined emit-value map-options clearable label="Company"
                :options="companies.map((c) => ({ label: c.name, value: c.id }))" hint="Leave empty to start a new company for them" />
              <q-select v-if="userForm.companyId" v-model="userForm.companyRole" class="wp-field" outlined label="Role In The Company" :options="['Member', 'Admin', 'Owner']" />
              <q-input v-else v-model="userForm.newCompanyName" class="wp-field" outlined label="New Company Name" :placeholder="userForm.displayName || userForm.email" />
            </template>
            <div v-else class="text-caption text-grey-6">To change which companies they belong to, open the company from the Companies tab.</div>
          </q-card-section>
          <div class="wp-form-actions">
            <q-btn flat icon="close" label="Cancel" v-close-popup />
            <q-btn type="submit" color="primary" unelevated :icon="userForm.id ? 'save' : 'person_add'" :label="userForm.id ? 'Save' : 'Add User'" :loading="saving" />
          </div>
        </q-form>
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useQuasar } from 'quasar'
import { api, fmtDate, dialogButtons } from '../lib.js'
import { auth } from '../auth.js'
import { loadLookups } from '../lookups.js'
import AdminDataPanel from '../components/AdminDataPanel.vue'

const $q = useQuasar()
const tab = ref('overview')
const tabLabels = { overview: 'Overview', users: 'Users', companies: 'Companies', lookups: 'Dropdown Values', data: 'Data' }
const tabSubs = {
  overview: 'How the site is being used: people, shirts, libraries, reports and Claude usage at a glance.',
  users: 'Everyone who can sign in. Add, edit or remove people and choose who is an admin.',
  companies: 'Every company: who owns it and what it holds. Open one to change its branding and members.',
  lookups: 'The choices offered in the dropdowns: kit types, manufacturers, clubs and countries with their colours, and competitions.',
  data: 'Player shirt sizes from the football shirts on mws.com: run the spider, browse what it found, and export it as CSV.',
}
const overview = ref(null)
const users = ref([])
const companies = ref([])
const companySearch = ref('')
const allLookups = ref([])
const kind = ref('KitType')
const kinds = [{ label: 'Kit Types', value: 'KitType', icon: 'checkroom' }, { label: 'Manufacturers', value: 'Manufacturer', icon: 'factory' },
  { label: 'Clubs & Countries', value: 'ClubCountry', icon: 'shield' }, { label: 'Competitions', value: 'Competition', icon: 'emoji_events' }]
const userSearch = ref('')
const lookupSearch = ref('')
const dialog = ref(false)
const form = ref({})
const userDialog = ref(false)
const userForm = ref({})
const showPw = ref(false)
const saving = ref(false)

const nf = new Intl.NumberFormat('en-GB')
const compact = (n) => new Intl.NumberFormat('en-GB', { notation: 'compact', maximumFractionDigits: 1 }).format(n || 0)
const initials = (u) => (u.displayName || u.email || '?').split(/[\s@.]+/).filter(Boolean).slice(0, 2).map((w) => w[0].toUpperCase()).join('')

const stats = computed(() => {
  const o = overview.value
  const rs = o.runsByStatus || {}
  const inProgress = ['Queued', 'Fingerprinting', 'Scanning', 'Comparing', 'Reporting'].reduce((t, k) => t + (rs[k] || 0), 0)
  const lk = o.lookupsByKind || {}
  return [
    { icon: 'group', label: 'Users', value: nf.format(o.users), sub: `${o.admins} admin${o.admins === 1 ? '' : 's'}`, tab: 'users' },
    { icon: 'business', label: 'Companies', value: nf.format(o.companies || 0), sub: 'Shirts, libraries and reports belong to a company', tab: 'companies' },
    { icon: 'checkroom', label: 'Shirts', value: nf.format(o.shirts), sub: `${nf.format(o.shirtPhotos)} reference photos` },
    { icon: 'photo_library', label: 'Photo Libraries', value: nf.format(o.libraries), sub: `${nf.format(o.sourcePhotos)} photos indexed` },
    { icon: 'description', label: 'Reports', value: nf.format(o.runs), sub: `${rs.Completed || 0} completed · ${inProgress} in progress · ${rs.Failed || 0} failed` },
    { icon: 'token', label: 'Claude Tokens', value: compact(o.inputTokens + o.outputTokens), sub: `${compact(o.inputTokens)} in · ${compact(o.outputTokens)} out` },
    { icon: 'list', label: 'Dropdown Values', value: nf.format((lk.KitType || 0) + (lk.Manufacturer || 0) + (lk.ClubCountry || 0) + (lk.Competition || 0)),
      sub: `${lk.ClubCountry || 0} clubs & countries · ${lk.Competition || 0} competitions · ${lk.Manufacturer || 0} makers · ${lk.KitType || 0} kit types`, tab: 'lookups' },
  ]
})

const userCols = [
  { name: 'name', label: 'User', field: (r) => r.displayName || r.email, align: 'left', sortable: true },
  { name: 'isAdmin', label: 'Admin', field: 'isAdmin', align: 'left', sortable: true },
  { name: 'companies', label: 'Companies', field: (r) => r.companies.map((c) => c.name).join(', '), align: 'left', sortable: true },
  { name: 'status', label: 'Status', field: 'isLocked', align: 'left', sortable: true },
  { name: 'shirts', label: 'Shirts', field: 'shirts', align: 'right', sortable: true },
  { name: 'libraries', label: 'Libraries', field: 'libraries', align: 'right', sortable: true },
  { name: 'runs', label: 'Reports', field: 'runs', align: 'right', sortable: true },
  { name: 'tokens', label: 'Tokens', field: 'tokens', align: 'right', sortable: true },
  { name: 'lastActiveUtc', label: 'Last Active', field: 'lastActiveUtc', align: 'left', sortable: true },
  { name: 'actions', label: '', field: 'id', align: 'right' },
]
function filterUsers(rows, term) {
  const t = (term || '').toLowerCase()
  return rows.filter((r) => [r.email, r.displayName, r.isAdmin ? 'admin' : '', r.isLocked ? 'locked' : 'active']
    .some((v) => (v || '').toLowerCase().includes(t)))
}

const lookupCols = computed(() => [
  ...(kind.value === 'ClubCountry' ? [{ name: 'swatch', label: '', field: 'color1', align: 'left', style: 'width: 40px' }] : []),
  { name: 'value', label: 'Value', field: 'value', align: 'left', sortable: true },
  ...(kind.value === 'ClubCountry' ? [{ name: 'type', label: 'Type', field: (r) => (r.isCountry ? 'Country' : 'Club'), align: 'left', sortable: true }] : []),
  ...(kind.value === 'ClubCountry' ? [{ name: 'colours', label: 'Colours', field: (r) => `${r.color1 || ''} ${r.color2 || ''}`, align: 'left' }] : []),
  ...(kind.value === 'ClubCountry' || kind.value === 'Competition' ? [{ name: 'country', label: 'Country', field: 'country', align: 'left', sortable: true }] : []),
  ...(kind.value === 'Competition' ? [] : [{ name: 'used', label: 'Shirts Using It', field: 'used', align: 'right', sortable: true }]),
  ...(kind.value === 'ClubCountry' || kind.value === 'Competition' ? [{ name: 'sizeRecords', label: 'Size Records', field: 'sizeRecords', align: 'right', sortable: true }] : []),
  { name: 'actions', label: '', field: 'id', align: 'right' },
])
const filteredLookups = computed(() => allLookups.value.filter((l) => l.kind === kind.value))
const countOf = (k) => allLookups.value.filter((l) => l.kind === k).length
const allCountries = computed(() => allLookups.value.filter((l) => l.kind === 'ClubCountry' && l.isCountry && l.id !== form.value.id)
  .map((l) => ({ label: l.value, value: l.id })).sort((a, b) => a.label.localeCompare(b.label)))
const countryFilter = ref('')
const countryOptions = computed(() => allCountries.value.filter((c) => c.label.toLowerCase().includes(countryFilter.value)))
function filterCountries(val, update) { update(() => { countryFilter.value = (val || '').toLowerCase() }) }

async function loadOverview() { overview.value = await api.get('/api/admin/overview') }
async function loadUsers() { users.value = await api.get('/api/admin/users') }
async function loadCompanies() { companies.value = await api.get('/api/admin/companies') }
const companyCols = [
  { name: 'name', label: 'Company', field: 'name', align: 'left', sortable: true },
  { name: 'members', label: 'Members', field: 'members', align: 'right', sortable: true },
  { name: 'shirts', label: 'Shirts', field: 'shirts', align: 'right', sortable: true },
  { name: 'libraries', label: 'Libraries', field: 'libraries', align: 'right', sortable: true },
  { name: 'runs', label: 'Reports', field: 'runs', align: 'right', sortable: true },
  { name: 'createdUtc', label: 'Created', field: 'createdUtc', align: 'left', sortable: true, format: (v) => fmtDate(v) },
  { name: 'actions', label: '', field: 'id', align: 'right' },
]
function addCompany() {
  $q.dialog({ title: 'Add A Company', message: 'Its owner must already have an account. They can add others from the company’s settings.',
    prompt: { model: '', type: 'text', label: 'Company Name', isValid: (v) => !!v.trim() }, ...dialogButtons('Next', 'arrow_forward') })
    .onOk((name) => $q.dialog({ title: `Owner Of ${name}`, message: 'The email of the person who will own it.',
      prompt: { model: auth.user?.email || '', type: 'email', label: 'Owner Email', isValid: (v) => /.+@.+\..+/.test(v) }, ...dialogButtons('Add Company', 'add_business') })
      .onOk(async (ownerEmail) => {
        await api.post('/api/admin/companies', { name, ownerEmail })
        $q.notify({ type: 'positive', message: `Added ${name}` })
        await Promise.all([loadCompanies(), loadUsers(), loadOverview()])
      }))
}
async function loadAll() { allLookups.value = await api.get('/api/admin/lookups') }

// ---- users ----
function editUser(row) {
  userForm.value = row
    ? { id: row.id, email: row.email, displayName: row.displayName || '', isAdmin: row.isAdmin }
    : { email: '', displayName: '', password: '', isAdmin: false, companyId: null, companyRole: 'Member', newCompanyName: '' }
  showPw.value = false
  userDialog.value = true
}
async function saveUser() {
  saving.value = true
  try {
    const f = userForm.value
    if (f.id) await api.put(`/api/admin/users/${f.id}`, { email: f.email, displayName: f.displayName, isAdmin: f.isAdmin })
    else await api.post('/api/admin/users', { email: f.email, password: f.password, displayName: f.displayName, isAdmin: f.isAdmin,
      companyId: f.companyId || null, companyRole: f.companyRole, newCompanyName: f.newCompanyName })
    $q.notify({ type: 'positive', message: f.id ? 'User updated' : `Added ${f.email}` })
    userDialog.value = false
    await Promise.all([loadUsers(), loadOverview(), loadCompanies()])
  } catch { /* api() already shows the error */ } finally { saving.value = false }
}
async function setAdmin(u, v) {
  await api.put(`/api/admin/users/${u.id}`, { displayName: u.displayName, isAdmin: v })
  await Promise.all([loadUsers(), loadOverview()])
}
async function setLocked(u, locked) {
  await api.post(`/api/admin/users/${u.id}/lock`, { locked })
  $q.notify({ type: 'positive', message: locked ? `${u.email} can no longer sign in` : `${u.email} unlocked` })
  await loadUsers()
}
function resetPw(u) {
  $q.dialog({ title: `Set Password For ${u.email}`, message: 'At least 8 characters.', prompt: { model: '', type: 'password', isValid: (v) => v.length >= 8 }, ...dialogButtons('Set Password', 'password') })
    .onOk(async (pw) => { await api.post(`/api/admin/users/${u.id}/password`, { newPassword: pw }); $q.notify({ type: 'positive', message: 'Password updated' }) })
}
function delUser(u) {
  $q.dialog({ title: 'Delete User?', message: `Delete ${u.email}? The shirts and reports they added stay with their company.`, ...dialogButtons('Delete', 'delete', 'negative') })
    .onOk(async () => { await api.del(`/api/admin/users/${u.id}`); await Promise.all([loadUsers(), loadOverview()]) })
}

// ---- dropdown values ----
function editLookup(row) {
  form.value = row ? { ...row } : { value: '', color1: '', color2: '', isCountry: false, countryId: null, kind: kind.value }
  dialog.value = true
}
async function saveLookup() {
  const body = { kind: kind.value, value: form.value.value, color1: form.value.color1, color2: form.value.color2, isCountry: !!form.value.isCountry,
    countryId: form.value.countryId || null }
  if (form.value.id) await api.put(`/api/admin/lookups/${form.value.id}`, body)
  else await api.post('/api/admin/lookups', body)
  dialog.value = false
  await Promise.all([loadAll(), loadOverview()])
  await loadLookups(true)
}
function delLookup(row) {
  if (row.sizeRecords) {
    $q.notify({ type: 'warning', message: `${row.sizeRecords} player shirt-size record(s) use “${row.value}”, so it can't be deleted.` })
    return
  }
  const usedMsg = row.used ? ` ${row.used} shirt(s) use it; they keep their text but it won't be offered in the dropdown.` : ''
  $q.dialog({ title: 'Delete Value?', message: `Remove “${row.value}” from the dropdown?${usedMsg}`, ...dialogButtons('Delete', 'delete', 'negative') })
    .onOk(async () => { await api.del(`/api/admin/lookups/${row.id}`); await Promise.all([loadAll(), loadOverview()]); await loadLookups(true) })
}

onMounted(() => { loadOverview(); loadUsers(); loadCompanies(); loadAll() })
</script>

<style scoped>
.wp-admin-search { width: 260px; max-width: 100%; }
.wp-admin-co-logo { display: inline-flex; align-items: center; justify-content: center; width: 40px; height: 32px; border-radius: 6px; background: #fff; flex: none; }
.wp-admin-co-logo img { max-width: 34px; max-height: 26px; object-fit: contain; }
.wp-admin-stats { display: grid; grid-template-columns: repeat(auto-fill, minmax(260px, 1fr)); gap: 16px; }
.wp-admin-stat { transition: box-shadow 0.15s; }
.wp-admin-stat.cursor-pointer:hover { box-shadow: 0 4px 18px rgba(0, 0, 0, 0.12); }
.wp-admin-stat-value { font-size: 32px; font-weight: 700; line-height: 1.1; margin: 10px 0 4px; }
</style>
