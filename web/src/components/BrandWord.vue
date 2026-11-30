<template>
  <span class="wp-brandword" :class="`wp-brandword--${tone}`" :style="{ fontSize: `${size}px` }" role="img" :aria-label="PRODUCT.name">
    <span aria-hidden="true">{{ beforeEye }}</span><svg v-if="eye" class="wp-brandword-eye" viewBox="0 0 54 73" aria-hidden="true">
      <path class="wp-brandword-handle" d="M35 40 L49 67" fill="none" stroke-width="11.5" stroke-linecap="round" />
      <circle cx="23" cy="25" r="17.5" fill="none" stroke="currentColor" stroke-width="10.5" />
      <path class="wp-brandword-glint" d="M14.5 22 A9 9 0 0 1 21 15.8" fill="none" stroke-width="3.6" stroke-linecap="round" />
    </svg><span aria-hidden="true">{{ afterEye }}</span><span class="wp-brandword-accent" aria-hidden="true">{{ accent }}<svg v-if="shirtT" class="wp-brandword-shirt" viewBox="0 0 60 70">
      <path d="M22.5 0 L10 3.5 L0 14.5 L8 27 L16 22.5 V70 H44 V22.5 L52 27 L60 14.5 L50 3.5 L37.5 0 Q30 9 22.5 0 Z" fill="currentColor" stroke="currentColor" stroke-width="2.4" stroke-linejoin="round" />
    </svg></span>
  </span>
</template>

<script setup>
import { PRODUCT, PRODUCT_WORD } from '../product.js'

defineProps({
  tone: { type: String, default: 'onDark' },
  size: { type: Number, default: 24 },
})

const split = Math.max(0, PRODUCT_WORD.indexOf('SIGHT'))
const shirtT = PRODUCT_WORD.endsWith('T')
const plain = PRODUCT_WORD.slice(0, split)
const accent = PRODUCT_WORD.slice(split, shirtT ? -1 : undefined)
const eyeAt = plain.indexOf('O')
const eye = eyeAt >= 0
const beforeEye = eye ? plain.slice(0, eyeAt) : plain
const afterEye = eye ? plain.slice(eyeAt + 1) : ''
</script>

<style>
.wp-brandword.wp-brandword { display: inline-flex; align-items: baseline; font-family: 'Barlow Condensed', 'Arial Narrow', sans-serif; font-weight: 800;
  letter-spacing: 0.07em; line-height: 1; white-space: nowrap; }
.wp-brandword-accent { display: inline-flex; align-items: baseline; }
.wp-brandword-shirt { display: inline-block; align-self: baseline; width: 0.6em; height: 0.7em; margin-left: 0.01em; overflow: visible; }
.wp-brandword-eye { display: inline-block; align-self: baseline; width: 0.54em; height: 0.73em; margin: 0 0.06em 0 0; transform: translateY(0.01em); }
.wp-brandword-handle, .wp-brandword-glint { stroke: var(--wp-header-accent); }
.wp-brandword--onLight .wp-brandword-handle, .wp-brandword--onLight .wp-brandword-glint { stroke: #A97C1F; }
.wp-brandword--onDark { color: #FFFFFF; }
.wp-brandword--onDark .wp-brandword-accent { color: var(--wp-header-accent); }
.wp-brandword--onLight { color: var(--wp-text); }
.wp-brandword--onLight .wp-brandword-accent { color: #A97C1F; }
</style>
