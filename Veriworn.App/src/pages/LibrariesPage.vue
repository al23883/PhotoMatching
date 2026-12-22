<template>
  <div class="page">
    <Breadcrumbs :items="[{ label: 'Photo Libraries' }]" />
    <PageHeader icon="photo_library" title="Photo Libraries"
      subtitle="The match photos your shirts are searched against, organised by game.">
      <q-btn color="primary" unelevated icon="add" label="Add Photos" @click="openAdd" />
    </PageHeader>

    <!-- Loading: card-shaped placeholders -->
    <div v-if="!loaded" class="wp-libs">
      <q-card v-for="n in 4" :key="n" class="wp-lib">
        <q-skeleton type="rect" height="170px" square />
        <div class="q-pa-md"><q-skeleton type="text" width="60%" height="28px" /><q-skeleton type="text" width="40%" /></div>
      </q-card>
    </div>
    <EmptyState v-else-if="!libraries.length" icon="photo_library" title="Add Your First Library"
      :text="`Drop in a folder of match photos, with one sub-folder per game${canLink ? ', or link a folder on this computer' : ''}. Your shirts are then searched against it.`">
      <q-btn color="primary" unelevated icon="add" label="Add Photos" @click="openAdd" />
    </EmptyState>

    <!-- One card per library: a peek at its photos, what's in it, and what you can do with it -->
    <div v-else class="wp-libs">
      <q-card v-for="lib in libraries" :key="lib.id" class="wp-lib">
        <div class="wp-lib-mosaic cursor-pointer" :class="`wp-lib-mosaic--${Math.min(previews[lib.id]?.length || 0, 4)}`" @click="browse(lib)">
          <img v-for="id in (previews[lib.id] || []).slice(0, 4)" :key="id" :src="apiUrl(`/api/source-images/${id}/file`)" loading="lazy" alt="" />
          <div v-if="!previews[lib.id]?.length" class="wp-lib-mosaic-empty"><q-icon name="photo_library" size="40px" /></div>
          <q-badge class="wp-lib-kind" :label="isUploaded(lib) ? 'Uploaded' : 'Linked Folder'" />
          <div class="wp-lib-open"><q-icon name="visibility" class="q-mr-xs" />Browse Photos</div>
        </div>
        <div class="wp-lib-body">
          <div class="wp-lib-name ellipsis-2-lines">{{ lib.name }}</div>
          <div class="wp-lib-stats">
            <div><b>{{ nf.format(lib.imageCount) }}</b><span>Photos</span></div>
            <div><b>{{ nf.format(lib.eventCount) }}</b><span>{{ lib.eventCount === 1 ? 'Game' : 'Games' }}</span></div>
          </div>
          <div v-if="!isUploaded(lib)" class="wp-lib-path ellipsis">
            <q-icon name="folder" class="q-mr-xs" />{{ lib.location }}<q-tooltip>{{ lib.location }}</q-tooltip>
          </div>
          <div class="wp-lib-indexed">{{ lib.lastIndexedUtc ? `Indexed ${fmtDate(lib.lastIndexedUtc)}` : 'Not indexed yet' }}</div>
        </div>
        <div class="wp-lib-actions">
          <q-btn flat dense no-caps color="primary" icon="photo_library" label="Browse" @click="browse(lib)" />
          <q-btn v-if="!isUploaded(lib)" flat dense no-caps icon="refresh" label="Re-Index" :loading="busy === lib.id" @click="reindex(lib)">
            <q-tooltip>Copy in new or changed photos from the folder, and mark removed ones</q-tooltip>
          </q-btn>
          <q-space />
          <q-btn flat dense round icon="delete_outline" class="wp-quiet-delete" aria-label="Remove library" @click="remove(lib)"><q-tooltip>Remove Library</q-tooltip></q-btn>
        </div>
      </q-card>

      <!-- Add another -->
      <button type="button" class="wp-lib wp-lib-add" @click="openAdd">
        <span class="wp-lib-add-icon"><q-icon name="add" /></span>
        <span class="wp-lib-add-title">Add Photos</span>
        <span class="wp-lib-add-text">Upload folders of match photos{{ canLink ? ', or link a folder on this computer' : '' }}</span>
      </button>
    </div>

    <q-dialog v-model="dialog" :persistent="adding">
      <q-card class="wp-form-card" style="width: 560px; max-width: 94vw">
        <div class="wp-form-head">
          <div>
            <div class="wp-form-title">Add Match Photos</div>
            <div class="wp-form-sub">Saved as a photo set you can search any shirt against.</div>
          </div>
          <q-btn flat round dense icon="close" class="wp-form-close" v-close-popup :disable="adding" />
        </div>
        <q-card-section class="wp-form-body column" style="gap: 12px">
          <q-btn-toggle v-if="canLink" v-model="mode" spread no-caps unelevated toggle-color="primary" color="white" text-color="grey-7"
            class="wp-view-toggle" :disable="adding" :options="[
              { label: 'Upload Folders', value: 'upload', icon: 'cloud_upload' },
              { label: 'Link A Local Folder', value: 'link', icon: 'link' }]" />
          <q-input class="wp-field" :class="{ 'wp-required': mode === 'link' }" outlined v-model="form.name" label="Name" maxlength="200"
            :error="v.error('name')" :error-message="v.message('name')" @blur="v.touch('name')" :placeholder="mode === 'upload' ? photoSetLabel(photos) : ''"
            :hint="mode === 'upload' && !form.name ? 'Leave blank to name it after the folders' : undefined" />
          <template v-if="mode === 'upload'">
            <div>
              <div class="text-weight-medium q-mb-sm wp-required-label">Match Photos</div>
              <div :class="{ 'wp-invalid': v.error('photos') }"><MatchPhotoPicker v-model="photos" confirm /></div>
              <div v-if="v.error('photos')" class="wp-error-text"><q-icon name="error" size="18px" />{{ v.message('photos') }}</div>
            </div>
            <div v-if="progress !== null">
              <div class="text-caption text-grey-7 q-mb-xs">{{ stage }}</div>
              <q-linear-progress :value="progress" color="primary" rounded size="8px" />
            </div>
          </template>
          <q-input v-else class="wp-field wp-required" outlined v-model="form.location" label="Folder Path" maxlength="500" :hint="`e.g. ${suggested}`"
            :error="v.error('location')" :error-message="v.message('location')" @blur="v.touch('location')" @update:model-value="folderMissing = ''" />

          <!-- How to lay out the folders so each photo is matched to the right game -->
          <q-expansion-item dense icon="lightbulb" label="How To Organise Your Folders" class="wp-lib-tips" header-class="wp-lib-tips-head">
            <ul>
              <li>Put each game's photos in its own folder, named with the date and the teams, e.g. <code>2024-05-19 Arsenal v Everton</code>. That name is how the report knows which game a photo is from.</li>
              <li>You can drop a parent folder, or several at once: the folders inside each one become its games.</li>
              <li>Prefer to keep folder names as they are? Add an <code>event.json</code> to the folder: <code>{ "event": "Arsenal v Everton", "date": "2024-05-19" }</code></li>
              <li>A <code>photo.jpg.json</code> next to a single photo overrides its game, and can add a caption and credit.</li>
            </ul>
          </q-expansion-item>
        </q-card-section>
        <div class="wp-form-actions">
          <q-btn flat icon="close" label="Cancel" v-close-popup :disable="adding" />
          <q-btn color="primary" unelevated :icon="mode === 'upload' ? 'cloud_upload' : 'create_new_folder'" :label="mode === 'upload' ? 'Upload And Index' : 'Add And Index'" :loading="adding"
            @click="add" />
        </div>
      </q-card>
    </q-dialog>

    <q-dialog v-model="browseOpen">
      <q-card style="width: min(1100px, 94vw); max-width: 94vw">
        <q-card-section class="row items-center no-wrap q-py-sm">
          <div class="text-subtitle1 text-weight-medium ellipsis">{{ browsing?.name }}</div>
          <span class="text-caption text-grey-5 q-ml-sm">{{ images.length }}{{ images.length === 500 ? '+' : '' }} photos</span>
          <q-space />
          <q-btn flat round dense icon="close" v-close-popup />
        </q-card-section>
        <q-separator />
        <q-card-section class="scroll" style="max-height: 75vh">
          <LibraryPhotoGrid :images="images" @open="(i) => (viewerIndex = i)" />
        </q-card-section>
      </q-card>
    </q-dialog>

    <PhotoViewer :photos="viewerPhotos" v-model:index="viewerIndex" />
  </div>
