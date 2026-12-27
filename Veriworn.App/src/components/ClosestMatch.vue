<template>
  <!--
    Closest match: the games ranked by how many of the shirt's attributes the AI found matching, each with its
    checklist (one tick per attribute) and the list of details that matched. A working ranking, not a grade.
  -->
  <q-card class="q-mb-md wp-cm">
    <q-card-section>
      <div class="wp-sec-head" style="margin-bottom: 4px">
        <span class="wp-sec-icon wp-sec-icon--sm"><q-icon name="leaderboard" /></span>
        <div class="wp-sec-title">{{ live ? 'Closest Match So Far' : 'Closest Match' }}</div>
        <span v-if="live" class="wp-cm-live"><q-spinner-dots size="16px" />{{ photos(comparisons.length) }} compared</span>
      </div>
      <div v-if="live" class="text-caption text-grey-6 q-mb-md">
        Comparisons appear here as they come in, and the order can change until the analysis finishes. Open a game to look at its photos.
        You can change answers once it's finished.
      </div>
      <div v-else class="text-caption text-grey-6 q-mb-md">
        The games ranked by how many of your shirt's features match in their photos, closest first. Only clear readings count
        (the AI at medium or high certainty, or your own answer). Every game is listed; games whose photos you marked not a match come last.
      </div>

      <div v-if="!allGames.length" class="text-grey-6">No photo has been checked against your shirt yet.</div>

      <!-- The games slide into their new places when the ranking changes (a detail unticked, a photo rejected). -->
      <TransitionGroup name="wp-cm-move" tag="div" class="wp-cm-games">
      <div v-for="g in shownGames" :key="g.game" class="wp-cm-game" :class="{ 'is-top': placeOf(g) === 1 }">
        <div class="wp-cm-head" @click="toggle(g.game)">
          <span class="wp-cm-rank">{{ placeOf(g) }}</span>
          <div style="min-width: 0; flex: 1">
            <div class="wp-cm-name">
              {{ g.game }}
              <span v-if="placeOf(g) === 1 && (!live || g.attributesMatched)" class="wp-cm-badge"><q-icon name="emoji_events" size="13px" />{{ live ? 'Closest so far' : g.attributesMatched ? 'Candidate match' : 'Closest game' }}</span>
            </div>
            <div class="wp-cm-meta">
              <b>{{ g.attributesMatched }} of {{ g.attributesChecked }}</b> features match {{ inPhotos(g) }}
              · <b>{{ tallyOf(g.countedPhotos).match }} of {{ tallyOf(g.countedPhotos).total }}</b> image matches
              <span v-if="g.attributesContradicted" class="text-negative"> · {{ g.attributesContradicted }} {{ g.attributesContradicted === 1 ? 'doesn’t' : 'don’t' }} match</span>
              <span v-if="g.attributesMixed" class="text-orange-9"> · {{ g.attributesMixed }} match in some photos but not others</span>
              <span v-if="g.otherShirt.size"> · {{ photos(g.otherShirt.size) }} look{{ g.otherShirt.size === 1 ? 's' : '' }} like a different shirt
                <q-tooltip max-width="280px">A player can wear more than one shirt in a game. These photos clearly don't fit yours while another one does, so they aren't counted. Open the game to check them.</q-tooltip></span>
            </div>
            <div v-if="g.sleeveDiffers" class="wp-cm-meta text-orange-9">
              <q-icon name="warning" size="14px" /> Sleeve length differs from the one recorded for your shirt in {{ photos(g.sleeveDiffers) }}. Check the shirt's details are right.
            </div>
            <div v-if="g.poppyDiffers" class="wp-cm-meta text-orange-9">
              <q-icon name="warning" size="14px" /> {{ photos(g.poppyDiffers) }} discounted: only one of the shirts has a Remembrance poppy on the front.
            </div>
          </div>
          <DetailsButton @click.stop="info = g">
            <q-tooltip>The details of your shirt that matched in this game's photos, and what the AI saw</q-tooltip>
          </DetailsButton>
          <q-icon :name="open.has(g.game) ? 'expand_less' : 'expand_more'" size="20px" color="grey-6" class="no-print" />
        </div>

        <!-- The checklist: one tick per attribute -->
        <div v-if="open.has(g.game)" class="wp-cm-list">
          <span v-for="x in g.checklist" :key="x.area" class="wp-cm-item" :class="`is-${x.status}`">
            <q-icon :name="ICON[x.status]" size="14px" />{{ x.label }}
            <q-tooltip max-width="260px">{{ tip(x) }}</q-tooltip>
          </span>
        </div>
        <!-- The game's photos: click one to see it full size -->
        <div v-if="open.has(g.game) && g.photos.length" class="wp-cm-photos">
          <!-- One photo: the match photo with its circles, beside its details (each to confirm) next to your shirt -->
          <div v-for="c in g.photos" :key="c.id" class="wp-cm-row">
            <!-- What this photo shows, in words, and which photo it is -->
            <div class="wp-cm-row-head" :class="`is-${photoTone(c)}`">
              <q-icon :name="PHOTO_ICON[photoTone(c)]" size="20px" />
              <b>{{ photoSummary(c) }}</b>
              <span v-if="photoEvidence(c).meetsPhotoRule" class="wp-cm-row-pill">Counts as a match</span>
              <span v-else-if="g.otherShirt.has(c.id)" class="wp-cm-row-pill is-other">Looks like a different shirt: not counted</span>
              <span class="wp-cm-row-file">{{ (c.image.externalKey || '').split('/').pop() }}</span>
            </div>
            <div class="wp-cm-photo" role="button" tabindex="0" @click="compare ??= { c, featureId: null }" @keydown.enter="compare = { c, featureId: null }">
              <BoxOverlay :src="apiUrl(`/api/source-images/${c.image.id}/file`)" :boxes="circles(c)" @select="(id) => (compare = { c, featureId: id })" />
              <q-btn unelevated dense no-caps size="sm" color="primary" icon="compare" label="Compare with my shirt" class="wp-cm-compare"
                     @click.stop="compare = { c, featureId: null }" />
            </div>
            <PhotoDetails :comparison="c" :shirt-landmarks="shirtLandmarks" :reference-images="referenceImages" :readonly="live" @open="(id) => (compare = { c, featureId: id })" />
          </div>
        </div>

      </div>
      </TransitionGroup>

      <div v-if="allGames.length > LIMIT" class="q-mt-sm no-print">
        <q-btn flat dense no-caps size="sm" color="primary" :icon="all ? 'expand_less' : 'expand_more'"
               :label="all ? 'Show fewer games' : `Show all ${allGames.length} games`" @click="all = !all" />
      </div>

    </q-card-section>

    <PhotoViewer :photos="viewing" v-model:index="viewIndex" />
    <!-- Side by side: the match photo next to your shirt's photos, feature by feature -->
    <MatchCompare :comparison="compare?.c ?? null" :initial-feature="compare?.featureId ?? null" :reference-images="referenceImages" :shirt-landmarks="shirtLandmarks" :readonly="live" @close="compare = null" />
    <!-- Details: the details of the shirt that matched in one game's photos, with what the AI saw -->
    <q-dialog :model-value="!!info" @update:model-value="(v) => !v && (info = null)">
      <q-card v-if="info" class="wp-cm-info">
        <q-card-section class="wp-cm-info-head">
          <q-icon name="stadium" size="22px" color="primary" />
          <div class="col" style="min-width: 0">
            <div class="wp-cm-info-title">{{ info.game }}</div>
            <div class="wp-cm-meta">
              {{ info.attributesMatched }} of {{ info.attributesChecked }} features match {{ inPhotos(info) }}
            </div>
          </div>
          <q-btn flat round dense icon="close" v-close-popup />
        </q-card-section>
        <q-card-section class="wp-cm-info-body">
          <div v-if="!info.details.length" class="text-grey-6">No detail matched clearly in this game's photos.</div>
          <div v-for="d in info.details" :key="d.id" class="wp-cm-detail">
            <q-icon name="check_circle" color="positive" size="18px" />
            <div style="min-width: 0">
              <div class="wp-cm-detail-title"><span class="font-mono text-grey-6">{{ featureNo(d.id) }}</span> {{ areaName(d.area) }}</div>
              <div class="wp-cm-detail-ref">{{ d.description }}</div>
              <div class="wp-cm-detail-seen">
                <b>Matches in {{ d.photos }} photo{{ d.photos === 1 ? '' : 's' }}</b><span v-if="d.observation"> · {{ d.observation }}</span>
              </div>
            </div>
          </div>
        </q-card-section>
      </q-card>
    </q-dialog>
  </q-card>
