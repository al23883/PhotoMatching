<template>
  <q-card class="wp-ob-card">
    <q-card-section class="wp-ob-head">
      <span class="wp-sec-icon q-mr-md"><q-icon name="image_search" /></span>
      <div class="col">
        <div class="wp-ob-title">Library Images</div>
        <div class="wp-ob-sub">Choose the match photos to search. We'll read the shirt and check every candidate for you.</div>
      </div>
    </q-card-section>

    <q-card-section class="q-pt-none">
      <q-banner v-if="latestRun" rounded dense class="q-mb-md wp-ob-note">
        <template #avatar><q-icon name="history" color="primary" /></template>
        This shirt already has an analysis (Results #{{ latestRun.id }}, {{ latestRun.status.toLowerCase() }}).
        Starting another one searches a new set of photos.
      </q-banner>

      <q-btn-toggle v-model="source" spread no-caps unelevated toggle-color="primary" color="white" text-color="grey-7"
        class="wp-view-toggle q-mb-md" :options="[
          { label: 'Upload Your Own Photos', value: 'upload', icon: 'cloud_upload' },
          { label: 'Use A Saved Set', value: 'existing', icon: 'photo_library' }]" />

      <div v-if="source === 'upload'">
        <MatchPhotoPicker v-model="matchFiles" />
        <div v-if="uploadProgress !== null" class="q-mt-md">
          <div class="text-caption text-grey-7 q-mb-xs">{{ uploadStage }}</div>
          <q-linear-progress :value="uploadProgress" color="primary" rounded size="8px" />
        </div>
      </div>
      <div v-else>
        <q-select class="wp-field" outlined v-model="libraryId" :options="libraries" option-value="id" option-label="name"
          emit-value map-options label="Saved Photo Set" />
        <div v-if="!libraries.length" class="text-caption text-grey-5 q-mt-sm">
          No saved sets yet — switch to “Upload your own photos”.
        </div>
      </div>

      <q-select class="wp-field q-mt-md" outlined v-model="model" :options="AI_MODELS" emit-value map-options label="AI Model"
        hint="Used to study the shirt, check each candidate in detail and write the report.">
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
          <q-input v-model.number="costCap" type="number" min="0" step="1" dense outlined clearable class="wp-field q-mt-md"
            label="Stop At This Cost (US $, Optional)" prefix="$"
            hint="When the run has spent this much, it stops scanning and comparing and writes the report from what it has." />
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
import { ref, computed, watch, onMounted, onBeforeUnmount } from 'vue'
import { api, uploadPhotoSet, photoSetLabel, estimateRunCost, dollars, AI_MODELS, DEFAULT_AI_MODEL } from '../../lib.js'
import MatchPhotoPicker from '../MatchPhotoPicker.vue'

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
const ready = computed(() => (source.value === 'upload' ? matchFiles.value.length > 0 : !!libraryId.value))

onMounted(async () => {
  libraries.value = (await api.get('/api/libraries')).sort((a, b) => a.name.localeCompare(b.name))
  if (libraries.value.length === 1) libraryId.value = libraries.value[0].id
})

// Uploads the chosen photos (if any), starts the analysis and returns the new run's id.
async function submit() {
  let libId = libraryId.value
  if (source.value === 'upload') {
    try {
      ;({ id: libId } = await uploadPhotoSet(`${props.shirt.title} — ${photoSetLabel(matchFiles.value)}`, matchFiles.value,
        (p, msg) => { uploadProgress.value = p; uploadStage.value = msg }))
    } finally { uploadProgress.value = null }
  }
  const { id } = await api.post('/api/runs', { shirtId: Number(props.shirt.id), libraryId: libId, economy: economy.value, model: model.value,
    costCapUsd: Number(costCap.value) > 0 ? Number(costCap.value) : null })
  return id
}
const emit = defineEmits(['status'])
watch([source, () => matchFiles.value.length, libraryId, estimatePhotos], () =>
  emit('status', { chosen: estimatePhotos.value, source: source.value }), { immediate: true })
onBeforeUnmount(() => emit('status', { chosen: 0 }))
defineExpose({ submit, ready })
</script>
