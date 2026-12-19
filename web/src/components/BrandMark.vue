<template>
  <!-- The shirt on its own. The artwork is the files in assets/brand, used as supplied. -->
  <span class="wp-brand-art" :style="{ width: `${width}px` }" v-html="art[tone]" />
</template>

<script setup>
import { computed } from 'vue'
import onLight from '../assets/brand/veriworn-mark-full-colour.svg?raw'
import onDark from '../assets/brand/veriworn-mark-reversed.svg?raw'
import white from '../assets/brand/veriworn-mark-white.svg?raw'
import black from '../assets/brand/veriworn-mark-black.svg?raw'

// height: in pixels; the width follows the artwork. tone: onLight, onDark, white or black (brandTone in branding.js picks one).
const props = defineProps({
  height: { type: Number, default: 32 },
  tone: { type: String, default: 'onDark' },
})
const art = { onLight, onDark, white, black }
const [, , artWidth, artHeight] = onLight.match(/viewBox="([^"]+)"/)[1].split(' ').map(Number)
const width = computed(() => Math.round((props.height * artWidth) / artHeight * 10) / 10)
</script>

<style>
.wp-brand-art { display: inline-block; flex-shrink: 0; line-height: 0; }
.wp-brand-art svg { display: block; width: 100%; height: auto; }
</style>
