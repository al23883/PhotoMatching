<template>
  <div class="page wp-ob-page">
    <Breadcrumbs :items="[{ label: 'Shirts', to: '/' }, ...(shirt ? [{ label: shirt.title || `Shirt #${shirt.id}`, to: `/shirts/${shirt.id}` }] : []), { label: shirt ? 'Setup' : 'New Shirt' }]" />
    <PageHeader back="/" eyebrow="New Shirt" icon="add_circle" :title="shirt?.title || 'New Shirt'"
      :tab-title="`${current.label} · ${shirt?.title || 'New Shirt'}`"
      :subtitle="current.blurb">
      <template v-if="shirt">
        <q-btn flat color="negative" icon="delete" label="Delete" @click="removeShirt" />
        <q-btn v-if="canManageCompany()" outline color="primary" icon="smart_toy" label="AI Log" @click="aiLog = { shirtId: shirt.id }">
          <q-tooltip max-width="260px">Every request sent to the AI for this shirt (its fingerprint and all its results) and what came back.</q-tooltip>
        </q-btn>
      </template>
    </PageHeader>

    <!-- Stays pinned under the app header while you scroll; each step's line updates as information comes in -->
    <div class="wp-ob-sticky">
      <OnboardingStepper :steps="stepsForBar" :model-value="step" @update:model-value="go" />
    </div>

    <PageSkeleton v-if="id && !shirt" bare />
    <template v-else>
      <!-- Step 1: the questionnaire, with the shirt's details as its first section. A new shirt shows only its
           details until it is created (the answers belong to a saved shirt). -->
      <template v-if="step === 'details'">
        <GradingPanel v-if="GRADING_ENABLED && shirt" key="questions" ref="stepRef" part="questions" :shirt-id="Number(shirt.id)"
                      :details-status="detailsLine" @status="(v) => (live.grading = v)">
          <template #details><ShirtDetailsStep ref="detailsRef" bare :shirt="shirt" @status="(v) => (live.details = v)" /></template>
        </GradingPanel>
        <ShirtDetailsStep v-else ref="detailsRef" :shirt="shirt" @status="(v) => (live.details = v)" />
      </template>
      <ShirtPhotosStep v-else-if="step === 'photos'" ref="stepRef" :shirt="shirt" @changed="loadShirt" @status="(v) => (live.photos = v)" />
      <GradingPanel v-else-if="step === 'grading'" key="grading" ref="stepRef" part="grading" :shirt-id="Number(shirt.id)" @status="(v) => (live.grading = v)" @questions="go('details')" />
      <ImageSelectionStep v-else-if="step === 'images'" ref="stepRef" :shirt="shirt" :latest-run="latestRun" @status="(v) => (live.images = v)" />
      <!-- No game matches: go on without a photo match, graded on wear and provenance (8, 7, 6 and below). -->
      <div v-if="step === 'result' && candidateLoaded && candidate && !matchedGames.length" class="wp-nomatch no-print"
           :class="{ 'is-on': noPhotoMatch }">
        <q-icon :name="noPhotoMatch ? 'task_alt' : 'help_outline'" size="22px" />
        <div class="wp-nomatch-text">
          <template v-if="noPhotoMatch"><b>Continuing without a photo match.</b> The shirt is graded on its wear and provenance (8 and below). Confirm a game below if one does match.</template>
          <template v-else><b>None of these games match?</b> Confirm the game the shirt was worn in, or continue without a photo match: it can still be graded 8, 7, 6 or below on its wear and provenance.</template>
        </div>
        <q-btn v-if="noPhotoMatch" flat no-caps color="primary" icon="undo" label="Undo" :loading="savingNoMatch" @click="setNoPhotoMatch(false)" />
        <q-btn v-else unelevated no-caps color="primary" icon="block" label="No Game Matches, Continue" :loading="savingNoMatch" @click="setNoPhotoMatch(true)" />
      </div>
      <RunPage v-if="step === 'result'" :key="`run-${latestRun.id}`" :id="String(latestRun.id)" embedded @restarted="loadRuns" />
      <ShirtDocumentsStep v-else-if="step === 'documents'" :shirt-id="Number(shirt.id)" :shirt="shirt" @changed="(r) => (report = { issued: !!r.issued, reference: r.reference, blockers: r.blockers })" />
      <template v-else-if="step === 'report'">
        <ReportBuilderPage :key="`builder-${latestRun.id}`" :id="String(latestRun.id)" embedded />
      </template>
    </template>

    <!-- Fixed to the bottom of the screen: a small version of the grade panel (live while answering and confirming),
         then back / next. The next button does the step's work (create, upload, save, start) before moving on. -->
    <div class="wp-ob-footer">
      <div v-if="showGrade && !footerMin" class="wp-gf" :class="gradeTone">
        <q-btn flat round dense size="sm" icon="close" class="wp-gf-close" aria-label="Hide the grade panel" @click="footerMin = true">
          <q-tooltip>Hide the grade panel</q-tooltip>
        </q-btn>
        <div class="wp-gf-medal"><q-spinner v-if="gradeNow.dirty" size="18px" /><template v-else>{{ gradeNow.quick ? '–' : shownGrade ?? '–' }}</template></div>
        <div class="wp-gf-main">
          <div class="wp-gf-name">
            {{ gradeNow.quick ? 'Quick opinion' : gradeNow.gradeName || (gradeNow.lastGradeName ? `${gradeNow.lastGradeName} (last grade)` : 'Not graded yet') }}
            <span v-if="gradeNow.summary" class="wp-gf-sentence">{{ gradeNow.summary }}</span>
          </div>
          <div class="wp-gf-chips">
            <!-- The candidate match from the results (fades to the new game when it changes); opens the results. -->
            <Transition name="wp-swap" mode="out-in">
              <button v-if="candidate" :key="candidate.game || 'none'" type="button" class="wp-gf-chip wp-gf-cand" :class="candidate.game ? 'is-gold' : ''"
                      @click="go('result')">
                <q-icon :name="candidate.game ? 'emoji_events' : 'help_outline'" />
                <template v-if="candidate.game">Candidate: <b>{{ candidate.game }}</b><span class="wp-gf-cand-n">{{ candidate.matched }} of {{ candidate.checked }} features match</span></template>
                <template v-else>No candidate match yet</template>
                <q-tooltip>The closest game in the results, by the details of your shirt that match. Click to open the results.</q-tooltip>
              </button>
            </Transition>
            <span v-if="gradeNow.passed != null" class="wp-gf-chip" :class="gradeNow.passed ? 'is-pass' : 'is-fail'">
              <q-icon :name="gradeNow.passed ? 'check_circle' : 'cancel'" />{{ gradeNow.passed ? 'Passed' : 'Not passed' }}</span>
            <span v-if="gradeNow.photoMatch && !gradeNow.quick" class="wp-gf-chip" :class="gradeNow.photoMatch.startsWith('Yes') ? 'is-pass' : ''">
              <q-icon name="photo_camera" />Photo match: {{ gradeNow.photoMatch }}</span>
            <span v-if="gradeNow.washed != null" class="wp-gf-chip"><q-icon :name="gradeNow.washed ? 'local_laundry_service' : 'water_drop'" />{{ gradeNow.washed ? 'Washed' : 'Unwashed' }}</span>
            <span class="wp-gf-chip" :class="gradeNow.documented ? 'is-pass' : ''"><q-icon name="history_edu" />{{ gradeNow.documented ? 'Documented' : 'No documents' }}</span>
            <span v-if="gradeNow.signature" class="wp-gf-chip is-gold"><q-icon name="draw" />Signature: {{ gradeNow.signature }}</span>
            <span v-if="gradeNow.needsReview" class="wp-gf-chip is-warn"><q-icon name="flag" />Human review
              <q-tooltip max-width="320px">{{ gradeNow.reviewReasons.join(' ') }}</q-tooltip></span>
            <span v-if="gradeNow.missing" class="wp-gf-chip is-warn"><q-icon name="error_outline" />{{ plural(gradeNow.missing, 'question') }} to answer</span>
            <span v-if="latestRun && !runFinished" class="wp-gf-chip"><q-icon name="hourglass_top" />Updates when the analysis finishes</span>
          </div>
        </div>
        <GradeLadder v-if="!gradeNow.quick" compact class="wp-gf-ladder" :grade="gradeNow.grade" :caps="gradeNow.caps" :steps="gradeNow.steps" explain />
      </div>
      <div class="wp-ob-nav">
        <q-btn v-if="index > 0" flat no-caps icon="arrow_back" :label="`Back: ${steps[index - 1].label}`" :disable="busy" @click="go(steps[index - 1].key)" />
        <!-- The grade panel is closed with its cross; closed, the grade shows on this button, which opens it again -->
        <q-btn v-if="showGrade && footerMin" flat dense no-caps class="wp-gf-toggle" :class="gradeTone" icon="open_in_full"
               :label="`Grade ${gradeNow.quick ? '–' : shownGrade ?? '–'}`" @click="footerMin = false">
          <q-tooltip>Show the grade panel</q-tooltip>
        </q-btn>
        <q-space />
        <span v-if="nextHint" class="text-caption text-grey-6 q-mr-sm gt-xs">{{ nextHint }}</span>
        <q-btn color="primary" unelevated no-caps :icon-right="index === steps.length - 1 ? 'check' : 'arrow_forward'"
          :label="nextLabel" :loading="busy" :disable="!canNext" @click="next" />
      </div>
    </div>
    <AiLogDialog v-if="shirt" :filter="aiLog" :title="shirt.title || `Shirt #${shirt.id}`" @close="aiLog = null" />

    <!-- On the way into Grading: the games confirmed as matches, from the grading itself. -->
    <q-dialog v-model="matchesOpen" persistent>
      <q-card class="wp-md">
        <q-card-section class="wp-md-head">
          <div class="wp-md-title">Confirmed Matches</div>
          <q-space />
          <q-btn flat round dense icon="close" aria-label="Close" v-close-popup />
        </q-card-section>
        <q-card-section class="q-pt-none">
          <div v-if="!matchedGames.length" class="wp-md-none"><q-icon name="info" size="18px" />No game confirmed: the shirt is graded without a photo match, on its wear and provenance (8 and below).</div>
          <template v-else>
            <div class="wp-md-count"><b>{{ matchedGames.length }}</b> {{ matchedGames.length === 1 ? 'game' : 'games' }} confirmed as a match</div>
            <div v-for="m in matchedGames" :key="m.game" class="wp-md-game">
              <q-icon name="stadium" size="20px" color="primary" />
              <span class="wp-md-name">{{ m.game }}</span>
              <span v-if="m.photos != null" class="wp-md-photos">{{ m.photos }} match photo{{ m.photos === 1 ? '' : 's' }}</span>
              
            </div>
          </template>
        </q-card-section>
        <q-card-actions align="right" class="q-px-md q-pb-md">
          <q-btn flat no-caps color="primary" icon="fact_check" label="Review The Matches" v-close-popup @click="reviewMatches" />
          <q-btn unelevated no-caps color="primary" icon="grading" label="Go To Grading" v-close-popup @click="router.push(`/shirts/${shirt.id}/setup/grading`)" />
        </q-card-actions>
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
import { ref, reactive, computed, watch, onMounted, onBeforeUnmount } from 'vue'
import { useRouter } from 'vue-router'
import { useQuasar } from 'quasar'
import { api, dialogButtons } from '../lib.js'
import { gradingProgress } from '../gradingProgress.js'
import { onDataChanged } from '../dataChanged.js'
import { candidateOf, noteCandidate } from '../candidate.js'
import { rankGames } from '../closestMatch.js'
import { tallyOf } from '../findingAnswer.js'
import OnboardingStepper from '../components/OnboardingStepper.vue'
import ShirtDetailsStep from '../components/onboarding/ShirtDetailsStep.vue'
import ShirtPhotosStep from '../components/onboarding/ShirtPhotosStep.vue'
import ImageSelectionStep from '../components/onboarding/ImageSelectionStep.vue'
import GradingPanel from '../components/GradingPanel.vue'
import GradeLadder from '../components/GradeLadder.vue'
import { signatureLabelOf } from '../components/SignatureAnswers.vue'
import { GRADING_ENABLED, REPORT_ENABLED, DOCUMENTS_ENABLED } from '../features.js'
import ShirtDocumentsStep from '../components/onboarding/ShirtDocumentsStep.vue'
import RunPage from './RunPage.vue'
import ReportBuilderPage from './ReportBuilderPage.vue'
import AiLogDialog from '../components/AiLogDialog.vue'
import { canManageCompany } from '../auth.js'

