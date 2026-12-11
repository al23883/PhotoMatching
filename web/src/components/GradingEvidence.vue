<template>
  <!--
    The variables the grading needs for one game (grading spec sections 1 and 4), as compiled from the AI's readings.
    Evidence only: it shows how far the game gets against each requirement, and never confirms anything.
  -->
  <div class="wp-ge">
    <div class="wp-ge-title"><q-icon name="checklist" size="16px" />Grading evidence · awaiting confirmation</div>
    <div class="wp-ge-grid">
      <div v-for="r in rows" :key="r.label" class="wp-ge-row" :class="`is-${r.state}`">
        <q-icon :name="ICON[r.state]" size="18px" />
        <div class="wp-ge-text">
          <div class="wp-ge-value">{{ r.value }}<span v-if="r.need" class="wp-ge-need"> / {{ r.need }} needed</span></div>
          <div class="wp-ge-label">{{ r.label }}</div>
        </div>
        <q-tooltip max-width="280px">{{ r.value }}<template v-if="r.need"> ({{ r.need }} needed)</template>. {{ r.tip }}</q-tooltip>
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
const fmt = (d) => (d ? new Date(d).toLocaleDateString(undefined, { day: 'numeric', month: 'short', year: 'numeric' }) : '')

const rows = computed(() => {
  const g = props.game || {}
  const photos = g.photosCombined ?? 0
  const features = g.distinctiveAgreements ?? 0
  const nonMud = g.nonMudAgreements ?? 0
  const contra = g.contradictingComparisonIds?.length ?? 0
  const at = (n, need) => (n >= need ? 'met' : 'short')
  return [
    // A count against the minimum the rule needs: shown "7 / 2 needed", never "7 of 2".
    { label: 'Photos meeting the photo rule', value: String(photos), need: 3, state: at(photos, 3),
      tip: 'Separate photos with 2+ unique features matching and nothing contradicting (a burst of near-identical shots counts once). 3 are needed for 10 or 10★; 1 or 2 for 9.' },
    { label: 'Unique features matching', value: String(features), need: 4, state: at(features, 4),
      tip: 'Across the matching photos. 4 different unique features are needed for 10 or 10★.' },
    { label: 'Of those, not mud/stains', value: String(nonMud), need: 2, state: at(nonMud, 2),
      tip: 'Of those features, at least 2 must be placement, pattern or damage, not mud or stains.' },
    { label: 'Photos contradicting', value: String(contra), state: contra ? 'bad' : 'met',
      tip: 'Clear photos from this game where a permanent unique feature does not match. Any contradiction caps the grade at 3.' },
    { label: 'Game & date from captions', value: g.confirmed ? `${g.eventName || g.game}${g.eventDate ? ', ' + fmt(g.eventDate) : ''}` : 'Not confirmed',
      state: g.confirmed ? 'met' : 'short',
      tip: 'The game and date must be confirmed from the photo captions and the fixture list. The fixture-list check is not built yet.' },
    { label: 'Mud/stains lining up', value: g.marksLineUp ? 'Yes' : 'No', state: g.marksLineUp ? 'met' : 'short',
      tip: 'A mud or stain mark lining up in a matching photo. Needed for 10★, and only counts on an unwashed shirt.' },
    { label: 'Washed', value: 'Not answered yet', state: 'info',
      tip: 'Decided by the person inspecting the shirt, not the AI. Washed: highest grade 10.' },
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
.wp-ge-row.is-met .q-icon { color: #0F7A52; }
.wp-ge-row.is-short .q-icon { color: var(--wp-muted); }
.wp-ge-row.is-bad .q-icon, .wp-ge-row.is-bad .wp-ge-value { color: #C0392B; }
.wp-ge-row.is-info .q-icon { color: var(--q-primary); }
@media print { .wp-ge { break-inside: avoid; } }
</style>
