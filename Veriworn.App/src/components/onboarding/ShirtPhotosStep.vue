<template>
  <q-card class="wp-ob-card">
    <q-card-section class="wp-ob-head">
      <span class="wp-sec-icon q-mr-md"><q-icon name="photo_library" /></span>
      <div class="col">
        <div class="wp-ob-title wp-required-label">Shirt Photos</div>
        <div class="wp-ob-sub">
          Sharp, evenly lit photos of the front, back, both sides and close-ups of the name, number, badge, sponsor and any marks.
          Click a photo to crop it to just the shirt.
        </div>
      </div>
    </q-card-section>

    <!-- Photos can be dropped anywhere on this card, as well as chosen with Add Photos -->
    <q-card-section class="q-pt-none wp-drop" :class="{ 'is-over': dragOver, 'wp-invalid': photosError }"
      @dragenter.prevent="dragEnter" @dragover.prevent @dragleave="dragLeave" @drop.prevent="dropped">
      <div v-if="dragOver" class="wp-drop-veil">
        <q-icon name="file_upload" size="40px" />
        <div class="text-weight-bold q-mt-sm">Drop photos to add them</div>
      </div>
      <div class="row items-center q-mb-md" style="gap: 12px">
        <q-select outlined v-model="uploadView" :options="views" :option-label="viewLabel" label="View" style="width: 190px" options-dense />
        <q-btn color="primary" unelevated no-caps icon="add_photo_alternate" label="Add Photos" @click="fileInput.click()" />
        <input ref="fileInput" type="file" accept="image/*" multiple hidden @change="queuePhotos" />
        <span class="text-caption text-grey-7 gt-xs">or drag and drop photos here</span>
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
            <q-badge v-if="pendingThumb === p.key" color="primary" label="Thumbnail" class="wp-pending-thumb" />
            <div class="wp-pending-actions">
              <q-select v-model="p.view" :options="views" :option-label="viewLabel" dense borderless options-dense class="wp-pending-view" />
              <q-btn flat dense round size="sm" :icon="pendingThumb === p.key ? 'star' : 'star_border'" :color="pendingThumb === p.key ? 'primary' : 'grey-7'"
                @click="thumbKey = p.key"><q-tooltip>{{ pendingThumb === p.key ? 'This photo will be the shirt’s thumbnail' : 'Use as the shirt’s thumbnail' }}</q-tooltip></q-btn>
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
          <div class="text-weight-bold">Photo Check: Worth Fixing</div>
        </div>
        <ul class="q-my-none q-pl-lg">
          <li v-for="(a, i) in photoAdvice" :key="i" class="text-body2">{{ a }}</li>
        </ul>
      </div>

      <div class="row q-col-gutter-sm">
        <div v-for="img in images" :key="img.id" class="col-6 col-sm-4 col-md-3 col-lg-2">
          <div class="wp-photo-tile" style="position: relative">
            <q-badge v-if="img.id === defaultImageId" color="primary" label="Thumbnail" style="position: absolute; top: 6px; left: 6px; z-index: 1" />
            <q-badge v-if="problemsFor(img.id).length" color="warning" text-color="white" style="position: absolute; top: 6px; right: 6px; z-index: 1">
              <q-icon name="warning" size="14px" class="q-mr-xs" />Check
              <q-tooltip max-width="280px"><div v-for="(p, k) in problemsFor(img.id)" :key="k">{{ p }}</div></q-tooltip>
            </q-badge>
            <q-img :src="apiUrl(`/api/shirt-images/${img.id}/file`)" ratio="1" fit="contain" class="wp-photo-tile-img" />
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
            <div class="text-caption">Drag photos here, or click Add Photos. Add at least one photo of the shirt to continue.</div>
          </div>
        </div>
      </div>
      <div v-if="photosError" class="wp-error-text"><q-icon name="error" size="18px" />Add at least one photo of the shirt to continue.</div>
    </q-card-section>
  </q-card>
</template>

<script setup>
import { apiUrl } from '../../stores/companyAddress.js'
import { ref, computed, watch, onMounted, onBeforeUnmount } from 'vue'
import { useQuasar } from 'quasar'
import { api } from '../../services/api.js'
import { views, viewLabel, dialogButtons } from '../../utils/lib.js'
import { removalWarning } from '../../utils/shirtPhotos.js'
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
function queueFiles(files) {
  let skipped = 0
  for (const file of files) {
    if (!file.type.startsWith('image/')) { skipped++; continue }
    pending.value.push({ key: `${file.name}-${file.size}-${Math.random()}`, file, url: URL.createObjectURL(file), view: uploadView.value, cropped: false })
  }
  const added = files.length - skipped
  if (added) $q.notify({ type: 'positive', icon: 'check', position: 'top', timeout: 3000,
    message: `${added} photo${added === 1 ? '' : 's'} added`, caption: 'Check them below, then press Upload to save them to the shirt.' })
  if (skipped) $q.notify({ type: 'warning', message: `${skipped} file${skipped === 1 ? ' isn’t a photo' : 's aren’t photos'}, so ${skipped === 1 ? 'it was' : 'they were'} left out` })
  if (pending.value.length === 1) cropIndex.value = 0
}
function queuePhotos(e) {
  queueFiles([...e.target.files])
  e.target.value = ''
}

