<template>
  <span class="wp-club-swatch" :style="style" :title="club || ''"></span>
</template>

<script setup>
import { computed } from 'vue'
import { colorFor } from '../stores/lookups.js'

const props = defineProps({ club: { type: String, default: '' }, size: { type: Number, default: 16 } })
const style = computed(() => {
  const [a, b] = colorFor(props.club)
  return {
    width: `${props.size}px`,
    height: `${props.size}px`,
    background: `linear-gradient(135deg, ${a} 0 50%, ${b} 50% 100%)`,
  }
})
</script>
