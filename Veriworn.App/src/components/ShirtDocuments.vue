<template>
  <!--
    A shirt's supporting documents: provenance letters, signed statements, auction records, photos of the player with
    the shirt. Stored in the database under the shirt and its company, with who uploaded each one.
  -->
  <!-- bare: inside the questionnaire's Documents section, which gives it its heading and frame -->
  <q-card :flat="bare" :class="{ 'wp-docs-bare': bare }">
    <q-card-section class="row items-center no-wrap wp-docs-bar">
      <q-space v-if="bare" />
      <div v-else class="col">
        <div class="text-subtitle1 text-weight-medium row items-center">
          <span class="wp-sec-icon wp-sec-icon--sm q-mr-sm"><q-icon name="folder_open" /></span>Documents
        </div>
        <div class="text-caption text-grey-6">Provenance letters, signed statements, auction records and anything else that backs up this shirt.</div>
      </div>
      <q-btn color="primary" unelevated no-caps icon="upload_file" label="Add Documents" :loading="uploading" @click="fileInput.click()" />
      <input ref="fileInput" type="file" :accept="accept" multiple hidden @change="upload" />
    </q-card-section>

    <q-card-section class="q-pt-none">
      <div v-if="!loaded" class="row items-center q-gutter-sm text-grey-6"><q-spinner size="18px" /><span>Loading…</span></div>
      <EmptyState v-else-if="!docs.length" icon="description" title="No documents yet"
        text="Add a PDF, a photo or a Word document. Everyone in your company can see the documents for this shirt." />
      <q-list v-else separator class="wp-doc-list">
        <q-item v-for="d in docs" :key="d.id" class="wp-doc">
          <q-item-section avatar>
            <div class="wp-doc-icon"><q-icon :name="iconFor(d)" /></div>
          </q-item-section>
          <q-item-section>
            <q-item-label class="wp-doc-name ellipsis">
              <a :href="d.url" target="_blank" rel="noopener">{{ d.fileName }}</a>
            </q-item-label>
            <q-item-label caption>
              <span v-if="d.description" class="wp-doc-desc">{{ d.description }} · </span>{{ size(d.length) }} · {{ fmtDate(d.createdUtc) }}<span v-if="d.uploadedBy"> · {{ d.uploadedBy }}</span>
            </q-item-label>
          </q-item-section>
          <q-item-section side class="wp-doc-actions">
            <div class="row no-wrap items-center">
              <q-btn flat round dense icon="edit_note" @click="describe(d)"><q-tooltip>Say what this document is</q-tooltip></q-btn>
              <q-btn flat round dense icon="download" :href="`${d.url}?download=true`"><q-tooltip>Download</q-tooltip></q-btn>
              <q-btn flat round dense icon="delete" color="negative" @click="remove(d)"><q-tooltip>Delete</q-tooltip></q-btn>
            </div>
          </q-item-section>
        </q-item>
      </q-list>
    </q-card-section>
  </q-card>
</template>

<script setup>
import { ref, onMounted, watch } from 'vue'
import { useQuasar } from 'quasar'
import { api } from '../services/api.js'
import { fmtDate, dialogButtons } from '../utils/lib.js'
import EmptyState from './EmptyState.vue'

const props = defineProps({ shirtId: { type: Number, required: true }, bare: Boolean })
const emit = defineEmits(['count'])
const $q = useQuasar()
const accept = '.pdf,.jpg,.jpeg,.png,.webp,.gif,.doc,.docx,.txt'

const docs = ref([])
watch(docs, (list) => emit('count', list.length))
const loaded = ref(false)
const uploading = ref(false)
const fileInput = ref(null)

async function load() {
  try { docs.value = await api.get(`/api/shirts/${props.shirtId}/documents`) } finally { loaded.value = true }
}

async function upload(e) {
  const files = [...(e.target.files || [])]
  e.target.value = ''
  if (!files.length) return
  const fd = new FormData()
  files.forEach((f) => fd.append('files', f))
  uploading.value = true
  try {
    docs.value = await api.upload(`/api/shirts/${props.shirtId}/documents`, fd)
    $q.notify({ type: 'positive', icon: 'upload_file', message: files.length === 1 ? `Added ${files[0].name}` : `Added ${files.length} documents` })
  } finally { uploading.value = false }
}

function describe(d) {
  $q.dialog({
    title: 'What is this document?',
    message: d.fileName,
    prompt: { model: d.description || '', type: 'text', outlined: true, counter: true, maxlength: 500, placeholder: 'e.g. Letter from the kit manager' },
    ...dialogButtons('Save', 'save'),
  }).onOk(async (text) => {
    await api.put(`/api/shirts/${props.shirtId}/documents/${d.id}`, { description: text })
    await load()
  })
}

function remove(d) {
  $q.dialog({ title: `Delete "${d.fileName}"?`, message: 'The document is removed for everyone in your company.', ...dialogButtons('Delete', 'delete', 'negative') })
    .onOk(async () => { await api.del(`/api/shirts/${props.shirtId}/documents/${d.id}`); await load() })
}

const iconFor = (d) => d.contentType === 'application/pdf' ? 'picture_as_pdf'
  : d.contentType.startsWith('image/') ? 'image'
  : d.contentType.includes('word') ? 'article' : 'description'
const size = (n) => n < 1024 ? `${n} B` : n < 1024 * 1024 ? `${Math.round(n / 1024)} KB` : `${(n / 1024 / 1024).toFixed(1)} MB`

onMounted(load)
watch(() => props.shirtId, load)
</script>

<style scoped>
.wp-docs-bare { border: 0; border-radius: 0; box-shadow: none; }
.wp-docs-bare > .q-card__section { padding: 20px; }
</style>
