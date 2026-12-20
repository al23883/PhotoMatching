<template>
  <div>
    <div class="wp-upload-drop" :class="{ 'wp-upload-drop--over': over }"
      @dragenter.prevent="over = true" @dragover.prevent="over = true" @dragleave.prevent="over = false" @drop.prevent="onDrop">
      <q-icon :name="reading ? 'hourglass_top' : 'drive_folder_upload'" size="30px" color="primary" />
      <div class="text-body2 q-mt-xs text-weight-medium">
        {{ reading ? 'Reading folders…' : 'Drop match photo folders here' }}
      </div>
      <div class="text-caption text-grey-6">
        Drop a parent folder, or several folders at once. Each top-level folder's sub-folders become the events / games.
      </div>
      <div class="row justify-center q-mt-sm" style="gap: 8px">
        <q-btn unelevated no-caps color="primary" icon="folder_open" label="Choose A Folder" @click="folderWindow = true" />
        <q-btn outline no-caps color="primary" icon="image" label="Choose Photos" @click="fileInput.click()" />
      </div>
    </div>
    <input ref="fileInput" type="file" accept="image/*" multiple hidden @change="onPick" />

    <!-- What will be uploaded: top-level folder › events -->
    <div v-if="tree.length" ref="listEl" class="q-mt-md wp-added-list">
      <div class="row items-center q-mb-xs">
        <div class="text-caption text-weight-bold text-grey-8">
          {{ modelValue.length }} photo{{ modelValue.length === 1 ? '' : 's' }} · {{ eventCount }} event{{ eventCount === 1 ? '' : 's' }}
          in {{ tree.length }} folder{{ tree.length === 1 ? '' : 's' }}
        </div>
        <q-space />
        <q-btn flat dense no-caps size="sm" color="grey-7" icon="clear_all" label="Clear All" @click="clearAll" />
      </div>
      <div class="text-caption text-grey-7 q-mb-xs">
        Open a game to pick the view each photo shows (front, back, side), so it's compared only with the same side of your shirt.
        <b>{{ viewsSet }} of {{ modelValue.length }} set.</b>
      </div>
      <q-list bordered separator class="rounded-borders wp-photo-tree">
        <q-expansion-item v-for="t in tree" :key="t.key" dense dense-toggle :default-opened="tree.length === 1"
          :icon="t.name ? 'folder' : 'photo_library'" header-class="text-weight-medium">
          <template #header>
            <q-item-section avatar style="min-width: 32px"><q-icon :name="t.name ? 'folder' : 'photo_library'" color="primary" /></q-item-section>
            <q-item-section>
              <q-item-label class="ellipsis">{{ t.name || 'Loose photos (no folder)' }}</q-item-label>
              <q-item-label caption>{{ t.events.length }} event{{ t.events.length === 1 ? '' : 's' }} · {{ t.count }} photo{{ t.count === 1 ? '' : 's' }}</q-item-label>
            </q-item-section>
            <q-item-section side>
              <q-btn flat round dense size="sm" icon="close" @click.stop="removeTop(t.key)"><q-tooltip>Remove this folder</q-tooltip></q-btn>
            </q-item-section>
          </template>
          <q-list dense class="q-pl-md">
            <q-expansion-item v-for="e in t.events.slice(0, 200)" :key="e.name" dense dense-toggle
              @show="opened.add(evKey(t, e))" @hide="opened.delete(evKey(t, e))">
              <template #header>
                <q-item-section avatar style="min-width: 28px"><q-icon name="event" size="18px" color="grey-6" /></q-item-section>
                <q-item-section><q-item-label class="ellipsis">{{ e.name }}</q-item-label></q-item-section>
                <q-item-section side class="text-caption">{{ e.count }} photo{{ e.count === 1 ? '' : 's' }}</q-item-section>
              </template>
              <!-- Thumbnails are only made while an event is open, so big drops stay light. -->
              <div v-if="opened.has(evKey(t, e))" class="wp-thumb-grid q-pa-sm">
                <div v-for="p in e.photos.slice(0, shown(t, e))" :key="p.path + p.file.size" class="wp-thumb" :title="p.file.name">
                  <img :src="thumb(p)" :alt="p.file.name" loading="lazy" @click="preview = p" />
                  <q-btn round dense unelevated size="xs" icon="close" color="negative" class="wp-thumb-del"
                    @click.stop="removePhoto(p)"><q-tooltip>Remove this photo</q-tooltip></q-btn>
                  <div class="wp-thumb-name ellipsis">{{ p.file.name }}</div>
                  <PhotoViewSelect :model-value="p.view" @update:model-value="(v) => setView(p, v)" />
                </div>
                <q-btn v-if="e.photos.length > shown(t, e)" flat dense no-caps size="sm" color="primary" icon="expand_more" class="wp-thumb-more"
                  :label="`Show ${Math.min(120, e.photos.length - shown(t, e))} More`" @click="more[evKey(t, e)] = shown(t, e) + 120" />
              </div>
            </q-expansion-item>
            <q-item v-if="t.events.length > 200"><q-item-section class="text-caption text-grey-6">…and {{ t.events.length - 200 }} more</q-item-section></q-item>
          </q-list>
        </q-expansion-item>
      </q-list>
      <div v-if="skipped" class="text-caption text-grey-6 q-mt-xs">{{ skipped }} non-photo file{{ skipped === 1 ? '' : 's' }} ignored.</div>
    </div>

    <PhotoCropper :file="cropping?.file || null" title="Crop Match Photo" @done="cropped" @cancel="cropping = null" />

    <!-- Confirm the photos (confirm prop), dropped or picked: what's in them, a peek, then add or cancel -->
    <q-dialog :model-value="!!pendingDrop" persistent @update:model-value="(v) => { if (!v) cancelDrop() }">
      <q-card v-if="pendingDrop" class="wp-form-card" style="width: 560px; max-width: 94vw">
        <div class="wp-form-head">
          <div>
            <div class="wp-form-title">{{ pendingDrop.photos.length ? 'Add These Match Photos?' : 'Nothing New To Add' }}</div>
            <div class="wp-form-sub">{{ pendingDrop.photos.length ? 'Check this is the right set before it’s added to the search.' : 'Every photo you chose is already in the list.' }}</div>
          </div>
          <q-btn flat round dense icon="close" class="wp-form-close" @click="cancelDrop" />
        </div>
        <q-card-section v-if="pendingDrop.photos.length" class="wp-form-body">
          <div class="wp-drop-stats">
            <div><b>{{ pendingDrop.photos.length.toLocaleString('en-GB') }}</b><span>{{ pendingDrop.photos.length === 1 ? 'Photo' : 'Photos' }}</span></div>
            <div><b>{{ dropSummary.games.toLocaleString('en-GB') }}</b><span>{{ dropSummary.games === 1 ? 'Game' : 'Games' }}</span></div>
            <div><b>{{ dropSummary.folders.length.toLocaleString('en-GB') }}</b><span>{{ dropSummary.folders.length === 1 ? 'Folder' : 'Folders' }}</span></div>
          </div>
          <div class="wp-drop-peek">
            <img v-for="p in pendingDrop.photos.slice(0, 8)" :key="p.path + p.file.size" :src="thumb(p)" :alt="p.file.name" />
          </div>
          <div class="text-caption text-grey-7 q-mt-sm ellipsis-2-lines">
            {{ dropSummary.folders.slice(0, 4).map((f) => f || 'Loose photos').join(', ') }}<template v-if="dropSummary.folders.length > 4"> and {{ dropSummary.folders.length - 4 }} more</template>
          </div>
          <div v-if="pendingDrop.repeats || pendingDrop.notPhotos" class="wp-drop-note">
            <q-icon name="info" size="16px" />
            {{ [pendingDrop.repeats && `${plural(pendingDrop.repeats, 'photo')} already added will be skipped`,
                pendingDrop.notPhotos && `${plural(pendingDrop.notPhotos, 'file')} that ${pendingDrop.notPhotos === 1 ? 'isn’t a photo' : 'aren’t photos'} will be ignored`].filter(Boolean).join('. ') }}.
          </div>
        </q-card-section>
        <div class="wp-form-actions">
          <q-btn flat icon="close" :label="pendingDrop.photos.length ? 'Cancel' : 'Close'" @click="cancelDrop" />
          <q-btn v-if="pendingDrop.photos.length" color="primary" unelevated icon="add_photo_alternate"
            :label="`Add ${plural(pendingDrop.photos.length, 'Photo')}`" @click="commit(pendingDrop)" />
        </div>
      </q-card>
    </q-dialog>

    <!--
      Choose A Folder: the app's own window with a large area to drop a folder on. Browsers ask "Upload N files to this
      site?" before a page may read a folder picked in their own folder picker, and a page can't turn that off; a dropped
      folder needs no such question, and keeps its sub-folders (the games) just the same.
    -->
    <q-dialog v-model="folderWindow">
      <q-card class="wp-form-card" style="width: 560px; max-width: 94vw">
        <div class="wp-form-head">
          <div>
            <div class="wp-form-title">Add A Folder Of Match Photos</div>
            <div class="wp-form-sub">Drag the folder from File Explorer and drop it below. Its sub-folders become the games.</div>
          </div>
          <q-btn flat round dense icon="close" class="wp-form-close" v-close-popup />
        </div>
        <q-card-section class="wp-form-body">
          <div class="wp-folder-drop" :class="{ 'is-over': folderOver }"
            @dragenter.prevent="folderOver = true" @dragover.prevent="folderOver = true" @dragleave.prevent="folderOver = false" @drop.prevent="folderDropped">
            <q-icon :name="reading ? 'hourglass_top' : 'drive_folder_upload'" size="48px" color="primary" />
            <div class="text-subtitle1 text-weight-bold q-mt-sm">{{ reading ? 'Reading the folder…' : 'Drop the folder here' }}</div>
            <div class="text-caption text-grey-7">A parent folder, or several folders at once</div>
          </div>
          <ol class="wp-folder-steps">
            <li>Open File Explorer next to this window.</li>
            <li>Find the folder of match photos, e.g. one with a sub-folder for each game.</li>
            <li>Drag it onto the box above. You'll see what's in it before anything is added.</li>
          </ol>
        </q-card-section>
        <div class="wp-form-actions">
          <q-btn flat icon="close" label="Cancel" v-close-popup />
          <q-btn flat no-caps color="primary" icon="image" label="Choose Photos Instead" @click="folderWindow = false; fileInput.click()" />
        </div>
      </q-card>
    </q-dialog>

    <!-- Bigger look at one photo -->
    <q-dialog :model-value="!!preview" @update:model-value="(v) => { if (!v) preview = null }">
      <q-card v-if="preview" style="max-width: 90vw">
        <div class="row items-center no-wrap q-px-md q-py-sm">
          <div class="text-body2 text-weight-medium ellipsis">{{ preview.path }}</div>
          <q-space />
          <q-btn flat dense no-caps color="primary" icon="crop" label="Crop" class="q-ml-md" @click="cropping = preview" />
          <q-btn flat dense no-caps color="negative" icon="delete" label="Remove" class="q-ml-sm" @click="removePhoto(preview); preview = null" />
          <q-btn flat round dense icon="close" v-close-popup />
        </div>
        <img :src="thumb(preview)" style="display: block; max-width: 90vw; max-height: 80vh; object-fit: contain" />
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
// Picks match photos and works out where each one goes: "<top-level folder>/<event>/<photo>".
//   - Drop (or choose) ONE parent folder whose photos sit two or more folders deep: its sub-folders are the top-level
//     folders, and their sub-folders are the events.
//   - Drop SEVERAL folders at once (e.g. a multi-selection inside a folder): each one is a top-level folder, and its
//     sub-folders are the events.
//   - Photos loose in a top-level folder use that folder's name as their event. Deeper folders are folded into their event.
import { ref, reactive, computed, watch, nextTick, onBeforeUnmount } from 'vue'
import { useQuasar } from 'quasar'
import PhotoCropper from './PhotoCropper.vue'
import PhotoViewSelect from './PhotoViewSelect.vue'
import { dialogButtons } from '../utils/lib.js'

