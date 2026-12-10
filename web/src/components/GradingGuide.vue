<template>
  <!-- The customer grading guide (spec section 9). "compact" fits it on the back page of a printed report. -->
  <div class="wp-gg" :class="{ 'wp-gg--compact': compact }">
    <h2>What your grade means</h2>
    <table class="wp-gg-table">
      <tbody><tr v-for="g in GRADE_MEANINGS" :key="g.grade"><th>{{ g.grade }}</th><td>{{ g.text }}</td></tr></tbody>
    </table>
    <p class="wp-gg-note">{{ SIGNED_SHIRTS }}</p>

    <h2>What helps your grade</h2>
    <ul><li v-for="h in HELPS" :key="h.lead"><b>{{ h.lead }}</b> {{ h.text }}</li></ul>

    <h2>What limits your grade</h2>
    <table class="wp-gg-table">
      <thead><tr><th>What we find</th><th>Effect</th></tr></thead>
      <tbody><tr v-for="l in LIMITS" :key="l.find"><td>{{ l.find }}</td><td>{{ l.effect }}</td></tr></tbody>
    </table>

    <h2>Your grade can go up later</h2>
    <p>{{ GO_UP }}</p>
    <template v-if="!compact">
      <h2>Quick opinion</h2>
      <p>{{ QUICK_OPINION }}</p>
    </template>
  </div>
</template>

<script setup>
import { GRADE_MEANINGS, SIGNED_SHIRTS, HELPS, LIMITS, GO_UP, QUICK_OPINION } from '../gradingGuide.js'
defineProps({ compact: { type: Boolean, default: false } })
</script>

<style scoped>
.wp-gg h2 { font-size: 18px; line-height: 1.3; margin: 20px 0 8px; font-weight: 700; }
.wp-gg-table { width: 100%; border-collapse: collapse; }
.wp-gg-table th, .wp-gg-table td { border: 1px solid #e3e3e3; padding: 6px 8px; text-align: left; vertical-align: top; }
.wp-gg-table tbody th { width: 60px; font-weight: 800; }
.wp-gg-table thead th { background: #f5f5f5; font-weight: 600; }
.wp-gg ul { padding-left: 18px; margin: 0; } .wp-gg li { margin-bottom: 4px; }
.wp-gg-note { margin-top: 8px; }
.wp-gg--compact { font-size: 11.5px; line-height: 1.4; }
.wp-gg--compact h2 { font-size: 14px; margin: 10px 0 4px; }
.wp-gg--compact .wp-gg-table th, .wp-gg--compact .wp-gg-table td { padding: 3px 6px; }
.wp-gg--compact li { margin-bottom: 2px; }
</style>
