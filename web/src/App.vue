<template>
  <q-layout view="hHh lpR fFf">
    <q-header v-if="auth.user" class="wp-header no-print">
      <q-toolbar style="min-height: 64px" class="q-px-lg">
        <router-link to="/" class="row items-center no-wrap" style="text-decoration: none">
          <WornprintMark :size="34" tone="onDark" />
          <div class="q-ml-md">
            <div class="wp-wordmark">{{ PRODUCT_WORD }}</div>
            <div class="wp-tagline gt-sm">{{ PRODUCT.tagline }}</div>
          </div>
        </router-link>
        <q-space />
        <q-tabs shrink stretch inline-label class="wp-tabs" indicator-color="accent" active-color="white">
          <q-route-tab to="/" icon="checkroom" label="Shirts" exact />
          <q-route-tab to="/libraries" icon="photo_library" label="Photo Libraries" />
          <q-route-tab to="/runs" icon="description" label="Reports" />
          <q-route-tab to="/accuracy" icon="fact_check" label="Accuracy" />
        </q-tabs>
        <!-- The company you're working in: shirts, libraries and reports are the company's -->
        <q-btn flat no-caps dense class="q-ml-sm wp-company-btn" color="white">
          <span v-if="company?.hasLogo" class="wp-company-logo"><img :src="`/api/companies/${company.id}/logo?v=${company.logoVersion || ''}`" alt="" /></span>
          <q-icon v-else name="business" size="20px" />
          <span class="q-ml-sm ellipsis gt-xs" style="max-width: 180px">{{ company?.name || 'No Company' }}</span>
          <q-icon name="arrow_drop_down" size="18px" />
          <q-menu anchor="bottom right" self="top right">
            <q-list style="min-width: 260px">
              <q-item-label header>Your Companies</q-item-label>
              <q-item v-for="c in auth.user.companies || []" :key="c.id" clickable v-close-popup :active="c.id === auth.user.currentCompanyId"
                active-class="wp-company-active" @click="pickCompany(c)">
                <q-item-section avatar>
                  <q-icon :name="c.id === auth.user.currentCompanyId ? 'radio_button_checked' : 'radio_button_unchecked'" :color="c.id === auth.user.currentCompanyId ? 'primary' : 'grey-6'" />
                </q-item-section>
                <q-item-section>
                  <q-item-label class="ellipsis">{{ c.name }}</q-item-label>
                  <q-item-label caption>{{ c.role }}</q-item-label>
                </q-item-section>
              </q-item>
              <q-separator />
              <q-item v-if="company" clickable :to="`/company/${company.id}`" v-close-popup>
                <q-item-section avatar><q-icon name="tune" /></q-item-section>
                <q-item-section>{{ canManageCompany(company) ? 'Company Settings & Branding' : 'Company Details' }}</q-item-section>
              </q-item>
              <q-item clickable v-close-popup @click="newCompany">
                <q-item-section avatar><q-icon name="add_business" /></q-item-section>
                <q-item-section>New Company</q-item-section>
              </q-item>
            </q-list>
          </q-menu>
        </q-btn>
        <q-btn flat round dense icon="account_circle" color="white" class="q-ml-sm">
          <q-menu anchor="bottom right" self="top right">
            <div class="q-pa-md" style="min-width: 200px">
              <div class="text-weight-medium ellipsis">{{ auth.user.displayName || auth.user.email }}</div>
              <div class="text-caption text-grey-5 ellipsis">{{ auth.user.email }}</div>
            </div>
            <q-separator />
            <q-list>
              <q-item clickable to="/profile" v-close-popup>
                <q-item-section avatar><q-icon name="badge" /></q-item-section>
                <q-item-section>My Profile</q-item-section>
              </q-item>
              <q-item v-if="auth.user.isAdmin" clickable to="/admin" v-close-popup>
                <q-item-section avatar><q-icon name="admin_panel_settings" /></q-item-section>
                <q-item-section>Admin</q-item-section>
              </q-item>
              <q-item clickable v-close-popup @click="signOut">
                <q-item-section avatar><q-icon name="logout" /></q-item-section>
                <q-item-section>Sign Out</q-item-section>
              </q-item>
            </q-list>
          </q-menu>
        </q-btn>
      </q-toolbar>
      <q-banner v-if="status && !status.apiKeyConfigured" dense class="bg-warning text-black">
        <template #avatar><q-icon name="key" /></template>
        No Claude API key configured. Add it to src/Wornprint.Api/appsettings.Local.json (Claude:ApiKey) or set ANTHROPIC_API_KEY, then restart the API.
      </q-banner>
    </q-header>
    <q-page-container>
      <router-view v-slot="{ Component, route }">
        <transition name="wp-fade" mode="out-in">
          <component :is="Component" :key="`${route.path}#${auth.user?.currentCompanyId ?? ''}`" />
        </transition>
      </router-view>
    </q-page-container>
  </q-layout>
</template>

<script setup>
import { PRODUCT, PRODUCT_WORD } from './product.js'
import { ref, computed, watch, onMounted } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useQuasar } from 'quasar'
import { api, dialogButtons } from './lib.js'
import { auth, logout, currentCompany, canManageCompany, switchCompany } from './auth.js'
import WornprintMark from './components/WornprintMark.vue'
import { loadAppTheme } from './branding.js'

const router = useRouter()
const route = useRoute()
const $q = useQuasar()
const status = ref(null)
const company = computed(() => currentCompany())
// The app takes on the current company's primary colour.
watch(() => [auth.user?.currentCompanyId, company.value?.primaryColor], ([id]) => loadAppTheme(id), { immediate: true })

// Pages that list the company's things just reload; anything else (one shirt or report) belongs to the old
// company, so go to the shirts list.
const listPages = ['/', '/libraries', '/runs', '/accuracy']
async function pickCompany(c) {
  if (c.id === auth.user.currentCompanyId) return
  await switchCompany(c.id)
  if (!listPages.includes(route.path) && !route.path.startsWith('/company') && !route.path.startsWith('/profile') && !route.path.startsWith('/admin')) router.push('/')
  $q.notify({ type: 'positive', icon: 'business', message: `Now working in ${c.name}`, timeout: 1600 })
}
function newCompany() {
  $q.dialog({
    title: 'New Company',
    message: 'You’ll be its owner. You can add people and set up its branding next.',
    prompt: { model: '', type: 'text', label: 'Company Name', isValid: (v) => !!v.trim() },
    ...dialogButtons('Create Company', 'add_business'),
  }).onOk(async (name) => {
    const c = await api.post('/api/companies', { name })
    await switchCompany(c.id)
    router.push(`/company/${c.id}`)
  })
}

async function loadStatus() {
  if (!auth.user) { status.value = null; return }
  try { status.value = await api.get('/api/status') } catch { /* ignore */ }
}
onMounted(loadStatus)
watch(() => auth.user, loadStatus)

async function signOut() {
  await logout()
  router.push('/login')
}
</script>

<style>
.wp-company-btn { padding: 4px 10px !important; border-radius: 10px; border: 1px solid rgba(255, 255, 255, 0.12); }
.wp-company-logo { display: inline-flex; align-items: center; justify-content: center; height: 26px; max-width: 64px; padding: 2px 4px; background: #fff; border-radius: 6px; }
.wp-company-logo img { max-height: 22px; max-width: 56px; object-fit: contain; display: block; }
.wp-company-active { color: inherit; background: rgba(var(--wp-lime-rgb), 0.08); }
</style>
