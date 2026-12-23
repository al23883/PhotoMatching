<template>
  <!-- Switch company: a button in the header that opens a drawer on the right. Only for people in more than one company. -->
  <template v-if="companies.length > 1">
    <q-btn flat round class="wp-switcher-btn" icon="swap_horiz" aria-label="Switch company" aria-haspopup="dialog" @click="open = true">
      <q-tooltip>Switch Company</q-tooltip>
    </q-btn>
    <q-dialog v-model="open" position="right" full-height class="wp-switcher no-print" aria-label="Switch company">
      <q-card class="wp-switcher-panel">
        <div class="wp-switcher-head">
          <div class="wp-switcher-title">Switch Company</div>
          <q-btn v-close-popup flat round dense icon="close" aria-label="Close" />
        </div>
        <q-list class="wp-switcher-list">
          <q-item v-for="c in companies" :key="c.id" v-close-popup clickable :to="companyPath('/shirts', c.slug)" class="wp-switcher-item"
            :class="{ 'is-open': c.id === company?.id }" active-class="" :aria-current="c.id === company?.id ? 'true' : undefined">
            <q-item-section avatar>
              <span class="wp-switcher-chip" :style="companyBand(c)">
                <img v-if="c.hasLogo" :src="companyLogoUrl(c)" alt="" />
                <template v-else>{{ companyInitials(c.name) }}</template>
              </span>
            </q-item-section>
            <q-item-section>
              <q-item-label class="wp-switcher-name">{{ c.name }}</q-item-label>
              <q-item-label caption>{{ myRoleLabel(c.role) }}</q-item-label>
            </q-item-section>
            <q-item-section v-if="c.id === company?.id" side><q-icon name="check_circle" color="primary" /></q-item-section>
          </q-item>
        </q-list>
        <q-separator />
        <q-item v-close-popup clickable to="/" exact class="wp-switcher-all">
          <q-item-section avatar><q-icon name="dashboard" /></q-item-section>
          <q-item-section>All Companies</q-item-section>
        </q-item>
      </q-card>
    </q-dialog>
  </template>
</template>

<script setup>
import { computed, ref } from 'vue'
import { auth, currentCompany, myRoleLabel } from '../stores/auth.js'
import { companyPath, companyLogoUrl } from '../stores/companyAddress.js'
import { companyBand, companyInitials } from '../utils/appTheme.js'
import { alphabetical } from '../utils/lib.js'

const open = ref(false)
const company = computed(() => currentCompany())
const companies = computed(() => alphabetical(auth.user?.companies || [], (c) => c.name))
</script>

<!-- Not scoped: the drawer is drawn outside this component, at the end of the page. -->
<style>
.wp-switcher-btn { flex: none; margin-left: 8px; color: var(--wp-header-text); }
.wp-switcher .q-dialog__inner { padding: 0; }
.wp-switcher .q-dialog__inner > .wp-switcher-panel { display: flex; flex-direction: column; width: 380px; max-width: 90vw; border-radius: 0; }
.wp-switcher-head { display: flex; flex: none; align-items: center; justify-content: space-between; padding: 16px 12px 16px 20px; border-bottom: 1px solid var(--wp-line); }
.wp-switcher-title { font: 700 18px/1.3 var(--wp-display); }
.wp-switcher-list { flex: 1; min-height: 0; overflow-y: auto; padding: 12px; }
.wp-switcher-item { padding: 10px 12px; border-radius: 10px; }
.wp-switcher-item + .wp-switcher-item { margin-top: 4px; }
.wp-switcher-item.is-open { background: var(--wp-tint); }
.wp-switcher-chip { display: flex; align-items: center; justify-content: center; width: 72px; height: 44px; padding: 5px 8px; border-radius: 8px; background: var(--co-band); color: #fff; font: 700 16px/1 var(--wp-display); }
.wp-switcher-chip img { max-width: 100%; max-height: 100%; object-fit: contain; display: block; }
.wp-switcher-name { font-weight: 400; overflow-wrap: anywhere; }
.wp-switcher-all { flex: none; min-height: 56px; padding: 8px 24px; }
</style>
