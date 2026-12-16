<template>
  <!--
    The grading scale as a ladder: Fail, then Authentic, 8, 9, 10 and 10★. Only passing shirts are graded; a fail gets
    no grade. The shirt's grade is lit up; grades above a cap (washed, fewer than 3 images...) are locked off.
  -->
  <div class="wp-ladder" :class="{ 'is-compact': compact }">
    <div class="wp-ladder-rungs">
      <div v-for="r in RUNGS" :key="r.label" class="wp-rung" @click="explain && (open = r)"
           :class="[r.n === 0 ? 'is-fail' : 'is-pass', { 'is-current': r.n === current, 'is-locked': r.n > ceiling && r.n !== current, 'is-clickable': explain, 'is-star': r.n === 5 }]">
        <q-icon v-if="r.n > ceiling && r.n !== current" name="lock" size="12px" class="wp-rung-lock" />
        <span v-if="r.n === 5" class="wp-rung-star">10<q-icon name="star" /></span><span v-else>{{ r.label }}</span>
        <q-tooltip>{{ r.name }}{{ r.n > ceiling ? ` · locked: ${capFor(r.n)}` : '' }}{{ explain ? ' · click for the reasoning' : '' }}</q-tooltip>
      </div>
    </div>
    <div v-if="!compact" class="wp-ladder-zones">
      <span class="is-fail">Fails: no grade</span>
      <span class="is-pass">Graded</span>
    </div>

    <!-- The reasoning for one grade: what it needs, and where this shirt stands against it -->
    <q-dialog :model-value="!!open" @update:model-value="(v) => !v && (open = null)">
      <q-card v-if="open" class="wp-why">
        <q-card-section class="wp-why-head" :class="open.n === 0 ? 'is-fail' : 'is-pass'">
          <div class="wp-why-badge" :class="{ 'is-current': open.n === current }">{{ open.label }}</div>
          <div class="col">
            <div class="wp-why-title">{{ open.name }}</div>
            <div class="wp-why-sub">{{ open.n === 0 ? 'Fails: no grade, report or certificate' : `Grade ${open.label}` }}</div>
          </div>
          <q-btn flat round dense icon="close" v-close-popup />
        </q-card-section>

        <q-card-section>
          <div class="wp-why-status" :class="statusOf(open).tone">
            <q-icon :name="statusOf(open).icon" size="20px" />{{ statusOf(open).text }}
          </div>

          <div class="wp-why-label">{{ open.n === 0 ? 'What makes a shirt fail' : 'What this grade needs' }}</div>
          <ul class="wp-why-list"><li v-for="(n, i) in NEEDS[open.n]" :key="i">{{ n }}</li></ul>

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
          <q-btn flat dense no-caps icon="chevron_left" label="Lower" :disable="open.n === 0" @click="open = RUNGS[open.n - 1]" />
          <q-btn flat dense no-caps icon-right="chevron_right" label="Higher" :disable="open.n === 5" @click="open = RUNGS[open.n + 1]" />
        </q-card-actions>
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
import { computed, ref } from 'vue'

// grade: '10★', '10', '9', '8' or 'AUTHENTIC' (null when not graded); passed: false when the shirt failed (no grade);
// caps: the grading engine's cap sentences. compact: a small version for the setup footer (shorter rungs, no zone labels).
// steps: the engine's reasoning for the current grade; explain: clicking a rung opens a modal with the reasoning.
const props = defineProps({ grade: { type: String, default: null }, passed: { type: Boolean, default: null }, caps: { type: Array, default: () => [] },
  steps: { type: Array, default: () => [] }, compact: Boolean, explain: Boolean })

// Rungs from the bottom: 0 = fail, then the grades.
const RUNGS = [
  { n: 0, label: '✕', code: null, name: 'Fails: no grade' },
  { n: 1, label: 'A', code: 'AUTHENTIC', name: 'Authentic: genuine shirt' },
  { n: 2, label: '8', code: '8', name: 'Issued: match issued or player issue' },
  { n: 3, label: '9', code: '9', name: 'Matched: photo-matched, washed' },
  { n: 4, label: '10', code: '10', name: 'Proven: photo-matched, 1–2 images' },
  { n: 5, label: '10★', code: '10★', name: 'Iconic: photo-matched, 3+ images' },
]

