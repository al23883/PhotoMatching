<template>
  <!--
    The title row every page shares: optional back button, eyebrow, icon + title, a one-line description, and the
    page's buttons on the right (default slot). Also names the browser tab after the page.
  -->
  <div class="wp-page-head" :class="{ 'no-print': noPrint }">
    <q-btn v-if="back" flat round icon="arrow_back" :to="back" class="wp-page-head-back">
      <q-tooltip>Back</q-tooltip>
    </q-btn>
    <div class="wp-page-head-text">
      <div v-if="eyebrow" class="wp-eyebrow">{{ eyebrow }}</div>
      <h1 class="wp-title"><q-icon :name="icon" class="wp-title-icon" />{{ title }}</h1>
      <div v-if="subtitle || $slots.subtitle" class="wp-page-head-sub"><slot name="subtitle">{{ subtitle }}</slot></div>
    </div>
    <div v-if="$slots.default" class="wp-page-head-actions"><slot /></div>
  </div>
</template>

<script setup>
import { watchEffect } from 'vue'
import { setTabTitle } from '../utils/lib.js'

const props = defineProps({
  title: { type: String, required: true },
  icon: { type: String, required: true },
  eyebrow: String,
  subtitle: String,
  back: [String, Object],
  // What the browser tab says (defaults to the title).
  tabTitle: String,
  noPrint: Boolean,
})
watchEffect(() => setTabTitle(props.tabTitle || props.title))
</script>
