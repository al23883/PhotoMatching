<template>
  <div class="page wp-ob-page">
    <Breadcrumbs :items="[{ label: 'Shirts', to: companyPath('/shirts') }, ...(shirt ? [{ label: shirt.title || `Shirt #${shirt.id}`, to: companyPath(`/shirts/${shirt.id}`) }] : []), { label: shirt ? 'Setup' : 'New Shirt' }]" />
    <PageHeader back="/" icon="add_circle" :title="shirt?.title || 'New Shirt'" :image="shirtCover(shirt)" :issued="shirt"
      :tab-title="`${current.label} · ${shirt?.title || 'New Shirt'}`"
      :subtitle="current.blurb">
      <template v-if="shirt">
        <q-btn outline color="negative" icon="delete" label="Delete" @click="removeShirt" />
        <q-btn v-if="canManageCompany()" outline color="primary" icon="smart_toy" label="AI Log" @click="aiLog = { shirtId: shirt.id }">
          <q-tooltip max-width="260px">Every request sent to the AI for this shirt (its fingerprint and all its results) and what came back.</q-tooltip>
        </q-btn>
      </template>
      <!-- Help: always the last button here, so it's in the same place on every step; opens the guide to the step you're on -->
      <q-btn :outline="!helpOpen" :unelevated="helpOpen" color="primary" icon="menu_book" label="Guide" @click="toggleStepGuide" />
    </PageHeader>

    <!-- Stays pinned under the app header while you scroll; each step's line updates as information comes in -->
    <div class="wp-ob-sticky">
      <OnboardingStepper :steps="stepsForBar" :model-value="step" @update:model-value="go" />
    </div>

    <StepHelpDrawer v-model="helpOpen" v-model:topic="helpTopic" :step="step" :section-list="helpSections" />

    <PageSkeleton v-if="id && !shirt" bare />
    <!-- Each step slides in: from the right going on, from the left going back -->
    <div v-else :key="step" class="wp-step-in" :class="{ 'is-back': goingBack }">
      <!-- Step 1: the questionnaire, with the customer's and the shirt's details as its first sections. A new shirt
           starts there too, with the other sections locked until it is created (the answers belong to a saved shirt). -->
      <template v-if="step === 'details'">
        <GradingPanel v-if="GRADING_ENABLED" key="questions" ref="stepRef" part="questions" :shirt-id="shirt ? Number(shirt.id) : null"
                      :details-status="detailsLine" :customer-status="customerLine" :document-count="documentCount" @check-details="shirt ? detailsRef?.validate() : next()" @check-customer="customerRef?.validate()" @status="(v) => (live.grading = v)">
          <template #details><ShirtDetailsStep ref="detailsRef" bare :shirt="shirt" @status="(v) => (live.details = v)" /></template>
          <!-- Who the shirt is being checked for: a section of its own -->
          <template #customer><CustomerDetails ref="customerRef" bare :shirt="shirt" @status="(v) => (live.customer = v)" /></template>
          <!-- Supporting documents (provenance letters, statements...): a section of its own -->
          <template #documents><ShirtDocuments v-if="shirt" bare :shirt-id="Number(shirt.id)" @count="(n) => (documentCount = n)" /></template>
        </GradingPanel>
        <CustomerDetails v-if="!GRADING_ENABLED" ref="customerRef" class="q-mb-md" :shirt="shirt" @status="(v) => (live.customer = v)" />
        <ShirtDetailsStep v-if="!GRADING_ENABLED" ref="detailsRef" :shirt="shirt" @status="(v) => (live.details = v)" />
        <!-- Without the questionnaire, the documents sit under the details once the shirt is saved -->
        <ShirtDocuments v-if="!GRADING_ENABLED && shirt?.id" class="q-mt-md" :shirt-id="Number(shirt.id)" />
      </template>
      <ShirtPhotosStep v-else-if="step === 'photos'" ref="stepRef" :shirt="shirt" @changed="loadShirt" @status="(v) => (live.photos = v)" />
      <GradingPanel v-else-if="step === 'grading'" key="grading" ref="stepRef" part="grading" :shirt-id="Number(shirt.id)" @status="(v) => (live.grading = v)" @questions="go('details')" />
      <ImageSelectionStep v-else-if="step === 'images'" ref="stepRef" :shirt="shirt" :latest-run="latestRun" @status="(v) => (live.images = v)" @start="next" />
      <RunPage v-if="step === 'result' && latestRun" :key="`run-${latestRun.id}`" :id="String(latestRun.id)" embedded @restarted="loadRuns" />
      <ShirtDocumentsStep v-else-if="step === 'documents'" :shirt-id="Number(shirt.id)" @changed="reportChanged" />
      <template v-else-if="step === 'report' && latestRun">
        <ReportBuilderPage :key="`builder-${latestRun.id}`" :id="String(latestRun.id)" embedded />
      </template>
    </div>

    <!-- Fixed to the bottom of the screen: a small version of the grade panel (live while answering and confirming),
         then back / next. The next button does the step's work (create, upload, save, start) before moving on. -->
    <div class="wp-ob-footer">
      <div v-if="showGrade && !footerMin" class="wp-gf" :class="gradeTone">
        <q-btn flat round dense size="sm" icon="close" class="wp-gf-close" aria-label="Hide the grade panel" @click="footerMin = true">
          <q-tooltip>Hide the grade panel</q-tooltip>
        </q-btn>
        <div class="wp-gf-medal"><q-spinner v-if="gradeNow.dirty" size="18px" /><q-icon v-else-if="gradeNow.sigOnly" name="draw" /><template v-else>{{ gradeNow.quick ? '–' : shownGrade ?? '–' }}</template></div>
        <div class="wp-gf-main">
          <div class="wp-gf-name">
            {{ gradeNow.quick ? 'Quick opinion' : gradeNow.sigOnly ? 'Signature only' : gradeNow.gradeName || (gradeNow.passed === false ? 'Failed' : gradeNow.lastGradeName ? `${gradeNow.lastGradeName} (last grade)` : 'Not graded yet') }}
            <span v-if="gradeNow.summary" class="wp-gf-sentence">{{ gradeNow.summary }}</span>
          </div>
          <div class="wp-gf-chips">
            <!-- The candidate match from the results (fades to the new game when it changes); opens the results. -->
            <Transition name="wp-swap" mode="out-in">
              <button v-if="candidate && !manual" :key="candidate.game || 'none'" type="button" class="wp-gf-chip wp-gf-cand" :class="candidate.game ? 'is-white' : ''"
                      @click="go('result')">
                <q-icon :name="candidate.game ? 'emoji_events' : 'help_outline'" />
                <template v-if="candidate.game">Candidate: <b>{{ candidate.game }}</b><span class="wp-gf-cand-n">{{ candidate.matched }} of {{ candidate.checked }} features match</span></template>
                <template v-else>No candidate match yet</template>
                <q-tooltip>The closest game in the results, by the details of your shirt that match. Click to open the results.</q-tooltip>
              </button>
            </Transition>
            <span v-if="gradeNow.passed != null" class="wp-gf-chip" :class="gradeNow.passed ? 'is-pass' : 'is-fail'">
              <q-icon :name="gradeNow.passed ? 'check_circle' : 'cancel'" />{{ gradeNow.passed ? 'Passed' : 'Failed: no grade' }}</span>
            <span v-if="gradeNow.photoMatch && !gradeNow.quick && !gradeNow.sigOnly" class="wp-gf-chip" :class="gradeNow.photoMatch.startsWith('Yes') ? 'is-pass' : ''">
              <q-icon name="photo_camera" />Photo match: {{ gradeNow.photoMatch }}</span>
            <span v-if="gradeNow.washed != null && !gradeNow.sigOnly" class="wp-gf-chip"><q-icon :name="gradeNow.washed ? 'local_laundry_service' : 'water_drop'" />{{ gradeNow.washed ? 'Washed' : 'Unwashed' }}</span>
            <span v-if="!gradeNow.sigOnly" class="wp-gf-chip" :class="gradeNow.documented ? 'is-pass' : ''"><q-icon name="history_edu" />{{ gradeNow.documented ? 'Documented' : 'No documents' }}</span>
            <span v-if="gradeNow.signature" class="wp-gf-chip is-gold"><q-icon name="draw" />Signature: {{ gradeNow.signature }}</span>
            <span v-if="gradeNow.needsReview" class="wp-gf-chip is-warn"><q-icon name="flag" />Human review
              <q-tooltip max-width="320px">{{ gradeNow.reviewReasons.join(' ') }}</q-tooltip></span>
            <span v-if="gradeNow.missing" class="wp-gf-chip is-warn"><q-icon name="error_outline" />{{ plural(gradeNow.missing, 'question') }} to answer</span>
            <span v-if="latestRun && !runFinished && !manual" class="wp-gf-chip"><q-icon name="hourglass_top" />Updates when the analysis finishes</span>
          </div>
        </div>
        <GradeLadder v-if="!gradeNow.quick && !gradeNow.sigOnly" compact class="wp-gf-ladder" :grade="gradeNow.grade" :passed="gradeNow.passed" :caps="gradeNow.caps" :steps="gradeNow.steps" explain />
      </div>
      <div class="wp-ob-nav">
        <q-btn v-if="index > 0" flat no-caps icon="arrow_back" :label="$q.screen.gt.xs ? `Back: ${steps[index - 1].label}` : 'Back'" :disable="busy" @click="go(steps[index - 1].key)" />
        <!-- The grade panel is closed with its cross; closed, the grade shows on this button, which opens it again -->
        <q-btn v-if="showGrade && footerMin" flat dense no-caps class="wp-gf-toggle" :class="gradeTone" icon="open_in_full"
               :label="`Grade ${gradeNow.quick ? '–' : shownGrade ?? '–'}`" @click="footerMin = false">
          <q-tooltip>Show the grade panel</q-tooltip>
        </q-btn>
        <q-space />
        <span v-if="nextHint" class="text-caption text-grey-6 q-mr-sm gt-xs">{{ nextHint }}</span>
        <q-btn color="primary" unelevated no-caps :icon-right="index === steps.length - 1 ? 'check' : 'arrow_forward'"
          :label="$q.screen.gt.xs ? nextLabel : nextLabel.replace(/^Continue To .*/, 'Continue')" :loading="busy" :disable="!canNext" @click="next" />
      </div>
    </div>
    <AiLogDialog v-if="shirt" :filter="aiLog" :title="shirt.title || `Shirt #${shirt.id}`" @close="aiLog = null" />

  </div>
