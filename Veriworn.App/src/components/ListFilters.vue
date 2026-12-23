<template>
  <!-- Above a list: a search box, a status to narrow it by, and how many are showing. -->
  <div class="wp-filters">
    <q-input v-model="filters.search" class="wp-field wp-filters-search" outlined dense clearable type="search" :placeholder="placeholder" :aria-label="placeholder">
      <template #prepend><q-icon name="search" /></template>
    </q-input>
    <q-select v-if="statuses.length" v-model="filters.status" class="wp-field wp-filters-status" outlined dense clearable emit-value map-options options-dense
      :options="statuses" label="Status" />
    <span v-if="shown !== total" class="wp-filters-count" role="status">{{ shown }} of {{ total }}</span>
  </div>
</template>

<script setup>
// The model is the list's filters from useListFilters. statuses: [{ value, label }].
const filters = defineModel({ type: Object, required: true })
defineProps({
  placeholder: { type: String, required: true },
  statuses: { type: Array, default: () => [] },
  shown: { type: Number, required: true },
  total: { type: Number, required: true },
})
</script>

<style scoped>
.wp-filters { display: flex; flex-wrap: wrap; align-items: center; gap: 12px; margin-bottom: 16px; }
.wp-filters-search { flex: 1 1 280px; max-width: 460px; }
.wp-filters-status { flex: 0 1 210px; min-width: 170px; }
.wp-filters-count { font-size: 13.5px; color: var(--wp-muted); }
.wp-filters-search :deep(input::-webkit-search-cancel-button) { display: none; }
</style>
