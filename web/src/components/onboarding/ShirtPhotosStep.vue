<template>
  <q-card class="wp-ob-card">
    <q-card-section class="wp-ob-head">
      <span class="wp-sec-icon q-mr-md"><q-icon name="photo_library" /></span>
      <div class="col">
        <div class="wp-ob-title">Shirt Photos</div>
        <div class="wp-ob-sub">
          Sharp, evenly lit photos of the front, back, both sides and close-ups of the name, number, badge, sponsor and any marks.
          Click a photo to crop it to just the shirt.
        </div>
      </div>
    </q-card-section>

    <q-card-section class="q-pt-none">
      <div class="row items-center q-gutter-sm q-mb-md">
        <q-select dense outlined v-model="uploadView" :options="views" :option-label="viewLabel" label="View" style="width: 190px" options-dense />
        <q-btn color="primary" unelevated icon="add_photo_alternate" label="Add Photos" @click="fileInput.click()" />
        <input ref="fileInput" type="file" accept="image/*" multiple hidden @change="queuePhotos" />
      </div>

      <!-- Chosen photos wait here so they can be cropped before they're uploaded -->
      <div v-if="pending.length" class="wp-pending">
        <div class="row items-center q-mb-sm">
          <q-icon name="schedule_send" color="primary" size="20px" class="q-mr-sm" />
          <div class="text-weight-bold">Ready To Upload ({{ pending.length }})</div>
          <q-space />
          <q-btn flat dense no-caps icon="close" label="Clear" class="q-mr-xs" :disable="uploading" @click="clearPending" />
          <q-btn color="primary" unelevated dense no-caps icon="upload" class="q-px-md" :loading="uploading"
            :label="`Upload ${pending.length} Photo${pending.length === 1 ? '' : 's'}`" @click="uploadPending" />
        </div>
        <div class="wp-pending-grid">
          <div v-for="(p, i) in pending" :key="p.key" class="wp-pending-item">
            <img :src="p.url" alt="" @click="cropIndex = i" />
            <q-badge v-if="p.cropped" color="primary" label="Cropped" class="wp-pending-badge" />
            <div class="wp-pending-actions">
              <q-select v-model="p.view" :options="views" :option-label="viewLabel" dense borderless options-dense class="wp-pending-view" />
              <q-btn flat dense round size="sm" icon="crop" @click="cropIndex = i"><q-tooltip>Crop</q-tooltip></q-btn>
              <q-btn flat dense round size="sm" icon="close" color="negative" @click="removePending(i)"><q-tooltip>Don't Upload This One</q-tooltip></q-btn>
            </div>
          </div>
        </div>
      </div>
      <PhotoCropper :file="cropIndex !== null ? pending[cropIndex]?.file : null" title="Crop Shirt Photo"
        @done="cropped" @cancel="cropIndex = null" />

      <!-- Photo check: size, sharpness, lighting and missing views, measured in code (no AI cost) -->
      <div v-if="photoAdvice.length" class="wp-photo-advice q-mb-md">
        <div class="row items-center q-mb-xs">
          <q-icon name="tips_and_updates" color="warning" size="20px" class="q-mr-sm" />
          <div class="text-weight-bold">Better Photos Mean Better Matching</div>
        </div>
        <ul class="q-my-none q-pl-lg">
          <li v-for="(a, i) in photoAdvice" :key="i" class="text-body2">{{ a }}</li>
        </ul>
      </div>

      <div class="row q-col-gutter-sm">
        <div v-for="img in images" :key="img.id" class="col-6 col-sm-4 col-md-3 col-lg-2">
          <div class="wp-photo-tile" style="position: relative">
            <q-badge v-if="img.id === defaultImageId" color="primary" label="Thumbnail" style="position: absolute; top: 6px; left: 6px; z-index: 1" />
            <q-badge v-if="problemsFor(img.id).length" color="warning" text-color="black" style="position: absolute; top: 6px; right: 6px; z-index: 1">
              <q-icon name="warning" size="14px" class="q-mr-xs" />Check
              <q-tooltip max-width="280px"><div v-for="(p, k) in problemsFor(img.id)" :key="k">{{ p }}</div></q-tooltip>
            </q-badge>
            <q-img :src="`/api/shirt-images/${img.id}/file`" ratio="1" fit="contain" class="wp-photo-tile-img" />
            <div class="row items-center q-px-sm q-py-xs">
              <span class="text-caption text-weight-medium">{{ viewLabel(img.view) }}</span>
              <q-space />
              <q-btn flat dense round size="sm" :icon="img.id === defaultImageId ? 'star' : 'star_border'"
                :color="img.id === defaultImageId ? 'primary' : 'grey-7'" @click="makeDefault(img)">
                <q-tooltip>{{ img.id === defaultImageId ? 'This photo is the shirt’s thumbnail' : 'Use as the shirt’s thumbnail' }}</q-tooltip>
              </q-btn>
              <q-btn flat dense round size="sm" icon="close" @click="removeImage(img)"><q-tooltip>Remove photo</q-tooltip></q-btn>
            </div>
          </div>
        </div>
        <div v-if="!images.length && !pending.length" class="col-12">
          <div class="wp-ob-empty">
            <q-icon name="add_a_photo" size="40px" />
            <div class="text-weight-bold q-mt-sm">No photos yet</div>
            <div class="text-caption">Add at least one photo of the shirt to continue.</div>
          </div>
        </div>
      </div>
    </q-card-section>
  </q-card>