</template>

<script setup>
import { companyPath } from '../stores/companyAddress.js'
import { ref, reactive, computed, watch, onMounted, onBeforeUnmount, provide } from 'vue'
import { useRouter } from 'vue-router'
import { useQuasar } from 'quasar'
import { api } from '../services/api.js'
import { shirtCover } from '../utils/shirtCover.js'
import { stepOpened } from '../services/activity.js'
import { dialogButtons } from '../utils/lib.js'
import { gradingProgress } from '../utils/gradingProgress.js'
import { onDataChanged } from '../stores/dataChanged.js'
import { candidateOf, noteCandidate } from '../stores/candidate.js'
import { rankGames } from '../utils/closestMatch.js'
import { tallyOf } from '../utils/findingAnswer.js'
import OnboardingStepper from '../components/OnboardingStepper.vue'
import ShirtDetailsStep from '../components/onboarding/ShirtDetailsStep.vue'
import CustomerDetails from '../components/onboarding/CustomerDetails.vue'
import ShirtPhotosStep from '../components/onboarding/ShirtPhotosStep.vue'
import ImageSelectionStep from '../components/onboarding/ImageSelectionStep.vue'
import GradingPanel from '../components/GradingPanel.vue'
import GradeLadder from '../components/GradeLadder.vue'
import { signatureLabelOf } from '../components/SignatureAnswers.vue'
import { GRADING_ENABLED, REPORT_ENABLED, DOCUMENTS_ENABLED } from '../constants/features.js'
import ShirtDocumentsStep from '../components/onboarding/ShirtDocumentsStep.vue'
import ShirtDocuments from '../components/ShirtDocuments.vue'
import RunPage from './RunPage.vue'
import ReportBuilderPage from './ReportBuilderPage.vue'
import AiLogDialog from '../components/AiLogDialog.vue'
import StepHelpDrawer from '../components/onboarding/StepHelpDrawer.vue'
import { canManageCompany } from '../stores/auth.js'
import { scrollToFirstError } from '../composables/validation.js'
import { useUnsavedChanges } from '../composables/unsavedChanges.js'
import { missingCustomer } from '../constants/customerDetails.js'
import { missingDetails } from '../constants/shirtDetails.js'

