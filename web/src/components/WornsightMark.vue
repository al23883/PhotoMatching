<template>
  <svg :width="size" :height="size" viewBox="0 0 64 64" role="img" :aria-label="PRODUCT.name" :class="{ 'wp-mark--glow': tone === 'onDark' && glow && !framed }">
    <defs>
      <clipPath :id="clipId"><path :d="shirt" /></clipPath>
    </defs>
    <template v-if="framed">
      <rect width="64" height="64" rx="15" fill="#0A1410" />
      <g fill="none" stroke="#E9B949" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round">
        <path d="M7 16 V7 H16" /><path d="M48 7 H57 V16" /><path d="M57 48 V57 H48" /><path d="M16 57 H7 V48" />
      </g>
    </template>
    <g :transform="framed ? 'translate(10.9 10.9) scale(0.66)' : null">
      <path :d="shirt" :fill="colours.body" />
      <g :clip-path="`url(#${clipId})`" fill="none" stroke-linecap="round" :stroke="colours.ridge" :stroke-width="ridgeWidth">
        <path d="M25 47 V40 A7 7 0 0 1 39 40 V45" />
        <path d="M21 50 V40 A11 11 0 0 1 30 29.2 M34.5 29.3 A11 11 0 0 1 43 40 V48" />
        <path d="M17 54 V40 A15 15 0 0 1 47 40 V52" />
        <path d="M13 60 V40 A19 19 0 0 1 51 40 V60" />
        <path v-if="!small" d="M9 60 V40 A23 23 0 0 1 55 40 V60" />
      </g>
      <circle cx="32" cy="40" r="3.2" :fill="colours.focus" />
    </g>
  </svg>
</template>

<script setup>
import { PRODUCT } from '../product.js'
import { computed } from 'vue'

const props = defineProps({
  size: { type: [Number, String], default: 32 },
  tone: { type: String, default: 'onDark' },
  glow: { type: Boolean, default: true },
  framed: { type: Boolean, default: false },
})

const shirt = 'M23 7 L13 10.5 L3 20 L10.5 30 L16 26.5 V57 H48 V26.5 L53.5 30 L61 20 L51 10.5 L41 7 C39.5 11.5 36 14 32 14 C28 14 24.5 11.5 23 7 Z'
const clipId = `wp-clip-${Math.random().toString(36).slice(2, 8)}`
const small = computed(() => Number(props.size) < 48 || props.framed)
const ridgeWidth = computed(() => (props.framed ? 3.1 : small.value ? 3 : 2.3))
const colours = computed(() => (props.tone === 'onDark' || props.framed
  ? { body: '#E9B949', ridge: '#0A1410', focus: '#0A1410' }
  : { body: '#0A1410', ridge: '#FFFFFF', focus: '#E9B949' }))
</script>

<style>
.wp-mark--glow { filter: drop-shadow(0 0 12px rgba(233, 185, 73, 0.35)); }
</style>
