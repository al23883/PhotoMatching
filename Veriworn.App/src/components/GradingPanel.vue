<template>
  <q-card class="wp-gp">
    <q-card-section class="row items-center" :class="{ 'gp-head': part !== 'all' }" style="gap: 12px">
      <!-- On the setup's steps: the same heading as every other step -->
      <div v-if="part !== 'all'" class="wp-ob-head">
        <span class="wp-sec-icon q-mr-md"><q-icon :name="part === 'questions' ? 'quiz' : 'workspace_premium'" /></span>
        <div>
          <div class="wp-ob-title">{{ part === 'questions' ? 'Questionnaire' : 'Grading' }}</div>
          <div class="wp-ob-sub">{{ part === 'questions' ? 'The physical inspection: what was bought, the claim, condition, authenticity, provenance and signature. Answers save as you go.'
            : isManual ? 'Graded by hand: set the grade yourself and say what it is based on.'
            : 'The photo match from the results, and the grade it gives with the questionnaire answers.' }}</div>
        </div>
      </div>
      <div v-else>
        <div class="text-subtitle1 text-weight-medium row items-center">
          <span class="wp-sec-icon wp-sec-icon--sm q-mr-sm"><q-icon name="workspace_premium" /></span>Grading
        </div>
        <div class="text-caption text-grey-6">Answered by the person inspecting the shirt. The grade comes only from these answers and the photo-match rules.</div>
      </div>
      <q-space />
      <q-btn v-if="part === 'all' && REPORT_ENABLED" flat color="primary" icon="verified" label="Authentication Report" class="q-mr-sm" :to="companyPath(`/shirts/${shirtId}/report`)" />
      <!-- Answers save themselves as you go; each save brings back the recalculated grade -->
      <div v-if="data && shirtId" class="gp-autosave">
        <template v-if="saveError"><q-icon name="error" color="negative" />Not saved, retrying…</template>
        <template v-else-if="saving || dirty"><q-spinner size="14px" />Saving…</template>
        <template v-else><q-icon name="cloud_done" color="positive" />All answers saved</template>
      </div>
    </q-card-section>

    <q-card-section v-if="!data">
      <PageSkeleton bare :retry="load" />
    </q-card-section>

    <template v-else>
      <!-- What was bought -->
      <q-card-section v-if="part !== 'grading'" class="q-pt-none">
        <ChoiceTiles v-model="form.answers.service" compact :cols="3" :options="SERVICES" />
        <!-- No match photos to search (older shirts): the examiner sets the grade instead -->
        <div v-if="!isQuick && !isSigOnly" class="gp-by">
          <span class="gp-by-label">Graded by</span>
          <ChoiceTiles v-model="form.answers.manual" compact :cols="2" :options="GRADED_BY" />
          <div v-if="isManual" class="gp-by-note">For shirts with no match photos, such as older ones. The photo search is skipped and you set the grade yourself{{ part === 'questions' ? ' on the Grading step' : ' below' }}.</div>
        </div>
      </q-card-section>

      <!-- The Questionnaire step: one flow, top to bottom, with its own section list and progress -->
      <q-card-section v-if="part === 'questions'" class="q-pt-none">
        <Questionnaire ref="questionnaire" :form="form" :run-options="runOptions" :game-options="gameOptions" :details-status="detailsStatus" :customer-status="customerStatus" :document-count="documentCount" @check-details="emit('check-details')" @check-customer="emit('check-customer')">
          <template v-if="$slots.details" #details><slot name="details" /></template>
          <template v-if="$slots.customer" #customer><slot name="customer" /></template>
          <template v-if="$slots.documents" #documents><slot name="documents" /></template>
        </Questionnaire>
      </q-card-section>

      <!-- The result (the shirt page only: on the setup's Grading step the grade sits in the footer) -->
      <q-card-section v-if="part === 'all'" class="q-pt-none">
        <div class="gp-hero" :class="heroClass">
          <div class="gp-hero-row">
            <div class="gp-medal" :class="heroClass">
              <div class="gp-medal-ring">
                <q-icon v-if="isQuick" :name="quickIcon" size="40px" />
                <q-icon v-else-if="isSigOnly" :name="result.passed ? 'verified' : 'draw'" size="40px" />
                <span v-else class="gp-medal-grade">{{ result.grade ?? result.lastGrade ?? '–' }}</span>
              </div>
              <div class="gp-medal-cap">{{ isQuick ? 'Opinion' : isSigOnly ? 'Signature' : 'Grade' }}</div>
            </div>
            <div class="col" style="min-width: 0">
              <div class="gp-hero-title">
                {{ isQuick ? quickLabel : isSigOnly ? (result.passed ? 'Signature: Authentic' : result.passed === false ? 'Signature failed: no grade' : 'Signature not graded yet') : result.grade ? result.gradeName : result.passed === false ? 'Failed: no grade' : result.lastGrade ? `${result.lastGradeName} (last grade)` : 'Not graded yet' }}
              </div>
              <div class="gp-hero-sentence" :class="{ 'is-stale': serviceChanged }">{{ serviceChanged ? 'Updating the wording for this service…' : result.summary }}</div>
              <div class="gp-chips">
                <span v-if="!isQuick && result.passed != null" class="gp-chip" :class="result.passed ? 'is-pass' : 'is-fail'">
                  <q-icon :name="result.passed ? 'check_circle' : 'cancel'" />{{ result.passed ? 'Passed' : 'Failed: no grade' }}</span>
                <span v-if="!isQuick && !isSigOnly" class="gp-chip" :class="result.photoMatch.startsWith('Yes') ? 'is-pass' : ''">
                  <q-icon name="photo_camera" />Photo match: {{ result.photoMatch }}</span>
                <span v-if="!isQuick && !isSigOnly && form.answers.washed != null" class="gp-chip">
                  <q-icon :name="form.answers.washed ? 'local_laundry_service' : 'water_drop'" />{{ form.answers.washed ? 'Washed' : 'Unwashed' }}</span>
                <span v-if="!isQuick && !isSigOnly" class="gp-chip" :class="form.answers.provenanceDocuments.length ? 'is-pass' : ''">
                  <q-icon name="history_edu" />{{ form.answers.provenanceDocuments.length ? 'Documented' : 'No documents' }}</span>
                <span v-if="signatureLabel" class="gp-chip is-gold"><q-icon name="draw" />Signature: {{ signatureLabel }}</span>
                <span v-if="result.needsReview" class="gp-chip is-warn"><q-icon name="flag" />Human review</span>
              </div>
            </div>
          </div>

          <GradeLadder v-if="!isQuick && !isSigOnly" class="q-mt-md" :grade="result.grade" :passed="result.passed" :caps="result.caps" />

          <!-- How far through the questions -->
          <div class="gp-progress q-mt-md">
            <div class="gp-progress-text">
              <span>{{ answered }} of {{ required }} answered</span>
              <span v-if="dirty || saving" class="gp-unsaved"><q-spinner size="12px" /> Updating the grade…</span>
            </div>
            <div class="gp-progress-bar"><div :style="{ width: `${Math.round((answered / required) * 100)}%` }" /></div>
          </div>

          <div v-if="result.resultsPending" class="gp-callout is-warn"><q-icon name="hourglass_top" />New results are still running: the grade updates from their photo match when they finish.</div>
          <div v-for="(r, i) in result.reviewReasons" :key="'r' + i" class="gp-callout is-warn"><q-icon name="flag" />{{ r }}</div>
          <div v-if="result.missing.length" class="gp-missing">
            <span class="gp-missing-label">Still to answer</span>
            <span v-for="m in result.missing" :key="m" class="gp-missing-item">{{ m.replace(/^Pre-check: /, '') }}</span>
            <q-btn v-if="part === 'grading'" flat dense no-caps size="sm" color="primary" icon="quiz" label="Answer in the Questionnaire" @click="emit('questions')" />
          </div>

          <q-expansion-item v-if="!isQuick" dense dense-toggle switch-toggle-side label="How this grade was reached" class="q-mt-sm gp-how">
            <div class="gp-steps">
              <div v-for="(s, i) in result.steps" :key="'s' + i" class="gp-step"><q-icon name="arrow_right" />{{ s }}</div>
              <div v-for="(c, i) in result.caps" :key="'c' + i" class="gp-step is-cap"><q-icon name="lock" />{{ c }}</div>
            </div>
          </q-expansion-item>
        </div>
      </q-card-section>

      <!-- The Grading step when the shirt itself isn't graded: says so, with the result there is, and the way to a full grade -->
      <q-card-section v-if="part === 'grading' && (isQuick || isSigOnly)" class="q-pt-none">
        <div class="gp-sect">
          <div class="gp-sect-head"><q-icon :name="isQuick ? quickIcon : 'draw'" /><div>
            <div class="gp-sect-title">{{ isQuick ? `Quick opinion: ${quickLabel}` : `Signature: ${signatureLabel || 'Not graded yet'}` }}</div>
            <div class="gp-sect-sub">This shirt is set to {{ isQuick ? 'Quick opinion' : 'Signature only' }}, so the shirt itself isn't graded and its photo match isn't used.</div></div></div>
          <div class="text-body2 q-mb-md">To confirm the photo match and grade the shirt, switch to full authentication. Your answers are kept.</div>
          <div class="row q-gutter-sm">
            <q-btn unelevated no-caps color="primary" icon="workspace_premium" label="Grade The Full Shirt" @click="form.answers.service = 'Full'" />
            <q-btn outline no-caps color="primary" icon="quiz" label="Open The Questionnaire" @click="emit('questions')" />
          </div>
        </div>
      </q-card-section>

      <!-- Quick opinion -->
      <q-card-section v-if="isQuick && part === 'all'" class="row q-col-gutter-md">
        <div class="col-12 col-md-6">
          <div class="gp-sect">
            <div class="gp-sect-head"><q-icon name="rate_review" /><div><div class="gp-sect-title">Quick opinion</div>
              <div class="gp-sect-sub">Photos of the shirt only. No match photos, no grade, no certificate.</div></div></div>
            <div class="text-body2 q-mb-sm">Is the shirt the correct player-spec version for the claimed player and season?</div>
            <ChoiceTiles v-model="form.answers.quickOpinion" clearable :cols="2" :options="QUICK" />
            <TextList v-if="form.answers.quickOpinion === 'ConcernsFound'" class="q-mt-md" v-model="form.answers.quickOpinionConcerns"
                      label="Concerns found" hint="One per line. Each becomes a line of the written opinion." />
            <q-select class="q-mt-md" outlined v-model="form.answers.size" :options="sizeOptions(form.answers.size)" clearable label="Size on label" style="max-width: 200px" />
          </div>
        </div>
        <div class="col-12 col-md-6">
          <div class="gp-sect">
            <div class="gp-sect-head"><q-icon name="draw" /><div><div class="gp-sect-title">Signature</div>
              <div class="gp-sect-sub">Its own result, shown beside the opinion.</div></div></div>
            <SignatureAnswers v-model="form.answers" />
          </div>
        </div>
      </q-card-section>

      <!-- Signature only: the shirt isn't graded -->
      <q-card-section v-if="isSigOnly && part === 'all'" class="row q-col-gutter-md">
        <div class="col-12 col-md-6">
          <div class="gp-sect">
            <div class="gp-sect-head"><q-icon name="draw" /><div><div class="gp-sect-title">Signature</div>
              <div class="gp-sect-sub">Only the signature is graded. The shirt itself is not graded.</div></div></div>
            <SignatureAnswers v-model="form.answers" only />
          </div>
        </div>
        <div class="col-12 col-md-6">
          <div class="gp-sect">
            <div class="gp-sect-head"><q-icon name="search" /><div><div class="gp-sect-title">Physical inspection</div>
              <div class="gp-sect-sub">Each check becomes a row of the report's inspection table.</div></div></div>
            <InspectionList v-model="form.answers.inspection" :presets="SIGNATURE_INSPECTION_CHECKS" />
          </div>
        </div>
      </q-card-section>

      <!-- Full authentication -->
      <q-card-section v-if="!isQuick && !isSigOnly && part !== 'questions'" class="row q-col-gutter-md">
        <!-- Graded by hand: the grade and what it is based on -->
        <div v-if="isManual" class="col-12">
          <div class="gp-sect">
            <div class="gp-sect-head"><q-icon name="edit_note" /><div><div class="gp-sect-title">Set the grade</div>
              <div class="gp-sect-sub">This shirt isn't photo-matched, so the grade is yours. The questionnaire still has to be answered.</div></div></div>
            <ManualGrade ref="manualGrade" :answers="form.answers" :shirt-id="shirtId" />
          </div>
        </div>

        <!-- A search still being analysed: each game, with a tick once all its photos have been checked -->
        <div v-if="data.pendingRunId" class="col-12">
          <div class="gp-sect">
            <div class="gp-sect-head"><q-icon name="hourglass_top" /><div><div class="gp-sect-title">Analysing the games</div>
              <div class="gp-sect-sub">A game gets a green tick once all its photos have been checked. You can confirm the match here when every game is done.</div></div></div>
            <GameAnalysis :key="data.pendingRunId" :run-id="data.pendingRunId" @finished="analysisFinished" />
          </div>
        </div>

        <!-- Confirm the photo match: only photos confirmed here count towards the grade -->
        <div v-if="part !== 'questions' && data.gradedRunId" class="col-12">
          <div class="gp-sect">
            <div class="gp-sect-head"><q-icon name="fact_check" /><div><div class="gp-sect-title">Confirm the photo match</div>
              <div class="gp-sect-sub">Only confirmed photos count. Confirm the game this shirt was worn in, or photos one by one; or choose No Game Matches to grade it on its wear and provenance. The grade updates as you go.</div></div></div>
            <PhotoConfirm :run-id="data.gradedRunId" :washed="form.answers.washed" />
          </div>
        </div>

        <!-- Photo match (the Questionnaire step and the shirt page): which results are graded, the declared game, the pattern -->
        <div v-if="part === 'all'" class="col-12 col-md-6">
          <div class="gp-sect">
            <div class="gp-sect-head"><q-icon name="photo_camera" /><div><div class="gp-sect-title">Photo match</div>
              <div class="gp-sect-sub">One confirmed photo is a match; 3 or more give 10★ on an unwashed shirt. Photos of another shirt the player wore aren't counted.</div></div></div>
            <q-select outlined v-model="form.runId" :options="runOptions" emit-value map-options label="Results whose photos are graded"
                      :hint="data.runs.length ? '' : 'No completed search yet: the grade is set without a photo match.'" />
            <q-select outlined class="q-mt-sm" v-model="form.answers.declaredGame" :options="gameOptions" emit-value map-options clearable
                      label="Game the customer declared (optional)" />
            <div class="row q-col-gutter-sm q-mt-none">
              <q-select class="col-4" outlined v-model="form.answers.size" :options="sizeOptions(form.answers.size)" clearable label="Size on label" />
              <q-input class="col-8" outlined v-model="form.answers.competition" label="Competition (e.g. Premier League)" maxlength="100" />
            </div>
            <q-toggle class="q-mt-sm" v-model="form.patternVaries" label="The kit's pattern falls differently on every shirt">
              <q-tooltip max-width="280px">Pattern features only count as unique when it does (e.g. camouflage or sublimated designs).</q-tooltip>
            </q-toggle>
            <div v-if="data.games.length" class="q-mt-sm">
              <GameMeter v-for="g in data.games" :key="g.game" :game="g" />
            </div>
            <div v-else class="gp-empty"><q-icon name="image_search" />No games found in the graded results yet.</div>
          </div>
        </div>

        <!-- Pre-checks -->
        <div v-if="part === 'all'" class="col-12 col-md-6">
          <div class="gp-sect">
            <div class="gp-sect-head"><q-icon name="fact_check" /><div class="col"><div class="gp-sect-title">Pre-checks</div>
              <div class="gp-sect-sub">Any No goes to human review.</div></div>
              <div class="gp-tally">
                <span class="is-pass"><q-icon name="check" />{{ tally.Yes }}</span>
                <span class="is-fail"><q-icon name="close" />{{ tally.No }}</span>
                <span class="is-neutral"><q-icon name="help_outline" />{{ tally.CantTell }}</span>
              </div>
            </div>
            <div v-for="pc in PRE_CHECKS" :key="pc.value" class="gp-qrow" :class="rowClass(form.answers.preChecks[pc.value])">
              <q-icon :name="pc.icon" class="gp-qrow-icon" />
              <div class="col gp-qrow-text">{{ pc.label }}</div>
              <q-btn-toggle dense no-caps unelevated size="sm" v-model="form.answers.preChecks[pc.value]" :options="YNC" class="gp-ync" />
            </div>
          </div>
        </div>

        <!-- Condition -->
        <div v-if="part === 'all'" class="col-12 col-md-6">
          <div class="gp-sect">
            <div class="gp-sect-head"><q-icon name="checkroom" /><div><div class="gp-sect-title">Condition</div>
              <div class="gp-sect-sub">From the physical inspection, never from the AI.</div></div></div>
            <div class="gp-q">Has the shirt been washed?</div>
            <ChoiceTiles v-model="form.answers.washed" :cols="2" :options="WASHED" />
            <div class="gp-q">Wear seen</div>
            <ChoiceTiles v-model="form.answers.wear" :cols="3" :options="WEAR" />
            <div class="gp-qrow q-mt-md" :class="rowClass(form.answers.genuine)">
              <q-icon name="verified_user" class="gp-qrow-icon" />
              <div class="col gp-qrow-text">Genuine shirt with correct details</div>
              <q-btn-toggle dense no-caps unelevated size="sm" v-model="form.answers.genuine" :options="YNC" class="gp-ync" />
            </div>
            <div class="gp-qrow" :class="rowClass(form.answers.playerSpec)">
              <q-icon name="sports_soccer" class="gp-qrow-icon" />
              <div class="col gp-qrow-text">Confirmed player spec, correct for player and season</div>
              <q-btn-toggle dense no-caps unelevated size="sm" v-model="form.answers.playerSpec" :options="YNC" class="gp-ync" />
            </div>
            <TextList class="q-mt-md" v-model="form.answers.alterations" label="Alterations after the match"
                      hint="Replaced patch, reprinted name or number, repaired seam. Always disclosed; rules out 10★ and 10 (graded 9 at best)." />
            <TextList class="q-mt-sm" v-model="form.answers.inconsistencies" label="Other details that don't fit"
                      hint="Anything not covered by the pre-checks that doesn't fit the claimed season, game or player." />
          </div>
        </div>

        <!-- Provenance -->
        <div v-if="part === 'all'" class="col-12 col-md-6">
          <div class="gp-sect">
            <div class="gp-sect-head"><q-icon name="history_edu" /><div><div class="gp-sect-title">Provenance</div>
              <div class="gp-sect-sub">A customer's word is not provenance. Tick every document supplied.</div></div></div>
            <ChoiceTiles v-model="form.answers.provenanceDocuments" multiple compact :cols="1" :options="DOCUMENTS" />
            <q-toggle class="q-mt-sm" v-model="form.answers.provenanceLinksGame" label="The documents link the shirt to a specific game" />
            <q-input v-if="form.answers.provenanceLinksGame" outlined v-model="form.answers.provenanceGame" label="That game (Home v Away)" />
            <div class="gp-qrow q-mt-sm" :class="rowClass(form.answers.provenanceFitsEvidence)">
              <q-icon name="link" class="gp-qrow-icon" />
              <div class="col gp-qrow-text">The provenance fits the evidence</div>
              <q-btn-toggle dense no-caps unelevated size="sm" v-model="form.answers.provenanceFitsEvidence" :options="YNC" clearable class="gp-ync" />
            </div>
            <q-input outlined class="q-mt-sm" v-model="form.answers.provenanceNotes" type="textarea" autogrow label="Provenance notes" />
          </div>
        </div>

        <!-- Physical inspection -->
        <div v-if="part === 'all'" class="col-12">
          <div class="gp-sect">
            <div class="gp-sect-head"><q-icon name="search" /><div><div class="gp-sect-title">Physical inspection</div>
              <div class="gp-sect-sub">Each check becomes a row of the report's inspection table.</div></div></div>
            <InspectionList v-model="form.answers.inspection" :presets="INSPECTION_CHECKS" />
          </div>
        </div>

        <!-- Signature -->
        <div v-if="part === 'all'" class="col-12">
          <div class="gp-sect">
            <div class="gp-sect-head"><q-icon name="draw" /><div><div class="gp-sect-title">Signature</div>
              <div class="gp-sect-sub">Its own result, shown beside the grade. It never raises or lowers the grade.</div></div></div>
            <SignatureAnswers v-model="form.answers" />
          </div>
        </div>
      </q-card-section>

      <q-card-section v-if="data.updatedUtc" class="q-pt-none text-caption text-grey-6">
        Last saved {{ fmtDate(data.updatedUtc) }}<span v-if="data.updatedBy"> by {{ data.updatedBy }}</span>
      </q-card-section>
    </template>
  </q-card>
</template>

<script setup>
import { companyPath } from '../stores/companyAddress.js'
import { ref, computed, watch, onMounted, onBeforeUnmount } from 'vue'
import { onDataChanged } from '../stores/dataChanged.js'
import { useQuasar } from 'quasar'
import { api } from '../services/api.js'
import { alphabetical, fmtDate } from '../utils/lib.js'
import TextList from './TextList.vue'
import { gradingProgress } from '../utils/gradingProgress.js'
import ChoiceTiles from './ChoiceTiles.vue'
import GradeLadder from './GradeLadder.vue'
import GameAnalysis from './GameAnalysis.vue'
import { YNC, PRE_CHECKS, SERVICES, GRADED_BY, QUICK, WASHED, WEAR, DOCUMENTS, INSPECTION_CHECKS, SIGNATURE_INSPECTION_CHECKS, sizeOptions } from '../constants/gradingOptions.js'
import InspectionList from './InspectionList.vue'
import Questionnaire from './Questionnaire.vue'
import GameMeter from './GameMeter.vue'
import PhotoConfirm from './PhotoConfirm.vue'
import ManualGrade from './ManualGrade.vue'
import { REPORT_ENABLED } from '../constants/features.js'
import SignatureAnswers, { signatureLabelOf } from './SignatureAnswers.vue'

// part: 'all' (the shirt page), 'questions' (the setup's Questionnaire step) or 'grading' (its Grading step).
// detailsStatus and the details slot: the setup's Shirt Details, shown as the questionnaire's first section.
// shirtId: null while a new shirt is being filled in: nothing is loaded or saved until it's created (see saveTo).
const props = defineProps({ shirtId: { type: Number, default: null }, part: { type: String, default: 'all' }, detailsStatus: { type: Object, default: null },
  customerStatus: { type: Object, default: null }, documentCount: { type: Number, default: 0 } })
const $q = useQuasar()


const data = ref(null)
const form = ref(null)
const saving = ref(false)
const savedJson = ref('')

const result = computed(() => data.value.result)
const isQuick = computed(() => form.value?.answers.service === 'QuickOpinion')
const isSigOnly = computed(() => form.value?.answers.service === 'SignatureOnly')
const isManual = computed(() => !!form.value?.answers.manual && !isQuick.value && !isSigOnly.value)
const quickLabel = computed(() => ({ ConsistentWithPlayerSpec: 'Consistent with player spec', ConcernsFound: 'Concerns found' }[form.value?.answers.quickOpinion] || 'No opinion given yet'))
const quickIcon = computed(() => ({ ConsistentWithPlayerSpec: 'thumb_up', ConcernsFound: 'report_problem' }[form.value?.answers.quickOpinion] || 'bolt'))
const signatureLabel = computed(() => form.value ? signatureLabelOf(form.value.answers) : '')
const serviceChanged = computed(() => form.value && (data.value.answers.service || 'Full') !== form.value.answers.service)
const dirty = computed(() => form.value && JSON.stringify(form.value) !== savedJson.value)
// Tells the page (the setup stepper) how grading stands: unsaved changes, the grade, and what's still unanswered.
const emit = defineEmits(['status', 'questions', 'check-details', 'check-customer'])
const runOptions = computed(() => [
  { label: 'Latest completed results', value: null },
  ...data.value.runs.map((r) => ({ label: `Results #${r.id} · ${r.libraryName} · ${fmtDate(r.createdUtc)}`, value: r.id })),
])
const gameOptions = computed(() => alphabetical(data.value.games.map((g) => ({ label: g.game, value: g.game, date: g.eventDate || null }))))

// The hero's colour: green passed, red not passed, gold for a quick opinion or 10★, grey until graded.
const heroClass = computed(() => {
  if (isQuick.value) return form.value.answers.quickOpinion === 'ConcernsFound' ? 'is-fail' : form.value.answers.quickOpinion ? 'is-pass' : 'is-gold'
  if (result.value.grade === '10★') return 'is-star'
  if (isSigOnly.value && result.value.passed) return 'is-pass'
  return result.value.passed == null ? 'is-none' : result.value.passed ? 'is-pass' : 'is-fail'
})

// Progress through the questions the grade needs (live, before saving).
const progress = computed(() => gradingProgress(form.value?.answers))
const required = computed(() => progress.value.required)
const answered = computed(() => progress.value.answered)
const tally = computed(() => {
  const t = { Yes: 0, No: 0, CantTell: 0 }
  for (const p of PRE_CHECKS) { const v = form.value.answers.preChecks[p.value]; if (v) t[v]++ }
  return t
})
const rowClass = (v) => ({ Yes: 'is-yes', No: 'is-no', CantTell: 'is-unsure' }[v] || '')

watch([dirty, saving, () => data.value?.result, () => form.value && answered.value], () => {
  const r = data.value?.result
  emit('status', { loaded: !!r, dirty: !!dirty.value || saving.value, grade: r?.grade ?? null, gradeName: r?.gradeName ?? null, missing: r?.missing?.length ?? 0,
    passed: r?.passed ?? null, photoMatch: r?.photoMatch ?? '', summary: r?.summary ?? '',
    lastGrade: r?.lastGrade ?? null, lastGradeName: r?.lastGradeName ?? null, resultsPending: !!r?.resultsPending,
    answered: form.value ? answered.value : 0, required: form.value ? required.value : 0,
    // For the setup footer's grade panel.
    caps: r?.caps ?? [], steps: r?.steps ?? [], needsReview: !!r?.needsReview, reviewReasons: r?.reviewReasons ?? [],
    washed: form.value?.answers.washed ?? null, documented: !!form.value?.answers.provenanceDocuments.length,
    // Not known until the answers have loaded.
    manual: form.value ? isManual.value : undefined,
    quick: isQuick.value, sigOnly: isSigOnly.value, signature: signatureLabel.value })
}, { immediate: true, deep: true })

function fill(d) {
  data.value = d
  const a = d.answers
  form.value = {
    runId: d.runId,
    patternVaries: d.patternVaries,
    answers: {
      preChecks: { ...(a.preChecks || {}) },
      noPhotoMatch: !!a.noPhotoMatch,
      manual: !!a.manual,
      manualGrade: a.manualGrade ?? null,
      manualFailed: !!a.manualFailed,
      manualReason: a.manualReason ?? '',
      manualEvidence: (a.manualEvidence || []).map((e) => ({ fileId: e.fileId ?? null, url: e.url ?? null, caption: e.caption ?? '' })),
      washed: a.washed ?? null,
      provenanceDocuments: [...(a.provenanceDocuments || [])],
      noProvenanceDocuments: !!a.noProvenanceDocuments,
      provenanceLinksGame: !!a.provenanceLinksGame,
      provenanceGame: a.provenanceGame ?? '',
      provenanceFitsEvidence: a.provenanceFitsEvidence ?? null,
      provenanceNotes: a.provenanceNotes ?? '',
      alterations: [...(a.alterations || [])],
      wear: a.wear ?? null,
      playerSpec: a.playerSpec ?? null,
      genuine: a.genuine ?? null,
      inconsistencies: [...(a.inconsistencies || [])],
      // Answers saved before the question existed: a declared game means the game is known.
      gameKnown: a.gameKnown ?? (a.declaredGame ? true : null),
      declaredGame: a.declaredGame ?? null,
      declaredGameDate: a.declaredGameDate ?? null,
      // Null until answered: signed or not is a required question with no default.
      signed: a.signed ?? null,
      service: a.service || 'Full',
      signatureAddOn: !!a.signatureAddOn,
      signatureResult: a.signatureResult ?? null,
      signatureAuthenticator: a.signatureAuthenticator ?? '',
      quickOpinion: a.quickOpinion ?? null,
      quickOpinionConcerns: [...(a.quickOpinionConcerns || [])],
      size: a.size ?? '',
      competition: a.competition ?? '',
      inspection: (a.inspection || []).map((r) => ({ check: r.check ?? '', result: r.result ?? 'Correct', found: r.found ?? '', ok: r.ok !== false })),
    },
  }
  savedJson.value = JSON.stringify(form.value)
}

async function load() {
  fill(props.shirtId ? await api.get(`/api/shirts/${props.shirtId}/grading`)
    : { runId: null, patternVaries: false, answers: {}, result: null, runs: [], games: [] })
}
// A new shirt has just been created: its first answers are saved to it.
const saveTo = (id) => api.put(`/api/shirts/${id}/grading`, form.value)

// Autosave: a short pause after each change saves the answers, and the response carries the recalculated grade.
// The form isn't replaced by the response, so anything typed while a save is in flight is kept and saved next.
const saveError = ref(false)
let saveTimer = null
let inFlight = null
async function save() {
  clearTimeout(saveTimer)
  if (!props.shirtId) return
  if (inFlight) await inFlight.catch(() => {})
  if (!form.value || !dirty.value) return
  const sent = JSON.stringify(form.value)
  saving.value = true
  inFlight = api.put(`/api/shirts/${props.shirtId}/grading`, JSON.parse(sent))
  try {
    data.value = await inFlight
    savedJson.value = sent
    saveError.value = false
  } catch {
    saveError.value = true
    saveTimer = setTimeout(save, 4000)
  } finally {
    inFlight = null
    saving.value = false
  }
  if (dirty.value) queueSave()
}
function queueSave() { clearTimeout(saveTimer); saveTimer = setTimeout(save, 600) }
watch(form, () => { if (dirty.value) queueSave() }, { deep: true })
// Leaving the page or the step: save whatever is waiting straight away.
onBeforeUnmount(() => { if (dirty.value) save() })

onMounted(load)
// The search being watched has finished: save anything waiting, then read its photo match and the new grade.
async function analysisFinished() {
  if (dirty.value) await save()
  if (!dirty.value) await load()
}
// Results changed elsewhere (a photo confirmed, a feature answered, another tab): reload the grade, but never over
// answers being typed or saved here. The panel's own saves already bring back the new grade.
const stopSync = onDataChanged(({ url, remote }) => {
  if (!props.shirtId || dirty.value || saving.value || inFlight) return
  // Photos added for the report are about to go into the answers here: reloading would take them out again.
  if (!remote && [`/api/shirts/${props.shirtId}/grading`, `/api/shirts/${props.shirtId}/documents/report-photos`].includes(url)) return
  load()
})
onBeforeUnmount(() => stopSync())
watch(() => props.shirtId, load)
// validate: highlights the unanswered required questions (the Questionnaire step), or a missing grade and reason when
// grading by hand (the Grading step), and returns whether all are answered.
const manualGrade = ref(null)
const questionnaire = ref(null)
const validate = () => (questionnaire.value ?? manualGrade.value)?.validate() ?? true
const validateShirt = () => questionnaire.value?.validateShirt() ?? true
defineExpose({ reload: load, save, saveTo, dirty, validate, validateShirt })
</script>

<style scoped>
/* ---- the result hero ---- */
.gp-hero { --tone: #8A948E; position: relative; border-radius: 16px; padding: 18px 20px; overflow: hidden;
  background: linear-gradient(135deg, color-mix(in srgb, var(--tone) 10%, #fff) 0%, #fff 60%);
  border: 1px solid color-mix(in srgb, var(--tone) 25%, transparent); }
.gp-hero.is-pass, .gp-medal.is-pass { --tone: #0B7A46; }
.gp-hero.is-fail, .gp-medal.is-fail { --tone: #B3261E; }
.gp-hero.is-gold, .gp-medal.is-gold, .gp-hero.is-star, .gp-medal.is-star { --tone: var(--wp-gold); }
/* White is too faint on gold, so gold medals carry dark lettering. */
.gp-medal.is-gold .gp-medal-ring, .gp-medal.is-star .gp-medal-ring { color: #2E2205; }
.gp-medal.is-gold .gp-medal-cap, .gp-medal.is-star .gp-medal-cap { color: var(--wp-gold-text); }
.gp-hero-row { display: flex; align-items: center; gap: 20px; }

.gp-medal { --tone: #8A948E; flex: none; display: flex; flex-direction: column; align-items: center; gap: 4px; }
.gp-medal-ring { width: 104px; height: 104px; border-radius: 50%; display: flex; align-items: center; justify-content: center; color: #fff;
  background: radial-gradient(circle at 30% 25%, color-mix(in srgb, var(--tone) 70%, #fff) 0%, var(--tone) 55%, color-mix(in srgb, var(--tone) 75%, #000) 100%);
  box-shadow: 0 0 0 5px #fff, 0 0 0 7px color-mix(in srgb, var(--tone) 40%, transparent), 0 10px 24px color-mix(in srgb, var(--tone) 35%, transparent); }
.gp-medal.is-none .gp-medal-ring { background: #EEF0EC; color: #8A948E; box-shadow: 0 0 0 5px #fff, 0 0 0 7px rgba(0,0,0,.06); }
.gp-medal.is-star .gp-medal-ring { background: conic-gradient(from 210deg, #F5D77A, var(--wp-gold), #C08F26, #E8C25A, #F5D77A); }
.gp-medal-grade { font-family: var(--wp-display, 'Barlow Condensed'), sans-serif; font-weight: 800; font-size: 50px; line-height: 1; letter-spacing: -.01em; }
.gp-medal-cap { font-size: 10px; font-weight: 700; text-transform: uppercase; letter-spacing: .14em; color: var(--tone); }
.gp-hero-title { font-family: var(--wp-display, 'Barlow Condensed'), sans-serif; font-size: 28px; font-weight: 700; line-height: 1.1; }
.gp-hero-sentence { margin-top: 6px; font-size: 15px; line-height: 1.45; color: var(--wp-text, #121614); }
.gp-hero-sentence.is-stale { font-style: italic; color: var(--wp-muted, #5E6B64); }

.gp-chips { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 12px; }
.gp-chip { --c: #5E6B64; display: inline-flex; align-items: center; gap: 5px; padding: 4px 10px; border-radius: 999px; font-size: 12px; font-weight: 600;
  color: #fff; background: var(--c); }
.gp-chip .q-icon { font-size: 15px; }
.gp-chip.is-pass { --c: #0B7A46; } .gp-chip.is-fail { --c: #B3261E; } .gp-chip.is-warn { --c: var(--wp-warn-strong); } .gp-chip.is-gold { --c: var(--wp-chip-gold); }

.gp-progress-text { display: flex; justify-content: space-between; font-size: 12px; color: var(--wp-muted, #5E6B64); margin-bottom: 5px; }
.gp-unsaved { color: var(--wp-warn-strong); font-weight: 600; }
.gp-progress-bar { height: 6px; border-radius: 999px; background: rgba(0,0,0,.07); overflow: hidden; }
.gp-progress-bar > div { height: 100%; border-radius: 999px; background: linear-gradient(90deg, color-mix(in srgb, var(--tone) 70%, #fff), var(--tone));
  transition: width .35s var(--wp-ease); }

.gp-callout { display: flex; gap: 8px; align-items: flex-start; margin-top: 10px; padding: 8px 12px; border-radius: 10px; font-size: 13px; }
.gp-callout.is-warn { background: var(--wp-warn-bg); color: var(--wp-warn-text); border: 1px solid var(--wp-warn-line); }
.gp-callout .q-icon { font-size: 18px; margin-top: 1px; }
.gp-missing { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; margin-top: 10px; }
.gp-missing-label { font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: .06em; color: var(--wp-muted, #5E6B64); margin-right: 2px; }
.gp-missing-item { font-size: 12px; padding: 2px 8px; border-radius: 6px; border: 1px dashed rgba(0,0,0,.2); color: var(--wp-muted, #5E6B64); }
.gp-how { font-size: 13px; }
.gp-steps { padding: 4px 4px 8px 12px; }
.gp-step { display: flex; gap: 6px; align-items: flex-start; font-size: 13px; padding: 2px 0; }
.gp-step .q-icon { font-size: 17px; color: var(--tone); margin-top: 1px; }
.gp-step.is-cap { color: var(--wp-muted, #5E6B64); }
.gp-step.is-cap .q-icon { color: #8A948E; font-size: 15px; }

/* ---- photo match or by hand ---- */
.gp-by { margin-top: 12px; }
.gp-by-label { display: block; margin-bottom: 6px; font-size: 12px; font-weight: 600; color: var(--wp-muted, #5E6B64); }
.gp-by-note { margin-top: 8px; font-size: 13px; color: var(--wp-muted, #5E6B64); }

/* ---- the question sections ---- */
.gp-sect { height: 100%; border: 1px solid var(--wp-line, rgba(0,0,0,.08)); border-radius: 14px; padding: 14px 16px 16px; background: var(--wp-surface, #fff); }
.gp-sect-head { display: flex; align-items: center; gap: 10px; margin-bottom: 12px; }
.gp-sect-head > .q-icon { font-size: 20px; width: 36px; height: 36px; border-radius: 10px; flex: none;
  background: color-mix(in srgb, var(--q-primary) 12%, #fff); color: var(--q-primary); }
.gp-sect-title { font-weight: 700; font-size: 15px; line-height: 1.2; }
.gp-sect-sub { font-size: 12px; color: var(--wp-muted, #5E6B64); line-height: 1.3; }
.gp-q { font-size: 13px; font-weight: 600; margin: 12px 0 6px; }
.gp-q:first-of-type { margin-top: 0; }
.gp-empty { display: flex; align-items: center; gap: 8px; margin-top: 10px; padding: 12px; border-radius: 10px; border: 1px dashed rgba(0,0,0,.16);
  font-size: 13px; color: var(--wp-muted, #5E6B64); }

.gp-tally { display: flex; gap: 6px; }
.gp-tally span { display: inline-flex; align-items: center; gap: 2px; font-weight: 700; font-size: 13px; padding: 2px 8px; border-radius: 999px; }
.gp-tally .is-pass { color: #0B7A46; background: rgba(11, 122, 70,.10); }
.gp-tally .is-fail { color: #B3261E; background: rgba(179,38,30,.10); }
.gp-tally .is-neutral { color: #5E6B64; background: rgba(0,0,0,.06); }

.gp-qrow { display: flex; align-items: center; gap: 10px; padding: 6px 8px; margin: 0 -8px; border-radius: 10px; border-left: 3px solid transparent;
  transition: background .15s; }
.gp-qrow + .gp-qrow { margin-top: 2px; }
.gp-qrow-icon { font-size: 18px; color: #8A948E; }
.gp-qrow-text { font-size: 13px; line-height: 1.3; }
.gp-qrow.is-yes { background: rgba(11, 122, 70,.05); border-left-color: #0B7A46; }
.gp-qrow.is-yes .gp-qrow-icon { color: #0B7A46; }
.gp-qrow.is-no { background: rgba(179,38,30,.06); border-left-color: #B3261E; }
.gp-qrow.is-no .gp-qrow-icon { color: #B3261E; }
.gp-qrow.is-unsure { background: rgba(0,0,0,.03); border-left-color: #8A948E; }
.gp-ync { border-radius: 8px; overflow: hidden; border: 1px solid var(--wp-line, rgba(0,0,0,.08)); flex: none; }

@media (max-width: 599px) {
  .gp-hero-row { flex-direction: column; text-align: center; }
  .gp-chips { justify-content: center; }
  .gp-qrow { flex-wrap: wrap; }
}
.gp-head { flex-wrap: nowrap; }
@media (max-width: 599px) { .gp-head { flex-wrap: wrap; } }
.gp-autosave { flex: none; display: flex; align-items: center; gap: 6px; font-size: 13px; color: var(--wp-muted, #5E6B64); font-weight: 500; }
</style>
