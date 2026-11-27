<template>
  <!-- Bullet points; click one to read its fuller explanation. Everything is expanded when printed. -->
  <ul class="wp-points" :class="{ 'wp-points--dense': dense }">
    <li v-for="(p, i) in items" :key="i" :class="{ 'is-open': open.has(i), 'has-detail': !!p.detail }">
      <div class="wp-point" :role="p.detail ? 'button' : undefined" :tabindex="p.detail ? 0 : undefined"
        @click="toggle(i, p)" @keydown.enter.prevent="toggle(i, p)" @keydown.space.prevent="toggle(i, p)">
        <span class="wp-point-dot" />
        <span class="wp-point-text">{{ p.point }}</span>
        <q-icon v-if="p.detail" name="expand_more" class="wp-point-chev no-print" size="18px" />
      </div>
      <div v-if="p.detail" class="wp-point-detail pre-wrap">{{ p.detail }}</div>
    </li>
  </ul>
</template>

<script setup>
import { reactive } from 'vue'

defineProps({ items: { type: Array, default: () => [] }, dense: Boolean }) // [{ point, detail }]
const open = reactive(new Set())
function toggle(i, p) {
  if (!p.detail) return
  open.has(i) ? open.delete(i) : open.add(i)
}
</script>

<style scoped>
.wp-points { list-style: none; margin: 0; padding: 0; }
.wp-points li + li { margin-top: 6px; }
.wp-point { display: flex; align-items: flex-start; gap: 10px; padding: 4px 6px; margin: 0 -6px; border-radius: 8px; line-height: 1.45; }
.has-detail > .wp-point { cursor: pointer; }
.has-detail > .wp-point:hover, .has-detail > .wp-point:focus-visible { background: var(--wp-surface-2); outline: none; }
.wp-point-dot { flex: none; width: 7px; height: 7px; border-radius: 50%; background: var(--q-primary); margin-top: 0.55em; }
.wp-point-text { flex: 1; }
.wp-point-chev { flex: none; color: var(--wp-muted); transition: transform 0.2s; margin-top: 1px; }
.is-open .wp-point-chev { transform: rotate(180deg); }
.wp-point-detail { display: none; margin: 2px 0 6px 17px; padding: 8px 12px; border-left: 2px solid var(--wp-line-strong);
  color: var(--wp-muted); font-size: 0.92em; line-height: 1.5; }
.is-open .wp-point-detail { display: block; }
.wp-points--dense .wp-point { padding: 2px 6px; }
@media print {
  .wp-point-detail { display: block !important; border-left-color: #ccc; }
}
</style>
