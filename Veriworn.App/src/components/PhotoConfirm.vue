<template>
  <!--
    Confirming the photo match: the one place a person decides which photos are this shirt. The results page only
    compiles evidence; nothing counts towards the grade until it is confirmed here. The candidate match (the closest
    game) comes first, with its photos and their evidence; other games can be opened below it.
  -->
  <div class="wp-pc">
    <div v-if="loading" class="text-grey-6"><q-spinner-dots color="primary" /> Loading the photos…</div>
    <div v-else-if="!games.length" class="gp-empty"><q-icon name="image_search" />No checked photos in these results to confirm.</div>
    <template v-else>
      <!-- The confirmed match, up top where it can't be missed -->
      <div v-if="confirmedGames.length" class="wp-pc-summary">
        <q-icon name="verified" size="28px" />
        <div class="wp-pc-summary-text">
          <div class="wp-pc-summary-label">Confirmed match</div>
          <div v-for="g in confirmedGames" :key="g.game" class="wp-pc-summary-game">
            {{ g.game }} <span>· {{ count(g, 'Confirmed') }} photo{{ count(g, 'Confirmed') === 1 ? '' : 's' }} confirmed</span>
          </div>
        </div>
      </div>

      <div v-for="(g, gi) in shownGames" :key="g.game" class="wp-pc-game"
           :class="{ 'is-candidate': g.game === candidateGame, 'is-confirmed': gameConfirmed(g) }">
        <div class="wp-pc-head" @click="toggle(g.game)">
          <q-icon name="stadium" size="20px" color="primary" />
          <div style="min-width: 0; flex: 1">
            <div class="wp-pc-name">
              {{ g.game }}
              <span v-if="gameConfirmed(g)" class="wp-pc-badge is-confirmed"><q-icon name="check_circle" size="14px" />Confirmed match</span>
              <span v-else-if="g.game === candidateGame" class="wp-pc-badge">Candidate match</span>
              <!-- These are finished results, so every game listed has been analysed -->
              <span class="wp-pc-analysed"><q-icon name="task_alt" size="15px" />Analysed
                <q-tooltip max-width="260px">All this game's photos have been checked against your shirt. It's ready for you to decide.</q-tooltip></span>
            </div>
            <div class="wp-pc-meta">
              {{ g.photos.length }} photo{{ g.photos.length === 1 ? '' : 's' }}
              · <b class="text-positive">{{ count(g, 'Confirmed') }} confirmed</b>
              · {{ count(g, 'Rejected') }} not a match
              · {{ count(g, 'Unreviewed') }} to decide
              <b v-if="issueCount(g)" class="text-orange-9"> · {{ issueCount(g) }} don't fit</b>
              <span v-if="g.otherShirt.size"> · {{ g.otherShirt.size }} look{{ g.otherShirt.size === 1 ? 's' : '' }} like a different shirt</span>
              <span v-if="g.rank"> · {{ g.rank.attributesMatched }} of {{ g.rank.attributesChecked }} features match</span>
            </div>
            <div v-if="starHint(g)" class="wp-pc-star"><q-icon name="star" size="14px" />{{ starHint(g) }}</div>
          </div>
          <!-- Confirm the game: this shirt was worn in it. Its photos count as match photos in the grade and the report. -->
          <q-btn no-caps dense :icon="gameConfirmed(g) ? 'check_circle' : 'radio_button_unchecked'" :label="gameConfirmed(g) ? 'Confirmed' : 'Confirm'"
                 class="wp-pc-gbtn" :class="{ 'is-on': gameConfirmed(g) }" :loading="deciding === g.game" @click.stop="toggleGame(g)">
            <q-tooltip max-width="280px">{{ gameConfirmed(g) ? 'Confirmed: this shirt was worn in this game. Click to unconfirm'
              : 'Confirm this shirt was worn in this game: its photos count as match photos in the grade and the report' }}</q-tooltip>
          </q-btn>
          <q-btn v-if="open.has(g.game) && readyToConfirm(g).length" flat dense no-caps size="sm" color="positive" icon="done_all"
                 :label="`Confirm ${readyToConfirm(g).length} meeting the photo rule`" @click.stop="confirmAll(g)">
            <q-tooltip max-width="280px">Confirms every photo of this game that is still to decide and meets the photo rule (2+ unique features matching, nothing contradicting).</q-tooltip>
          </q-btn>
          <q-icon :name="open.has(g.game) ? 'expand_less' : 'expand_more'" size="20px" color="grey-6" />
        </div>

        <div v-if="open.has(g.game)" class="wp-pc-photos">
          <div v-for="c in g.photos" :key="c.id" class="wp-pc-photo" :class="`is-${c.review.toLowerCase()}`">
            <!-- The photo with its circles, as set in the compare window -->
            <div class="wp-pc-img" role="button" tabindex="0" @click="openCompare(c)" @keydown.enter="openCompare(c)">
              <BoxOverlay :src="apiUrl(`/api/source-images/${c.image.id}/file`)" :boxes="circles(c)" />
            </div>
            <div class="wp-pc-body">
              <div v-if="c.review === 'Confirmed'" class="wp-pc-confirmed"><q-icon name="check_circle" size="16px" />Confirmed match</div>
              <!-- Why this photo counts against the shirt, until you decide it -->
              <div v-if="g.otherShirt.has(c.id)" class="wp-pc-other">
                <q-icon name="checkroom" size="16px" />
                <div><b>Looks like a different shirt</b> worn in this game, so it isn't counted. Turn Confirm match on if the AI is wrong.</div>
              </div>
              <div v-else-if="issues(c).length" class="wp-pc-issue">
                <q-icon name="report_problem" size="16px" />
                <div><b>Doesn't fit the shirt:</b> {{ issues(c).join('; ') }}.
                  <span class="wp-pc-issue-how">Turn Confirm match on if the AI is wrong, or </span>
                  <a href="#" class="wp-pc-issue-link" @click.prevent="setMatch(c, false)">mark it not a match</a>.</div>
              </div>
              <div class="wp-pc-facts">
                <span><b class="text-positive">{{ tallyOf([c]).match }}</b> of {{ tallyOf([c]).total }} details match<template v-if="tallyRest(tallyOf([c]))"> · {{ tallyRest(tallyOf([c])) }}</template></span>
                <span><b>{{ ev(c).uniqueMatched }}</b> unique matching (2 needed)</span>
                <span :class="ev(c).contradictions ? 'text-negative' : ''">{{ ev(c).contradictions }} clearly different</span>
                <span>{{ ev(c).mud }} mud/stain</span>
              </div>
              <div class="wp-pc-areas">
                <!-- Every detail with its answer, the same list as the compare window; click one to open it there -->
                <button v-for="f in photoDetails(c)" :key="f.shirtFeatureId" type="button" class="wp-pc-area" :class="`is-${answerInfo(f).tone}`" @click="openCompare(c, f.shirtFeatureId)">
                  <q-icon :name="answerInfo(f).icon" size="12px" />{{ featureNo(f.shirtFeatureId) }} {{ areaLabel(f.area) || splitWords(f.category) }}
                  <q-tooltip max-width="320px" class="pre-wrap">{{ [`${answerInfo(f).label}: ${answerInfo(f).help}`, f.featureDescription, f.observation].filter(Boolean).join('\n') }}</q-tooltip>
                </button>
                <span v-if="!photoDetails(c).length" class="text-caption text-grey-6">No detail of your shirt could be read in this photo</span>
              </div>
              <!-- Match marks: each mud or stain mark the AI found lining up, for you to confirm -->
              <div v-for="f in marks(c)" :key="f.shirtFeatureId" class="wp-pc-mark" :class="{ 'is-on': f.examinerAnswer === 'Match' }">
                <q-icon name="landscape" size="16px" />
                <span class="wp-pc-mark-text">{{ f.featureDescription }}<q-tooltip v-if="f.observation" max-width="320px">{{ f.observation }}</q-tooltip></span>
                <q-btn flat dense no-caps size="sm" :icon="f.examinerAnswer === 'Match' ? 'check_circle' : 'radio_button_unchecked'"
                       :color="f.examinerAnswer === 'Match' ? 'positive' : 'grey-8'"
                       :label="f.examinerAnswer === 'Match' ? 'Match' : 'Mark as a match'"
                       :loading="busyMark === `${c.id}-${f.shirtFeatureId}`" @click="confirmMark(c, f)">
                  <q-tooltip max-width="280px">{{ f.examinerAnswer === 'Match' ? 'Undo: back to the AI\'s reading'
                    : 'This mark is in the same place, with the same shape, in this match photo. Extra evidence on an unwashed shirt.' }}</q-tooltip>
                </q-btn>
              </div>
              <div v-if="c.reviewNote" class="text-caption text-grey-6">Note: {{ c.reviewNote }}</div>
            </div>
            <div class="wp-pc-actions">
                <q-btn flat dense no-caps size="sm" icon="compare" color="primary" label="Compare" @click="openCompare(c)" />
                <!-- One toggle: on = a confirmed match (counts towards the photo match); off = not a match (left out) -->
                <q-toggle :model-value="c.review === 'Confirmed'" color="positive" checked-icon="check" unchecked-icon="clear"
                          :label="c.review === 'Confirmed' ? 'Confirmed match' : c.review === 'Rejected' ? 'Not a match' : 'Confirm match'"
                          class="wp-pc-toggle" :class="`is-${c.review.toLowerCase()}`" :disable="busy === c.id" @update:model-value="setMatch(c, $event)">
                  <q-tooltip max-width="260px">{{ c.review === 'Confirmed' ? 'Turn off: not this shirt, left out of its game'
                    : 'Turn on: this photo shows this shirt, it counts towards the photo match' }}</q-tooltip>
                </q-toggle>
            </div>
          </div>
        </div>
      </div>
      <q-btn v-if="games.length > LIMIT" flat dense no-caps size="sm" color="primary" :icon="all ? 'expand_less' : 'expand_more'"
             :label="all ? 'Show fewer games' : `Show all ${games.length} games`" @click="all = !all" />

      <!-- No game matches: go on without a photo match, graded on wear and provenance (8 at best). -->
      <div v-if="noMatch?.show" class="wp-nomatch" :class="{ 'is-on': noMatch.on }">
        <q-icon :name="noMatch.on ? 'task_alt' : 'help_outline'" size="22px" />
        <div class="wp-nomatch-text">
          <template v-if="noMatch.on"><b>Continuing without a photo match.</b> The shirt is graded on its wear and provenance (8 and below). Confirm a game above if one does match.</template>
          <template v-else><b>None of these games match?</b> Confirm the game the shirt was worn in, or continue without a photo match: it can still be graded 8 or Authentic on its wear and provenance.</template>
        </div>
        <q-btn v-if="noMatch.on" flat no-caps color="primary" icon="undo" label="Undo" :loading="noMatch.saving" @click="noMatch.set(false)" />
        <q-btn v-else unelevated no-caps color="primary" icon="block" label="No Game Matches" :loading="noMatch.saving" @click="noMatch.set(true)" />
      </div>
    </template>

    <MatchCompare :comparison="compare?.c ?? null" :initial-feature="compare?.featureId ?? null" :reference-images="run?.referenceImages || []" :shirt-landmarks="run?.shirtLandmarks" @close="closeCompare" />
  </div>
