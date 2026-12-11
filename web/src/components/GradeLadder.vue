<template>
  <!--
    The grading scale as a ladder: 1 to 10★, the not-passed zone (1–3) in red, the passed zone (4–10★) in green.
    The shirt's grade is lit up; grades above a cap (washed, fewer than 3 photos...) are locked off.
  -->
  <div class="wp-ladder" :class="{ 'is-compact': compact }">
    <div class="wp-ladder-rungs">
      <div v-for="r in RUNGS" :key="r.label" class="wp-rung" @click="explain && (open = r)"
           :class="[r.n <= 3 ? 'is-fail' : 'is-pass', { 'is-current': r.n === current, 'is-locked': r.n > ceiling && r.n !== current, 'is-clickable': explain, 'is-star': r.n === 11 }]">
        <q-icon v-if="r.n > ceiling && r.n !== current" name="lock" size="12px" class="wp-rung-lock" />
        <span v-if="r.n === 11" class="wp-rung-star">10<q-icon name="star" /></span><span v-else>{{ r.label }}</span>
        <q-tooltip>{{ r.name }}{{ r.n > ceiling ? ` · locked: ${capFor(r.n)}` : '' }}{{ explain ? ' · click for the reasoning' : '' }}</q-tooltip>
      </div>
    </div>
    <div v-if="!compact" class="wp-ladder-zones">
      <span class="is-fail">Not passed</span>
      <span class="is-pass">Passed</span>
    </div>

    <!-- The reasoning for one grade: what it needs, and where this shirt stands against it -->
    <q-dialog :model-value="!!open" @update:model-value="(v) => !v && (open = null)">
      <q-card v-if="open" class="wp-why">
        <q-card-section class="wp-why-head" :class="open.n <= 3 ? 'is-fail' : 'is-pass'">
          <div class="wp-why-badge" :class="{ 'is-current': open.n === current }">{{ open.label }}</div>
          <div class="col">
            <div class="wp-why-title">{{ open.name }}</div>
            <div class="wp-why-sub">{{ open.n <= 3 ? 'Not passed' : 'Passed' }} · Grade {{ open.label }}</div>
          </div>
          <q-btn flat round dense icon="close" v-close-popup />
        </q-card-section>

        <q-card-section>
          <div class="wp-why-status" :class="statusOf(open).tone">
            <q-icon :name="statusOf(open).icon" size="20px" />{{ statusOf(open).text }}
          </div>

          <div class="wp-why-label">What this grade needs</div>
          <ul class="wp-why-list"><li v-for="(n, i) in NEEDS[open.n - 1]" :key="i">{{ n }}</li></ul>

          <template v-if="open.n > ceiling && open.n !== current">
            <div class="wp-why-label">Why it's locked for this shirt</div>
            <ul class="wp-why-list is-cap"><li v-for="c in capsFor(open.n)" :key="c">{{ c }}</li></ul>
          </template>

          <template v-if="steps.length && (open.n === current || current == null)">
            <div class="wp-why-label">How this shirt's grade was reached</div>
            <ul class="wp-why-list"><li v-for="(s, i) in steps" :key="i">{{ s }}</li></ul>
          </template>
        </q-card-section>

        <q-card-actions align="between" class="q-px-md q-pb-md">
          <q-btn flat dense no-caps icon="chevron_left" label="Lower" :disable="open.n === 1" @click="open = RUNGS[open.n - 2]" />
          <q-btn flat dense no-caps icon-right="chevron_right" label="Higher" :disable="open.n === 11" @click="open = RUNGS[open.n]" />
        </q-card-actions>
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
import { computed, ref } from 'vue'

// grade: '1'..'10' or '10★' (null when not graded); caps: the grading engine's cap sentences.
// compact: a small version for the setup footer (shorter rungs, no zone labels).
// steps: the engine's reasoning for the current grade; explain: clicking a rung opens a modal with the reasoning.
const props = defineProps({ grade: { type: String, default: null }, caps: { type: Array, default: () => [] }, steps: { type: Array, default: () => [] }, compact: Boolean, explain: Boolean })