// confirm: dropped or picked photos are shown in a dialog to add or cancel, and a toast says what was added. Every page that
// takes match photos turns it on (Library Images, Photo Libraries, the shirt page).
const props = defineProps({ modelValue: { type: Array, default: () => [] }, confirm: Boolean }) // [{ file, path, top, event, view }]
const emit = defineEmits(['update:modelValue'])

const over = ref(false)
const reading = ref(false)
const skipped = ref(0)
const folderWindow = ref(false)
const folderOver = ref(false)
const fileInput = ref(null)
const isImage = (name) => /\.(jpe?g|png|webp|gif)$/i.test(name)

// ---- reading dropped folders ----
async function onDrop(e) {
  over.value = false
  // Entries must be taken synchronously, before any await.
  const entries = [...(e.dataTransfer?.items || [])].map((i) => i.webkitGetAsEntry?.()).filter(Boolean)
  reading.value = true
  try {
    const found = []
    if (entries.length) for (const entry of entries) await walk(entry, found)
    else for (const f of e.dataTransfer?.files || []) found.push({ file: f, rel: f.name })
    add(found, true)
  } finally { reading.value = false }
}
// A folder dropped in the Choose A Folder window: read it the same way, then close the window so the confirm shows.
async function folderDropped(e) {
  folderOver.value = false
  const reading = onDrop(e)
  folderWindow.value = false
  await reading
}
async function walk(entry, out) {
  if (entry.isFile) {
    const file = await new Promise((res, rej) => entry.file(res, rej))
    out.push({ file, rel: entry.fullPath.replace(/^\/+/, '') })
  } else if (entry.isDirectory) {
    const reader = entry.createReader()
    for (;;) {
      const batch = await new Promise((res, rej) => reader.readEntries(res, rej))
      if (!batch.length) break
      for (const child of batch) await walk(child, out)
    }
  }
}
function onPick(e) {
  add([...e.target.files].map((f) => ({ file: f, rel: f.webkitRelativePath || f.name })), true)
  e.target.value = ''
}