// id: absent on /shirts/new; step: which tab of the setup is open.
const props = defineProps({ id: String, step: String })
const router = useRouter()
const $q = useQuasar()

const shirt = ref(null)
// The Documents step has loaded or issued the report: the title and the steps show it too.
function reportChanged(r) {
  report.value = { issued: !!r.issued, reference: r.reference, version: r.issue, blockers: r.blockers, hologramMissing: r.hologramMissing }
  if (r.issued && shirt.value) Object.assign(shirt.value, { issuedHeadline: r.issued.headline, issuedReference: r.reference })
}
const runs = ref([])
const stepRef = ref(null)
const detailsRef = ref(null) // the details form on step 1
const customerRef = ref(null) // the customer's details on step 1
const documentCount = ref(0) // the shirt's supporting documents, for the Documents section's tick
const busy = ref(false)

// The help drawer: the open step's guide, or (topic set) the guide to one questionnaire section on step 1.
const helpOpen = ref(false)
const helpTopic = ref(null)
const helpSections = ref([])
provide('stepHelp', {
  isOpen: helpOpen, topic: helpTopic, sections: helpSections,
  open: (topic) => { helpTopic.value = topic; helpOpen.value = true },
})
function toggleStepGuide() {
  if (helpOpen.value && !helpTopic.value) { helpOpen.value = false; return }
  helpTopic.value = null
  helpOpen.value = true
}

