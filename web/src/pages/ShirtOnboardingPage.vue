<template>
  <div class="page wp-ob-page">
    <Breadcrumbs :items="[{ label: 'Shirts', to: '/' }, ...(shirt ? [{ label: shirt.title || `Shirt #${shirt.id}`, to: `/shirts/${shirt.id}` }] : []), { label: shirt ? 'Setup' : 'New Shirt' }]" />
    <PageHeader back="/" eyebrow="New Shirt" icon="add_circle" :title="shirt?.title || 'New Shirt'"
      :tab-title="`${current.label} · ${shirt?.title || 'New Shirt'}`"
      :subtitle="current.blurb">
      <q-btn v-if="shirt" flat no-caps icon="open_in_new" label="Open Shirt Page" :to="`/shirts/${shirt.id}`" />
    </PageHeader>

    <!-- Stays pinned under the app header while you scroll; each step's line updates as information comes in -->
    <div class="wp-ob-sticky">
      <OnboardingStepper :steps="stepsForBar" :model-value="step" @update:model-value="go" />
    </div>

    <PageSkeleton v-if="id && !shirt" bare />
    <template v-else>
      <ShirtDetailsStep v-if="step === 'details'" ref="stepRef" :shirt="shirt" @status="(v) => (live.details = v)" />
      <ShirtPhotosStep v-else-if="step === 'photos'" ref="stepRef" :shirt="shirt" @changed="loadShirt" @status="(v) => (live.photos = v)" />
      <GradingPanel v-else-if="step === 'questions'" key="questions" ref="stepRef" part="questions" :shirt-id="Number(shirt.id)" @status="(v) => (live.grading = v)" />
      <GradingPanel v-else-if="step === 'grading'" key="grading" ref="stepRef" part="grading" :shirt-id="Number(shirt.id)" @status="(v) => (live.grading = v)" @questions="go('questions')" />
      <ImageSelectionStep v-else-if="step === 'images'" ref="stepRef" :shirt="shirt" :latest-run="latestRun" @status="(v) => (live.images = v)" />
      <RunPage v-if="step === 'result'" :key="`run-${latestRun.id}`" :id="String(latestRun.id)" embedded @restarted="loadRuns" />
      <template v-else-if="step === 'report'">
        <ReportBuilderPage :key="`builder-${latestRun.id}`" :id="String(latestRun.id)" embedded />
      </template>
    </template>

    <!-- The current grade: a tab on the right edge from step 3 on, opening into a small drawer. Live while answering. -->
    <aside v-if="shirt && index >= 2 && gradeNow?.loaded" class="wp-gd" :class="[{ 'is-open': gradeOpen }, gradeTone]">
      <button class="wp-gd-tab" :aria-expanded="gradeOpen" @click="gradeOpen = !gradeOpen">
        <q-spinner v-if="gradeNow.dirty" size="14px" />
        <q-icon v-else name="workspace_premium" size="16px" />
        <span>Grade {{ shownGrade ?? '–' }}</span>
      </button>
      <div v-if="gradeOpen" class="wp-gd-body">
        <div class="row items-center no-wrap" style="gap: 10px">
          <div class="wp-gd-medal">{{ shownGrade ?? '–' }}</div>
          <div style="min-width: 0">
            <div class="wp-gd-name">{{ gradeNow.gradeName || gradeNow.lastGradeName || 'Not graded yet' }}</div>
            <div class="wp-gd-pass">{{ gradeNow.passed === true ? 'Passed' : gradeNow.passed === false ? 'Not passed' : 'Not confirmed yet' }}</div>
          </div>
          <q-space />
          <q-btn flat round dense size="sm" icon="close" aria-label="Close" @click="gradeOpen = false" />
        </div>
        <div class="wp-gd-lines">
          <div v-if="gradeNow.photoMatch"><q-icon name="photo_camera" />Photo match: {{ gradeNow.photoMatch }}</div>
          <div v-if="gradeNow.missing" class="is-warn"><q-icon name="error_outline" />{{ plural(gradeNow.missing, 'question') }} to answer</div>
          <div v-if="latestRun && !runFinished"><q-icon name="hourglass_top" />Updates when the analysis finishes</div>
          <div v-else-if="!gradeNow.grade && gradeNow.lastGrade && !gradeNow.missing" class="is-warn"><q-icon name="rate_review" />Last grade shown: the new results need review</div>
        </div>
        <div v-if="gradeNow.summary" class="wp-gd-summary">{{ gradeNow.summary }}</div>
        <q-btn v-if="step !== 'questions' && !steps[ORDER.indexOf('questions')].locked" flat dense no-caps color="primary" icon="quiz" label="Open the questionnaire" class="q-mt-xs" @click="go('questions')" />
      </div>
    </aside>

    <!-- Back / next: the next button does the step's work (create, upload, save, start) before moving on -->
    <div class="wp-ob-footer">
      <q-btn v-if="index > 0" flat no-caps icon="arrow_back" :label="`Back: ${steps[index - 1].label}`" :disable="busy" @click="go(steps[index - 1].key)" />
      <q-space />
      <span v-if="nextHint" class="text-caption text-grey-6 q-mr-sm gt-xs">{{ nextHint }}</span>
      <q-btn color="primary" unelevated no-caps :icon-right="index === steps.length - 1 ? 'check' : 'arrow_forward'"
        :label="nextLabel" :loading="busy" :disable="!canNext" @click="next" />
    </div>
  </div>
