<template>
  <q-card class="wp-ob-card">
    <q-card-section class="wp-ob-head">
      <span class="wp-sec-icon q-mr-md"><q-icon name="image_search" /></span>
      <div class="col">
        <div class="wp-ob-title">Library Images</div>
        <div class="wp-ob-sub">Choose the match photos to search. The games should all be from the same season as the shirt. We'll read the shirt and check every candidate for you.</div>
      </div>
    </q-card-section>

    <q-card-section class="q-pt-none">
      <!-- The button sits on the same line as the message, except on narrow screens -->
      <q-banner v-if="latestRun" rounded dense :inline-actions="$q.screen.gt.sm" class="q-mb-md wp-ob-note">
        <template #avatar><q-icon name="history" color="primary" /></template>
        <template v-if="samePhotos">
          These are the photos searched for Results #{{ latestRun.id }} ({{ latestRun.status.toLowerCase() }}).
          Continue to go back to the results, or choose other photos to start a new search.
        </template>
        <template v-else>
          This shirt already has an analysis (Results #{{ latestRun.id }}, {{ latestRun.status.toLowerCase() }}).
          Starting another one searches the photos chosen below.
        </template>
        <template v-if="finishedRun && samePhotos && !willRun" #action>
          <q-btn flat dense no-caps color="primary" no-wrap class="text-no-wrap" icon="replay" label="Search These Photos Again" @click="runAgain">
            <q-tooltip max-width="260px">Starts a new analysis of the same photos, e.g. after changing the shirt's photos or a photo's view. Photos that haven't changed are reused for free.</q-tooltip>
          </q-btn>
        </template>
      </q-banner>

      <q-btn-toggle v-model="source" @update:model-value="touched = true" spread no-caps unelevated toggle-color="primary" color="white" text-color="grey-7"
        class="wp-view-toggle q-mb-md" :options="[
          { label: 'Upload Your Own Photos', value: 'upload', icon: 'cloud_upload' },
          { label: 'Use A Saved Set', value: 'existing', icon: 'photo_library' }]" />

      <div v-if="source === 'upload'">
        <div class="text-weight-medium q-mb-sm" :class="{ 'wp-required-label': needsPhotos }">Match Photos</div>
        <div :class="{ 'wp-invalid': v.error('matchFiles') }">
          <MatchPhotoPicker v-model="matchFiles" confirm />
        </div>
        <div v-if="v.error('matchFiles')" class="wp-error-text"><q-icon name="error" size="18px" />{{ v.message('matchFiles') }}</div>
        <div v-if="uploadProgress !== null" class="q-mt-md">
          <div class="text-caption text-grey-7 q-mb-xs">{{ uploadStage }}</div>
          <q-linear-progress :value="uploadProgress" color="primary" rounded size="8px" />
        </div>
      </div>
      <div v-else>
        <q-select class="wp-field" :class="{ 'wp-required': needsPhotos }" outlined v-model="libraryId" :options="libraries"
          :error="v.error('libraryId')" :error-message="v.message('libraryId')" @update:model-value="touched = true; v.touch('libraryId')" option-value="id" option-label="name"
          emit-value map-options label="Saved Photo Set" />
        <div v-if="!libraries.length" class="text-caption text-grey-5 q-mt-sm">
          No saved sets yet — switch to “Upload your own photos”.
        </div>
        <LibraryPhotoViews :library-id="libraryId" />
      </div>

      <q-select class="wp-field wp-required q-mt-md" outlined v-model="model" :options="AI_MODELS"
        :error="v.error('model')" :error-message="v.message('model')" emit-value map-options label="AI Model"
        hint="Used to study the shirt, check each candidate in detail and write the summary.">
        <template #option="scope">
          <q-item v-bind="scope.itemProps">
            <q-item-section>
              <q-item-label>{{ scope.opt.label }}</q-item-label>
              <q-item-label caption>{{ scope.opt.caption }}</q-item-label>
            </q-item-section>
          </q-item>
        </template>
      </q-select>

      <q-expansion-item dense dense-toggle icon="tune" label="Advanced" class="q-mt-md wp-panel rounded-borders">
        <div class="q-pa-sm">
          <q-toggle v-model="economy" color="primary" label="Economy Mode (On By Default)" />
          <div class="text-caption text-grey-5 q-ml-sm">
            {{ economy ? 'Cheaper batch processing; can take minutes to a few hours, good for overnight runs.' : 'Full analysis of every candidate, results in minutes. Best for most sets.' }}
          </div>
          <q-input v-model.number="costCap" type="number" min="0" step="1" outlined clearable class="wp-field q-mt-md"
            :error="v.error('costCap')" :error-message="v.message('costCap')" @blur="v.touch('costCap')"
            label="Stop At This Cost (US $, Optional)" prefix="$"
            hint="When the run has spent this much, it stops scanning and comparing and writes the summary from what it has." />
        </div>
      </q-expansion-item>

      <!-- What it's likely to cost: from the number of photos and the mode chosen -->
      <div v-if="estimate" class="wp-estimate q-mt-md">
        <q-icon name="payments" class="q-mr-sm" />
        <div>
          <div>Estimated cost: <b>{{ dollars(estimate.low) }} to {{ dollars(estimate.high) }}</b> for {{ estimatePhotos }} photo{{ estimatePhotos === 1 ? '' : 's' }}</div>
          <div class="text-caption text-grey-6">
            A rough guide: it depends on how many players in your kit the photos show. Photos checked in earlier runs of this shirt are reused for free.
            <span v-if="costCap"> Capped at {{ dollars(Number(costCap)) }}.</span>
          </div>
        </div>
      </div>
    </q-card-section>
  </q-card>
</template>