const current = computed(() => {
  if (props.passed === false) return 0
  const g = String(props.grade || '').toUpperCase()
  return RUNGS.find((r) => r.code && r.code === g)?.n ?? null
})

// The highest grade the caps still allow (5 = 10★). The engine words every cap the same way, so it's read from the text.
const capLevel = { '10': 4, '9': 3, '8': 2, AUTHENTIC: 1 }
const limits = computed(() => props.caps.map((t) => {
  const m = /highest possible grade is (\w+)/i.exec(t)
  return { text: t, max: m ? capLevel[m[1].toUpperCase()] ?? 5 : /fails/i.test(t) ? 0 : 5 }
}))
const ceiling = computed(() => Math.min(5, ...limits.value.map((l) => l.max)))
const capFor = (n) => capsFor(n).join(' ')
const capsFor = (n) => limits.value.filter((l) => l.max < n).map((l) => l.text)

// The reasoning modal (explain): the rung that's open, and what each grade needs, as the grading engine decides it.
const open = ref(null)
const NEEDS = [
  ['The shirt is not genuine: a reproduction, a fake, or details altered to mislead.', 'Or a detail doesn\'t fit the claimed season, game or player.', 'Or the photos from the declared game contradict the shirt.'],
  ['A genuine shirt with correct details.', 'No link to the player or a match proven.'],
  ['No photo match.', 'Made for the player (confirmed player issue), or documents link it to a named game.', 'Not proven worn.'],
  ['Photo-matched to one game, confirmed by you.', 'Washed since the match (or altered after it).'],
  ['Photo-matched in 1 or 2 confirmed match images from one game, nothing contradicting.', 'Unwashed, no alterations after the match.'],
  ['Photo-matched in 3 or more confirmed match images from one game, nothing contradicting.', 'Unwashed, no alterations after the match.'],
]
function statusOf(r) {
  if (r.n === current.value) return r.n === 0
    ? { tone: 'is-fail', icon: 'block', text: 'This shirt fails: it gets no grade, report or certificate.' }
    : { tone: 'is-current', icon: 'workspace_premium', text: 'This shirt\'s current grade.' }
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
.wp-ladder-rungs { display: grid; grid-template-columns: minmax(0, .8fr) repeat(4, minmax(0, 1fr)) minmax(0, 1.4fr); gap: 4px; }
.wp-rung { position: relative; height: 34px; border-radius: 7px; display: flex; align-items: center; justify-content: center;
  font-family: 'Barlow Condensed', sans-serif; font-weight: 700; font-size: 17px; transition: transform .15s; cursor: default; }
.wp-rung.is-fail { background: rgba(179, 38, 30, .10); color: #9A2A22; }
.wp-rung.is-pass { background: rgba(15, 122, 82, .10); color: #0F6B48; }
.wp-rung.is-locked { background: repeating-linear-gradient(135deg, rgba(0,0,0,.05) 0 6px, rgba(0,0,0,.10) 6px 12px); color: rgba(0,0,0,.30); }
.wp-rung.is-current { transform: scale(1.18); z-index: 1; color: #fff; box-shadow: 0 4px 14px rgba(0,0,0,.22); }
.wp-rung.is-current.is-fail { background: #B3261E; }
.wp-rung.is-current.is-pass { background: var(--wp-emerald, #0F7A52); }
.wp-rung-lock { position: absolute; top: 2px; right: 3px; opacity: .55; }
.wp-ladder-zones { display: grid; grid-template-columns: .8fr 5.4fr; gap: 4px; margin-top: 6px; font-size: 11px; font-weight: 600;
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
.wp-why-status.is-fail { background: rgba(179, 38, 30, .08); color: #9A2A22; }
.wp-why-label { margin: 16px 0 6px; font-size: 11.5px; font-weight: 700; text-transform: uppercase; letter-spacing: .06em; color: var(--wp-muted); }
.wp-why-list { margin: 0; padding-left: 18px; font-size: 14px; line-height: 1.45; }
.wp-why-list li + li { margin-top: 4px; }
.wp-why-list.is-cap li::marker { content: "🔒  "; }
</style>
