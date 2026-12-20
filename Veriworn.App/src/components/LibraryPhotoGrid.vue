<template>
  <div>
    <div v-if="images.length" class="text-caption text-grey-7 q-mb-sm">
      Pick the view each photo shows, and it's compared only with the same side of your shirt.
      <b>{{ setCount }} of {{ images.length }} set.</b>
      <template v-if="setCount < images.length"> Photos without a view are compared with the whole shirt.</template>
    </div>
    <div class="row q-col-gutter-sm">
      <div v-for="(img, i) in images" :key="img.id" class="col-6 col-sm-3" :class="{ 'col-md-2': !compact }">
        <div class="wp-photo-tile">
          <q-img :src="apiUrl(`/api/source-images/${img.id}/file`)" ratio="1" fit="contain" class="wp-photo-tile-img cursor-pointer" loading="lazy" @click="emit('open', i)" />
          <div class="text-caption q-px-sm q-py-xs ellipsis">{{ img.eventName || img.externalKey }}</div>
          <PhotoViewSelect :model-value="img.view" :loading="saving.has(img.id)" @update:model-value="(v) => setView(img, v)" />
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { apiUrl } from '../stores/companyAddress.js'
// A library's photos, each with a dropdown for the side of the shirt it shows. Every choice is saved straight away.
import { computed, reactive } from 'vue'
import { api } from '../services/api.js'
import PhotoViewSelect from './PhotoViewSelect.vue'

// images: the rows from /api/libraries/{id}/images. compact: fewer across, for narrow windows.
const props = defineProps({ images: { type: Array, default: () => [] }, compact: Boolean })
const emit = defineEmits(['open'])

const saving = reactive(new Set())
const setCount = computed(() => props.images.filter((i) => i.view).length)

async function setView(img, view) {
  const before = img.view
  img.view = view
  saving.add(img.id)
  try { await api.put(`/api/source-images/${img.id}/view`, { view }) }
  catch { img.view = before }   // the error itself is shown by api
  finally { saving.delete(img.id) }
}
</script>