const NAMES = ['Not genuine', 'Major inconsistencies', 'Inconsistencies found', 'Authentic, unconfirmed use', 'Player spec', 'Match issued',
  'Match worn, washed', 'Match worn, unwashed', 'Photo-matched, single photo', 'Photo-matched', 'Photo-matched, unwashed']
const RUNGS = NAMES.map((name, i) => ({ n: i + 1, label: i === 10 ? '10★' : String(i + 1), name }))

const current = computed(() => (props.grade === '10★' ? 11 : props.grade ? Number(props.grade) : null))

// The highest grade the caps still allow (11 = 10★). The engine words every cap the same way, so it's read from the text.
const limits = computed(() => props.caps.map((t) => {
  const m = /highest possible grade is (\d+)/.exec(t)
  return { text: t, max: m ? Number(m[1]) : /cannot score 10★ or 10/.test(t) ? 9 : 11 }
}))
const ceiling = computed(() => Math.min(11, ...limits.value.map((l) => l.max)))
const capFor = (n) => capsFor(n).join(' ')
const capsFor = (n) => limits.value.filter((l) => l.max < n).map((l) => l.text)

// The reasoning modal (explain): the rung that's open, and what each grade needs, as the grading engine decides it.
const open = ref(null)
const NEEDS = [
  ['The shirt is not genuine: a reproduction, a fake, or details altered to mislead.'],
  ['Two or more details don\'t fit the claimed season, game or player, or the photos from the declared game contradict the shirt.'],
  ['One detail doesn\'t fit the claimed season, game or player.'],
  ['A genuine shirt with correct details.', 'Player spec or use by a player can\'t be confirmed.'],
  ['A confirmed player-spec shirt, correct for the player and season.', 'No photo match; without documents a shirt can\'t score higher than this.'],
  ['Confirmed player spec.', 'Documented provenance that links the shirt to a specific game.'],
  ['No photo match needed.', 'Washed, with signs of wear (or clear match wear).', 'Documented provenance.'],
  ['No photo match needed.', 'Unwashed, with clear match wear.', 'Documented provenance.'],
  ['Matching photos from one game, confirmed by you, with nothing contradicting.', 'Fewer than 3 photos, or alterations after the match.'],
  ['A full photo match: 3 confirmed photos from one game, 4 different unique features matching (2 of them not mud or stains), nothing contradicting.', 'No alterations after the match.'],
  ['Everything grade 10 needs.', 'Unwashed.', 'A mud or stain mark lining up in a confirmed match photo, confirmed by you.'],
]
function statusOf(r) {
  if (r.n === current.value) return { tone: 'is-current', icon: 'workspace_premium', text: 'This shirt\'s current grade.' }
  if (r.n > ceiling.value) return { tone: 'is-locked', icon: 'lock', text: 'Locked: this shirt can\'t reach this grade as things stand.' }
  if (current.value == null) return { tone: '', icon: 'hourglass_empty', text: 'Not graded yet: answer the questionnaire to see where this shirt lands.' }
  if (r.n > current.value) return { tone: '', icon: 'arrow_upward', text: 'Above this shirt\'s grade: possible if more evidence is confirmed.' }
  return { tone: '', icon: 'check', text: 'Below this shirt\'s grade: it already does better than this.' }
}
</script>

<style scoped>
/* 10★: a wider rung, with a proper star icon instead of the font's narrow star character. */
.wp-rung.is-star { margin-left: 8px; }
.wp-rung-star { display: inline-flex; align-items: center; gap: 1px; white-space: nowrap; }
.wp-rung-star .q-icon { font-size: .8em; }
.wp-ladder-rungs { display: grid; grid-template-columns: repeat(10, minmax(0, 1fr)) minmax(0, 1.5fr); gap: 4px; }
.wp-rung { position: relative; height: 34px; border-radius: 7px; display: flex; align-items: center; justify-content: center;
  font-family: 'Barlow Condensed', sans-serif; font-weight: 700; font-size: 17px; transition: transform .15s; cursor: default; }
