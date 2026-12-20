<template>
  <!-- A standard-size modal that shows a photo at its natural aspect ratio, with previous/next for a set. -->
  <q-dialog :model-value="index !== null" @update:model-value="(v) => { if (!v) close() }" @keydown="onKey">
    <q-card v-if="current" class="wp-viewer">
      <q-card-section class="row items-center no-wrap q-py-sm">
        <div class="ellipsis">
          <div class="text-subtitle1 text-weight-medium ellipsis">{{ current.title }}</div>
          <div v-if="current.subtitle" class="text-caption text-grey-5 ellipsis">{{ current.subtitle }}</div>
        </div>
        <q-space />
        <span v-if="photos.length > 1" class="text-caption text-grey-5 q-mr-sm">{{ index + 1 }} / {{ photos.length }}</span>
        <q-btn flat round dense icon="open_in_new" :href="current.src" target="_blank"><q-tooltip>Open full size</q-tooltip></q-btn>
        <q-btn flat round dense icon="close" @click="close" />
      </q-card-section>
      <q-separator />
      <div class="wp-viewer-stage">
        <q-spinner v-if="loading" size="32px" color="grey-6" class="absolute-center" />
        <!-- Wheel to zoom at the cursor, drag to pan, double-click to toggle; resets for each photo. -->
        <ZoomPane :key="current.src" class="wp-viewer-zoom">
          <BoxOverlay :src="current.src" :alt="current.title" :boxes="current.boxes || []"
                      :img-style="{ opacity: loading ? 0 : 1 }" @load="loading = false" />
        </ZoomPane>
        <q-btn v-if="photos.length > 1" round unelevated color="white" text-color="black" icon="chevron_left"
               class="wp-viewer-nav left" @click="step(-1)" />
        <q-btn v-if="photos.length > 1" round unelevated color="white" text-color="black" icon="chevron_right"
               class="wp-viewer-nav right" @click="step(1)" />
      </div>
    </q-card>
  </q-dialog>
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import BoxOverlay from './BoxOverlay.vue'
import ZoomPane from './ZoomPane.vue'

// photos: [{ src, title, subtitle?, boxes? }] (boxes as BoxOverlay expects); index: which one is open (null = closed).
const props = defineProps({ photos: { type: Array, default: () => [] }, index: { type: Number, default: null } })
const emit = defineEmits(['update:index'])

const loading = ref(true)
const current = computed(() => (props.index === null ? null : props.photos[props.index]))
watch(() => current.value?.src, () => { loading.value = true })

function close() { emit('update:index', null) }
function step(d) { emit('update:index', (props.index + d + props.photos.length) % props.photos.length) }
function onKey(e) {
  if (e.key === 'ArrowLeft') step(-1)
  else if (e.key === 'ArrowRight') step(1)
}
</script>

<style lang="sass">
.wp-viewer
  width: min(960px, 92vw)
  max-width: 92vw !important
  overflow: hidden

.wp-viewer-stage
  position: relative
  display: flex
  align-items: center
  justify-content: center
  background: #060A08
  min-height: 240px
  img
    display: block
    max-width: 100%
    max-height: 72vh
    width: auto
    height: auto
    object-fit: contain
    transition: opacity 0.2s

.wp-viewer-zoom
  height: 72vh
  img
    max-height: 72vh

.wp-viewer-nav
  position: absolute !important
  top: 50%
  transform: translateY(-50%)
  box-shadow: 0 4px 14px rgba(14, 16, 18, 0.18)
  &.left
    left: 12px
  &.right
    right: 12px
</style>