</template>

<script setup>
import { apiUrl } from '../stores/companyAddress.js'
import { computed, ref } from 'vue'
import { rankGames, CHECKLIST, photoEvidence } from '../utils/closestMatch.js'
import PhotoViewer from './PhotoViewer.vue'
import BoxOverlay from './BoxOverlay.vue'
import MatchCompare from './MatchCompare.vue'
import PhotoDetails from './PhotoDetails.vue'
import DetailsButton from './DetailsButton.vue'
import { tallyOf } from '../utils/findingAnswer.js'
import { featureNo, splitWords, isUniqueMatch } from '../utils/lib.js'

// comparisons: the run's checked photos (with findings).
// referenceImages: your shirt's photos, for the side-by-side compare.
// shirtLandmarks: your shirt's landmark regions, for the close-ups.
// live: the analysis is still running, so more photos are on their way and nothing can be answered yet.
const props = defineProps({ comparisons: { type: Array, default: () => [] }, referenceImages: { type: Array, default: () => [] }, shirtLandmarks: { type: Object, default: null },
  live: Boolean })

const LIMIT = 5
const open = ref(new Set()) // the games opened
const ranked = computed(() => rankGames(props.comparisons))
const placeOf = (g) => ranked.value.indexOf(g) + 1
// While results are still coming in, the games stay where they are for as long as one is open, so the photo you are
// looking at doesn't move. New games join at the end; the numbers always show the true order.
const held = ref([])
const allGames = computed(() => {
  if (!props.live || !open.value.size) return ranked.value
  const at = (g) => { const i = held.value.indexOf(g.game); return i < 0 ? Infinity : i }
  return [...ranked.value].sort((a, b) => (at(a) === at(b) ? 0 : at(a) - at(b)))
})
const all = ref(false)
const info = ref(null) // the game whose details are open in the Details window
const compare = ref(null) // { c, featureId }: the photo open side by side with your shirt
// The photo viewer, opened from a game's photos.
const viewing = ref([])
const viewIndex = ref(null)
// The matching unique features, circled on the photo and numbered like everywhere else.
const circles = (c) => (c.findings || []).filter((f) => f.matchBox && isUniqueMatch(f)).map((f) => ({
  key: f.shirtFeatureId, label: featureNo(f.shirtFeatureId), box: f.matchBox,
  tone: 'match', shape: 'circle', tooltip: `${splitWords(f.category)}: ${f.observation}`,
}))
// One photo in words: how many unique features match in it, and how many clearly don't.
const features = (n) => `${n} unique feature${n === 1 ? '' : 's'}`
function photoSummary(c) {
  const { uniqueMatched: yes, contradictions: no } = photoEvidence(c)
  if (yes && no) return `${features(yes)} match${yes === 1 ? 'es' : ''}, ${no} ${no === 1 ? "doesn't" : "don't"}`
  if (yes) return `${features(yes)} match${yes === 1 ? 'es' : ''}`
  if (no) return `${features(no)} ${no === 1 ? "doesn't" : "don't"} match`
  return 'No unique feature could be matched in this photo'
}
const photoTone = (c) => { const e = photoEvidence(c); return e.uniqueMatched && e.contradictions ? 'mixed' : e.uniqueMatched ? 'match' : e.contradictions ? 'nomatch' : 'unseen' }
const PHOTO_ICON = { match: 'check_circle', mixed: 'rule', nomatch: 'cancel', unseen: 'visibility_off' }
const shownGames = computed(() => (all.value ? allGames.value : allGames.value.slice(0, LIMIT)))