const latestRun = computed(() => runs.value.reduce((a, r) => (!a || r.id > a.id ? r : a), null))
const runFinished = computed(() => ['Completed', 'Failed'].includes(latestRun.value?.status))
const hasPhotos = computed(() => (shirt.value?.images?.length ?? 0) > 0)

// Live status from the step that's open (what's typed or chosen but not saved yet). The other steps use saved data.
const live = reactive({ details: null, customer: null, photos: null, grading: null, images: null })
// The saved grade and what's still unanswered, for the Grading step's line when it isn't open.
const grading = ref(null)
const gradingLoaded = ref(false)

// Steps switched off in features.js are left out: without grading the setup ends at Result, without the report at Grading.
// The questionnaire isn't a step of its own: it's the second tab of step 1, beside the shirt's details.
const HIDDEN_STEPS = [...(GRADING_ENABLED ? [] : ['grading', 'documents']), ...(REPORT_ENABLED ? [] : ['report']), ...(DOCUMENTS_ENABLED ? [] : ['documents'])]
// Graded by hand (chosen on step 1): there are no match photos to search, so the setup goes from the photos to grading.
const manual = computed(() => GRADING_ENABLED && !!(live.grading?.manual ?? grading.value?.manual))
const SEARCH_STEPS = ['images', 'result']
const ORDER = computed(() => ['details', 'photos', 'images', 'result', 'grading', 'documents', 'report']
  .filter((k) => !HIDDEN_STEPS.includes(k) && !(manual.value && SEARCH_STEPS.includes(k))))
const step = computed(() => (ORDER.value.includes(props.step) ? props.step : 'details'))
const index = computed(() => ORDER.value.indexOf(step.value))

const goingBack = ref(false)
watch(() => step.value, (s, old) => {
  goingBack.value = ORDER.value.indexOf(s) < ORDER.value.indexOf(old)
  // Leaving a step: forget its unsaved state, and refresh what was saved.
  if (old === 'details') { live.details = null; live.customer = null }
  if (old === 'photos') live.photos = null
  if (old === 'images') live.images = null
  if (old === 'grading' || old === 'details') { if (live.grading?.loaded) grading.value = { ...live.grading, dirty: false }; live.grading = null; setTimeout(loadGrading, 1500) }
  if (s === 'report' || old === 'report' || s === 'documents' || old === 'documents') loadReport()
  if (s === 'result' || s === 'images') loadGrading()
  // The page stays open from step to step, so each one starts from what's saved now.
  loadShirt(); loadRuns()
})

// The side drawer's grade: live from the Grading step while it's open, otherwise the saved one.
// A panel still loading (nothing to show yet) never blanks the drawer: the last saved grade stays until a new one comes.
const gradeNow = computed(() => (live.grading?.loaded ? live.grading : grading.value ?? live.grading))
// The grade to show: the current one, or while it can't be given for now (new results to review) the latest one.
const shownGrade = computed(() => gradeNow.value?.grade ?? gradeNow.value?.lastGrade ?? null)
const gradeTone = computed(() => (gradeNow.value?.passed === true ? 'is-pass' : gradeNow.value?.passed === false ? 'is-fail' : ''))
// The grade shows in the footer on the questionnaire and from Library Images on (what feeds it), once grading has loaded.
// The footer's grade panel can be minimised; the choice is remembered on this device.
// Closed to begin with on a phone, where it would cover the questions.
const footerMin = ref((localStorage.getItem('wp-footer-min') ?? (window.innerWidth < 600 ? '1' : '0')) === '1')
watch(footerMin, (v) => localStorage.setItem('wp-footer-min', v ? '1' : '0'))
const showGrade = computed(() => GRADING_ENABLED && !!shirt.value && (index.value >= 2 || step.value === 'details') && !!gradeNow.value?.loaded)