// ---- deciding top-level folder and event ----
// review: with confirm on, the photos (dropped or picked) are shown in a dialog to check before they're added.
function add(found, review = false) {
  const photos = found.filter((f) => isImage(f.file.name))
  const notPhotos = found.length - photos.length
  if (!photos.length) {
    skipped.value += notPhotos
    if (props.confirm && found.length) $q.notify({ type: 'warning', position: 'top', message: 'No photos were added', caption: 'Only JPG, PNG, WebP and GIF photos can be used.' })
    return
  }
  const split = photos.map((p) => ({ file: p.file, segs: p.rel.split('/').filter(Boolean) }))
  const roots = new Set(split.filter((s) => s.segs.length > 1).map((s) => s.segs[0]))
  // A single dropped folder is just a container when its photos typically sit two or more folders below it
  // (Parent/Season/Event/photo). The median is used so one stray deeper folder (Event/Raw/photo) doesn't tip it.
  const depths = split.map((s) => s.segs.length - 2).sort((a, b) => a - b)
  const median = depths[Math.floor(depths.length / 2)]
  const stripRoot = roots.size === 1 && split.every((s) => s.segs.length > 1) && median >= 2
  const next = split.map(({ file, segs }) => {
    const parts = stripRoot ? segs.slice(1) : segs
    const dirs = parts.slice(0, -1)
    const top = dirs[0] || ''
    const event = dirs[1] || top
    const path = [top, dirs[1], file.name].filter(Boolean).join('/')
    return { file, path, top, event }
  })
  // Skip exact repeats (same path and size) if the same folder is dropped twice.
  const seen = new Set(props.modelValue.map((p) => `${p.path}|${p.file.size}`))
  const fresh = next.filter((p) => !seen.has(`${p.path}|${p.file.size}`))
  const batch = { photos: fresh, notPhotos, repeats: next.length - fresh.length }
  if (props.confirm && review) pendingDrop.value = batch
  else commit(batch)
}