</template>

<script setup>
import { ref, computed, watch, onMounted, onBeforeUnmount } from 'vue'
import { useQuasar } from 'quasar'
import { api, views, viewLabel, dialogButtons } from '../../lib.js'
import PhotoCropper from '../PhotoCropper.vue'

const props = defineProps({ shirt: { type: Object, required: true } })
const emit = defineEmits(['changed', 'status'])
const $q = useQuasar()

const images = computed(() => props.shirt.images ?? [])
const uploadView = ref('Front')
const fileInput = ref(null)
const uploading = ref(false)

// ---- Choose, optionally crop, then upload ----
const pending = ref([]) // [{ key, file, url, view, cropped }]
const cropIndex = ref(null)
function queuePhotos(e) {
  for (const file of e.target.files) {
    if (!file.type.startsWith('image/')) continue
    pending.value.push({ key: `${file.name}-${file.size}-${Math.random()}`, file, url: URL.createObjectURL(file), view: uploadView.value, cropped: false })
  }
  e.target.value = ''
  if (pending.value.length === 1) cropIndex.value = 0
}
function cropped(file) {
  const p = pending.value[cropIndex.value]
  if (p && file !== p.file) {
    URL.revokeObjectURL(p.url)
    Object.assign(p, { file, url: URL.createObjectURL(file), cropped: true })
  }
  cropIndex.value = null
}
function removePending(i) {
  URL.revokeObjectURL(pending.value[i].url)
  pending.value.splice(i, 1)
}
function clearPending() {
  pending.value.forEach((p) => URL.revokeObjectURL(p.url))
  pending.value = []
}
onBeforeUnmount(() => { clearPending(); emit('status', { pending: 0 }) })
watch(() => pending.value.length, (n) => emit('status', { pending: n }), { immediate: true })

async function uploadPending() {
  if (!pending.value.length) return
  uploading.value = true
  try {
    // One request per view, so each photo keeps the view chosen for it.
    const byView = {}
    for (const p of pending.value) (byView[p.view] ??= []).push(p.file)
    for (const [view, files] of Object.entries(byView)) {
      const fd = new FormData()
      fd.append('view', view)
      files.forEach((f) => fd.append('files', f))
      await api.upload(`/api/shirts/${props.shirt.id}/images`, fd)
    }
    const n = pending.value.length
    clearPending()
    $q.notify({ type: 'positive', icon: 'check', message: `${n} photo${n === 1 ? '' : 's'} added` })
  } finally { uploading.value = false }
  emit('changed')
  checkPhotos()
}

// ---- Existing photos ----
const defaultImageId = computed(() => images.value.find((i) => i.isDefault)?.id ?? images.value[0]?.id)
async function makeDefault(img) {
  if (img.id === defaultImageId.value && img.isDefault) return
  await api.post(`/api/shirt-images/${img.id}/default`)
  images.value.forEach((i) => { i.isDefault = i.id === img.id })
}
function removeImage(img) {
  $q.dialog({ title: 'Remove Photo?', ...dialogButtons('Remove', 'delete', 'negative') })
    .onOk(async () => { await api.del(`/api/shirt-images/${img.id}`); emit('changed'); checkPhotos() })
}

// ---- Photo quality check ----
const photoCheck = ref(null)
const problemsFor = (id) => photoCheck.value?.photos.find((p) => p.imageId === id)?.problems ?? []
const photoAdvice = computed(() => {
  const c = photoCheck.value
  if (!c || !images.value.length) return []
  const flagged = c.photos.filter((p) => p.problems.length).length
  return [
    ...(flagged ? [`${flagged} photo${flagged === 1 ? ' has' : 's have'} something to fix: look for the Check badge.`] : []),
    ...c.missingViews.map((v) => `Add ${v.charAt(0).toLowerCase()}${v.slice(1)}`),
  ]
})
async function checkPhotos() {
  try { photoCheck.value = await api.get(`/api/shirts/${props.shirt.id}/photo-check`) } catch { photoCheck.value = null }
}
onMounted(checkPhotos)

// Called by the wizard's Next button: anything still waiting is uploaded first.
async function submit() {
  if (pending.value.length) await uploadPending()
}
defineExpose({ submit, hasPending: computed(() => pending.value.length > 0) })
</script>
