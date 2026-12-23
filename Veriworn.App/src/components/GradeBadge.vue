<template>
  <!-- A shirt's issued grade as a small badge: black and gold for 10★, the header's colour for the rest. -->
  <span v-if="grade.grade" class="wp-gbadge" :class="{ 'is-top': grade.grade.includes('★'), 'is-large': large }" :aria-label="`Issued: ${headline}`" role="img">{{ grade.grade }}</span>
</template>

<script setup>
import { computed } from 'vue'
import { splitHeadline } from '../constants/gradingGuide.js'

// headline: the issued report's, such as "10★ Iconic". Shows nothing when it has no grade.
const props = defineProps({ headline: { type: String, default: '' }, large: Boolean })
const grade = computed(() => splitHeadline(props.headline))
</script>

<style scoped>
.wp-gbadge { display: inline-grid; place-items: center; min-width: 46px; height: 34px; padding: 0 9px; border: 1.5px solid color-mix(in srgb, var(--wp-header-text) 45%, var(--wp-header)); border-radius: 9px;
  background: var(--wp-header); color: var(--wp-header-text); font-family: Graduate, Georgia, serif; font-size: 16px; line-height: 1; white-space: nowrap; }
.wp-gbadge.is-top { border-color: #F2C27C; background: linear-gradient(150deg, #4A3819, #15110A 70%); color: #F2C27C; }
.wp-gbadge.is-large { min-width: 72px; height: 58px; padding: 0 12px; border-radius: 13px; font-size: 25px; }
</style>