<script setup>
import { ref, computed, watch, nextTick, onMounted, onBeforeUnmount } from 'vue'
import { useQuasar } from 'quasar'
import { api } from '../../services/api.js'
import { checkPhotosBeforeRun } from '../../utils/shirtPhotos.js'
import { uploadPhotoSet, photoSetLabel, estimateRunCost, dollars, AI_MODELS, DEFAULT_AI_MODEL } from '../../utils/lib.js'
import MatchPhotoPicker from '../MatchPhotoPicker.vue'
import LibraryPhotoViews from '../LibraryPhotoViews.vue'
import { useValidation, required, minNumber } from '../../composables/validation.js'

const props = defineProps({ shirt: { type: Object, required: true }, latestRun: { type: Object, default: null } })

const libraries = ref([])
const libraryId = ref(null)
const source = ref('upload')
const matchFiles = ref([]) // [{ file, path, top, event }] from MatchPhotoPicker
const economy = ref(true)
const model = ref(DEFAULT_AI_MODEL)
const costCap = ref(null)
const uploadProgress = ref(null)
const uploadStage = ref('')

const estimatePhotos = computed(() => (source.value === 'upload' ? matchFiles.value.length
  : libraries.value.find((l) => l.id === libraryId.value)?.imageCount ?? 0))
const estimate = computed(() => estimateRunCost(estimatePhotos.value, economy.value, model.value))
const hasChoice = computed(() => (source.value === 'upload' ? matchFiles.value.length > 0 : !!libraryId.value))

// Coming back after an analysis: the photos it searched are shown again, with the settings it used. They only start a
// new (paid) analysis when something is changed, the last one failed, or it's asked for; otherwise Next goes to the results.
const touched = ref(false)     // the photos were chosen by hand here, so they are left alone
const rerun = ref(false)       // Search These Photos Again was clicked
const usedSettings = ref(null) // { model, economy } as restored
const finishedRun = computed(() => ['Completed', 'Failed'].includes(props.latestRun?.status))
const samePhotos = computed(() => !!props.latestRun && source.value === 'existing' && libraryId.value === props.latestRun.libraryId)
const settingsChanged = computed(() => !!usedSettings.value && (usedSettings.value.model !== model.value || usedSettings.value.economy !== economy.value))
// Whether Next starts an analysis.
const willRun = computed(() => hasChoice.value
  && (!samePhotos.value || rerun.value || (finishedRun.value && (settingsChanged.value || props.latestRun.status === 'Failed'))))
watch([() => props.latestRun?.id, libraries], () => {
  const run = props.latestRun
  if (!run || touched.value || matchFiles.value.length || !libraries.value.some((l) => l.id === run.libraryId)) return
  source.value = 'existing'
  libraryId.value = run.libraryId
  economy.value = run.economy
  if (AI_MODELS.some((m) => m.value === run.model)) model.value = run.model
  usedSettings.value = { model: model.value, economy: economy.value }
})
async function runAgain() {
  rerun.value = true
  await nextTick()
  emit('start')
}

// Photos to search are required for the first analysis; once the shirt has results, leaving them empty just carries
// on with those. The model is always required, and a cost limit, if given, must be more than nothing.
const needsPhotos = computed(() => !props.latestRun)
const v = useValidation(() => ({ matchFiles: matchFiles.value, libraryId: libraryId.value, model: model.value, costCap: costCap.value }), () => ({
  matchFiles: source.value === 'upload' && needsPhotos.value ? [required('', 'Add match photos to search, or switch to a saved set')] : [],
  libraryId: source.value === 'existing' && needsPhotos.value ? [required('', 'Choose a saved photo set, or switch to uploading photos')] : [],
  model: [required('AI model')],
  costCap: [minNumber(0.01, 'Enter an amount above $0, or leave it blank for no limit')],
}))
// Errors from a previous check would point at the wrong field once the source is switched.
watch(source, () => v.reset())

onMounted(async () => {
  libraries.value = (await api.get('/api/libraries')).sort((a, b) => a.name.localeCompare(b.name))
  if (libraries.value.length === 1 && !libraryId.value) libraryId.value = libraries.value[0].id
})

// Uploads the chosen photos (if any), starts the analysis and returns the new run's id. Null when it was called off at
// the warning that the shirt's own photos have changed.
const $q = useQuasar()
async function submit() {
  const go = await checkPhotosBeforeRun($q, props.shirt.id)
  if (!go) { rerun.value = false; return null }
  let libId = libraryId.value
  if (source.value === 'upload') {
    try {
      ;({ id: libId } = await uploadPhotoSet(`${props.shirt.title} — ${photoSetLabel(matchFiles.value)}`, matchFiles.value,
        (p, msg) => { uploadProgress.value = p; uploadStage.value = msg }))
    } finally { uploadProgress.value = null }
  }
  const { id } = await api.post('/api/runs', { shirtId: Number(props.shirt.id), libraryId: libId, economy: economy.value, model: model.value,
    costCapUsd: Number(costCap.value) > 0 ? Number(costCap.value) : null, reanalyse: go.reanalyse })
  return id
}
// status: what's chosen. start: start the analysis now, as Next would.
const emit = defineEmits(['status', 'start'])
watch([source, () => matchFiles.value.length, libraryId, estimatePhotos, willRun], () =>
  emit('status', { chosen: estimatePhotos.value, source: source.value, willRun: willRun.value }), { immediate: true })
onBeforeUnmount(() => emit('status', { chosen: 0 }))
// ready: there are photos to start an analysis with (not just the last one's, shown again).
// validate: shows every field's error (Next calls it) and returns whether the analysis can start.
defineExpose({ submit, ready: willRun, validate: v.validate })
</script>