// id: absent on /shirts/new; step: which tab of the setup is open.
const props = defineProps({ id: String, step: String })
const router = useRouter()
const $q = useQuasar()

const shirt = ref(null)
const runs = ref([])
const stepRef = ref(null)
const detailsRef = ref(null) // the details form on step 1
const busy = ref(false)

const latestRun = computed(() => runs.value.reduce((a, r) => (!a || r.id > a.id ? r : a), null))
const runFinished = computed(() => ['Completed', 'Failed'].includes(latestRun.value?.status))
const hasPhotos = computed(() => (shirt.value?.images?.length ?? 0) > 0)

// Steps switched off in features.js are left out: without grading the setup ends at Result, without the report at Grading.
// The questionnaire isn't a step of its own: it's the second tab of step 1, beside the shirt's details.
const HIDDEN_STEPS = [...(GRADING_ENABLED ? [] : ['grading', 'documents']), ...(REPORT_ENABLED ? [] : ['report']), ...(DOCUMENTS_ENABLED ? [] : ['documents'])]
const ORDER = ['details', 'photos', 'images', 'result', 'grading', 'documents', 'report'].filter((k) => !HIDDEN_STEPS.includes(k))
const step = computed(() => (ORDER.includes(props.step) ? props.step : 'details'))
const index = computed(() => ORDER.indexOf(step.value))

