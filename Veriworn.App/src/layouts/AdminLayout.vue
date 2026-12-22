<template>
  <!-- Administration: one area with a side menu of every admin page; the page itself shows on the right. -->
  <div class="page wp-admin">
    <nav class="wp-admin-nav" aria-label="Administration">
      <div class="wp-admin-nav-title"><q-icon name="admin_panel_settings" size="20px" />Administration</div>
      <div v-for="(group, i) in adminNav" :key="i" class="wp-admin-nav-group">
        <div v-if="group.label" class="wp-admin-nav-label">{{ group.label }}</div>
        <router-link v-for="item in group.items" :key="item.to" :to="item.to" class="wp-admin-nav-item" active-class="is-active"
          :class="{ 'is-active': route.path.startsWith(`${item.to}/`) }">
          <q-icon :name="item.icon" size="18px" />
          <span class="wp-admin-nav-text">{{ item.label }}</span>
          <span v-if="item.count && counts[item.count] != null" class="wp-admin-nav-count">{{ compact(counts[item.count]) }}</span>
        </router-link>
      </div>
    </nav>
    <main class="wp-admin-main">
      <!-- Only the page changes; the side menu stays put -->
      <router-view v-slot="{ Component, route: r }">
        <transition name="wp-page" mode="out-in" @before-leave="pageLeaving" @after-leave="pageLeft" @leave-cancelled="pageLeft">
          <component :is="Component" :key="r.path" />
        </transition>
      </router-view>
    </main>
  </div>
</template>

<script setup>
import { reactive, provide, watch } from 'vue'
import { useRoute } from 'vue-router'
import { api } from '../services/api.js'
import { adminNav } from '../constants/adminNav.js'
import { pageLeaving, pageLeft } from '../composables/pageTransition.js'

const route = useRoute()
const counts = reactive({})
const compact = (n) => new Intl.NumberFormat('en-GB', { notation: 'compact', maximumFractionDigits: 1 }).format(n || 0)

// The figures beside the menu items. Pages call refreshAdminCounts after adding or deleting something.
async function refresh() {
  const [o, d] = await Promise.all([api.get('/api/admin/overview').catch(() => null), api.get('/api/admin/data/summary').catch(() => null)])
  if (o) Object.assign(counts, { users: o.users, companies: o.companies, issuedReports: o.issuedReports, ...(o.lookupsByKind || {}) })
  if (d) Object.assign(counts, { players: d.players, records: d.records, sources: d.sources, runs: d.runs, pages: d.pages })
}
provide('refreshAdminCounts', refresh)
watch(() => route.path, refresh, { immediate: true })
</script>

<style scoped>
.wp-admin { display: grid; grid-template-columns: 240px minmax(0, 1fr); gap: 32px; align-items: start; }
.wp-admin-nav { position: sticky; top: 88px; display: flex; flex-direction: column; gap: 18px; }
.wp-admin-nav-title { display: flex; align-items: center; gap: 8px; font-weight: 700; font-size: 15px; padding: 0 10px; }
.wp-admin-nav-group { display: flex; flex-direction: column; gap: 2px; }
.wp-admin-nav-label { font-size: 11px; font-weight: 600; letter-spacing: 0.08em; text-transform: uppercase; color: var(--wp-muted, #6b7280); padding: 0 10px 4px; }
.wp-admin-nav-item {
  display: flex; align-items: center; gap: 10px; padding: 7px 10px; border-radius: 8px; color: inherit; text-decoration: none;
  font-size: 14px; border-left: 3px solid transparent;
}
.wp-admin-nav-item:hover { background: rgba(0, 0, 0, 0.04); }
.wp-admin-nav-item.is-active { background: var(--wp-tint); border-left-color: var(--q-primary); font-weight: 600; }
.wp-admin-nav-item.is-active .q-icon { color: var(--q-primary); }
.wp-admin-nav-text { flex: 1; min-width: 0; }
.wp-admin-nav-count { font-size: 12px; color: var(--wp-muted, #6b7280); font-variant-numeric: tabular-nums; }
.wp-admin-main { min-width: 0; }
/* The pages inside bring their own .page padding; inside the layout it is already applied once. */
.wp-admin-main :deep(> .page) { padding: 0; }

/* Narrow screens: the menu goes above the page as one scrolling row. */
@media (max-width: 900px) {
  .wp-admin { grid-template-columns: 1fr; gap: 16px; }
  .wp-admin-nav { position: static; flex-direction: row; overflow-x: auto; gap: 2px; padding-bottom: 8px; border-bottom: 1px solid var(--wp-line); scrollbar-width: thin; }
  .wp-admin-nav-title, .wp-admin-nav-label { display: none; }
  .wp-admin-nav-group { flex: none; flex-direction: row; }
  .wp-admin-nav-item { white-space: nowrap; border-left: 0; }
}
</style>
