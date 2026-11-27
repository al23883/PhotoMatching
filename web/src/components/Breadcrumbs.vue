<template>
  <q-breadcrumbs class="wp-breadcrumbs no-print q-mb-md" active-color="grey-8" gutter="xs">
    <template #separator><q-icon name="chevron_right" size="16px" color="grey-6" /></template>
    <q-breadcrumbs-el icon="home" to="/" aria-label="Home" />
    <q-breadcrumbs-el v-for="(c, i) in items" :key="i" :label="c.label" :icon="c.icon"
      :to="i < items.length - 1 ? c.to : undefined" />
  </q-breadcrumbs>
</template>

<script setup>
// The trail above each page: Home › section › item. The last crumb is the current page and isn't a link.
defineProps({ items: { type: Array, default: () => [] } })
</script>

<style scoped>
.wp-breadcrumbs { font-size: 13px; font-weight: 500; }
.wp-breadcrumbs :deep(a.q-breadcrumbs__el) { color: var(--q-primary); text-decoration: none; }
.wp-breadcrumbs :deep(a.q-breadcrumbs__el:hover) { text-decoration: underline; }
</style>