// Live status from the step that's open (what's typed or chosen but not saved yet). The other steps use saved data.
const live = reactive({ details: null, photos: null, grading: null, images: null })
watch(() => step.value, (s, old) => {
  // Leaving a step: forget its unsaved state, and refresh what was saved.
  if (old === 'details') live.details = null
  if (old === 'photos') live.photos = null
  if (old === 'images') live.images = null
  if (old === 'grading' || old === 'details') { if (live.grading?.loaded) grading.value = { ...live.grading, dirty: false }; live.grading = null; setTimeout(loadGrading, 1500) }
  if (s === 'report' || old === 'report' || s === 'documents' || old === 'documents') loadReport()
  if (s === 'result' || s === 'images') loadGrading()
})

// The side drawer's grade: live from the Grading step while it's open, otherwise the saved one.
// A panel still loading (nothing to show yet) never blanks the drawer: the last saved grade stays until a new one comes.
const gradeNow = computed(() => (live.grading?.loaded ? live.grading : grading.value ?? live.grading))
// The grade to show: the current one, or while it can't be given for now (new results to review) the latest one.
const shownGrade = computed(() => gradeNow.value?.grade ?? gradeNow.value?.lastGrade ?? null)
const gradeTone = computed(() => (gradeNow.value?.passed === true ? 'is-pass' : gradeNow.value?.passed === false ? 'is-fail' : ''))
// The grade shows in the footer on the questionnaire and from Library Images on (what feeds it), once grading has loaded.
// The footer's grade panel can be minimised; the choice is remembered on this device.
const footerMin = ref(localStorage.getItem('wp-footer-min') === '1')
watch(footerMin, (v) => localStorage.setItem('wp-footer-min', v ? '1' : '0'))
const showGrade = computed(() => GRADING_ENABLED && !!shirt.value && (index.value >= 2 || step.value === 'details') && !!gradeNow.value?.loaded)

