<template>
  <div class="page">
    <PageHeader eyebrow="Dashboard" icon="business" title="Your Companies" subtitle="Choose a company to see its shirts, photo libraries and results.">
      <q-btn-toggle v-if="companies.length" v-model="view" class="wp-view-toggle" unelevated no-caps toggle-color="primary"
        color="white" text-color="grey-7" :options="[
          { value: 'table', slot: 'table', 'aria-label': 'Table view' },
          { value: 'grid', slot: 'grid', 'aria-label': 'Grid view' } ]">
        <template #table><q-icon name="view_list" /><q-tooltip>Table</q-tooltip></template>
        <template #grid><q-icon name="grid_view" /><q-tooltip>Grid</q-tooltip></template>
      </q-btn-toggle>
      <q-btn v-if="auth.user?.isAdmin" color="primary" unelevated icon="add_business" label="New Company" @click="newCompany" />
    </PageHeader>

    <EmptyState v-if="!companies.length" icon="business" title="No Companies Yet"
      :text="auth.user?.isAdmin ? 'Create the first company to get started.' : 'Ask a company’s admin to add you to it.'">
      <q-btn v-if="auth.user?.isAdmin" color="primary" unelevated icon="add_business" label="New Company" @click="newCompany" />
    </EmptyState>

    <!-- Table view -->
    <q-table v-else-if="view === 'table'" class="wp-table wp-table--click" flat bordered :rows="companies" :columns="columns" row-key="id"
      :pagination="{ rowsPerPage: 25, sortBy: 'name' }" :rows-per-page-options="[10, 25, 50, 0]" :hide-pagination="companies.length <= 10"
      @row-click="(e, c) => router.push(companyPath('/shirts', c.slug))">
      <template #body-cell-logo="props">
        <q-td :props="props">
          <span class="wp-company-chip" :style="colours(props.row)">
            <img v-if="props.row.hasLogo" :src="companyLogoUrl(props.row)" alt="" />
            <template v-else>{{ initials(props.row.name) }}</template>
          </span>
        </q-td>
      </template>
      <template #body-cell-name="props">
        <q-td :props="props">
          <router-link :to="companyPath('/shirts', props.row.slug)" class="wp-company-link" @click.stop>{{ props.row.name }}</router-link>
          <div class="wp-company-address">/{{ props.row.slug }}</div>
        </q-td>
      </template>
      <template #body-cell-settings="props">
        <q-td :props="props">
          <q-btn v-if="canManageCompany(props.row)" flat dense no-caps size="sm" color="grey-8" icon="tune" label="Settings"
            :to="companyPath('/settings', props.row.slug)" @click.stop />
        </q-td>
      </template>
    </q-table>

    <!-- Grid view (default) -->
    <div v-else class="wp-companies">
      <q-card v-for="c in companies" :key="c.id" class="wp-company" :style="colours(c)">
        <router-link :to="companyPath('/shirts', c.slug)" class="wp-company-open" :aria-label="`Open ${c.name}`">
          <div class="wp-company-band">
            <span v-if="c.hasLogo" class="wp-company-card-logo"><img :src="companyLogoUrl(c)" alt="" /></span>
            <span v-else class="wp-company-initials">{{ initials(c.name) }}</span>
          </div>
          <div class="wp-company-body">
            <div class="wp-company-name">{{ c.name }}</div>
            <div class="wp-company-address">/{{ c.slug }}</div>
            <div class="wp-company-facts">
              <span><b>{{ c.shirts }}</b> {{ c.shirts === 1 ? 'shirt' : 'shirts' }}</span>
              <span><b>{{ c.results }}</b> {{ c.results === 1 ? 'result' : 'results' }}</span>
              <span><b>{{ c.members }}</b> {{ c.members === 1 ? 'member' : 'members' }}</span>
            </div>
          </div>
        </router-link>
        <div class="wp-company-foot">
          <span class="text-caption text-grey-7">You: {{ myRoleLabel(c.role) }}</span>
          <q-btn v-if="canManageCompany(c)" flat dense no-caps size="sm" color="grey-8" icon="tune" label="Settings" :to="companyPath('/settings', c.slug)" />
        </div>
      </q-card>
    </div>
  </div>
</template>

