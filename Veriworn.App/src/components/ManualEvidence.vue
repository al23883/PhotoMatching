<template>
  <!-- Photos and web links the examiner adds to the report of a shirt graded by hand, each with a few words on what it shows -->
  <div class="wp-me">
    <div class="wp-me-title">Evidence for the report <span>Optional</span></div>
    <div class="wp-me-sub">Printed on the report and shown on its verify page, which anyone with the reference can open. Only add photos you have the right to use.</div>

    <!-- Photos: a grid of cards, the last one adds more -->
    <div class="wp-me-label"><q-icon name="photo_library" />Photos<span v-if="photos.length">{{ photos.length }}</span></div>
    <div class="wp-me-grid">
      <div v-for="(e, i) in photos" :key="e.fileId" class="wp-me-card">
        <div class="wp-me-pic">
          <a :href="fileUrl(e)" target="_blank" rel="noopener"><img :src="fileUrl(e)" alt="Open this photo" /></a>
          <q-btn round unelevated size="sm" icon="close" class="wp-me-x" aria-label="Remove this photo" @click="remove(e)" />
          <div v-if="photos.length > 1" class="wp-me-order">
            <q-btn round unelevated size="sm" icon="chevron_left" aria-label="Move earlier" :disable="i === 0" @click="swap(e, photos[i - 1])" />
            <q-btn round unelevated size="sm" icon="chevron_right" aria-label="Move later" :disable="i === photos.length - 1" @click="swap(e, photos[i + 1])" />
          </div>
        </div>
        <q-input v-model="e.caption" borderless dense autogrow maxlength="200" placeholder="What it shows" @keydown.enter.prevent aria-label="What the photo shows" class="wp-me-caption" />
      </div>
      <button v-if="room > 0" type="button" class="wp-me-drop" :class="{ 'is-over': over, 'is-first': !photos.length }" :disabled="uploading"
              @click="fileInput.click()" @dragover.prevent="over = true" @dragleave="over = false" @drop.prevent="drop">
        <q-spinner v-if="uploading" size="26px" /><q-icon v-else name="add_photo_alternate" size="28px" />
        <b>{{ uploading ? 'Adding…' : photos.length ? 'Add more' : 'Add photos' }}</b><small>Click, or drop them here</small>
      </button>
      <input ref="fileInput" type="file" accept=".jpg,.jpeg,.png,.webp,.gif" multiple hidden @change="pick" />
    </div>

    <!-- Links: one box to paste into, then a list -->
    <div class="wp-me-label"><q-icon name="link" />Links<span v-if="links.length">{{ links.length }}</span></div>
    <q-input v-if="room > 0" v-model="link" outlined placeholder="Paste a web address, then press Add" aria-label="Link to add" :error="!!linkError" :error-message="linkError" hide-bottom-space
             @update:model-value="linkError = ''" @keydown.enter.prevent="addLink">
      <template #append><q-btn unelevated no-caps color="primary" label="Add" :disable="!link.trim()" @click="addLink" /></template>
    </q-input>
    <div v-if="links.length" class="wp-me-links">
      <div v-for="(e, i) in links" :key="e.url" class="wp-me-link">
        <span class="wp-me-no">{{ i + 1 }}</span>
        <div class="col" style="min-width: 0">
          <q-input v-model="e.caption" borderless dense autogrow maxlength="200" placeholder="What it shows" @keydown.enter.prevent aria-label="What the link shows" class="wp-me-caption" />
          <a :href="e.url" target="_blank" rel="noopener noreferrer" class="wp-me-url ellipsis">{{ e.url }}</a>
        </div>
        <template v-if="links.length > 1">
          <q-btn flat round dense size="sm" color="grey-7" icon="arrow_upward" aria-label="Move up" :disable="i === 0" @click="swap(e, links[i - 1])" />
          <q-btn flat round dense size="sm" color="grey-7" icon="arrow_downward" aria-label="Move down" :disable="i === links.length - 1" @click="swap(e, links[i + 1])" />
        </template>
        <q-btn flat round dense size="sm" color="grey-7" icon="close" aria-label="Remove this link" @click="remove(e)" />
      </div>
    </div>
    <div v-if="room <= 0" class="wp-me-sub q-mt-sm">That’s the most a report can hold ({{ MAX }} photos and links).</div>
  </div>
</template>

<script setup>
import { ref, computed } from 'vue'
import { useQuasar } from 'quasar'
import { api } from '../services/api.js'
import { apiUrl } from '../stores/companyAddress.js'

// answers: the grading panel's own answers, edited in place so they save like the rest (manualEvidence: { fileId | url, caption }).
const props = defineProps({ answers: { type: Object, required: true }, shirtId: { type: Number, required: true } })
const $q = useQuasar()
const MAX = 30 // the server's limit
const room = computed(() => MAX - props.answers.manualEvidence.length)
const photos = computed(() => props.answers.manualEvidence.filter((e) => e.fileId))
const links = computed(() => props.answers.manualEvidence.filter((e) => !e.fileId))
const fileUrl = (e) => apiUrl(`/api/files/${e.fileId}`)