// ---- Drag and drop ----
// dragenter / dragleave fire for every child element, so count them to know when the drag has really left the card.
const dragOver = ref(false)
let dragDepth = 0
const hasFiles = (e) => [...(e.dataTransfer?.types ?? [])].includes('Files')
function dragEnter(e) { if (hasFiles(e)) { dragDepth++; dragOver.value = true } }
function dragLeave() { if (dragDepth > 0 && --dragDepth === 0) dragOver.value = false }
function dropped(e) {
  dragDepth = 0
  dragOver.value = false
  if (e.dataTransfer?.files?.length) queueFiles([...e.dataTransfer.files])
}

// ---- Thumbnail for photos not uploaded yet ----
// The starred one becomes the shirt's thumbnail once uploaded. A shirt with no photos yet uses the first one unless
// another is starred; a shirt that already has photos keeps its thumbnail unless one is starred here.
const thumbKey = ref(null)
const pendingThumb = computed(() => pending.value.find((p) => p.key === thumbKey.value)?.key
  ?? (!images.value.length ? pending.value[0]?.key : null))
function cropped(file) {
  const p = pending.value[cropIndex.value]
  if (p && file !== p.file) {
    URL.revokeObjectURL(p.url)
    Object.assign(p, { file, url: URL.createObjectURL(file), cropped: true })
  }
  cropIndex.value = null
}
function removePending(i) {
  if (pending.value[i].key === thumbKey.value) thumbKey.value = null
  URL.revokeObjectURL(pending.value[i].url)
  pending.value.splice(i, 1)
}
function clearPending() {
  pending.value.forEach((p) => URL.revokeObjectURL(p.url))
  pending.value = []
  thumbKey.value = null
}
onBeforeUnmount(() => { clearPending(); emit('status', { pending: 0 }) })
watch(() => pending.value.length, (n) => emit('status', { pending: n }), { immediate: true })

async function uploadPending() {
  if (!pending.value.length) return
  uploading.value = true
  try {
    // One request per view, so each photo keeps the view chosen for it.
    const byView = {}
    for (const p of pending.value) (byView[p.view] ??= []).push(p)
    const thumb = pendingThumb.value
    let thumbId = null
    for (const [view, items] of Object.entries(byView)) {
      const fd = new FormData()
      fd.append('view', view)
      items.forEach((p) => fd.append('files', p.file))
      // The new photos' ids come back in the order they were sent.
      const ids = await api.upload(`/api/shirts/${props.shirt.id}/images`, fd)
      const at = items.findIndex((p) => p.key === thumb)
      if (at >= 0 && Array.isArray(ids)) thumbId = ids[at] ?? null
    }
    if (thumbId) await api.post(`/api/shirt-images/${thumbId}/default`)
    const n = pending.value.length
    clearPending()
    $q.notify({ type: 'positive', icon: 'cloud_done', position: 'top', timeout: 3500,
      message: `${n} photo${n === 1 ? '' : 's'} uploaded`,
      caption: thumbId ? 'Saved to Shirt Photos, with the starred photo as the thumbnail.' : 'Saved to Shirt Photos.' })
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
  $q.dialog({ title: 'Remove Photo?', message: removalWarning(props.shirt, img.id), ...dialogButtons('Remove', 'delete', 'negative') })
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

// At least one photo (uploaded, or waiting to upload) is required. The card turns dark red once Next is pressed
// without one, and clears again as soon as a photo is added.
const checked = ref(false)
const photosError = computed(() => checked.value && !images.value.length && !pending.value.length)
function validate() {
  checked.value = true
  return !photosError.value
}

// Called by the wizard's Next button: anything still waiting is uploaded first.
async function submit() {
  if (pending.value.length) await uploadPending()
}
defineExpose({ submit, validate, hasPending: computed(() => pending.value.length > 0) })
</script>

<style scoped>
.wp-drop {
  position: relative;
  border-radius: 12px;
  transition: background-color 0.15s;
}
.wp-drop.is-over {
  background: color-mix(in srgb, var(--q-primary) 6%, transparent);
}
.wp-drop-veil {
  position: absolute;
  inset: 0 8px 8px;
  z-index: 3;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  border: 2px dashed var(--q-primary);
  border-radius: 12px;
  color: var(--q-primary);
  background: color-mix(in srgb, var(--wp-surface, #fff) 88%, transparent);
  pointer-events: none;
}
.wp-pending-thumb {
  position: absolute;
  top: 6px;
  right: 6px;
}
</style>
