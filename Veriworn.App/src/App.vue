<template>
  <q-layout view="hHh lpR fFf">
    <q-header v-if="auth.user" class="wp-header no-print">
      <q-toolbar class="wp-header-bar">
        <!-- Inside a company: its own logo (its name until it has one). Anywhere else: Veriworn's. -->
        <router-link v-if="company" :to="companyPath('/shirts')" class="wp-company-brand" :aria-label="`${company.name}: shirts`">
          <span v-if="company.hasLogo" class="wp-company-logo"><img :src="companyLogoUrl(company)" alt="" /></span>
          <span v-else class="wp-company-brand-name">{{ company.name }}</span>
        </router-link>
        <router-link v-else to="/" class="row items-center no-wrap" style="text-decoration: none">
          <div>
            <div class="row items-center no-wrap" style="gap: 8px">
              <BrandLogo :height="34" tone="onDark" />
              <span class="wp-beta">BETA</span>
            </div>
            <div class="wp-tagline gt-sm">{{ PRODUCT.tagline }}</div>
          </div>
        </router-link>
        <HeaderArt />
        <q-tabs shrink stretch :inline-label="$q.screen.gt.xs" class="wp-tabs" indicator-color="accent" active-color="white">
          <template v-if="company">
            <q-route-tab :to="companyPath('/shirts')" icon="checkroom" label="Shirts" />
            <q-route-tab :to="companyPath('/libraries')" icon="photo_library" label="Photo Libraries" />
            <q-route-tab :to="companyPath('/results')" icon="fact_check" label="Results" />
            <q-route-tab :to="companyPath('/settings')" icon="tune" label="Settings" />
            <!-- Accuracy is hidden from the menu for now; the page is still reachable at /{company}/accuracy -->
          </template>
          <template v-else>
            <q-route-tab to="/" icon="business" label="Companies" exact />
            <!-- Admins only: Administration, with its own side menu (users, companies, reference data, shirt sizes) -->
            <q-route-tab v-if="auth.user.isAdmin" to="/admin" icon="admin_panel_settings" label="Admin" />
          </template>
        </q-tabs>
        <!-- Always in sight; just the icon where there isn't room for the words -->
        <q-btn flat no-caps to="/help" icon="menu_book" :label="$q.screen.gt.sm ? 'Help Guide' : undefined" class="q-ml-md wp-guide-btn" aria-label="Help Guide">
          <q-tooltip v-if="!$q.screen.gt.sm">Help Guide</q-tooltip>
        </q-btn>
        <q-btn flat dense no-caps class="q-ml-sm wp-account-btn" color="white" :aria-label="`Account menu for ${auth.user.displayName || auth.user.email}`">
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
              <q-item v-for="c in alphabetical(auth.user.companies || [], (x) => x.name)" :key="c.id" clickable v-close-popup :active="c.id === company?.id"
                active-class="wp-company-active" :to="companyPath('/shirts', c.slug)">
                <q-item-section avatar>
                  <q-icon :name="c.id === company?.id ? 'radio_button_checked' : 'radio_button_unchecked'" :color="c.id === company?.id ? 'primary' : 'grey-6'" />
                </q-item-section>
                <q-item-section>
                  <q-item-label class="ellipsis">{{ c.name }}</q-item-label>
                  <q-item-label caption>{{ myRoleLabel(c.role) }}</q-item-label>
                </q-item-section>
              </q-item>
              <q-item clickable to="/" exact v-close-popup>
                <q-item-section avatar><q-icon name="dashboard" /></q-item-section>
                <q-item-section>All Companies</q-item-section>
              </q-item>
              <q-separator spaced />
              <q-item v-if="auth.user.isAdmin" clickable to="/admin" v-close-popup>
                <q-item-section avatar><q-icon name="admin_panel_settings" /></q-item-section>
                <q-item-section>Administration</q-item-section>
              </q-item>
              <q-item clickable to="/profile" v-close-popup>
                <q-item-section avatar><q-icon name="badge" /></q-item-section>
                <q-item-section>My Profile</q-item-section>
              </q-item>
              <q-item clickable to="/help" v-close-popup>
                <q-item-section avatar><q-icon name="menu_book" /></q-item-section>
                <q-item-section>Help Guide</q-item-section>
              </q-item>
              <q-item clickable v-close-popup @click="signOut">
                <q-item-section avatar><q-icon name="logout" /></q-item-section>
                <q-item-section>Sign Out</q-item-section>
              </q-item>
            </q-list>
          </q-menu>
        </q-btn>
      </q-toolbar>
      <!-- A slim one-line warning: no Claude API key for the open company -->
      <div v-if="company && status && !status.apiKeyConfigured" class="wp-key-bar">
        <q-icon name="key" size="18px" class="wp-key-bar-icon" />
        <span v-if="status.canManageCompany" class="wp-key-bar-text">Connect your Claude API key to start analysing shirts and building reports.</span>
        <span v-else class="wp-key-bar-text">Shirt analysis and reports are paused until a company admin connects a Claude API key.</span>
        <router-link v-if="status.canManageCompany" :to="companyPath('/settings?tab=ai')" class="wp-key-bar-link">Connect API Key</router-link>
      </div>
    </q-header>
    <!-- Pages open to everyone that ask for it (the guide): the logo and a way to sign in -->
    <q-header v-else-if="$route.meta.guestHeader" class="wp-header no-print">
      <q-toolbar class="wp-header-bar wp-header-bar--guest">
        <router-link to="/login" class="row items-center no-wrap" style="text-decoration: none; gap: 8px" :aria-label="`${PRODUCT.name}: sign in`">
          <BrandLogo :height="34" tone="onDark" />
          <span class="wp-beta">BETA</span>
        </router-link>
        <HeaderArt />
        <q-space />
        <q-btn flat no-caps to="/login" icon="login" label="Sign In" class="wp-guide-btn" />
      </q-toolbar>
    </q-header>
    <q-page-container>
      <router-view v-slot="{ Component, route }">
        <transition :name="pageTransition" mode="out-in" @before-leave="pageLeaving" @after-leave="pageLeft" @leave-cancelled="pageLeft">
          <component :is="Component" :key="pageKey(route.path)" />
        </transition>
      </router-view>
    </q-page-container>
  </q-layout>
