<template>
  <!-- The customer grading guide (spec section 9). -->
  <div class="wp-gg">
    <h2>What each grade means</h2>
    <p class="wp-gg-note">{{ SCALE_INTRO }}</p>
    <GradeCards />
    <div class="wp-gg-pair">
      <div class="wp-gg-panel"><h3><q-icon name="draw" size="22px" />Signatures</h3><p>{{ SIGNED_SHIRTS }}</p><p>{{ SIGNATURE_ONLY }}</p></div>
      <div class="wp-gg-panel"><h3><q-icon name="gpp_bad" size="22px" />If it doesn’t pass</h3><p>{{ FAILS }}</p></div>
    </div>

    <h2>What helps your grade</h2>
    <ul class="wp-gg-helps">
      <li v-for="(h, i) in HELPS" :key="h.lead"><q-icon :name="HELP_ICONS[i]" size="24px" /><span><b>{{ h.lead }}</b> {{ h.text }}</span></li>
    </ul>

    <h2>What limits your grade</h2>
    <table class="wp-gg-limits">
      <thead><tr><th>What we find</th><th>Effect</th></tr></thead>
      <tbody><tr v-for="l in LIMITS" :key="l.find"><td>{{ l.find }}</td><td>{{ l.effect }}</td></tr></tbody>
    </table>

    <div class="wp-gg-pair">
      <div class="wp-gg-panel"><h3><q-icon name="trending_up" size="22px" />Your grade can go up later</h3><p>{{ GO_UP }}</p></div>
      <div class="wp-gg-panel"><h3><q-icon name="photo_camera" size="22px" />Quick opinion</h3><p>{{ QUICK_OPINION }}</p></div>
    </div>
  </div>
</template>

<script setup>
import GradeCards from './GradeCards.vue'
import { SCALE_INTRO, SIGNED_SHIRTS, SIGNATURE_ONLY, FAILS, HELPS, LIMITS, GO_UP, QUICK_OPINION } from '../constants/gradingGuide.js'

// One for each of HELPS, in the same order.
const HELP_ICONS = ['local_laundry_service', 'stadium', 'folder_open', 'photo_camera', 'content_cut']
</script>

<style scoped>
.wp-gg h2 { margin: 40px 0 10px; font-family: var(--wp-display); font-size: 24px; font-weight: 700; line-height: 1.25; }
.wp-gg p { margin: 0; }
.wp-gg-note { margin-bottom: 16px !important; max-width: 680px; font-size: 15.5px; color: var(--wp-muted); }
.wp-gg-pair { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; margin-top: 14px; }
.wp-gg-panel, .wp-gg-helps li, .wp-gg-limits { border: 1px solid var(--wp-line); border-radius: 16px; background: var(--wp-surface); box-shadow: 0 1px 2px rgba(0, 0, 0, .05), 0 8px 24px rgba(14, 42, 36, .07); }
.wp-gg-panel { padding: 20px; font-size: 14.5px; }
.wp-gg-panel h3 { display: flex; align-items: center; gap: 9px; margin: 0 0 8px; font-size: 17px; font-weight: 700; line-height: 1.3; }
.wp-gg-panel h3 .q-icon, .wp-gg-helps .q-icon { flex: none; color: var(--wp-accent-text); }
.wp-gg-panel p + p { margin-top: 8px; }
.wp-gg-helps { display: grid; gap: 10px; margin: 0; padding: 0; list-style: none; }
.wp-gg-helps li { display: flex; gap: 14px; padding: 16px 18px; font-size: 15px; }
.wp-gg-limits { width: 100%; border-collapse: separate; border-spacing: 0; overflow: hidden; font-size: 15px; }
.wp-gg-limits th, .wp-gg-limits td { width: 50%; padding: 13px 18px; text-align: left; vertical-align: top; }
.wp-gg-limits th { background: var(--wp-surface-2); font-size: 13.5px; font-weight: 600; color: var(--wp-muted); }
.wp-gg-limits td { border-top: 1px solid var(--wp-line); }
.wp-gg-limits td:last-child { font-weight: 600; }
@media (max-width: 719px) { .wp-gg-pair { grid-template-columns: 1fr; } .wp-gg-limits th, .wp-gg-limits td { padding: 12px 14px; } }
</style>