</template>

<script setup>
import { apiUrl } from '../stores/companyAddress.js'
import { ref, computed, watch, inject, unref, onBeforeUnmount } from 'vue'
import { useQuasar } from 'quasar'
import { api } from '../services/api.js'
import { dialogButtons, numberFeatures, runFeatureIds, featureNo, areaLabel, splitWords } from '../utils/lib.js'
import { answerInfo, photoDetails, tallyOf, tallyRest } from '../utils/findingAnswer.js'
import { onDataChanged } from '../stores/dataChanged.js'
import BoxOverlay from './BoxOverlay.vue'
import { rankGames, photoEvidence, photoInconsistencies, otherShirtPhotos, anotherPlayer, poppyDiffers } from '../utils/closestMatch.js'
import { UNKNOWN_GAME } from '../utils/reportDoc.js'
import MatchCompare from './MatchCompare.vue'

// runId: the results whose photos are graded.
// washed: the questionnaire's answer (null until given); match marks only count on an unwashed shirt.
const props = defineProps({ runId: { type: Number, default: null }, washed: { default: null } })
const $q = useQuasar()

const run = ref(null)
const loading = ref(false)
const compare = ref(null) // { c, featureId }: the photo open in the compare window
const openCompare = (c, featureId = null) => { compare.value = { c, featureId } }