// The required shirt details (see shirtDetails.js).
const savedMissing = computed(() => missingDetails(shirt.value))
// Everything step 1 needs before the questions: the customer's details, then the shirt's.
const customerMissing = computed(() => live.customer?.missing ?? missingCustomer(shirt.value?.customer))
const allMissing = computed(() => [...customerMissing.value, ...(live.details?.missing ?? savedMissing.value)])
const plural = (n, one, many = one + 's') => `${n} ${n === 1 ? one : many}`

// The Shirt Details line in the questionnaire's section list.
const detailsLine = computed(() => {
  const d = live.details
  const missing = d ? d.missing : savedMissing.value
  // Not created yet: never done, which keeps the other sections locked until it is.
  if (!shirt.value) return { done: false, status: missing.length ? `Missing: ${missing.join(', ')}` : 'Ready to create' }
  return missing.length ? { done: false, status: `Missing: ${missing.join(', ')}` }
    : d?.invalid ? { done: false, status: 'Something to correct' }
    : d?.dirty ? { done: true, status: 'Saving…' } : { done: true, status: 'Complete' }
})
// The Customer Details line.
const customerLine = computed(() => ({ done: !customerMissing.value.length && !live.customer?.invalid }))
// Beside the questionnaire (which saves as you go), the details save themselves too, a moment after each change.
let detailsTimer = null
watch(() => live.details, (d) => {
  clearTimeout(detailsTimer)
  if (!shirt.value || step.value !== 'details' || !d?.dirty || d.missing.length || d.invalid) return
  detailsTimer = setTimeout(async () => {
    try { await detailsRef.value?.submit() } catch (e) { $q.notify({ type: 'negative', message: `Couldn't save the shirt details: ${e.message}` }) }
  }, 1200)
})
onBeforeUnmount(() => clearTimeout(detailsTimer))
// Leaving the page or the step first saves details still waiting to be. What's left to ask about: a shirt not created yet,
// details that can't be saved as they are, and photos waiting to be uploaded. Not while Next is doing its work: that is
// what saves them.
const deleted = ref(false)
useUnsavedChanges(() => {
  if (busy.value || deleted.value) return ''
  const d = live.details
  if ((d?.dirty || live.customer?.dirty) && !shirt.value) return 'the details of this new shirt'
  if (d?.dirty) return `your last changes to the shirt details${d.missing.length || d.invalid ? ', which still need something filled in or corrected' : ''}`
  if (live.customer?.dirty) return `your last changes to the customer details${live.customer.invalid ? ', which still need something filled in or corrected' : ''}`
  return live.photos?.pending ? `the ${plural(live.photos.pending, 'photo')} you haven’t uploaded yet` : ''
}, async () => {
  if (live.customer?.dirty) await customerRef.value?.submit()
  const d = live.details
  if (!shirt.value || !d?.dirty || d.missing.length || d.invalid) return
  clearTimeout(detailsTimer)
  await detailsRef.value?.submit()
})