const fileInput = ref(null)
const uploading = ref(false)
const over = ref(false)
function pick(ev) {
  const files = [...(ev.target.files || [])]
  ev.target.value = ''
  upload(files)
}
function drop(ev) {
  over.value = false
  upload([...(ev.dataTransfer?.files || [])])
}
async function upload(files) {
  if (!files.length || uploading.value) return
  if (files.length > room.value) { $q.notify({ type: 'warning', message: `There’s room for ${room.value} more.` }); return }
  const fd = new FormData()
  files.forEach((f) => fd.append('files', f))
  uploading.value = true
  try {
    const added = await api.upload(`/api/shirts/${props.shirtId}/documents/report-photos`, fd)
    props.answers.manualEvidence.push(...added.map((f) => ({ fileId: f.id, url: null, caption: '' })))
  } finally { uploading.value = false }
}

const link = ref('')
const linkError = ref('')
function addLink() {
  const text = link.value.trim()
  if (!text) return
  const url = text.includes('://') ? text : `https://${text}`
  let ok = false
  try { const u = new URL(url); ok = /^https?:$/.test(u.protocol) && u.hostname.includes('.') && url.length <= 1000 } catch { /* not an address */ }
  if (!ok) { linkError.value = 'Enter a web address, e.g. https://…'; return }
  if (props.answers.manualEvidence.some((e) => e.url === url)) { linkError.value = 'That link is already added'; return }
  props.answers.manualEvidence.push({ fileId: null, url, caption: '' })
  link.value = ''
}

// The report prints the photos, then the links, so each kind is put in order among its own.
function swap(a, b) {
  const list = props.answers.manualEvidence
  const i = list.indexOf(a), j = list.indexOf(b)
  ;[list[i], list[j]] = [b, a]
}
function remove(e) { props.answers.manualEvidence.splice(props.answers.manualEvidence.indexOf(e), 1) }
</script>

<style scoped>
.wp-me { margin-top: 24px; padding-top: 20px; border-top: 1px solid var(--wp-line, rgba(0,0,0,.08)); }
.wp-me-title { font-size: 15px; font-weight: 700; }
.wp-me-title span { margin-left: 6px; font-size: 12px; font-weight: 500; color: var(--wp-muted, #5E6B64); }
.wp-me-sub { margin-top: 2px; font-size: 13px; color: var(--wp-muted, #5E6B64); }
.wp-me-label { display: flex; align-items: center; gap: 7px; margin: 18px 0 8px; font-size: 14px; font-weight: 600; }
.wp-me-label .q-icon { font-size: 18px; color: var(--q-primary); }
.wp-me-label span { min-width: 20px; padding: 0 6px; border-radius: 999px; font-size: 12px; line-height: 20px; text-align: center; background: var(--wp-surface-2, #F1F4F2); color: var(--wp-muted, #5E6B64); }

.wp-me-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(170px, 1fr)); gap: 12px; }
.wp-me-card { border: 1px solid var(--wp-line-strong, rgba(0,0,0,.2)); border-radius: 12px; overflow: hidden; background: var(--wp-surface, #fff); }
.wp-me-pic { position: relative; height: 130px; background: var(--wp-surface-2, #F1F4F2); }
.wp-me-pic img { display: block; width: 100%; height: 130px; object-fit: contain; }
.wp-me-x, .wp-me-order .q-btn { background: rgba(18, 22, 20, .72); color: #fff; }
.wp-me-x { position: absolute; top: 6px; right: 6px; }
.wp-me-order { position: absolute; left: 6px; bottom: 6px; display: flex; gap: 4px; }
.wp-me-card .wp-me-caption { padding: 0 10px; border-top: 1px solid var(--wp-line, rgba(0,0,0,.08)); }
.wp-me-drop { display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 2px; min-height: 171px; padding: 12px; font: inherit; cursor: pointer;
  border: 1.5px dashed var(--wp-line-strong, rgba(0,0,0,.2)); border-radius: 12px; background: var(--wp-surface-2, #F7F9F7); color: var(--wp-text, #121614); transition: border-color .15s, background .15s; }
.wp-me-drop .q-icon, .wp-me-drop .q-spinner { color: var(--q-primary); }
.wp-me-drop small { font-size: 12px; color: var(--wp-muted, #5E6B64); }
.wp-me-drop:hover, .wp-me-drop.is-over { border-color: var(--q-primary); background: color-mix(in srgb, var(--q-primary) 7%, var(--wp-surface, #fff)); }
.wp-me-drop:focus-visible { outline: 2px solid var(--q-primary); outline-offset: 2px; }
/* Nothing added yet: one wide box */
.wp-me-drop.is-first { grid-column: 1 / -1; min-height: 120px; }

.wp-me-links { margin-top: 10px; border: 1px solid var(--wp-line-strong, rgba(0,0,0,.2)); border-radius: 12px; overflow: hidden; }
.wp-me-link { display: flex; align-items: center; gap: 10px; padding: 6px 10px 10px 12px; }
.wp-me-link + .wp-me-link { border-top: 1px solid var(--wp-line, rgba(0,0,0,.08)); }
.wp-me-no { flex: none; width: 24px; height: 24px; border-radius: 50%; display: grid; place-items: center; font-size: 12px; font-weight: 700; background: var(--q-primary); color: #fff; }
.wp-me-url { display: block; font-size: 12.5px; color: var(--q-primary); }
</style>