// ---- confirming a drop, and saying what was added (only with the confirm prop) ----
const $q = useQuasar()
const pendingDrop = ref(null) // { photos, notPhotos, repeats } waiting in the confirm dialog
const summarise = (photos) => {
  const folders = [...new Set(photos.map((p) => p.top))]
  const games = new Set(photos.map((p) => `${p.top}\u0000${p.event}`)).size
  return { folders, games }
}
const dropSummary = computed(() => (pendingDrop.value ? summarise(pendingDrop.value.photos) : null))
const plural = (n, one, many = `${one}s`) => `${n.toLocaleString('en-GB')} ${n === 1 ? one : many}`
function commit({ photos, notPhotos, repeats }) {
  pendingDrop.value = null
  skipped.value += notPhotos
  if (photos.length) {
    emit('update:modelValue', [...props.modelValue, ...photos])
    showList()
  }
  if (!props.confirm) return
  if (!photos.length) {
    $q.notify({ type: 'info', position: 'top', message: 'Those photos are already added' })
    return
  }
  const { folders, games } = summarise(photos)
  const extra = [repeats && `${plural(repeats, 'repeat')} skipped`, notPhotos && `${plural(notPhotos, 'non-photo file')} ignored`].filter(Boolean)
  $q.notify({ type: 'positive', icon: 'check_circle', position: 'top', timeout: 4000,
    message: `${plural(photos.length, 'photo')} added`,
    caption: [`${plural(games, 'game')} in ${plural(folders.length, 'folder')}`, ...extra].join(' · ') })
}
// After photos are added, scroll the list of what's been added into view (smoothly), so it's clear they're there.
const listEl = ref(null)
async function showList() {
  await nextTick()
  listEl.value?.scrollIntoView({ behavior: 'smooth', block: 'start' })
}
function cancelDrop() {
  // The peek's thumbnails were made for photos that aren't being added: release them.
  pendingDrop.value?.photos.slice(0, 8).forEach(forget)
  pendingDrop.value = null
}
// Clear All: asks first, since a big folder of photos takes a while to choose again.
function clearAll() {
  const n = props.modelValue.length
  $q.dialog({ title: 'Remove All Photos?', message: `${n === 1 ? 'The photo' : `All ${plural(n, 'photo')}`} will be taken out of the list. Nothing is deleted from your computer.`,
    ...dialogButtons('Remove All', 'clear_all', 'negative') })
    .onOk(() => {
      props.modelValue.forEach(forget)
      emit('update:modelValue', [])
      skipped.value = 0
    })
}
function removeTop(key) {
  const keep = props.modelValue.filter((p) => p.top !== key)
  props.modelValue.filter((p) => p.top === key).forEach(forget)
  emit('update:modelValue', keep)
}
// Crop one photo: it's swapped for the cropped copy (same folder and event, so it still lands in the right game).
const cropping = ref(null)
function cropped(file) {
  const old = cropping.value
  cropping.value = null
  if (!old || file === old.file) return
  forget(old)
  // Keep the original file name so the photo keeps its place (and its .json sidecar, if any) in the folder.
  const name = old.file.type === file.type ? old.file.name : old.file.name.replace(/\.[^.]+$/, '') + file.name.slice(file.name.lastIndexOf('.'))
  const renamed = new File([file], name, { type: file.type })
  const next = { ...old, file: renamed, path: old.path.replace(/[^/]+$/, renamed.name) }
  emit('update:modelValue', props.modelValue.map((p) => (p === old ? next : p)))
  if (preview.value === old) preview.value = next
}
// The side of the shirt the photo shows, uploaded with it.
const viewsSet = computed(() => props.modelValue.filter((p) => p.view).length)
function setView(photo, view) {
  emit('update:modelValue', props.modelValue.map((p) => (p === photo ? { ...p, view } : p)))
}
function removePhoto(photo) {
  forget(photo)
  emit('update:modelValue', props.modelValue.filter((p) => p !== photo))
}