.wp-rung.is-fail { background: rgba(179, 38, 30, .10); color: #9A2A22; }
.wp-rung.is-pass { background: rgba(15, 122, 82, .10); color: #0F6B48; }
.wp-rung.is-locked { background: repeating-linear-gradient(135deg, rgba(0,0,0,.05) 0 6px, rgba(0,0,0,.10) 6px 12px); color: rgba(0,0,0,.30); }
.wp-rung.is-current { transform: scale(1.18); z-index: 1; color: #fff; box-shadow: 0 4px 14px rgba(0,0,0,.22); }
.wp-rung.is-current.is-fail { background: #B3261E; }
.wp-rung.is-current.is-pass { background: var(--wp-emerald, #0F7A52); }
.wp-rung-lock { position: absolute; top: 2px; right: 3px; opacity: .55; }
.wp-ladder-zones { display: grid; grid-template-columns: 3fr 8fr; gap: 4px; margin-top: 6px; font-size: 11px; font-weight: 600;
  text-transform: uppercase; letter-spacing: .06em; }
.wp-ladder-zones span { border-top: 3px solid; padding-top: 3px; text-align: center; }
.wp-ladder-zones .is-fail { border-color: #B3261E; color: #9A2A22; }
.wp-ladder-zones .is-pass { border-color: var(--wp-emerald, #0F7A52); color: #0F6B48; }
.is-compact .wp-ladder-rungs { gap: 3px; }
.is-compact .wp-rung { height: 38px; font-size: 21px; border-radius: 7px; cursor: pointer; }
.is-compact .wp-rung.is-current { transform: scale(1.12); }
.is-compact .wp-rung-lock { display: none; }
.is-compact .wp-rung.is-fail:not(.is-current) { border-bottom: 3px solid #B3261E; }
.is-compact .wp-rung.is-pass:not(.is-current):not(.is-locked) { border-bottom: 3px solid var(--wp-emerald, #0F7A52); }
.wp-rung.is-clickable { cursor: pointer; }
.wp-rung.is-clickable:hover { transform: translateY(-2px); }
.wp-rung.is-clickable.is-current:hover { transform: scale(1.12) translateY(-2px); }
.wp-why { width: 520px; max-width: 94vw; border-radius: 14px; }
.wp-why-head { display: flex; align-items: center; gap: 14px; border-bottom: 1px solid var(--wp-line); }
.wp-why-badge { width: 52px; height: 52px; border-radius: 12px; display: grid; place-items: center; flex: none;
  font-family: 'Barlow Condensed', sans-serif; font-weight: 700; font-size: 24px; }
.is-pass .wp-why-badge { background: rgba(15, 122, 82, .10); color: #0F6B48; }
.is-fail .wp-why-badge { background: rgba(179, 38, 30, .10); color: #9A2A22; }
.is-pass .wp-why-badge.is-current { background: var(--wp-emerald, #0F7A52); color: #fff; }
.is-fail .wp-why-badge.is-current { background: #B3261E; color: #fff; }
.wp-why-title { font-size: 18px; font-weight: 700; line-height: 1.2; }
.wp-why-sub { font-size: 12.5px; color: var(--wp-muted); }
.wp-why-status { display: flex; align-items: center; gap: 8px; padding: 10px 12px; border-radius: 10px; font-size: 13.5px; font-weight: 600;
  background: var(--wp-surface-2, rgba(0,0,0,.04)); }
.wp-why-status.is-current { background: rgba(15, 122, 82, .10); color: #0F6B48; }
.wp-why-status.is-locked { background: rgba(0, 0, 0, .06); color: #5E6B64; }
.wp-why-label { margin: 16px 0 6px; font-size: 11.5px; font-weight: 700; text-transform: uppercase; letter-spacing: .06em; color: var(--wp-muted); }
.wp-why-list { margin: 0; padding-left: 18px; font-size: 14px; line-height: 1.45; }
.wp-why-list li + li { margin-top: 4px; }
.wp-why-list.is-cap li::marker { content: "🔒  "; }
</style>