// Each step: done (tick), attention (something needed), busy (working), with a one-line status under its name.
const steps = computed(() => {
  // A search done before the shirt was set to be graded by hand has no part in it.
  const run = manual.value ? null : latestRun.value
  const ran = !!run
  const g = gradeNow.value
  const d = live.details
  const missing = allMissing.value
  const missingDetail = missing.length ? `Still to fill in: ${missing.join(', ')}` : ''
  const photos = shirt.value?.images?.length ?? 0
  const pending = live.photos?.pending ?? 0
  const chosen = live.images?.chosen ?? 0

  const details = !shirt.value
    ? { done: false, attention: true, hint: missing.length ? `${missing.length} missing` : 'Ready to create', detail: missingDetail }
    : missing.length ? { done: false, attention: true, hint: `${missing.length} missing`, detail: missingDetail }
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
    : g.missing ? { done: false, attention: true, hint: `${g.missing} to answer` }
    : g.grade ? { done: true, hint: 'Graded' }
    : manual.value && g.passed === false ? { done: true, hint: 'Failed: no grade' }
    : manual.value && g.passed == null ? { done: false, attention: true, hint: 'Set the grade' }
    : g.sigOnly && g.passed != null ? { done: true, hint: g.passed ? 'Signature passed' : 'Signature failed' }
    : { done: false, attention: true, hint: 'Needs review' }

  const imageStep = chosen && step.value === 'images' ? { done: ran, hint: `${plural(chosen, 'photo')} chosen` }
    : ran ? { done: true, hint: `Results #${run.id}` }
    : { done: false, attention: hasPhotos.value, hint: hasPhotos.value ? 'Choose match photos' : '' }

  const resultStep = !run ? { done: false, hint: '' }
    : run.status === 'Completed' ? { done: true, hint: run.matches ? `${plural(run.matches, 'matching photo')}` : 'No matches found', attention: !run.matches }
    : run.status === 'Failed' ? { done: false, attention: true, hint: 'Analysis failed' }
    : { done: false, busy: true, hint: run.status === 'Queued' ? 'Queued…' : 'Analysing…' }

  const reportStep = report.value?.issued ? { done: true, hint: `Issued, v.${report.value.version}` }
    : manual.value || run?.status === 'Completed' ? { done: false, attention: !!report.value?.blockers?.length || !!report.value?.hologramMissing,
      hint: report.value?.blockers?.length ? 'Needs grading' : report.value?.hologramMissing ? 'Needs hologram location' : 'Draft' }
    : { done: false, hint: '' }

  // Step 1 covers both tabs: it needs attention until the details are complete, then shows the questionnaire's progress.
  const first = !GRADING_ENABLED || details.attention || !shirt.value ? details
    : { ...questionStep, done: details.done && questionStep.done, attention: !!questionStep.attention || !!details.attention,
        hint: d?.dirty ? 'Unsaved changes' : questionStep.hint }

  return [
    { key: 'details', label: 'Shirt Details', locked: false, ...first,
      blurb: GRADING_ENABLED
        ? 'Tell us about the shirt, then answer the inspection questions: condition, authenticity, provenance and signature.'
        : 'Tell us about the shirt: club, season, kit, player and number.' },
    { key: 'photos', label: 'Shirt Photos', locked: !shirt.value, lockedHint: 'Save the shirt details first', ...photoStep,
      blurb: 'Upload reference photos of the shirt from every side.' },
    { key: 'images', label: 'Library Images', locked: !hasPhotos.value, lockedHint: 'Add photos of the shirt first', ...imageStep,
      blurb: 'Pick the match photos to search for the games this shirt was worn in.' },
    { key: 'result', label: 'Results', locked: !ran, lockedHint: 'Start an analysis first', ...resultStep,
      blurb: 'Where the shirt was worn, and the evidence behind it.' },
    { key: 'grading', label: 'Grading', ...(manual.value ? { locked: !hasPhotos.value, lockedHint: 'Add photos of the shirt first' } : { locked: !ran, lockedHint: 'Start an analysis first' }), ...gradeStep,
      blurb: manual.value ? 'Set the grade yourself and say what it is based on.' : 'Check the photo match from the results and the grade it gives with your answers.' },
    { key: 'documents', label: 'Documents', locked: manual.value ? !hasPhotos.value : run?.status !== 'Completed' || noConfirmedGame.value,
      lockedHint: manual.value ? 'Add photos of the shirt first' : run?.status !== 'Completed' ? 'Available once the analysis is complete' : 'Confirm a game, or choose No Game Matches, on the Grading page', ...reportStep,
      blurb: 'Sign off and issue the authentication report, then download it and the certificate of authenticity.' },
    { key: 'report', label: 'Report', locked: run?.status !== 'Completed' || noConfirmedGame.value,
      lockedHint: manual.value ? 'Not used for a shirt graded by hand' : run?.status !== 'Completed' ? 'Available once the analysis is complete' : 'Confirm a game, or choose No Game Matches, on the Grading page', ...reportStep,
      blurb: 'Check the grade and the final report, sign it and generate the documents.' },
  ].filter((s) => ORDER.value.includes(s.key))
})
// Steps before the current one are always open, so you can step back to any of them.
const stepsForBar = computed(() => steps.value.map((s, i) => (i < index.value ? { ...s, locked: false } : s)))
const current = computed(() => steps.value[index.value])