// The details the grading pre-checks need.
const REQUIRED = [['club', 'club or country'], ['season', 'season'], ['kitType', 'kit'], ['playerName', 'player']]
const savedMissing = computed(() => REQUIRED.filter(([k]) => !String(shirt.value?.[k] ?? '').trim()).map(([, l]) => l))
const plural = (n, one, many = one + 's') => `${n} ${n === 1 ? one : many}`

// The Shirt Details line in the questionnaire's section list.
const detailsLine = computed(() => {
  const d = live.details
  const missing = d ? d.missing : savedMissing.value
  return missing.length ? { done: false, status: `Missing: ${missing.join(', ')}` }
    : d?.dirty ? { done: true, status: 'Saving…' } : { done: true, status: 'Complete' }
})
// Beside the questionnaire (which saves as you go), the details save themselves too, a moment after each change.
let detailsTimer = null
watch(() => live.details, (d) => {
  clearTimeout(detailsTimer)
  if (!shirt.value || step.value !== 'details' || !d?.dirty || d.missing.length) return
  detailsTimer = setTimeout(async () => {
    try { await detailsRef.value?.submit() } catch (e) { $q.notify({ type: 'negative', message: `Couldn't save the shirt details: ${e.message}` }) }
  }, 1200)
})
onBeforeUnmount(() => clearTimeout(detailsTimer))

