<template>
  <!--
    One game's photo match: the matching photos as a row of dots (3 are needed for 10★), and how many unique features
    match across them.
  -->
  <div class="wp-gm" :class="`wp-gm--${tone}`">
    <div class="wp-gm-head">
      <q-icon :name="icon" class="wp-gm-icon" />
      <div class="wp-gm-title ellipsis">{{ game.game }}</div>
      <span class="wp-gm-level">{{ levelLabel }}</span>
      <q-icon v-if="game.explanation" name="info_outline" size="16px" class="wp-gm-info">
        <q-tooltip max-width="360px" class="pre-wrap">{{ game.explanation }}</q-tooltip>
      </q-icon>
    </div>
    <div class="wp-gm-meters">
      <div v-for="m in meters" :key="m.label" class="wp-gm-meter">
        <div class="wp-gm-dots">
          <span v-for="n in m.target" :key="n" class="wp-gm-dot" :class="{ 'is-on': n <= m.value }" />
          <span v-if="!m.target" class="wp-gm-extra">{{ m.value }}</span>
          <span v-else-if="m.value > m.target" class="wp-gm-extra">+{{ m.value - m.target }}</span>
        </div>
        <div class="wp-gm-label">{{ m.label }}</div>
      </div>
    </div>
    <div v-if="!game.confirmed" class="wp-gm-warn"><q-icon name="event_busy" /> The photos don't name this game</div>
  </div>
</template>

<script setup>
import { computed } from 'vue'

const props = defineProps({ game: { type: Object, required: true } })

const LEVELS = {
  Full: { label: 'Photo-matched', tone: 'pass', icon: 'verified' },
  SinglePhoto: { label: '1–2 photos', tone: 'part', icon: 'photo_camera' },
  Contradicted: { label: 'Contradicted', tone: 'fail', icon: 'gpp_bad' },
  None: { label: 'No match', tone: 'none', icon: 'image_search' },
}
const lvl = computed(() => LEVELS[props.game.level] || LEVELS.None)
const tone = computed(() => lvl.value.tone)
const icon = computed(() => lvl.value.icon)
const levelLabel = computed(() => lvl.value.label)
const meters = computed(() => [
  { label: 'Matching photos', value: props.game.photosCombined ?? 0, target: 3 },
  { label: 'Unique features', value: props.game.distinctiveAgreements ?? 0 },
  { label: 'Not mud or stains', value: props.game.nonMudAgreements ?? 0 },
])
</script>

<style scoped>
.wp-gm { --tone: #5E6B64; border: 1px solid var(--wp-line, rgba(0,0,0,.08)); border-left: 4px solid var(--tone); border-radius: 12px;
  padding: 10px 12px; background: var(--wp-surface, #fff); }
.wp-gm + .wp-gm { margin-top: 8px; }
.wp-gm--pass { --tone: #0B7A46; } .wp-gm--part { --tone: var(--wp-warn-strong); } .wp-gm--fail { --tone: #B3261E; } .wp-gm--none { --tone: #8A948E; }
.wp-gm-head { display: flex; align-items: center; gap: 8px; }
.wp-gm-icon { color: var(--tone); font-size: 20px; }
.wp-gm-title { flex: 1; min-width: 0; font-weight: 600; }
.wp-gm-level { font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: .05em; color: var(--tone);
  background: color-mix(in srgb, var(--tone) 12%, transparent); padding: 3px 8px; border-radius: 999px; white-space: nowrap; }
.wp-gm-info { color: var(--wp-muted, #5E6B64); cursor: help; }
.wp-gm-meters { display: grid; grid-template-columns: repeat(3, 1fr); gap: 10px; margin-top: 10px; }
.wp-gm-dots { display: flex; align-items: center; gap: 5px; }
.wp-gm-dot { width: 14px; height: 14px; border-radius: 50%; border: 2px solid color-mix(in srgb, var(--tone) 45%, transparent); transition: all .2s; }
.wp-gm-dot.is-on { background: var(--tone); border-color: var(--tone); box-shadow: 0 0 0 3px color-mix(in srgb, var(--tone) 15%, transparent); }
.wp-gm-extra { font-size: 11px; font-weight: 700; color: var(--tone); }
.wp-gm-label { font-size: 11px; color: var(--wp-muted, #5E6B64); margin-top: 4px; }
.wp-gm-warn { margin-top: 8px; font-size: 12px; color: var(--wp-warn-strong); }
</style>