// What is changed in the compare window (answers, circles, words) shows here at once, as it edits the same photo. Once
// it is closed the results are read again, so what belongs to the whole shirt (a detail's description, its circle on
// your shirt) follows on every photo. Never while the window is open: it would be left editing an old copy.
let stale = false, latest = 0
async function refresh() {
  if (!props.runId) return
  if (compare.value) { stale = true; return }
  stale = false
  const id = props.runId, n = ++latest
  try {
    const fresh = await api.get(`/api/runs/${id}`)
    if (n !== latest || id !== props.runId) return // a newer read is on its way
    if (compare.value) { stale = true; return }
    run.value = fresh
    numberFeatures(runFeatureIds(fresh))
  } catch { /* already shown; what is on screen is still right */ }
}
function closeCompare() {
  compare.value = null
  if (stale) refresh()
}
const stopSync = onDataChanged(({ url }) => { if (/^\/api\/comparisons\//.test(url || '')) refresh() })
onBeforeUnmount(() => stopSync())
async function load() {
  latest++
  if (!props.runId) { run.value = null; return }
  loading.value = true
  try {
    run.value = await api.get(`/api/runs/${props.runId}`)
    numberFeatures(runFeatureIds(run.value))
  } finally { loading.value = false }
}
watch(() => props.runId, load, { immediate: true })

// Photos of someone else are never this shirt, so they aren't offered. One with another sleeve length is, with a warning.
const usable = computed(() => (run.value?.comparisons || []).filter((c) => !anotherPlayer(c)))
// The games in closest-match order (the candidate first), each with all its photos, decided or not.
const ranking = computed(() => rankGames(usable.value))
const candidateGame = computed(() => ranking.value[0]?.game ?? null)
const games = computed(() => {
  const by = new Map()
  for (const c of usable.value) {
    const g = c.image?.event || UNKNOWN_GAME
    if (!by.has(g)) by.set(g, [])
    by.get(g).push(c)
  }
  const order = ranking.value.map((g) => g.game)
  const pos = (g) => { const i = order.indexOf(g); return i < 0 ? Infinity : i }
  return [...by].map(([game, photos]) => ({
    game, rank: ranking.value.find((r) => r.game === game) || null,
    // As the grade sees it: photos that don't fit are another shirt's once you've confirmed one that does.
    otherShirt: otherShirtPhotos(photos, true),
    photos: photos.sort((a, b) => photoEvidence(b).uniqueMatched - photoEvidence(a).uniqueMatched),
  })).sort((a, b) => pos(a.game) - pos(b.game) || a.game.localeCompare(b.game))
})
const LIMIT = 3
const all = ref(false)
const shownGames = computed(() => (all.value ? games.value : games.value.slice(0, LIMIT)))

// The candidate match opens straight away.
const open = ref(new Set())
watch(candidateGame, (g) => { if (g && !open.value.size) open.value = new Set([g]) }, { immediate: true })
// A game is confirmed when any of its photos is confirmed as a match.
const gameConfirmed = (g) => g.photos.some((c) => c.review === 'Confirmed')
const confirmedGames = computed(() => games.value.filter(gameConfirmed))
const deciding = ref(null)
// Confirm: every photo of the game not set aside (or discounted for a poppy, or clearly another shirt) becomes a confirmed match (all of them, if every one was set aside).
// Unconfirm: its confirmed photos go back to undecided.
async function toggleGame(g) {
  const on = gameConfirmed(g)
  const kept = g.photos.filter((c) => c.review !== 'Rejected' && !poppyDiffers(c) && !photoEvidence(c).ruledOut)
  const change = on ? g.photos.filter((c) => c.review === 'Confirmed') : (kept.length ? kept : g.photos)
  deciding.value = g.game
  try { for (const c of change) await save(c, on ? 'Unreviewed' : 'Confirmed', c.reviewNote ?? null) }
  finally { deciding.value = null }
}
// The "No game matches" choice, from the shirt setup page.
const noMatchRef = inject('noGameMatch', null)
const noMatch = computed(() => unref(noMatchRef))
function toggle(game) { const s = new Set(open.value); s.has(game) ? s.delete(game) : s.add(game); open.value = s }

const ev = (c) => photoEvidence(c)
const issues = (c) => photoInconsistencies(c, props.washed)
const issueCount = (g) => g.photos.filter((c) => !g.otherShirt.has(c.id) && issues(c).length).length
const count = (g, status) => g.photos.filter((c) => c.review === status).length
const circles = (c) => photoDetails(c).filter((f) => f.matchBox).map((f) => ({ key: f.shirtFeatureId, box: f.matchBox, tone: answerInfo(f).tone, shape: 'circle' }))
// Mud or stain marks the AI read as lining up in this photo, or that you confirmed.
const marks = (c) => (c.findings || []).filter((f) => f.area === 'MudAndStains' && !f.rejected
  && (f.examinerAnswer === 'Match' || (f.result === 'Consistent' && !f.examinerAnswer)))
// How close a game with a confirmed photo is to 10★: 3 confirmed photos on an unwashed shirt.
const STAR_PHOTOS = 3
function starHint(g) {
  const confirmed = count(g, 'Confirmed')
  if (props.washed === true || !confirmed) return ''
  if (confirmed >= STAR_PHOTOS) return props.washed === false ? 'Enough confirmed photos for 10★' : 'Enough confirmed photos for 10★ if the shirt is unwashed'
  const more = STAR_PHOTOS - confirmed
  return `${more} more confirmed photo${more === 1 ? '' : 's'} needed for 10★${props.washed === false ? '' : ' (unwashed shirts only)'}`
}
// Confirming a mark sets your answer on that detail (Match); clicking again goes back to the AI's reading.
const busyMark = ref(null)
async function confirmMark(c, f) {
  busyMark.value = `${c.id}-${f.shirtFeatureId}`
  try {
    const answer = f.examinerAnswer === 'Match' ? null : 'Match'
    await api.put(`/api/comparisons/${c.id}/findings/${f.shirtFeatureId}/review`, { rejected: false, answer })
    f.examinerAnswer = answer
    f.answer = answer ?? ((f.certainty === 'High' || f.certainty === 'Medium') && f.result === 'Consistent' ? 'Match' : 'CantSee')
  } finally { busyMark.value = null }
}
const readyToConfirm = (g) => g.photos.filter((c) => c.review === 'Unreviewed' && photoEvidence(c).meetsPhotoRule)

// Each decision saves straight away; the grading panel reloads the grade when it hears of the change.
async function save(c, status, note) {
  await api.put(`/api/comparisons/${c.id}/review`, { review: status, note })
  c.review = status
  c.reviewNote = note
}
// The photo's toggle: on confirms it as a match, off marks it not a match. Saves straight away.
const busy = ref(null)
async function setMatch(c, on) {
  busy.value = c.id
  try { await save(c, on ? 'Confirmed' : 'Rejected', null) } finally { busy.value = null }
}
function confirmAll(g) {
  const list = readyToConfirm(g)
  $q.dialog({
    title: `Confirm ${list.length} Photo${list.length === 1 ? '' : 's'}`,
    message: `Confirm every photo of ${g.game} that is still to decide and meets the photo rule? Each counts towards the photo match.`,
    ...dialogButtons('Confirm', 'done_all', 'positive'),
  }).onOk(async () => { for (const c of list) await save(c, 'Confirmed', null) })
}
</script>

<style scoped>
.wp-pc-game { border: 1px solid var(--wp-line); border-radius: 10px; padding: 10px 12px; margin-bottom: 8px; }
.wp-pc-game.is-candidate { border-color: var(--q-primary); }
.wp-pc-head { display: flex; align-items: center; gap: 10px; cursor: pointer; }
.wp-pc-gbtn { padding: 2px 10px; border-radius: 999px; border: 1px solid var(--wp-line); background: #fff; color: var(--wp-muted); font-size: 12.5px; flex-shrink: 0; }
.wp-pc-gbtn.is-on { background: #E7F6EC; border-color: #2E9E5B; color: #1F7A43; font-weight: 700; }
.wp-nomatch { display: flex; align-items: center; gap: 12px; padding: 12px 16px; margin-top: 14px; border: 1px dashed var(--wp-line); border-radius: 12px; background: #FAFAF7; color: var(--wp-muted); }
.wp-nomatch b { color: var(--wp-text); }
.wp-nomatch.is-on { border-style: solid; border-color: #2E9E5B; background: #F1FAF4; color: #1F7A43; }
.wp-nomatch-text { flex: 1; font-size: 13.5px; }
.wp-pc-name { font-weight: 600; display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
.wp-pc-badge { font-size: 11px; font-weight: 700; padding: 2px 8px; border-radius: 999px; background: #fff; color: #0E1512; border: 1px solid var(--wp-line-strong); }
/* Finished analysing: outlined, so it isn't mistaken for the solid green Confirmed match. */
.wp-pc-analysed { display: inline-flex; align-items: center; gap: 4px; font-size: 11px; font-weight: 700; color: #0B7A46; }
.wp-pc-meta { font-size: 12.5px; color: var(--wp-muted); }
/* One photo per row, spread across the whole card: photo | evidence | actions on the right. */
.wp-pc-photos { display: flex; flex-direction: column; gap: 8px; margin-top: 10px; }
.wp-pc-photo { display: flex; align-items: center; gap: 14px; padding: 8px 12px 8px 8px; border-radius: 8px; border: 1px solid var(--wp-line); background: var(--wp-surface-2); }
.wp-pc-photo.is-confirmed { border-color: #0B7A46; box-shadow: 0 0 0 1px #0B7A46 inset; background: #EAF6EF; }
.wp-pc-photo.is-confirmed .wp-pc-img { outline: 3px solid #0B7A46; outline-offset: -3px; }
.wp-pc-toggle { font-size: 13px; font-weight: 600; color: var(--wp-muted); white-space: nowrap; }
.wp-pc-toggle.is-confirmed { color: #0B7A46; }
.wp-pc-toggle.is-rejected { color: #B3261E; }
.wp-pc-other { display: flex; gap: 6px; align-items: flex-start; padding: 6px 10px; border-radius: 8px; font-size: 12.5px;
  background: var(--wp-surface-2); border: 1px solid var(--wp-line); color: var(--wp-text); }
.wp-pc-other .q-icon { color: var(--wp-muted); margin-top: 1px; flex: none; }
.wp-pc-issue { display: flex; gap: 6px; align-items: flex-start; padding: 6px 10px; border-radius: 8px; font-size: 12.5px;
  background: var(--wp-warn-bg); border: 1px solid var(--wp-warn-line); color: var(--wp-warn-text); }
.wp-pc-issue .q-icon { color: var(--wp-warn); margin-top: 1px; flex: none; }
.wp-pc-issue-how { color: var(--wp-warn-text); }
.wp-pc-issue-link { color: #B3261E; font-weight: 600; }
.wp-pc-confirmed { align-self: flex-start; display: inline-flex; align-items: center; gap: 5px; padding: 3px 10px; border-radius: 999px;
  background: #0B7A46; color: #fff; font-size: 12.5px; font-weight: 700; }
/* A confirmed game: green all round, with the badge in green. */
.wp-pc-game.is-confirmed { border: 2px solid #0B7A46; background: #F4FBF7; }
.wp-pc-badge.is-confirmed { background: #0B7A46; color: #fff; border-color: transparent; display: inline-flex; align-items: center; gap: 4px; }
/* The confirmed match summary at the top */
.wp-pc-summary { display: flex; align-items: center; gap: 14px; padding: 14px 18px; margin-bottom: 12px; border-radius: 12px;
  background: #0B7A46; color: #fff; box-shadow: 0 6px 18px rgba(11, 122, 70, .25); }
.wp-pc-summary-label { font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: .12em; opacity: .85; }
.wp-pc-summary-game { font-size: 18px; font-weight: 700; line-height: 1.25; }
.wp-pc-summary-game span { font-size: 13.5px; font-weight: 500; opacity: .9; }
.wp-pc-photo.is-rejected { opacity: 0.6; }
.wp-pc-img { width: 160px; height: 120px; border-radius: 6px; cursor: zoom-in; flex: none; overflow: hidden; display: grid; place-items: center; background: var(--wp-surface); }
.wp-pc-img :deep(.wp-boxes img) { max-width: 160px; max-height: 120px; width: auto; height: auto; }
.wp-pc-img :deep(.wp-box) { pointer-events: none; border-width: 2px; box-shadow: none; }
.wp-pc-body { min-width: 0; flex: 1; display: flex; flex-direction: column; gap: 6px; }
.wp-pc-facts { display: flex; flex-wrap: wrap; gap: 2px 18px; font-size: 13px; color: var(--wp-text); }
.wp-pc-areas { display: flex; flex-wrap: wrap; gap: 4px; }
.wp-pc-area { border: 0; font-family: inherit; cursor: pointer; display: inline-flex; align-items: center; gap: 2px; font-size: 11px; font-weight: 600; padding: 1px 7px; border-radius: 999px;
  background: var(--wp-chip); color: #fff; }
.wp-pc-area.is-partial { background: #B45309; }
.wp-pc-area.is-mismatch { background: var(--wp-chip-fail); }
.wp-pc-area.is-unverifiable { background: var(--wp-chip-neutral); }
.wp-pc-area:hover { text-decoration: underline; }
.wp-pc-mark { display: flex; align-items: center; gap: 6px; font-size: 12.5px; padding: 2px 8px; border-radius: 6px;
  background: var(--wp-warn-bg); border: 1px solid var(--wp-warn-line); color: var(--wp-warn-text); }
.wp-pc-mark.is-on { background: #E7F5EC; border-color: #BFE3CD; color: #1E5E3A; }
.wp-pc-mark-text { flex: 1; min-width: 0; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.wp-pc-star { display: inline-flex; align-items: center; gap: 4px; margin-top: 2px; font-size: 12px; font-weight: 600; color: var(--wp-gold-text); }
.wp-pc-actions { flex: none; display: flex; align-items: center; gap: 8px; }
@media (max-width: 700px) {
  .wp-pc-photo { flex-wrap: wrap; }
  .wp-pc-actions { flex-basis: 100%; justify-content: flex-end; }
}
</style>