// Each step: done (tick), attention (something needed), busy (working), with a one-line status under its name.
const steps = computed(() => {
  const ran = !!latestRun.value
  const run = latestRun.value
  const g = gradeNow.value
  const d = live.details
  const missing = d ? d.missing : savedMissing.value
  const photos = shirt.value?.images?.length ?? 0
  const pending = live.photos?.pending ?? 0
  const chosen = live.images?.chosen ?? 0

  const details = !shirt.value
    ? { done: false, attention: true, hint: missing.length ? `${REQUIRED.length - missing.length} of ${REQUIRED.length} required · not saved` : 'Ready to create' }
    : missing.length ? { done: false, attention: true, hint: `Missing: ${missing.join(', ')}` }
    : d?.dirty ? { done: true, attention: true, hint: 'Unsaved changes' }
    : { done: true, hint: 'Complete' }

  const photoStep = pending ? { done: photos > 0, attention: true, hint: `${plural(pending, 'photo')} to upload` }
    : photos ? { done: true, hint: plural(photos, 'photo') }
    : { done: false, attention: !!shirt.value, hint: shirt.value ? 'Add at least one photo' : '' }

  const questionStep = !g?.loaded ? { done: false, hint: shirt.value ? 'Not started' : '' }
    : g.dirty ? { done: g.answered === g.required, busy: true, hint: 'Saving…' }
    : g.answered >= g.required ? { done: true, hint: 'All answered' }
    : { done: false, attention: true, hint: `${g.answered} of ${g.required} answered` }

  // Grading works from the Result step's photo match, so it can't be done while that run is still going or failed.
  const gradeStep = run && run.status !== 'Completed' && run.status !== 'Failed'
  // Its line says where grading stands, never the grade itself (that's in the grade panel).
      ? { done: false, busy: true, hint: 'Waiting for results' }
    : run?.status === 'Failed' ? { done: false, attention: true, hint: 'Results failed' }
    : !g?.loaded ? { done: false, hint: shirt.value ? 'Not started' : '' }
    : g.dirty ? { done: !!g.grade, busy: true, hint: 'Saving…' }
    : g.missing ? { done: false, attention: true, hint: `${plural(g.missing, 'question')} to answer` }
    : g.grade ? { done: true, hint: 'Graded' }
    : { done: false, attention: true, hint: 'Needs review' }

  const imageStep = chosen && step.value === 'images' ? { done: ran, hint: `${plural(chosen, 'photo')} chosen` }
    : ran ? { done: true, hint: `Results #${run.id}` }
    : { done: false, attention: hasPhotos.value, hint: hasPhotos.value ? 'Choose match photos' : '' }

  const resultStep = !run ? { done: false, hint: '' }
    : run.status === 'Completed' ? { done: true, hint: run.matches ? `${plural(run.matches, 'matching photo')}` : 'No matches found', attention: !run.matches }
    : run.status === 'Failed' ? { done: false, attention: true, hint: 'Analysis failed' }
    : { done: false, busy: true, hint: run.status === 'Queued' ? 'Queued…' : 'Analysing…' }

  const reportStep = report.value?.issued ? { done: true, hint: `Issued ${report.value.reference}` }
    : run?.status === 'Completed' ? { done: false, attention: !!report.value?.blockers?.length, hint: report.value?.blockers?.length ? 'Grading needed first' : 'Draft' }
    : { done: false, hint: '' }

  // Step 1 covers both tabs: it needs attention until the details are complete, then shows the questionnaire's progress.
  const first = !GRADING_ENABLED || details.attention || !shirt.value ? details
    : { ...questionStep, done: details.done && questionStep.done, attention: !!questionStep.attention || !!details.attention,
        hint: d?.dirty ? 'Unsaved changes' : questionStep.hint }

  return [
    { key: 'details', label: 'Shirt Details', locked: false, ...first,
      blurb: GRADING_ENABLED && shirt.value
        ? 'Tell us about the shirt, then answer the inspection questions: condition, authenticity, provenance and signature.'
        : 'Tell us about the shirt: club, season, kit, player and number.' },
    { key: 'photos', label: 'Shirt Photos', locked: !shirt.value, lockedHint: 'Save the shirt details first', ...photoStep,
      blurb: 'Upload reference photos of the shirt from every side.' },
    { key: 'images', label: 'Library Images', locked: !hasPhotos.value, lockedHint: 'Add photos of the shirt first', ...imageStep,
      blurb: 'Pick the match photos to search for the games this shirt was worn in.' },
    { key: 'result', label: 'Results', locked: !ran, lockedHint: 'Start an analysis first', ...resultStep,
      blurb: 'Where the shirt was worn, and the evidence behind it.' },
    { key: 'grading', label: 'Grading', locked: !ran || noConfirmedGame.value, lockedHint: !ran ? 'Start an analysis first' : 'Confirm a game on the Results page first', ...gradeStep,
      blurb: 'Check the photo match from the results and the grade it gives with your answers.' },
    { key: 'documents', label: 'Documents', locked: run?.status !== 'Completed', lockedHint: 'Available once the analysis is complete', ...reportStep,
      blurb: 'Sign off and issue the authentication report, then download it and the certificate of authenticity.' },
    { key: 'report', label: 'Report', locked: run?.status !== 'Completed', lockedHint: 'Available once the analysis is complete', ...reportStep,
      blurb: 'Check the grade and the final report, sign it and generate the documents.' },
  ].filter((s) => ORDER.includes(s.key))
})
// Steps before the current one are always open, so you can step back to any of them.
const stepsForBar = computed(() => steps.value.map((s, i) => (i < index.value ? { ...s, locked: false } : s)))
const current = computed(() => steps.value[index.value])

