<template>
  <!--
    Testimonial mark: a shirt whose fabric resolves into a fingerprint whorl. Sky blue with navy ridges on dark
    backgrounds (the header, report covers); navy with white ridges on light ones (pages, paper).
  -->
  <svg :width="size" :height="size" viewBox="0 0 64 64" role="img" :aria-label="PRODUCT.name" :class="{ 'wp-mark--glow': tone === 'onDark' && glow }">
    <defs>
      <clipPath :id="clipId"><path :d="shirt" /></clipPath>
    </defs>
    <path :d="shirt" :fill="body" />
    <g :clip-path="`url(#${clipId})`" fill="none" stroke-linecap="round" :stroke="ridge" :stroke-width="small ? 3 : 2.3">
      <path d="M29 44 V40 A3 3 0 0 1 35 40 V42" />
      <path d="M25 47 V40 A7 7 0 0 1 39 40 V45" />
      <path d="M21 50 V40 A11 11 0 0 1 30 29.2 M34.5 29.3 A11 11 0 0 1 43 40 V48" />
      <path d="M17 54 V40 A15 15 0 0 1 47 40 V52" />
      <path d="M13 60 V40 A19 19 0 0 1 51 40 V60" />
      <path v-if="!small" d="M9 60 V40 A23 23 0 0 1 55 40 V60" />
    </g>
  </svg>
</template>

<script setup>
import { PRODUCT, PRODUCT_WORD } from '../product.js'
import { computed } from 'vue'

const props = defineProps({
  size: { type: [Number, String], default: 32 },
  /** 'onDark' = sky-blue shirt for dark backgrounds, 'onLight' = navy shirt for light pages and paper. */
  tone: { type: String, default: 'onDark' },
  /** A soft glow (small marks only; big watermarks don't need it). */
  glow: { type: Boolean, default: true },
})

const shirt = 'M23 7 L13 10.5 L3 20 L10.5 30 L16 26.5 V57 H48 V26.5 L53.5 30 L61 20 L51 10.5 L41 7 C39.5 11.5 36 14 32 14 C28 14 24.5 11.5 23 7 Z'
const clipId = `wp-clip-${Math.random().toString(36).slice(2, 8)}`
const small = computed(() => Number(props.size) < 48)
const body = computed(() => (props.tone === 'onDark' ? '#3FA7D6' : '#16233F'))
const ridge = computed(() => (props.tone === 'onDark' ? '#16233F' : '#FFFFFF'))
</script>

<style>
.wp-mark--glow { filter: drop-shadow(0 0 10px rgba(63, 167, 214, 0.3)); }
</style>