</template>

<script setup>
import { PRODUCT } from './constants/product.js'
import { pageTransition, pageKey, pageLeaving, pageLeft } from './composables/pageTransition.js'
import { ref, computed, watch } from 'vue'
import { useRouter } from 'vue-router'
import { api } from './services/api.js'
import { alphabetical } from './utils/lib.js'
import { applyAppColours } from './utils/appTheme.js'
import { auth, logout, currentCompany, myRoleLabel } from './stores/auth.js'
import { companyPath, companyLogoUrl } from './stores/companyAddress.js'
import BrandLogo from './components/BrandLogo.vue'
import HeaderArt from './components/HeaderArt.vue'

const router = useRouter()
const status = ref(null)
const company = computed(() => currentCompany())
const initials = computed(() => {
  const n = (auth.user?.displayName || auth.user?.email || '?').trim()
  const parts = n.includes('@') ? [n] : n.split(/\s+/)
  return (parts.length > 1 ? parts[0][0] + parts[parts.length - 1][0] : parts[0].slice(0, 2)).toUpperCase()
})

async function loadStatus() {
  status.value = null
  if (!auth.user || !company.value) return
  try { status.value = await api.get('/api/status') } catch { /* ignore */ }
}
// Again when the user is re-read (e.g. after a key is saved) or another company is opened.
watch([() => auth.user, () => company.value?.slug], loadStatus, { immediate: true })
// The company's colours on its pages; Veriworn's everywhere else.
watch(company, applyAppColours, { immediate: true })

