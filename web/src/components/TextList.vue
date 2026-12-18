<template>
  <div>
    <div class="wp-tl-label">{{ label }}</div>
    <div v-if="hint" class="wp-tl-hint">{{ hint }}</div>
    <div v-for="(item, i) in modelValue" :key="i" class="row items-center no-wrap q-mb-sm" style="gap: 8px">
      <q-input outlined class="col" :model-value="item" @update:model-value="(v) => set(i, v)" />
      <q-btn flat dense round icon="close" color="grey-7" aria-label="Remove" @click="remove(i)"><q-tooltip>Remove</q-tooltip></q-btn>
    </div>
    <q-btn outline no-caps color="primary" icon="add" label="Add" @click="add" />
  </div>
</template>

<script setup>
// A short editable list of one-line answers (alterations, inconsistencies).
const props = defineProps({ modelValue: { type: Array, default: () => [] }, label: String, hint: String })
const emit = defineEmits(['update:modelValue'])
const set = (i, v) => emit('update:modelValue', props.modelValue.map((x, j) => (j === i ? v : x)))
const remove = (i) => emit('update:modelValue', props.modelValue.filter((_, j) => j !== i))
const add = () => emit('update:modelValue', [...props.modelValue, ''])
</script>

<style scoped>
/* Same as the questionnaire's question text */
.wp-tl-label { font-size: 14px; font-weight: 500; }
.wp-tl-hint { margin: 2px 0 10px; font-size: 12px; color: var(--wp-muted); }
</style>