</template>

<script setup>
import { ref, reactive, computed, watch, onMounted, onBeforeUnmount } from 'vue'
import { useRouter } from 'vue-router'
import { useQuasar } from 'quasar'
import { api } from '../lib.js'
import { gradingProgress } from '../gradingProgress.js'
import { onDataChanged } from '../dataChanged.js'
import OnboardingStepper from '../components/OnboardingStepper.vue'
import ShirtDetailsStep from '../components/onboarding/ShirtDetailsStep.vue'
import ShirtPhotosStep from '../components/onboarding/ShirtPhotosStep.vue'
import ImageSelectionStep from '../components/onboarding/ImageSelectionStep.vue'
import GradingPanel from '../components/GradingPanel.vue'
import RunPage from './RunPage.vue'
import ReportBuilderPage from './ReportBuilderPage.vue'

// id: absent on /shirts/new; step: which tab of the setup is open.
const props = defineProps({ id: String, step: String })
const router = useRouter()
const $q = useQuasar()

const shirt = ref(null)
const runs = ref([])
const stepRef = ref(null)
const busy = ref(false)

const latestRun = computed(() => runs.value.reduce((a, r) => (!a || r.id > a.id ? r : a), null))
const runFinished = computed(() => ['Completed', 'Failed'].includes(latestRun.value?.status))
const hasPhotos = computed(() => (shirt.value?.images?.length ?? 0) > 0)

const ORDER = ['details', 'photos', 'images', 'questions', 'result', 'grading', 'report']
const step = computed(() => (ORDER.includes(props.step) ? props.step : 'details'))
const index = computed(() => ORDER.indexOf(step.value))

// Live status from the step that's open (what's typed or chosen but not saved yet). The other steps use saved data.
const live = reactive({ details: null, photos: null, grading: null, images: null })
watch(() => props.step, (s, old) => {
  // Leaving a step: forget its unsaved state, and refresh what was saved.
  if (old === 'details') live.details = null
  if (old === 'photos') live.photos = null
  if (old === 'images') live.images = null
  if (old === 'grading' || old === 'questions') { if (live.grading?.loaded) grading.value = { ...live.grading, dirty: false }; live.grading = null; setTimeout(loadGrading, 1500) }
  if (s === 'report' || old === 'report') loadReport()
  if (s === 'result' || s === 'images') loadGrading()
})

// The side drawer's grade: live from the Grading step while it's open, otherwise the saved one.
// A panel still loading (nothing to show yet) never blanks the drawer: the last saved grade stays until a new one comes.
const gradeNow = computed(() => (live.grading?.loaded ? live.grading : grading.value ?? live.grading))
// The grade to show: the current one, or while it can't be given for now (new results to review) the latest one.
const shownGrade = computed(() => gradeNow.value?.grade ?? gradeNow.value?.lastGrade ?? null)
const gradeTone = computed(() => (gradeNow.value?.passed === true ? 'is-pass' : gradeNow.value?.passed === false ? 'is-fail' : ''))
const gradeOpen = ref(localStorage.getItem('wp-grade-drawer') !== 'closed')
watch(gradeOpen, (v) => localStorage.setItem('wp-grade-drawer', v ? 'open' : 'closed'))

