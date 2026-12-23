<template>
  <!--
    The title panel every page shares, in the header's colours (css/polish.css): optional back button, icon + title, a one-line description, and the
    page's buttons on the right (default slot). Also names the browser tab after the page.
  -->
  <div class="wp-page-head" :class="{ 'no-print': noPrint }">
    <q-btn v-if="back" flat round icon="arrow_back" :to="back" class="wp-page-head-back">
      <q-tooltip>Back</q-tooltip>
    </q-btn>
    <img v-if="image" :src="image" alt="" class="wp-page-head-image" />
    <div class="wp-page-head-text">
      <h1 class="wp-title"><q-icon v-if="!image" :name="icon" class="wp-title-icon" />{{ title }}</h1>
      <div v-if="subtitle || $slots.subtitle" class="wp-page-head-sub"><slot name="subtitle">{{ subtitle }}</slot></div>
    </div>
    <div v-if="issued?.issuedHeadline" class="wp-page-head-issued">
      <GradeBadge :headline="issued.issuedHeadline" large />
      <div><b>{{ splitHeadline(issued.issuedHeadline).label }}</b><span>{{ issued.issuedReference }}</span></div>
    </div>
    <div v-if="$slots.default" class="wp-page-head-actions"><slot /></div>
  </div>
</template>

<script setup>
import { watchEffect } from 'vue'
import GradeBadge from './GradeBadge.vue'
import { splitHeadline } from '../constants/gradingGuide.js'
import { setTabTitle } from '../utils/lib.js'

const props = defineProps({
  title: { type: String, required: true },
  icon: { type: String, required: true },
  subtitle: String,
  back: [String, Object],
  // What the browser tab says (defaults to the title).
  tabTitle: String,
  noPrint: Boolean,
  // A photo to show in place of the icon: its address.
  image: String,
  // A shirt whose issued grade and reference are shown ({ issuedHeadline, issuedReference }).
  issued: Object,
})
watchEffect(() => setTabTitle(props.tabTitle || props.title))
</script>
