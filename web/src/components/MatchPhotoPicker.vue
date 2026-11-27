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
        <q-btn outline no-caps color="primary" size="sm" icon="folder_open" label="Choose A Folder" @click="folderInput.click()" />
        <q-btn flat no-caps color="primary" size="sm" icon="image" label="Choose Photos" @click="fileInput.click()" />
      </div>
    </div>
    <input ref="folderInput" type="file" webkitdirectory directory multiple hidden @change="onPick" />
    <input ref="fileInput" type="file" accept="image/*" multiple hidden @change="onPick" />

    <!-- What will be uploaded: top-level folder › events -->
    <div v-if="tree.length" class="q-mt-md">
      <div class="row items-center q-mb-xs">
        <div class="text-caption text-weight-bold text-grey-8">
          {{ modelValue.length }} photo{{ modelValue.length === 1 ? '' : 's' }} · {{ eventCount }} event{{ eventCount === 1 ? '' : 's' }}
          in {{ tree.length }} folder{{ tree.length === 1 ? '' : 's' }}
        </div>
        <q-space />
        <q-btn flat dense no-caps size="sm" color="grey-7" icon="clear_all" label="Clear All" @click="emit('update:modelValue', [])" />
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
import { ref, reactive, computed, watch, onBeforeUnmount } from 'vue'
import PhotoCropper from './PhotoCropper.vue'

const props = defineProps({ modelValue: { type: Array, default: () => [] } }) // [{ file, path, top, event }]
const emit = defineEmits(['update:modelValue'])

const over = ref(false)
const reading = ref(false)
const skipped = ref(0)
const folderInput = ref(null)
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
    add(found)
  } finally { reading.value = false }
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
  add([...e.target.files].map((f) => ({ file: f, rel: f.webkitRelativePath || f.name })))
  e.target.value = ''
}

// ---- deciding top-level folder and event ----
function add(found) {
  const photos = found.filter((f) => isImage(f.file.name))
  skipped.value += found.length - photos.length
  if (!photos.length) return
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
  emit('update:modelValue', [...props.modelValue, ...next.filter((p) => !seen.has(`${p.path}|${p.file.size}`))])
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
.wp-thumb-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(84px, 1fr)); gap: 8px; }
.wp-thumb { position: relative; border-radius: 8px; overflow: hidden; background: var(--wp-surface-2); border: 1px solid var(--wp-line); }
.wp-thumb img { display: block; width: 100%; aspect-ratio: 1; object-fit: cover; cursor: zoom-in; }
.wp-thumb-del { position: absolute; top: 4px; right: 4px; opacity: 0; transition: opacity 0.15s; }
.wp-thumb:hover .wp-thumb-del, .wp-thumb-del:focus { opacity: 1; }
.wp-thumb-name { font-size: 10px; padding: 2px 5px; color: var(--wp-muted); }
.wp-thumb-more { grid-column: 1 / -1; }
@media (hover: none) { .wp-thumb-del { opacity: 1; } }
</style>
