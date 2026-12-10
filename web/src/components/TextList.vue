<template>
  <div>
    <div class="text-body2">{{ label }}</div>
    <div v-if="hint" class="text-caption text-grey-6 q-mb-xs">{{ hint }}</div>
    <div v-for="(item, i) in modelValue" :key="i" class="row items-center no-wrap q-mb-xs">
      <q-input dense outlined class="col" :model-value="item" @update:model-value="(v) => set(i, v)" />
      <q-btn flat dense round size="sm" icon="close" @click="remove(i)"><q-tooltip>Remove</q-tooltip></q-btn>
    </div>
    <q-btn flat dense no-caps size="sm" color="primary" icon="add" label="Add" @click="add" />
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