// The next button's wording and whether it can be pressed, per step.
const nextLabel = computed(() => ({
  details: shirt.value ? 'Save & Continue' : 'Create Shirt & Continue',
  photos: stepRef.value?.hasPending ? 'Upload & Continue' : 'Continue',
  images: live.images?.chosen || !latestRun.value ? 'Start Analysis' : 'Continue',
  result: GRADING_ENABLED ? 'Continue To Grading' : 'Finish',
  grading: DOCUMENTS_ENABLED ? 'Continue To Documents' : REPORT_ENABLED ? 'Build The Report' : 'Finish',
  documents: REPORT_ENABLED ? 'Build The Report' : 'Finish',
  report: 'Finish',
}[step.value]))
const canNext = computed(() => {
  // The grading pre-checks need club, season, kit and player, so the shirt can't move on without them.
  if (step.value === 'details') return (live.details?.missing ?? savedMissing.value).length === 0
  if (step.value === 'photos') return hasPhotos.value || !!stepRef.value?.hasPending
  if (step.value === 'images') return !!stepRef.value?.ready || !!latestRun.value
  if (step.value === 'result' || step.value === 'grading') return latestRun.value?.status === 'Completed'
  return true
})
const nextHint = computed(() => {
  if (step.value === 'details' && !canNext.value) return `Fill in the ${(live.details?.missing ?? savedMissing.value).join(', ')} to continue`
  if (step.value === 'photos' && !canNext.value) return 'Add at least one photo to continue'
  if (step.value === 'images' && !canNext.value) return 'Choose photos or a saved set'
  if (step.value === 'result' && runFinished.value === false && latestRun.value) return 'The analysis is still running — answer the questionnaire meanwhile'
  if (step.value === 'grading' && !canNext.value) return 'The report opens once the analysis is complete'
  if (step.value === 'result' && latestRun.value?.status === 'Failed') return 'This analysis failed: go back to Library Images to try again'
  return ''
})

// Header actions: delete the shirt (with its photos and reports), and the AI log of everything sent for it.
const aiLog = ref(null) // the AI log dialog's filter, or null when closed
function removeShirt() {
  $q.dialog({ title: 'Delete This Shirt?', message: 'Its photos and reports are deleted too.', ...dialogButtons('Delete', 'delete', 'negative') })
    .onOk(async () => { await api.del(`/api/shirts/${shirt.value.id}`); router.push('/') })
}
function go(key, shirtId = shirt.value?.id) {
  if (!shirtId) return
  // On the way into Grading (from the stepper, Next or anywhere else), check the matches have been looked at first:
  // the grade comes from the details marked Match on the results page.
  if (key === 'grading' && step.value !== 'grading') {
    if (noConfirmedGame.value) {
      $q.notify({ type: 'warning', message: 'Confirm a game first', caption: 'On the Results page, click Confirm on the game this shirt was worn in, or No Game Matches to go on without a photo match.' })
      if (step.value !== 'result') router.push(`/shirts/${shirtId}/setup/result`)
      return
    }
    return askMatchesConfirmed()
  }
  router.push(`/shirts/${shirtId}/setup/${key}`)
}
function askMatchesConfirmed() { matchesOpen.value = true }
function reviewMatches() { if (step.value !== 'result') go('result') }
const matchesOpen = ref(false)
const matchedGames = computed(() => candidate.value?.confirmedGames ?? [])
// Known only once the results have loaded, so a page opened straight on Grading isn't sent back while it loads.
const candidateLoaded = ref(false)
// Grading opens once a game is confirmed, or the examiner chose to go on without a photo match.
const noPhotoMatch = computed(() => !!grading.value?.noPhotoMatch)
const noConfirmedGame = computed(() => candidateLoaded.value && !matchedGames.value.length && !noPhotoMatch.value)
const savingNoMatch = ref(false)
async function setNoPhotoMatch(on) {
  savingNoMatch.value = true
  try {
    const d = await api.get(`/api/shirts/${props.id}/grading`)
    await api.put(`/api/shirts/${props.id}/grading`, { ...(d.answers || {}), noPhotoMatch: on })
    await loadGrading()
    if (on) go('grading')
  } finally { savingNoMatch.value = false }
}
async function next() {
  busy.value = true
  try {
    switch (step.value) {
      case 'details': {
        // A new shirt is created and stays on step 1, where its questionnaire opens below the details.
        clearTimeout(detailsTimer)
        const id = await detailsRef.value.submit()
        if (!shirt.value) { await router.replace(`/shirts/${id}/setup/${GRADING_ENABLED ? 'details' : 'photos'}`); return }
        if (stepRef.value?.dirty) await stepRef.value.save()
        await loadShirt()
        return go('photos')
      }
      case 'photos':
        await stepRef.value.submit()
        await loadShirt()
        if (!hasPhotos.value) return
        return go('images')
      case 'images':
        // A new search only when match photos are chosen; otherwise carry on with the existing results.
        if (stepRef.value?.ready) { await stepRef.value.submit(); await loadRuns() }
        return go('result')
      case 'result':
        if (GRADING_ENABLED) return go('grading')
        $q.notify({ type: 'positive', icon: 'check', message: 'Shirt set up' })
        return router.push('/')
      case 'grading':
        if (stepRef.value?.dirty) await stepRef.value.save()
        if (DOCUMENTS_ENABLED) return go('documents')
        if (REPORT_ENABLED) return go('report')
        $q.notify({ type: 'positive', icon: 'check', message: 'Shirt set up' })
        return router.push('/')
      case 'documents':
        if (REPORT_ENABLED) return go('report')
        $q.notify({ type: 'positive', icon: 'check', message: 'Shirt set up' })
        return router.push('/')
      case 'report':
        $q.notify({ type: 'positive', icon: 'check', message: 'Shirt set up' })
        return router.push('/')
    }
  } finally { busy.value = false }
}

