<template>
  <!--
    A certificate on screen, scaled to the space there is: the front and back side by side and level with each other
    where there is room for both, otherwise (phones, narrow panels) the front on top of the back.
    The PDF is made from GradedCertificate itself, at its full size.
  -->
  <div ref="box" class="wp-certfit">
    <GradedCertificate v-if="width" class="wp-certfit-sides" :class="{ 'is-side': side }" :style="{ zoom }" :branding="branding" :data="data" />
  </div>
</template>

<script setup>
import { ref, computed, onMounted, onBeforeUnmount } from 'vue'
import GradedCertificate from './GradedCertificate.vue'

defineProps({ branding: { type: Object, default: null }, data: { type: Object, required: true } })

const SIDE = 1123 // one side of the certificate, px at full size
const GAP = 24
const ROOM_FOR_BOTH = 900 // narrower than this, two sides next to each other are too small to read

const box = ref(null)
const width = ref(0)
const side = computed(() => width.value >= ROOM_FOR_BOTH)
const zoom = computed(() => Math.min(1, width.value / (side.value ? SIDE * 2 + GAP : SIDE)))

let sizes
onMounted(() => {
  width.value = box.value.clientWidth
  sizes = new ResizeObserver(() => { if (box.value?.clientWidth) width.value = box.value.clientWidth })
  sizes.observe(box.value)
})
onBeforeUnmount(() => sizes?.disconnect())
</script>

<style scoped>
.wp-certfit { width: 100%; overflow: hidden; }
.wp-certfit-sides { width: 1123px; margin: 0 auto; }
.wp-certfit-sides.is-side { flex-direction: row; width: 2270px; }
</style>
