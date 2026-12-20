<template>
  <!-- The photos of the saved set chosen for a run, to set their views before it starts -->
  <q-expansion-item v-if="images.length" v-model="open" dense dense-toggle icon="photo_library" label="Photo Views" class="wp-panel rounded-borders">
    <div class="q-pa-sm wp-lib-views"><LibraryPhotoGrid :images="images" compact @open="(i) => (viewerIndex = i)" /></div>
    <PhotoViewer :photos="photos" v-model:index="viewerIndex" />
  </q-expansion-item>
</template>

<script setup>
import { apiUrl } from '../stores/companyAddress.js'
import { ref, computed, watch } from 'vue'
import { api } from '../services/api.js'
import LibraryPhotoGrid from './LibraryPhotoGrid.vue'
import PhotoViewer from './PhotoViewer.vue'

const props = defineProps({ libraryId: { type: Number, default: null } })
const images = ref([])
const open = ref(true)
const viewerIndex = ref(null)
const photos = computed(() => images.value.map((i) => ({ src: apiUrl(`/api/source-images/${i.id}/file`), title: i.eventName || i.externalKey })))

watch(() => props.libraryId, async (id) => {
  images.value = []
  if (!id) return
  const found = await api.get(`/api/libraries/${id}/images`)
  if (props.libraryId === id) images.value = found   // ignore a slow answer for a set no longer chosen
}, { immediate: true })
</script>

<style scoped>
.wp-lib-views { max-height: 420px; overflow: auto; }
</style>