</template>

<script setup>
import { apiUrl } from '../stores/companyAddress.js'
import { ref, computed, watch, onMounted } from 'vue'
import { useQuasar } from 'quasar'
import { api } from '../services/api.js'
import { auth } from '../stores/auth.js'
import { fmtDate, uploadPhotoSet, photoSetLabel, dialogButtons } from '../utils/lib.js'
import { useValidation, required, maxLength, scrollToFirstError } from '../composables/validation.js'
import PhotoViewer from '../components/PhotoViewer.vue'
import MatchPhotoPicker from '../components/MatchPhotoPicker.vue'
import LibraryPhotoGrid from '../components/LibraryPhotoGrid.vue'

const $q = useQuasar()
const libraries = ref([])
const dialog = ref(false)
const adding = ref(false)
const busy = ref(null)
const suggested = 'C:\\Users\\you\\OneDrive\\Desktop\\Shirt Photos'
const form = ref({ name: '', location: '' })
const mode = ref('upload')
// Linking reads a folder on the server's own disk, so only a site admin can (the server checks this too).
const canLink = computed(() => !!auth.user?.isAdmin)
const photos = ref([]) // [{ file, path, top, event }] from MatchPhotoPicker
const progress = ref(null)
const stage = ref('')
const browseOpen = ref(false)
const browsing = ref(null)
const images = ref([])
const viewerIndex = ref(null)
const viewerPhotos = computed(() => images.value.map((img) => ({
  src: apiUrl(`/api/source-images/${img.id}/file`),
  title: img.eventName ? `${img.eventName}${img.eventDate ? ` (${img.eventDate})` : ''}` : img.externalKey,
  subtitle: [img.eventName ? img.externalKey : null, img.caption].filter(Boolean).join(' · '),
})))