// The details the grading pre-checks need.
const REQUIRED = [['club', 'club or country'], ['season', 'season'], ['kitType', 'kit'], ['playerName', 'player']]
const savedMissing = computed(() => REQUIRED.filter(([k]) => !String(shirt.value?.[k] ?? '').trim()).map(([, l]) => l))
const plural = (n, one, many = one + 's') => `${n} ${n === 1 ? one : many}`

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
      ? { done: false, busy: true, hint: g?.lastGrade ? `Grade ${g.lastGrade} · waiting for results` : 'Waiting for results' }
    : run?.status === 'Failed' ? { done: false, attention: true, hint: 'Results failed' }
    : !g?.loaded ? { done: false, hint: shirt.value ? 'Not started' : '' }
    : g.dirty ? { done: !!g.grade, busy: true, hint: 'Saving…' }
    : g.missing ? { done: false, attention: true, hint: `${plural(g.missing, 'question')} to answer` }
    : g.grade ? { done: true, hint: `Grade ${g.grade}` }
    : { done: false, attention: true, hint: g.lastGrade ? `Grade ${g.lastGrade} · needs review` : 'Needs review' }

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

  return [
    { key: 'details', label: 'Shirt Details', locked: false, ...details,
      blurb: 'Tell us about the shirt: club, season, kit, player and number.' },
    { key: 'photos', label: 'Shirt Photos', locked: !shirt.value, lockedHint: 'Save the shirt details first', ...photoStep,
      blurb: 'Upload reference photos of the shirt from every side.' },
    { key: 'images', label: 'Image Selection', locked: !hasPhotos.value, lockedHint: 'Add photos of the shirt first', ...imageStep,
      blurb: 'Pick the match photos to search for the games this shirt was worn in.' },
    { key: 'questions', label: 'Questionnaire', locked: !shirt.value, lockedHint: 'Save the shirt details first', ...questionStep,
      blurb: 'Answer the inspection questions: pre-checks, condition, provenance and signature.' },
    { key: 'result', label: 'Result', locked: !ran, lockedHint: 'Start an analysis first', ...resultStep,
      blurb: 'Where the shirt was worn, and the evidence behind it.' },
    { key: 'grading', label: 'Grading', locked: !ran, lockedHint: 'Start an analysis first', ...gradeStep,
      blurb: 'Check the photo match from the results and the grade it gives with your answers.' },
    { key: 'report', label: 'Report', locked: run?.status !== 'Completed', lockedHint: 'Available once the analysis is complete', ...reportStep,
      blurb: 'Check the grade and the final report, sign it and generate the documents.' },
  ]
})
// Steps before the current one are always open, so you can step back to any of them.
const stepsForBar = computed(() => steps.value.map((s, i) => (i < index.value ? { ...s, locked: false } : s)))
const current = computed(() => steps.value[index.value])

// The next button's wording and whether it can be pressed, per step.
const nextLabel = computed(() => ({
  details: shirt.value ? 'Save & Continue' : 'Create Shirt & Continue',
  photos: stepRef.value?.hasPending ? 'Upload & Continue' : 'Continue',
  images: live.images?.chosen || !latestRun.value ? 'Start Analysis' : 'Continue',
  questions: 'Continue',
  result: 'Continue To Grading',
  grading: 'Build The Report',
  report: 'Finish',
}[step.value]))
const canNext = computed(() => {
  // The grading pre-checks need club, season, kit and player, so the shirt can't move on without them.
  if (step.value === 'details') return (live.details?.missing ?? savedMissing.value).length === 0
  if (step.value === 'photos') return hasPhotos.value || !!stepRef.value?.hasPending
  if (step.value === 'images') return !!stepRef.value?.ready || !!latestRun.value
  if (step.value === 'questions') return !!latestRun.value
  if (step.value === 'result' || step.value === 'grading') return latestRun.value?.status === 'Completed'
  return true
})
const nextHint = computed(() => {
  if (step.value === 'details' && !canNext.value) return `Fill in the ${(live.details?.missing ?? savedMissing.value).join(', ')} to continue`
  if (step.value === 'photos' && !canNext.value) return 'Add at least one photo to continue'
  if (step.value === 'images' && !canNext.value) return 'Choose photos or a saved set'
  if (step.value === 'questions' && !canNext.value) return 'Start an analysis in Image Selection to see the result'
  if (step.value === 'result' && runFinished.value === false && latestRun.value) return 'The analysis is still running — answer the questionnaire meanwhile'
  if (step.value === 'grading' && !canNext.value) return 'The report opens once the analysis is complete'
  if (step.value === 'result' && latestRun.value?.status === 'Failed') return 'This analysis failed: go back to Image Selection to try again'
  return ''
})

function go(key, shirtId = shirt.value?.id) {
  if (!shirtId) return
  router.push(`/shirts/${shirtId}/setup/${key}`)
}

async function next() {
  busy.value = true
  try {
    switch (step.value) {
      case 'details': {
        const id = await stepRef.value.submit()
        if (!shirt.value) { await router.replace(`/shirts/${id}/setup/photos`); return }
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
        return go('questions')
      case 'questions':
        if (stepRef.value?.dirty) await stepRef.value.save()
        return go(latestRun.value ? 'result' : 'images')
      case 'result':
        return go('grading')
      case 'grading':
        if (stepRef.value?.dirty) await stepRef.value.save()
        return go('report')
      case 'report':
        $q.notify({ type: 'positive', icon: 'check', message: 'Shirt set up' })
        return router.push(`/shirts/${shirt.value.id}`)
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
      lastGrade: r?.lastGrade ?? null, lastGradeName: r?.lastGradeName ?? null, resultsPending: !!r?.resultsPending }
  } catch { grading.value = null }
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
    // The run just finished: the open grading panel picks up its photo match too (never over unsaved answers).
    if (wasRunning && (step.value === 'grading' || step.value === 'questions') && !stepRef.value?.dirty) stepRef.value?.reload?.()
  }
}
onBeforeUnmount(() => clearTimeout(runTimer))

// A step that isn't unlocked yet (an old link, a refresh) falls back to the furthest one that is.
watch([steps, () => props.step], () => {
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
    if (props.step === 'report' || report.value) loadReport()
  })
})
onBeforeUnmount(() => { window.removeEventListener('resize', measureHeader); stopSync?.() })
</script>
