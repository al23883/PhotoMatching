<template>
  <!-- The customer grading guide (spec section 9). "compact" fits it on the back page of a printed report; "highlight"
       marks the row a shirt's own grade falls in, so the customer sees where it landed. -->
  <div class="wp-gg" :class="{ 'wp-gg--compact': compact }">
    <h2>What your grade means</h2>
    <p class="wp-gg-note">{{ SCALE_INTRO }}</p>
    <table class="wp-gg-table wp-gg-scale">
      <tbody>
        <tr v-for="g in GRADE_MEANINGS" :key="g.grade" :class="{ 'is-yours': g === mine }">
          <th>{{ g.grade }}</th>
          <td class="wp-gg-name">{{ g.name }}<span v-if="g === mine" class="wp-gg-yours">Your grade</span></td>
          <td>{{ g.text }}</td>
        </tr>
      </tbody>
    </table>
    <p class="wp-gg-note"><b>Signatures.</b> {{ SIGNED_SHIRTS }} {{ SIGNATURE_ONLY }}</p>
    <p class="wp-gg-note">{{ FAILS }}</p>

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
import { computed } from 'vue'
import { GRADE_MEANINGS, SCALE_INTRO, SIGNED_SHIRTS, SIGNATURE_ONLY, FAILS, HELPS, LIMITS, GO_UP, QUICK_OPINION, gradeRow } from '../constants/gradingGuide.js'
const props = defineProps({
  compact: { type: Boolean, default: false },
  // The shirt's grade ("10★", "8", "AUTHENTIC"): its row is highlighted. Empty highlights nothing.
  highlight: { type: String, default: '' },
})
const mine = computed(() => gradeRow(props.highlight))
</script>

<style scoped>
.wp-gg h2 { font-size: 18px; line-height: 1.3; margin: 20px 0 8px; font-weight: 700; }
.wp-gg-table { width: 100%; border-collapse: collapse; }
.wp-gg-table th, .wp-gg-table td { border: 1px solid #e3e3e3; padding: 6px 8px; text-align: left; vertical-align: top; }
.wp-gg-table tbody th { width: 60px; font-weight: 800; white-space: nowrap; }
.wp-gg-table thead th { background: #f5f5f5; font-weight: 600; }
.wp-gg-name { width: 120px; font-weight: 700; white-space: nowrap; }
/* The shirt's own grade: a tint and a bar in the brand colour (plain rgb from --wp-gg-mark, for the PDF capture). */
.wp-gg-scale tr.is-yours th, .wp-gg-scale tr.is-yours td { background: var(--wp-gg-mark-bg, #FFF6B0); border-color: var(--wp-gg-mark, #E28829); }
.wp-gg-scale tr.is-yours th { box-shadow: inset 4px 0 0 var(--wp-gg-mark, #E28829); }
.wp-gg-yours { display: block; font-size: 0.78em; font-weight: 700; letter-spacing: .06em; text-transform: uppercase; color: var(--wp-gg-mark-ink, #8A4E0F); }
.wp-gg ul { padding-left: 18px; margin: 0; } .wp-gg li { margin-bottom: 4px; }
.wp-gg-note { margin-top: 8px; }
.wp-gg--compact { font-size: 11px; line-height: 1.38; }
.wp-gg--compact h2 { font-size: 14px; margin: 10px 0 4px; }
.wp-gg--compact .wp-gg-table th, .wp-gg--compact .wp-gg-table td { padding: 3px 6px; }
.wp-gg--compact li { margin-bottom: 1px; }
.wp-gg--compact p { margin: 0 0 6px; }
</style>
