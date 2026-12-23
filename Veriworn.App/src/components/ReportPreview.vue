<template>
  <!-- An authentication report on screen, scaled to the space there is. It is the report customers get, not a copy of its design. -->
  <div ref="box" class="wp-repfit" :class="{ 'is-first': firstPage }">
    <AuthenticationReport v-if="width" :style="{ zoom: Math.min(1, width / PAGE) }" v-bind="$attrs" />
  </div>
</template>

<script setup>
import { ref, onMounted, onBeforeUnmount } from 'vue'
import AuthenticationReport from './AuthenticationReport.vue'

// Everything else given to it goes to the report. firstPage: leave out the pages after the first.
defineOptions({ inheritAttrs: false })
defineProps({ firstPage: Boolean })

const PAGE = 794 // an A4 page, px at full size
const box = ref(null)
const width = ref(0)
let sizes
onMounted(() => {
  width.value = box.value.clientWidth
  sizes = new ResizeObserver(() => { if (box.value?.clientWidth) width.value = box.value.clientWidth })
  sizes.observe(box.value)
})
onBeforeUnmount(() => sizes?.disconnect())
</script>

<style scoped>
.wp-repfit { width: 100%; overflow: hidden; }
.is-first :deep(.wp-ar-page ~ .wp-ar-page) { display: none; }
</style>