// The next button's wording and whether it can be pressed, per step.
const nextLabel = computed(() => ({
  details: shirt.value ? 'Save & Continue' : 'Create Shirt & Continue',
  photos: stepRef.value?.hasPending ? 'Upload & Continue' : 'Continue',
  images: live.images?.willRun || !latestRun.value ? 'Start Analysis' : 'Continue',
  result: GRADING_ENABLED ? 'Continue To Grading' : 'Finish',
  grading: DOCUMENTS_ENABLED ? 'Continue To Documents' : REPORT_ENABLED ? 'Build The Report' : 'Finish',
  documents: REPORT_ENABLED ? 'Build The Report' : 'Finish',
  report: 'Finish',
}[step.value]))
// Whether the open step has what it needs. Details, Photos and Library Images keep Next clickable anyway: pressing it
// highlights what is missing (dark red, with a message under each field) rather than leaving a greyed-out button.
const stepComplete = computed(() => {
  // The shirt can't move on until the required details (shirtDetails.js) are filled in.
  if (step.value === 'details') return allMissing.value.length === 0
  if (step.value === 'photos') return hasPhotos.value || !!stepRef.value?.hasPending
  if (step.value === 'images') return !!stepRef.value?.ready || !!latestRun.value
  if (step.value === 'grading' && manual.value) return true
  if (step.value === 'result' || step.value === 'grading') return latestRun.value?.status === 'Completed'
  return true
})
const canNext = computed(() => ['details', 'photos', 'images'].includes(step.value) || stepComplete.value)
const nextHint = computed(() => {
  if (step.value === 'details' && !stepComplete.value) return `Fill in the ${allMissing.value.join(', ')} to continue`
  if (step.value === 'details' && shirt.value && GRADING_ENABLED && gradeNow.value?.missing) return `Answer the ${plural(gradeNow.value.missing, 'required question')} to continue`
  if (step.value === 'photos' && !stepComplete.value) return 'Add at least one photo to continue'
  if (step.value === 'images' && !stepComplete.value) return 'Choose photos or a saved set'
  if (step.value === 'grading' && !canNext.value) return 'The report opens once the analysis is complete'
  if (step.value === 'result' && latestRun.value?.status === 'Failed') return 'This analysis failed: go back to Library Images to try again'
  return ''
})