// Every game starts closed: open one to see its photos.
function toggle(game) { if (!open.value.size) held.value = ranked.value.map((g) => g.game); const s = new Set(open.value); s.has(game) ? s.delete(game) : s.add(game); open.value = s }

const ICON = { match: 'check', mixed: 'rule', nomatch: 'close', partial: 'contrast', unseen: 'visibility_off', none: 'remove' }
const areaName = (a) => CHECKLIST.find((x) => x.area === a)?.label || a
const photos = (n) => `${n} photo${n === 1 ? '' : 's'}`
// Where the features match: "in 1 photo" when every photo of the game shows a match, else "in 1 of 3 photos".
const inPhotos = (g) => (g.photosWithMatch === g.photosChecked ? `in ${photos(g.photosChecked)}` : `in ${g.photosWithMatch} of ${photos(g.photosChecked)}`)
function tip(x) {
  return {
    match: `${x.label}: matches in ${photos(x.matchIn)}`,
    mixed: `${x.label}: matches in ${photos(x.matchIn)}, but doesn't match in ${photos(x.noMatchIn)}`,
    nomatch: `${x.label}: doesn't match in ${photos(x.noMatchIn)}`,
    partial: `${x.label}: partly matches in ${photos(x.partialIn)}, so it isn't counted`,
    unseen: `${x.label}: couldn't be seen clearly in this game's photos`,
    none: `${x.label}: no detail of your shirt recorded here`,
  }[x.status]
}
</script>

