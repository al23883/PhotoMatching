<template>
  <!-- A row of choices for one part of the App Style. Plain buttons, so they don't change with the style being chosen. -->
  <div role="group" :aria-label="label">
    <div class="wp-as-label">{{ label }}</div>
    <div class="wp-choice">
      <button v-for="o in options" :key="o.value" type="button" class="wp-choice-opt" :class="{ 'is-on': o.value === modelValue }"
        :aria-pressed="o.value === modelValue" :disabled="disable" @click="$emit('update:modelValue', o.value)">{{ o.label }}</button>
    </div>
  </div>
</template>

<script setup>
// options: [{ value, label }]
defineProps({ modelValue: { type: String, required: true }, label: { type: String, required: true }, options: { type: Array, required: true }, disable: Boolean })
defineEmits(['update:modelValue'])
</script>

<style scoped>
.wp-choice { display: flex; flex-wrap: wrap; gap: 6px; }
.wp-choice-opt { min-height: 38px; padding: 6px 14px; font: inherit; font-size: 13.5px; font-weight: 600; color: var(--wp-text); background: var(--wp-surface);
  border: 1px solid var(--wp-line-strong); border-radius: 8px; cursor: pointer; }
.wp-choice-opt:hover:not(:disabled) { border-color: var(--wp-text); }
.wp-choice-opt:focus-visible { outline: 2px solid var(--q-primary); outline-offset: 2px; }
.wp-choice-opt.is-on { background: var(--wp-text); border-color: var(--wp-text); color: #fff; }
.wp-choice-opt:disabled { cursor: default; opacity: 0.6; }
</style>