const nf = new Intl.NumberFormat('en-GB')
// Uploaded photo sets are kept in the database; a linked folder's photos are copied in from the folder when indexed.
const isUploaded = (lib) => lib.kind === 'Uploaded'

// A few photos to preview each library, picked from different games where possible.
const previews = ref({})
async function loadPreviews(lib) {
  try {
    const imgs = await api.get(`/api/libraries/${lib.id}/images`)
    const seen = new Set()
    const firstPerGame = imgs.filter((i) => !seen.has(i.eventName) && seen.add(i.eventName))
    const pick = [...firstPerGame, ...imgs.filter((i) => !firstPerGame.includes(i))].slice(0, 4).map((i) => i.id)
    previews.value = { ...previews.value, [lib.id]: pick }
  } catch { /* the card just shows its placeholder */ }
}

const loaded = ref(false)
async function load() {
  libraries.value = await api.get('/api/libraries')
  loaded.value = true
  libraries.value.forEach(loadPreviews)
}

// Uploading needs photos (the name can be left blank: it's taken from the folders). Linking a folder needs a name and
// the folder's path; the server checks the folder exists, and its "not found" answer is shown on the path field.
const folderMissing = ref('')
const v = useValidation(() => ({ ...form.value, photos: photos.value }), () => (mode.value === 'upload'
  ? { name: [maxLength(200, 'Name')], photos: [required('', 'Add match photos to upload: drop folders above, or choose them')] }
  : {
      name: [required('Name'), maxLength(200, 'Name')],
      location: [required('Folder path'), maxLength(500, 'Folder path'), () => !folderMissing.value || folderMissing.value],
    }))
// Errors from the other mode would point at fields that aren't there.
watch(mode, () => { v.reset(); folderMissing.value = '' })

function openAdd() {
  form.value = { name: '', location: '' }
  photos.value = []
  folderMissing.value = ''
  v.reset()
  dialog.value = true
}

async function add() {
  if (!v.validate()) return scrollToFirstError()
  adding.value = true
  try {
    const res = mode.value === 'upload'
      ? await uploadPhotoSet(form.value.name?.trim() || photoSetLabel(photos.value), photos.value, (p, msg) => { progress.value = p; stage.value = msg })
      : await api.post('/api/libraries', { name: form.value.name, kind: 'Folder', location: form.value.location })
    $q.notify({ type: 'positive', message: `Indexed ${res.summary?.total ?? 0} photos` })
    dialog.value = false
    await load()
  } catch (e) {
    if (mode.value === 'link' && /folder not found/i.test(e.message)) { folderMissing.value = 'This folder wasn’t found on this computer: check the path'; return }
    throw e
  } finally { adding.value = false; progress.value = null }
}

async function reindex(lib) {
  busy.value = lib.id
  try {
    const s = await api.post(`/api/libraries/${lib.id}/index`)
    $q.notify({ type: 'positive', message: `${s.total} photos (${s.added} new, ${s.updated} changed, ${s.missing} missing)` })
    await load()
  } finally { busy.value = null }
}

async function browse(lib) {
  browsing.value = lib
  images.value = await api.get(`/api/libraries/${lib.id}/images`)
  browseOpen.value = true
}

function remove(lib) {
  $q.dialog({ title: `Remove "${lib.name}"?`, message: 'Reports using this library are deleted, and so are its photos stored in veriworn. A linked folder on this computer is left as it is.', ...dialogButtons('Remove', 'delete', 'negative') })
    .onOk(async () => { await api.del(`/api/libraries/${lib.id}`); await load() })
}

onMounted(load)
</script>