// The saved grade and what's still unanswered, for the Grading step's line when it isn't open.
const grading = ref(null)
async function loadGrading() {
  if (!props.id) { grading.value = null; return }
  try {
    const d = await api.get(`/api/shirts/${props.id}/grading`)
    const r = d.result
    grading.value = { loaded: !!r, ...gradingProgress(d.answers), dirty: false, grade: r?.grade ?? null, gradeName: r?.gradeName ?? null, missing: r?.missing?.length ?? 0,
      passed: r?.passed ?? null, photoMatch: r?.photoMatch ?? '', summary: r?.summary ?? '',
      lastGrade: r?.lastGrade ?? null, lastGradeName: r?.lastGradeName ?? null, resultsPending: !!r?.resultsPending,
      caps: r?.caps ?? [], steps: r?.steps ?? [], needsReview: !!r?.needsReview, reviewReasons: r?.reviewReasons ?? [],
      washed: d.answers?.washed ?? null, documented: !!d.answers?.provenanceDocuments?.length,
      quick: d.answers?.service === 'QuickOpinion', noPhotoMatch: !!d.answers?.noPhotoMatch, signature: signatureLabelOf(d.answers || {}), matchedGames: r?.matchedGames ?? (r?.matchedGame ? [{ game: r.matchedGame, photos: null, setsGrade: true }] : []) }
  } catch { grading.value = null }
}
// The candidate match for the footer: the closest game in the latest finished results, leaving out games excluded
// from the report (as the results page does). A change is told once (on the results page it tells it itself).
const candidate = ref(null)
let candidateSeq = 0
async function loadCandidate() {
  const r = latestRun.value
  if (!props.id || r?.status !== 'Completed') { candidate.value = null; candidateLoaded.value = !!props.id && !!r; return }
  const seq = ++candidateSeq
  try {
    const [run, saved] = await Promise.all([api.get(`/api/runs/${r.id}`), REPORT_ENABLED ? api.get(`/api/runs/${r.id}/builder`).catch(() => null) : null])
    if (seq !== candidateSeq) return
    const excluded = saved?.version ? saved.excludedGames || [] : []
    const g = candidateOf(run.comparisons, excluded)
    // The image matches, counted exactly as the results page counts them: every detail of every photo, those set to Match.
    const games = rankGames(run.comparisons).filter((x) => !excluded.includes(x.game))
    const here = tallyOf(g?.photos), all = tallyOf(games.flatMap((x) => x.photos))
    candidate.value = { game: g?.game ?? null, matched: g?.attributesMatched ?? 0, checked: g?.attributesChecked ?? 0,
      images: here.match, imagesTotal: here.total, photosChecked: g?.photosChecked ?? 0,
      allImages: all.match, allTotal: all.total, allGames: games.length,
      // Games the examiner confirmed (any photo confirmed as a match): grading needs at least one.
      confirmedGames: rankGames(run.comparisons.filter((c) => c.review === 'Confirmed')).filter((x) => !excluded.includes(x.game))
        .map((x) => ({ game: x.game, photos: x.photos.length })) }
    candidateLoaded.value = true
    if (step.value !== 'result') noteCandidate(r.id, candidate.value.game)
  } catch { /* the footer just keeps what it had */ }
}
// Whether the report has been issued, for the Report step's line.
const report = ref(null)
async function loadReport() {
  if (!props.id || latestRun.value?.status !== 'Completed') { report.value = null; return }
  try {
    const r = await api.get(`/api/shirts/${props.id}/report`)
    report.value = { issued: !!r.issued, reference: r.reference, blockers: r.blockers }
  } catch { report.value = null }
}