<style scoped>
.wp-cm-game { border: 1px solid var(--wp-line); border-radius: 10px; padding: 10px 12px; margin-bottom: 8px;
  transition: border-color .4s ease, box-shadow .4s ease; }
.wp-cm-games { position: relative; }
/* Reordering: each game glides to its new place; one arriving at the top glows once. */
.wp-cm-move-move { transition: transform .5s cubic-bezier(.2, .8, .2, 1); }
.wp-cm-move-enter-active, .wp-cm-move-leave-active { transition: opacity .3s ease, transform .3s ease; }
.wp-cm-move-enter-from, .wp-cm-move-leave-to { opacity: 0; transform: translateY(-6px); }
.wp-cm-move-leave-active { position: absolute; left: 0; right: 0; }
.wp-cm-game.is-top { animation: wp-cm-glow 1.2s ease 1; }
@keyframes wp-cm-glow { 0% { box-shadow: 0 0 0 1px var(--wp-lime) inset, 0 0 0 0 color-mix(in srgb, var(--wp-lime) 45%, transparent); }
  60% { box-shadow: 0 0 0 1px var(--wp-lime) inset, 0 0 0 8px transparent; } 100% { box-shadow: 0 0 0 1px var(--wp-lime) inset; } }
.wp-cm-rank { transition: background .4s ease, color .4s ease, border-color .4s ease; }
.wp-cm-game.is-top { border-color: var(--wp-lime); box-shadow: 0 0 0 1px var(--wp-lime) inset; }
.wp-cm-head { display: flex; align-items: center; gap: 10px; cursor: pointer; }
.wp-cm-rank { flex: none; width: 26px; height: 26px; border-radius: 50%; display: grid; place-items: center; font-weight: 700;
  font-size: 13px; background: var(--wp-chip-neutral); color: #fff; border: 1px solid transparent; }
.is-top .wp-cm-rank { background: var(--wp-fill); color: var(--wp-ink); border-color: var(--wp-fill); }
.wp-cm-name { font-weight: 600; color: var(--wp-text); display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
.wp-cm-badge { display: inline-flex; align-items: center; gap: 4px; font-size: 11px; font-weight: 700; padding: 2px 8px;
  border-radius: 999px; background: #fff; color: #0E1512; border: 1px solid var(--wp-line-strong); }
.wp-cm-live { margin-left: auto; display: inline-flex; align-items: center; gap: 6px; font-size: 12.5px; color: var(--wp-muted); }
.wp-cm-meta { font-size: 12.5px; color: var(--wp-muted); }
.wp-cm-list { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 8px; }
.wp-cm-item { display: inline-flex; align-items: center; gap: 4px; padding: 3px 9px; border-radius: 999px; font-size: 12px;
  font-weight: 600; background: var(--wp-chip-neutral); color: #fff; }
.wp-cm-item.is-match { background: var(--wp-chip); }
.wp-cm-item.is-partial { background: #B45309; color: #fff; }
.wp-cm-item.is-nomatch { background: var(--wp-chip-fail); }
.wp-cm-item.is-mixed { background: var(--wp-chip-warn); }
.wp-cm-item.is-none { opacity: 0.6; }
.wp-cm-compare { position: absolute; top: 6px; right: 6px; z-index: 3; box-shadow: 0 2px 8px rgba(0,0,0,.25); }
.wp-cm-photos { display: flex; flex-direction: column; gap: 12px; margin-top: 10px; }
/* One photo per row: the match photo in a fixed frame on the left, its details in an even grid on the right. */
.wp-cm-row { display: grid; grid-template-columns: 340px minmax(0, 1fr); gap: 14px; align-items: start; padding: 12px; border: 1px solid var(--wp-line); border-radius: 10px; background: var(--wp-surface); }
@media (max-width: 900px) { .wp-cm-row { grid-template-columns: 1fr; } }
/* The photo sits whole inside a fixed 4:3 frame, centred, whatever its shape. */
.wp-cm-photo { position: relative; aspect-ratio: 4 / 3; display: grid; place-items: center; container-type: size; border: 1px solid var(--wp-line);
  border-radius: 8px; overflow: hidden; cursor: zoom-in; background: var(--wp-surface-2); }
.wp-cm-photo :deep(.wp-boxes) { max-width: 100cqw; max-height: 100cqh; }
.wp-cm-photo :deep(.wp-boxes img) { display: block; max-width: 100cqw; max-height: 100cqh; width: auto; height: auto; }
.wp-cm-row-head { grid-column: 1 / -1; display: flex; align-items: center; flex-wrap: wrap; gap: 4px 8px; font-size: 15px; color: var(--wp-text); }
.wp-cm-row-head.is-match .q-icon { color: #0B7A46; }
.wp-cm-row-head.is-mixed .q-icon { color: #B45309; }
.wp-cm-row-head.is-nomatch .q-icon { color: #B3261E; }
.wp-cm-row-head.is-unseen .q-icon { color: var(--wp-muted); }
.wp-cm-row-pill { padding: 1px 9px; border-radius: 999px; font-size: 12px; font-weight: 700; background: #0B7A46; color: #fff; }
.wp-cm-row-pill.is-other { background: var(--wp-chip-neutral); }
.wp-cm-row-file { margin-left: auto; min-width: 0; font-size: 12.5px; color: var(--wp-muted); overflow-wrap: anywhere; }
.wp-cm-details { margin-top: 10px; border-top: 1px dashed var(--wp-line); padding-top: 8px; }
.wp-cm-detail { display: flex; gap: 10px; align-items: flex-start; font-size: 13.5px; padding: 10px 0; color: var(--wp-text); }
.wp-cm-detail + .wp-cm-detail { border-top: 1px solid var(--wp-line); }
.wp-cm-detail-title { font-weight: 700; }
.wp-cm-detail-ref { margin-top: 2px; line-height: 1.45; }
.wp-cm-detail-seen { margin-top: 6px; padding: 6px 10px; border-radius: 8px; background: var(--wp-surface-2); font-size: 13px; line-height: 1.45; color: var(--wp-muted); }
.wp-cm-detail-seen b { color: #0B7A46; }
.wp-cm-info { width: 760px; max-width: 94vw; border-radius: 14px; }
.wp-cm-info-head { display: flex; align-items: center; gap: 12px; border-bottom: 1px solid var(--wp-line); }
.wp-cm-info-title { font-size: 18px; font-weight: 700; }
.wp-cm-info-body { max-height: 70vh; overflow: auto; padding-top: 4px; }
@media print { .wp-cm-game { break-inside: avoid; } }
</style>
