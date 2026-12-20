<template>
  <!-- A colour for one part of the App Style: the company's primary or secondary (following them if they change), or any other. -->
  <div role="group" :aria-label="label">
    <div class="wp-as-label">{{ label }}</div>
    <div class="wp-colours">
      <button v-for="o in brand" :key="o.value" type="button" class="wp-colour" :class="{ 'is-on': o.value === modelValue }" :aria-pressed="o.value === modelValue"
        :disabled="disable" @click="$emit('update:modelValue', o.value)">
        <span class="wp-colour-dot" :style="{ background: styleColour(company, o.value) }" />{{ o.label }}
      </button>
      <button type="button" class="wp-colour" :class="{ 'is-on': own }" :aria-pressed="own" :disabled="disable">
        <span class="wp-colour-dot" :class="{ 'is-any': !own }" :style="own ? { background: modelValue } : null" />{{ own ? modelValue.toUpperCase() : 'Other…' }}
        <q-popup-proxy v-if="!disable" transition-show="scale" transition-hide="scale">
          <q-color :model-value="styleColour(company, modelValue)" default-view="spectrum" format-model="hex" @update:model-value="(v) => $emit('update:modelValue', v)" />
        </q-popup-proxy>
      </button>
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue'
import { styleColour } from '../utils/appStyle.js'

const props = defineProps({ modelValue: { type: String, required: true }, label: { type: String, required: true }, company: Object, disable: Boolean })
defineEmits(['update:modelValue'])
const brand = [{ value: '', label: 'Primary' }, { value: 'secondary', label: 'Secondary' }]
const own = computed(() => props.modelValue.startsWith('#'))
</script>

<style scoped>
.wp-colours { display: flex; flex-wrap: wrap; gap: 6px; }
.wp-colour { display: inline-flex; align-items: center; gap: 8px; min-height: 38px; padding: 6px 14px 6px 8px; font: inherit; font-size: 13.5px; font-weight: 600; color: var(--wp-text);
  background: var(--wp-surface); border: 1px solid var(--wp-line-strong); border-radius: 8px; cursor: pointer; }
.wp-colour:hover:not(:disabled) { border-color: var(--wp-text); }
.wp-colour:focus-visible { outline: 2px solid var(--q-primary); outline-offset: 2px; }
.wp-colour.is-on { border-color: var(--wp-text); box-shadow: inset 0 0 0 1px var(--wp-text); }
.wp-colour:disabled { cursor: default; opacity: 0.6; }
.wp-colour-dot { width: 22px; height: 22px; border-radius: 6px; border: 1px solid var(--wp-line-strong); }
.wp-colour-dot.is-any { background: conic-gradient(#E5484D, #F2C200, #30A46C, #2E79C4, #8E4EC6, #E5484D); }
</style>