// ---- thumbnails (object URLs, made on demand and released when no longer needed) ----
const urls = new Map() // File -> object URL
const preview = ref(null)
const opened = reactive(new Set()) // events whose photos are showing
const more = reactive({}) // event key -> how many photos to show
const evKey = (t, e) => `${t.key}\u0000${e.name}`
const shown = (t, e) => more[evKey(t, e)] || 120
function thumb(p) {
  let u = urls.get(p.file)
  if (!u) urls.set(p.file, (u = URL.createObjectURL(p.file)))
  return u
}
function forget(p) {
  const u = urls.get(p.file)
  if (u) { URL.revokeObjectURL(u); urls.delete(p.file) }
}
// Release thumbnails for photos that were cleared from outside (e.g. "Clear all").
watch(() => props.modelValue, (list) => {
  const live = new Set(list.map((p) => p.file))
  for (const [file, u] of urls) if (!live.has(file)) { URL.revokeObjectURL(u); urls.delete(file) }
})
onBeforeUnmount(() => { urls.forEach((u) => URL.revokeObjectURL(u)); urls.clear() })

const tree = computed(() => {
  const tops = new Map()
  for (const p of props.modelValue) {
    if (!tops.has(p.top)) tops.set(p.top, { key: p.top, name: p.top, count: 0, events: new Map() })
    const t = tops.get(p.top)
    t.count++
    const ev = p.event || '(no event)'
    if (!t.events.has(ev)) t.events.set(ev, [])
    t.events.get(ev).push(p)
  }
  const byName = (a, b) => a.file.name.localeCompare(b.file.name, undefined, { numeric: true })
  return [...tops.values()]
    .map((t) => ({ ...t, events: [...t.events].map(([name, photos]) => ({ name, count: photos.length, photos: photos.sort(byName) }))
      .sort((a, b) => a.name.localeCompare(b.name)) }))
    .sort((a, b) => (a.name || '￿').localeCompare(b.name || '￿'))
})
const eventCount = computed(() => tree.value.reduce((n, t) => n + t.events.length, 0))
</script>

