<template>
  <!-- Which side of the shirt a match photo shows: the same options as the photos of the shirt itself -->
  <q-select :model-value="modelValue || null" :options="views" :option-label="viewLabel" dense borderless options-dense clearable
    :loading="loading" :disable="loading" :display-value="modelValue ? viewLabel(modelValue) : 'Set View'" aria-label="View"
    class="wp-photo-view" :class="{ 'is-unset': !modelValue }" @update:model-value="(v) => emit('update:modelValue', v || null)" />
</template>

<script setup>
import { views, viewLabel } from '../utils/lib.js'

defineProps({ modelValue: { type: String, default: null }, loading: Boolean })
const emit = defineEmits(['update:modelValue'])
</script>

<style scoped>
.wp-photo-view { font-size: 12px; padding: 0 4px 0 8px; border-top: 1px solid var(--wp-line); }
.wp-photo-view :deep(.q-field__control), .wp-photo-view :deep(.q-field__native), .wp-photo-view :deep(.q-field__marginal) { min-height: 30px; height: 30px; }
.wp-photo-view :deep(.q-field__marginal) { font-size: 16px; }
.wp-photo-view.is-unset :deep(.q-field__native) { color: var(--q-primary); font-weight: 600; }
</style>