// Header actions: delete the shirt (with its photos and reports), and the AI log of everything sent for it.
const aiLog = ref(null) // the AI log dialog's filter, or null when closed
function removeShirt() {
  $q.dialog({ title: 'Delete This Shirt?', message: 'Its photos, results and report are deleted too.', ...dialogButtons('Delete', 'delete', 'negative') })
    .onOk(async () => { await api.del(`/api/shirts/${shirt.value.id}`); deleted.value = true; router.push(companyPath('/shirts')) })
}
function go(key, shirtId = shirt.value?.id) {
  if (!shirtId) return
  router.push(companyPath(`/shirts/${shirtId}/setup/${key}`))
}
const matchedGames = computed(() => candidate.value?.confirmedGames ?? [])
// Known only once the results have loaded, so a page opened straight on Grading isn't sent back while it loads.
const candidateLoaded = ref(false)
// Grading opens once a game is confirmed, or the examiner chose to go on without a photo match.
const noPhotoMatch = computed(() => !!grading.value?.noPhotoMatch)
const noConfirmedGame = computed(() => candidateLoaded.value && !matchedGames.value.length && !noPhotoMatch.value)
const savingNoMatch = ref(false)
// The Closest match section (inside the results) shows the "No game matches" choice from here.
provide('noGameMatch', computed(() => ({
  show: candidateLoaded.value && !!candidate.value && !matchedGames.value.length,
  on: noPhotoMatch.value, saving: savingNoMatch.value, set: setNoPhotoMatch,
})))
async function setNoPhotoMatch(on) {
  savingNoMatch.value = true
  try {
    const d = await api.get(`/api/shirts/${props.id}/grading`)
    await api.put(`/api/shirts/${props.id}/grading`, { runId: d.runId, patternVaries: d.patternVaries, answers: { ...(d.answers || {}), noPhotoMatch: on } })
    await loadGrading()
  } finally { savingNoMatch.value = false }
}
async function next() {
  if (busy.value) return
  busy.value = true
  try {
    switch (step.value) {
      case 'details': {
        // A new shirt is created from the first section and stays on step 1, where the next section opens.
        clearTimeout(detailsTimer)
        // The details, and (once the shirt exists) the questionnaire below them: both are checked so every gap shows.
        const detailsOk = detailsRef.value.validate()
        const questionsOk = (shirt.value ? stepRef.value?.validate?.() : stepRef.value?.validateShirt?.()) ?? true
        const customerOk = customerRef.value?.validate() ?? true
        if (!detailsOk || !customerOk || !questionsOk) return scrollToFirstError()
        const id = await detailsRef.value.submit()
        if (!shirt.value) {
          // The shirt exists now, so a failure here mustn't stop the move to it (trying again would create a second one).
          try { await customerRef.value?.submit(id) } catch (e) { $q.notify({ type: 'negative', message: `The shirt was created, but the customer details couldn't be saved: ${e.message}` }) }
          try { await stepRef.value?.saveTo?.(id) } catch (e) { $q.notify({ type: 'negative', message: `The shirt was created, but its first answers couldn't be saved: ${e.message}` }) }
          await router.replace(companyPath(`/shirts/${id}/setup/${GRADING_ENABLED ? 'details' : 'photos'}`))
          return
        }
        await customerRef.value?.submit()
        if (stepRef.value?.dirty) await stepRef.value.save()
        await loadShirt()
        return go('photos')
      }
      case 'photos':
        if (!stepRef.value.validate()) return scrollToFirstError()
        await stepRef.value.submit()
        await loadShirt()
        if (!hasPhotos.value) return
        return go(manual.value ? 'grading' : 'images')
      case 'images':
        // A new search only when there's something new to search; otherwise carry on with the existing results.
        if (!stepRef.value.validate()) return scrollToFirstError()
        if (stepRef.value?.ready) {
          if (await stepRef.value.submit() === null) return
          await loadRuns()
        }
        return go('result')
      case 'result':
        if (GRADING_ENABLED) return go('grading')
        $q.notify({ type: 'positive', icon: 'check', message: 'Shirt set up' })
        return router.push(companyPath('/shirts'))
      case 'grading':
        if (manual.value && !stepRef.value.validate()) return scrollToFirstError()
        if (stepRef.value?.dirty) await stepRef.value.save()
        if (DOCUMENTS_ENABLED) return go('documents')
        if (REPORT_ENABLED) return go('report')
        $q.notify({ type: 'positive', icon: 'check', message: 'Shirt set up' })
        return router.push(companyPath('/shirts'))
      case 'documents':
        if (REPORT_ENABLED) return go('report')
        $q.notify({ type: 'positive', icon: 'check', message: 'Shirt set up' })
        return router.push(companyPath('/shirts'))
      case 'report':
        $q.notify({ type: 'positive', icon: 'check', message: 'Shirt set up' })
        return router.push(companyPath('/shirts'))
    }
  } finally { busy.value = false }
}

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
      quick: d.answers?.service === 'QuickOpinion', sigOnly: d.answers?.service === 'SignatureOnly', noPhotoMatch: !!d.answers?.noPhotoMatch,
      manual: !!d.answers?.manual && !['QuickOpinion', 'SignatureOnly'].includes(d.answers.service), signature: signatureLabelOf(d.answers || {}), matchedGames: r?.matchedGames ?? (r?.matchedGame ? [{ game: r.matchedGame, photos: null, setsGrade: true }] : []) }
  } catch { grading.value = null }
  gradingLoaded.value = true
  if (manual.value && !report.value) loadReport()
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
  if (!props.id || (!manual.value && latestRun.value?.status !== 'Completed')) { report.value = null; return }
  try {
    const r = await api.get(`/api/shirts/${props.id}/report`)
    report.value = { issued: !!r.issued, reference: r.reference, version: r.issue, blockers: r.blockers, hologramMissing: r.hologramMissing }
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
watch([steps, () => props.step, gradingLoaded], () => {
  // The questionnaire used to be a step of its own: old links open it as step 1's tab.
  if (props.step === 'questions' && props.id) { router.replace(companyPath(`/shirts/${props.id}/setup/details`)); return }
  if (props.id && (!shirt.value || !runsLoaded.value || !gradingLoaded.value)) return
  // The search steps aren't part of a shirt graded by hand: old links and addresses open its Grading step.
  if (manual.value && SEARCH_STEPS.includes(props.step)) { router.replace(companyPath(`/shirts/${props.id}/setup/grading`)); return }
  if (current.value.locked) {
    const open = [...steps.value].reverse().find((s) => !s.locked)
    if (open && shirt.value) router.replace(companyPath(`/shirts/${shirt.value.id}/setup/${open.key}`))
  }
})
// Moving through the setup goes in the audit log: each step once it is really open, not one that is about to fall back.
const openStep = computed(() => {
  if (!shirt.value || String(shirt.value.id) !== props.id || !runsLoaded.value || !gradingLoaded.value || current.value.locked) return null
  // Until the results have loaded, Documents and Report can't tell that they are locked.
  if (!manual.value && latestRun.value?.status === 'Completed' && !candidateLoaded.value) return null
  return `${shirt.value.id}/${step.value}`
})
let lastStep = null
watch(openStep, (key) => {
  if (!key || key === lastStep) return
  lastStep = key
  stepOpened(shirt.value.id, step.value)
}, { immediate: true })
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
</style>