<style scoped>
.wp-upload-drop { cursor: default; }
.wp-upload-drop--over { border-color: var(--wp-lime); background: var(--wp-surface-2); }
.wp-photo-tree { max-height: 360px; overflow: auto; }
.wp-thumb-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(120px, 1fr)); gap: 8px; }
.wp-thumb { position: relative; border-radius: 8px; overflow: hidden; background: var(--wp-surface-2); border: 1px solid var(--wp-line); }
.wp-thumb img { display: block; width: 100%; aspect-ratio: 1; object-fit: cover; cursor: zoom-in; }
.wp-thumb-del { position: absolute; top: 4px; right: 4px; opacity: 0; transition: opacity 0.15s; }
.wp-thumb:hover .wp-thumb-del, .wp-thumb-del:focus { opacity: 1; }
.wp-thumb-name { font-size: 10px; padding: 2px 5px; color: var(--wp-muted); }
.wp-thumb-more { grid-column: 1 / -1; }
@media (hover: none) { .wp-thumb-del { opacity: 1; } }

/* The added photos list: scrolled to after adding, clear of the sticky page header and step bar. */
.wp-added-list { scroll-margin-top: calc(var(--wp-head-h, 96px) + 130px); }

/* The Choose A Folder window */
.wp-folder-drop { display: flex; flex-direction: column; align-items: center; justify-content: center; text-align: center; min-height: 200px;
  padding: 24px; border: 2px dashed var(--wp-line-strong, #C9CFCB); border-radius: 14px; background: var(--wp-surface-2); transition: border-color .15s, background .15s; }
.wp-folder-drop.is-over { border-color: var(--q-primary); background: color-mix(in srgb, var(--q-primary) 8%, transparent); }
.wp-folder-steps { margin: 14px 0 0; padding-left: 20px; font-size: 13px; color: var(--wp-muted); }
.wp-folder-steps li + li { margin-top: 2px; }

/* The drop confirm dialog */
.wp-drop-stats { display: grid; grid-template-columns: repeat(3, 1fr); gap: 8px; margin-bottom: 12px; }
.wp-drop-stats > div { display: flex; flex-direction: column; align-items: center; padding: 10px 6px; border: 1px solid var(--wp-line); border-radius: 12px; background: var(--wp-surface-2); }
.wp-drop-stats b { font-size: 22px; line-height: 1.1; }
.wp-drop-stats span { font-size: 12px; color: var(--wp-muted); }
.wp-drop-peek { display: grid; grid-template-columns: repeat(8, 1fr); gap: 6px; }
.wp-drop-peek img { width: 100%; aspect-ratio: 1; object-fit: cover; border-radius: 8px; background: var(--wp-surface-2); }
.wp-drop-note { display: flex; align-items: flex-start; gap: 6px; margin-top: 10px; padding: 8px 10px; border-radius: 10px; font-size: 12.5px; color: var(--wp-muted); background: var(--wp-surface-2); }
@media (max-width: 520px) { .wp-drop-peek { grid-template-columns: repeat(4, 1fr); } }
</style>