async function loadShirt() {
  if (!props.id) { shirt.value = null; return }
  shirt.value = await api.get(`/api/shirts/${props.id}`)
}
// Keep an eye on the analysis while it runs, so Result and Report unlock by themselves.
let runTimer = null
const runsLoaded = ref(false)
async function loadRuns() {
  clearTimeout(runTimer)
  if (!props.id) { runs.value = []; return }
  const wasRunning = !!latestRun.value && !runFinished.value
  try { runs.value = await api.get(`/api/runs?shirtId=${props.id}`) } catch { runs.value = [] }
  runsLoaded.value = true
  if (latestRun.value && !runFinished.value) runTimer = setTimeout(loadRuns, 5000)
  else {
    if (!report.value) loadReport()
    loadGrading()
    loadCandidate()
    // The run just finished: the open grading panel picks up its photo match too (never over unsaved answers).
    if (wasRunning && (step.value === 'grading' || step.value === 'details') && !stepRef.value?.dirty) stepRef.value?.reload?.()
  }
}
onBeforeUnmount(() => clearTimeout(runTimer))

// A step that isn't unlocked yet (an old link, a refresh) falls back to the furthest one that is.
watch([steps, () => props.step], () => {
  // The questionnaire used to be a step of its own: old links open it as step 1's tab.
  if (props.step === 'questions' && props.id) { router.replace(`/shirts/${props.id}/setup/details`); return }
  if (props.id && (!shirt.value || !runsLoaded.value)) return
  if (current.value.locked) {
    const open = [...steps.value].reverse().find((s) => !s.locked)
    if (open && shirt.value) router.replace(`/shirts/${shirt.value.id}/setup/${open.key}`)
  }
})
watch(() => props.id, () => { loadShirt(); loadRuns(); loadGrading() })
function measureHeader() {
  const h = document.querySelector('.q-header')?.offsetHeight ?? 0
  document.documentElement.style.setProperty('--wp-head-h', `${h}px`)
}
// Keep the grade in step with every action: a photo or feature decision, report choices, a new run, answers saved in
// another tab. On the Questionnaire and Grading steps the open panel reloads itself and feeds the drawer live.
let stopSync = null
onMounted(() => {
  loadShirt(); loadRuns(); loadGrading(); measureHeader(); window.addEventListener('resize', measureHeader)
  stopSync = onDataChanged(({ url, remote }) => {
    // The open questionnaire already feeds the drawer live from its own saves.
    if (!remote && url.endsWith('/grading') && live.grading) return
    if (/^\/api\/runs$/.test(url) || /^\/api\/runs\/\d+$/.test(url)) loadRuns()
    loadGrading()
    // Anything that can move the candidate: a photo or detail decision, a new run, a game excluded in the report.
    if (/^\/api\/(comparisons|runs)\b/.test(url)) loadCandidate()
    if (props.step === 'report' || report.value) loadReport()
  })
})
onBeforeUnmount(() => { window.removeEventListener('resize', measureHeader); stopSync?.() })
</script>

<style scoped>
.wp-md { width: 440px; max-width: 94vw; border-radius: 14px; }
.wp-md-head { display: flex; align-items: center; padding-bottom: 6px; }
.wp-md-title { font-size: 18px; font-weight: 700; }
.wp-md-count { font-size: 13.5px; color: var(--wp-muted); margin-bottom: 8px; }
.wp-md-count b { color: var(--wp-text); font-size: 15px; }
.wp-md-game { display: flex; align-items: center; gap: 10px; padding: 9px 12px; border: 1px solid var(--wp-line); border-radius: 10px; margin-bottom: 6px; }
.wp-md-name { font-weight: 600; flex: 1; min-width: 0; }
.wp-md-photos { font-size: 12.5px; color: var(--wp-muted); white-space: nowrap; }
.wp-md-sets { font-size: 11px; font-weight: 700; padding: 1px 8px; border-radius: 999px; background: #FBF3E2; color: #8A6516; white-space: nowrap; }
.wp-nomatch { display: flex; align-items: center; gap: 12px; padding: 12px 16px; margin-bottom: 14px; border: 1px dashed var(--wp-line); border-radius: 12px; background: #FAFAF7; color: var(--wp-muted); }
.wp-nomatch b { color: var(--wp-text); }
.wp-nomatch.is-on { border-style: solid; border-color: #2E9E5B; background: #F1FAF4; color: #1F7A43; }
.wp-nomatch-text { flex: 1; font-size: 13.5px; }
.wp-md-none { display: flex; align-items: center; gap: 8px; color: var(--wp-muted); }
</style>