<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { useQuasar } from 'quasar'
import { api } from '../services/api.js'
import { auth, refreshMe, canManageCompany, myRoleLabel } from '../stores/auth.js'
import { companyPath, companyLogoUrl } from '../stores/companyAddress.js'
import { appColours } from '../utils/appTheme.js'
import { dialogButtons } from '../utils/lib.js'

const router = useRouter()
const $q = useQuasar()
const companies = computed(() => auth.user?.companies || [])
const colours = (c) => ({ '--co-band': appColours(c)?.['--wp-header'] || 'var(--wp-header)', '--co-line': appColours(c)?.['--wp-header-accent'] || 'var(--wp-header-accent)' })
const initials = (name) => name.split(/\s+/).filter(Boolean).slice(0, 2).map((w) => w[0]).join('').toUpperCase()

// Grid or table view, remembered across visits.
const view = ref(localStorage.getItem('wp-companies-view') === 'table' ? 'table' : 'grid')
watch(view, (v) => localStorage.setItem('wp-companies-view', v))
const columns = [
  { name: 'logo', label: '', field: 'hasLogo', align: 'left', style: 'width: 128px' },
  { name: 'name', label: 'Company', field: 'name', align: 'left', sortable: true, sort: (a, b) => a.localeCompare(b) },
  { name: 'shirts', label: 'Shirts', field: 'shirts', align: 'right', sortable: true },
  { name: 'results', label: 'Results', field: 'results', align: 'right', sortable: true },
  { name: 'members', label: 'Members', field: 'members', align: 'right', sortable: true },
  { name: 'role', label: 'Your Role', field: (c) => myRoleLabel(c.role), align: 'left', sortable: true },
  { name: 'settings', label: '', field: 'id', align: 'right' },
]

// The figures, and any company you've been added to since signing in.
onMounted(refreshMe)

function newCompany() {
  $q.dialog({
    title: 'New Company',
    message: 'You’ll be its Company Admin. You can add people and set up its branding next.',
    prompt: { model: '', type: 'text', label: 'Company Name', isValid: (v) => !!v.trim() },
    ...dialogButtons('Create Company', 'add_business'),
  }).onOk(async (name) => {
    const c = await api.post('/api/companies', { name })
    await refreshMe()
    router.push(companyPath('/settings', c.slug))
  })
}
</script>

<style scoped>
.wp-companies { display: grid; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); gap: 20px; }
.wp-company { display: flex; flex-direction: column; overflow: hidden; }
.wp-company:hover, .wp-company:focus-within { border-color: var(--co-line); box-shadow: 0 14px 32px rgba(14, 16, 18, 0.12); }
.wp-company-open { flex: 1; color: inherit; text-decoration: none; display: block; }
.wp-company-band { display: flex; align-items: center; justify-content: center; height: 132px; padding: 16px; background: var(--co-band); border-bottom: 4px solid var(--co-line); }
.wp-company-card-logo { display: flex; align-items: center; justify-content: center; max-width: 100%; }
.wp-company-card-logo img { max-height: 96px; max-width: 100%; object-fit: contain; display: block; }
.wp-company-initials { color: #fff; font: 700 38px/1 var(--wp-display); letter-spacing: 0.02em; }
.wp-company-body { padding: 16px 18px 12px; }
.wp-company-name { font: 700 18px/1.3 var(--wp-display); overflow-wrap: anywhere; }
.wp-company-address { font-size: 13px; color: var(--wp-muted); overflow-wrap: anywhere; }
.wp-company-facts { display: flex; flex-wrap: wrap; gap: 4px 16px; margin-top: 12px; font-size: 13.5px; color: var(--wp-muted); }
.wp-company-facts b { color: var(--wp-text); }
.wp-company-foot { display: flex; align-items: center; justify-content: space-between; min-height: 44px; padding: 6px 10px 6px 18px; border-top: 1px solid var(--wp-line); }
.wp-company-chip { display: flex; align-items: center; justify-content: center; width: 104px; height: 44px; padding: 5px 8px; border-radius: 8px; background: var(--co-band); color: #fff; font: 700 16px/1 var(--wp-display); }
.wp-company-chip img { max-width: 100%; max-height: 100%; object-fit: contain; display: block; }
.wp-company-link { color: inherit; font-weight: 700; text-decoration: none; }
.wp-company-link:hover, .wp-company-link:focus-visible { text-decoration: underline; }
</style>