async function signOut() {
  await logout()
  router.push('/login')
}
</script>

<style>
/* Always one line: the message is cut short with "…" on narrow screens, the link never wraps. */
.wp-key-bar { display: flex; align-items: center; gap: 10px; height: 40px; padding: 0 clamp(16px, 3vw, 48px); font-size: 14px; line-height: 40px;
  background: var(--wp-warn-bg); color: var(--wp-warn-text); border-bottom: 1px solid var(--wp-warn-line); white-space: nowrap; overflow: hidden; }
.wp-key-bar-icon { flex: none; color: var(--wp-warn-strong); }
.wp-key-bar-text { min-width: 0; overflow: hidden; text-overflow: ellipsis; }
.wp-key-bar-link { flex: none; color: inherit; font-weight: 700; text-decoration: underline; }
/* The artwork (HeaderArt) lies behind everything else in the banner. */
.wp-header-bar { position: relative; min-height: 72px; padding: 0 clamp(16px, 3vw, 48px); }
.wp-header-bar > :not(.wp-header-pitch) { position: relative; z-index: 1; }
.wp-company-brand { display: flex; align-items: center; gap: 14px; min-width: 0; color: var(--wp-header-text); text-decoration: none; }
.wp-company-logo { display: inline-flex; flex: none; align-items: center; justify-content: center; max-width: 170px; }
.wp-company-logo img { max-height: 52px; max-width: 100%; object-fit: contain; display: block; }
.wp-company-brand-name { font: 700 20px/1.2 var(--wp-display); overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
/* On a phone the menu has a row of its own under the logo, so every page is there to tap. */
@media (max-width: 599px) {
  .wp-header-bar { flex-wrap: wrap; min-height: 0; padding: 8px 12px 0; }
  .wp-company-brand { max-width: calc(100% - 140px); }
  .wp-header-bar--guest { padding-bottom: 8px; }
  /* Room for the guide and account buttons beside the logo */
  .wp-header-bar:not(.wp-header-bar--guest) .wp-beta { display: none; }
  .wp-header-bar:not(.wp-header-bar--guest) .wp-guide-btn { margin-left: auto !important; }
  .wp-company-logo img { max-height: 40px; }
  .wp-header-bar .wp-tabs { order: 1; flex: 0 0 100%; margin-top: 4px; }
  .wp-header-bar .wp-tabs .q-tab { flex: 1 1 0; min-width: 0; min-height: 50px; padding: 0 2px; }
  .wp-header-bar .wp-tabs .q-tab__label { font-size: 11.5px; line-height: 1.3; }
  .wp-header-bar .wp-tabs .q-tab__icon { font-size: 21px; width: 21px; height: 21px; }
}
.wp-company-active { color: inherit; background: rgba(var(--wp-lime-rgb), 0.08); }
.wp-guide-btn { flex: none; min-height: 40px; padding: 4px 14px; border-radius: 999px; color: var(--wp-header-text); font-weight: 700; background: rgba(255, 255, 255, 0.14); border: 1px solid rgba(255, 255, 255, 0.45); }
.wp-guide-btn:hover { background: rgba(255, 255, 255, 0.24); }
@media (max-width: 1023px) { .wp-header-bar:not(.wp-header-bar--guest) .wp-guide-btn { min-width: 40px; padding: 4px; } }
.wp-account-btn { flex: none; padding: 4px 6px 4px 4px !important; border-radius: 999px; }
.wp-account-avatar { display: inline-flex; align-items: center; justify-content: center; width: 36px; height: 36px; border-radius: 50%; flex-shrink: 0;
  background: var(--wp-fill); color: #FFFFFF; font: 700 14px/1 var(--wp-display); letter-spacing: 0.02em; }
.wp-account-avatar--lg { width: 44px; height: 44px; font-size: 16px; }
</style>
