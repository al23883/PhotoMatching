<template>
  <q-btn outline dense no-caps color="primary" class="wp-details-btn no-print" :icon="icon" :label="open ? 'Hide Details' : 'Details'">
    <slot />
  </q-btn>
</template>

<script setup>
import { computed } from 'vue'

// Every "Details" button in the app, so they always share one size, style and colour. Put a q-tooltip in the slot.
// open: leave out when it opens a window; true / false when it shows or hides something on the page.
const props = defineProps({ open: { type: Boolean, default: null } })
const icon = computed(() => (props.open === null ? 'info' : props.open ? 'expand_less' : 'expand_more'))
</script>

<style scoped>
.wp-details-btn.q-btn { flex: none; height: 34px; min-height: 34px; padding: 0 12px; border-radius: 8px; font-size: 13px; font-weight: 600; }
.wp-details-btn :deep(.q-icon) { font-size: 18px; margin-right: 6px; }
</style>
