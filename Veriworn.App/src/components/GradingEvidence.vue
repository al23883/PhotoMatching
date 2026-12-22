<template>
  <!--
    The variables the grading needs for one game (grading spec sections 1 and 4), as compiled from the AI's readings.
    Evidence only: it shows how far the game gets against each requirement, and never confirms anything.
  -->
  <div class="wp-ge">
    <div class="wp-ge-title"><q-icon name="checklist" size="16px" />Grading evidence</div>
    <div class="wp-ge-grid">
      <div v-for="r in rows" :key="r.label" class="wp-ge-row" :class="`is-${r.state}`">
        <q-icon :name="ICON[r.state]" size="18px" />
        <div class="wp-ge-text">
          <div class="wp-ge-value">{{ r.value }}<span v-if="r.need" class="wp-ge-need"> / {{ r.need }} for 10★</span></div>
          <div class="wp-ge-label">{{ r.label }}</div>
        </div>
        <q-tooltip max-width="280px">{{ r.value }}<template v-if="r.need"> ({{ r.need }} for 10★)</template>. {{ r.tip }}</q-tooltip>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue'

// game: the run's result for this game (GameScore); photos: how many of its photos were checked; sleeve: the shirt's sleeve length.
const props = defineProps({
  game: { type: Object, default: null },
  photos: { type: Number, default: 0 },
  sleeve: { type: String, default: null },
})

const ICON = { met: 'check_circle', short: 'radio_button_unchecked', bad: 'cancel', info: 'info' }

const rows = computed(() => {
  const g = props.game || {}
  const photos = g.photosCombined ?? 0
  const features = g.distinctiveAgreements ?? 0
  const nonMud = g.nonMudAgreements ?? 0
  const contra = g.contradictingComparisonIds?.length ?? 0
  const other = g.otherShirtComparisonIds?.length ?? 0
  const at = (n, need) => (n >= need ? 'met' : 'short')
  return [
    // A count against what 10★ needs: shown "1 / 3 for 10★". One confirmed photo is already a match.
    { label: 'Photos meeting the photo rule', value: String(photos), need: 3, state: at(photos, 3),
      tip: 'Separate photos with 2+ unique features matching and nothing contradicting (a burst of near-identical shots counts once). On an unwashed shirt, 1 or 2 confirmed photos give a 10 and 3 or more give 10★.' },
    { label: 'Unique features matching', value: String(features), state: 'info',
      tip: 'Different unique features matching across the matching photos. More make a stronger case, but the grade goes by the photos you confirm. Where badges and prints sit counts as one at most.' },
    { label: 'Of those, not mud/stains', value: String(nonMud), state: 'info',
      tip: 'How many are pattern, damage or print details. These prove more than mud or stains.' },
    { label: 'Photos contradicting', value: String(contra), state: contra ? 'bad' : 'met',
      tip: 'Clear photos from this game where a permanent unique feature does not match, when no photo from it matches.' },
    ...(other ? [{ label: 'Photos of a different shirt', value: String(other), state: 'info',
      tip: 'A player can wear more than one shirt in a game. These photos clearly do not fit yours while another one does, so they are not counted.' }] : []),
    { label: 'Mud/stains lining up', value: g.marksLineUp ? 'Yes' : 'No', state: g.marksLineUp ? 'met' : 'info',
      tip: 'A mud or stain mark lining up in a matching photo. Extra evidence on an unwashed shirt; no grade needs it.' },
    { label: 'Washed', value: 'Not answered yet', state: 'info',
      tip: 'Decided by the person inspecting the shirt, not the AI. Washed: highest possible grade is 9.' },
    { label: 'Sleeve length', value: props.sleeve || 'Not known', state: 'info',
      tip: 'Players in a different sleeve length are left out automatically.' },
    { label: 'Photos checked', value: String(props.photos), state: 'info', tip: 'Photos from this game compared against your shirt.' },
  ]
})
</script>

<style scoped>
.wp-ge { border: 1px solid var(--wp-line); border-radius: 10px; padding: 10px 12px; margin: 0 0 12px; background: var(--wp-surface); }
.wp-ge-title { display: flex; align-items: center; gap: 6px; font-size: 12px; font-weight: 700; text-transform: uppercase;
  letter-spacing: 0.06em; color: var(--wp-muted); margin-bottom: 8px; }
.wp-ge-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(220px, 1fr)); gap: 8px; }
.wp-ge-row { display: flex; align-items: flex-start; gap: 8px; padding: 8px 10px; border-radius: 8px;
  background: var(--wp-surface-2); border: 1px solid var(--wp-line); color: var(--wp-text); min-width: 0; }
.wp-ge-row .q-icon { margin-top: 2px; flex: none; }
.wp-ge-text { min-width: 0; flex: 1; }
.wp-ge-value { font-weight: 700; font-size: 15px; line-height: 1.25; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.wp-ge-need { font-weight: 500; font-size: 12px; color: var(--wp-muted); }
.wp-ge-label { font-size: 12px; line-height: 1.3; color: var(--wp-muted); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
/* Ticks are always green (the theme's lime can be near-black); info icons follow the brand colour, like the stepper. */
.wp-ge-row.is-met .q-icon { color: #0B7A46; }
.wp-ge-row.is-short .q-icon { color: var(--wp-muted); }
.wp-ge-row.is-bad .q-icon, .wp-ge-row.is-bad .wp-ge-value { color: #C0392B; }
.wp-ge-row.is-info .q-icon { color: var(--q-primary); }
@media print { .wp-ge { break-inside: avoid; } }
</style>
