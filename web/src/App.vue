<template>
  <q-layout view="hHh lpR fFf">
    <q-header v-if="auth.user" class="wp-header no-print">
      <q-toolbar style="min-height: 96px" class="q-px-lg">
        <router-link to="/" class="row items-center no-wrap" style="text-decoration: none">
          <div>
            <div class="row items-center no-wrap" style="gap: 8px">
              <BrandWord class="wp-wordmark" :size="34" />
              <span class="wp-beta">BETA</span>
            </div>
            <div class="wp-tagline gt-sm">{{ PRODUCT.tagline }}</div>
          </div>
        </router-link>
        <q-space />
        <q-tabs shrink stretch inline-label class="wp-tabs" indicator-color="accent" active-color="white">
          <q-route-tab to="/" icon="checkroom" label="Shirts" exact />
          <q-route-tab to="/libraries" icon="photo_library" label="Photo Libraries" />
          <q-route-tab to="/results" icon="fact_check" label="Results" />
          <!-- Accuracy is hidden from the menu for now; the page is still reachable at /accuracy -->
          <!-- <q-route-tab to="/accuracy" icon="fact_check" label="Accuracy" /> -->
        </q-tabs>
        <!-- The company you're working in: shirts, libraries and reports are the company's -->
        <q-btn flat dense no-caps class="q-ml-md wp-account-btn" color="white" :aria-label="`Account menu for ${auth.user.displayName || auth.user.email}`">
          <span class="wp-account-avatar">{{ initials }}</span>
          <q-icon name="expand_more" size="20px" class="q-ml-xs" />
          <q-menu anchor="bottom right" self="top right" :offset="[0, 8]">
            <div class="row items-center no-wrap q-pa-md" style="min-width: 280px">
              <span class="wp-account-avatar wp-account-avatar--lg">{{ initials }}</span>
              <div class="q-ml-md" style="min-width: 0">
                <div class="text-weight-bold ellipsis">{{ auth.user.displayName || auth.user.email }}</div>
                <div v-if="auth.user.displayName" class="text-caption text-grey-6 ellipsis">{{ auth.user.email }}</div>
              </div>
            </div>
            <q-separator />
            <q-list style="min-width: 280px">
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
              <q-separator spaced />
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
      <!-- A slim one-line warning: no Claude API key for the company the user is working in -->
      <div v-if="status && !status.apiKeyConfigured" class="wp-key-bar bg-warning text-black">
        <q-icon name="key" size="18px" class="wp-key-bar-icon" />
        <span v-if="status.canManageCompany" class="wp-key-bar-text">Connect your Claude API key to start analysing shirts and building reports.</span>
        <span v-else class="wp-key-bar-text">Shirt analysis and reports are paused until a company admin connects a Claude API key.</span>
        <router-link v-if="status.canManageCompany && status.companyId" :to="`/company/${status.companyId}?tab=ai`" class="wp-key-bar-link">Connect API Key</router-link>
      </div>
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
import { PRODUCT } from './product.js'
import { ref, computed, watch, onMounted } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useQuasar } from 'quasar'
import { api, dialogButtons } from './lib.js'
import { auth, logout, currentCompany, canManageCompany, switchCompany } from './auth.js'
import BrandWord from './components/BrandWord.vue'
import { loadAppTheme } from './branding.js'

const router = useRouter()
const route = useRoute()
const $q = useQuasar()
const status = ref(null)
const company = computed(() => currentCompany())
const initials = computed(() => {
  const n = (auth.user?.displayName || auth.user?.email || '?').trim()
  const parts = n.includes('@') ? [n] : n.split(/\s+/)
  return (parts.length > 1 ? parts[0][0] + parts[parts.length - 1][0] : parts[0].slice(0, 2)).toUpperCase()
})
// The app takes on the current company's primary colour.
watch(() => [auth.user?.currentCompanyId, company.value?.primaryColor], ([id]) => loadAppTheme(id), { immediate: true })

// Pages that list the company's things just reload; anything else (one shirt or report) belongs to the old
// company, so go to the shirts list.
const listPages = ['/', '/libraries', '/results', '/accuracy']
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
/* Always one line: the message is cut short with "…" on narrow screens, the link never wraps. */
.wp-key-bar { display: flex; align-items: center; gap: 10px; height: 42px; padding: 0 clamp(12px, 3vw, 48px); font-size: 14px; line-height: 42px; white-space: nowrap; overflow: hidden; }
.wp-key-bar-icon { flex: none; }
.wp-key-bar-text { min-width: 0; overflow: hidden; text-overflow: ellipsis; }
.wp-key-bar-link { flex: none; color: inherit; font-weight: 700; text-decoration: underline; }
.wp-company-btn { padding: 4px 10px !important; border-radius: 10px; border: 1px solid rgba(255, 255, 255, 0.12); }
.wp-company-logo { display: inline-flex; align-items: center; justify-content: center; height: 26px; max-width: 64px; padding: 2px 4px; background: #fff; border-radius: 6px; }
.wp-company-logo img { max-height: 22px; max-width: 56px; object-fit: contain; display: block; }
.wp-company-active { color: inherit; background: rgba(var(--wp-lime-rgb), 0.08); }
.wp-account-btn { padding: 4px 6px 4px 4px !important; border-radius: 999px; }
.wp-account-avatar { display: inline-flex; align-items: center; justify-content: center; width: 38px; height: 38px; border-radius: 50%; flex-shrink: 0;
  background: var(--wp-header-accent); color: var(--wp-header); font: 700 14px/1 var(--wp-display); letter-spacing: 0.02em; }
.wp-account-avatar--lg { width: 44px; height: 44px; font-size: 16px; }
</style>
