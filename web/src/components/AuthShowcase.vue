<template>
  <!-- Left-hand panel on the sign-in and sign-up pages: what Testimonial is and how it works. -->
  <section class="wp-showcase">
    <WornprintMark class="wp-showcase-watermark" :size="420" tone="onDark" :glow="false" />
    <div class="wp-showcase-brand">
      <WornprintMark :size="40" tone="onDark" />
      <div>
        <div class="wp-showcase-word">{{ PRODUCT_WORD }}</div>
        <div class="wp-showcase-tag">{{ PRODUCT.tagline }}</div>
      </div>
    </div>

    <div class="wp-showcase-body">
      <div class="wp-showcase-kicker">Match-Worn Photo Matching</div>
      <h1>Find out exactly which match <em>your shirt was worn in.</em></h1>
      <p>
        {{ PRODUCT.name }} studies your shirt from its own photos: where the name and number sit, how the fabric pattern
        lines up with the badge and sponsor, printing flaws, creases and marks. Then it searches match photography for
        the same shirt and shows you the evidence, photo by photo.
      </p>

      <div class="wp-showcase-steps">
        <div v-for="(s, i) in steps" :key="s.title" class="wp-showcase-step">
          <div class="wp-showcase-step-num">{{ String(i + 1).padStart(2, '0') }}</div>
          <div>
            <div class="wp-showcase-step-title"><q-icon :name="s.icon" size="18px" class="q-mr-xs" />{{ s.title }}</div>
            <div class="wp-showcase-step-text">{{ s.text }}</div>
          </div>
        </div>
      </div>

      <div class="wp-showcase-perks">
        <span v-for="p in perks" :key="p.text"><q-icon :name="p.icon" size="16px" class="q-mr-xs" />{{ p.text }}</span>
      </div>
    </div>
  </section>
</template>

<script setup>
import { PRODUCT, PRODUCT_WORD } from '../product.js'
import WornprintMark from './WornprintMark.vue'

const steps = [
  { icon: 'add_a_photo', title: 'Add Your Shirt', text: 'Upload a few clear photos: front, back, sleeves and collar.' },
  { icon: 'photo_library', title: 'Add Match Photos', text: 'Drop in folders of photos from the games you want to check.' },
  { icon: 'travel_explore', title: 'We Search And Compare', text: 'Every sighting is checked detail by detail against your shirt.' },
  { icon: 'description', title: 'Get Your Report', text: 'A clear, printable evidence report you can sign and share.' },
]
const perks = [
  { icon: 'lock', text: 'Private to your account' },
  { icon: 'verified', text: 'Evidence you can check yourself' },
  { icon: 'picture_as_pdf', text: 'Print or save as PDF' },
]
</script>

<style scoped>
/* The navy brand panel: a soft sky-blue light from the top right, the halfway line and centre circle marked out. */
.wp-showcase { position: relative; overflow: hidden; display: flex; flex-direction: column; gap: 40px; padding: 48px 56px; color: #EEF3EE;
  background: radial-gradient(60% 55% at 90% 0%, rgba(63, 167, 214, 0.22) 0%, rgba(63, 167, 214, 0) 60%),
    repeating-linear-gradient(90deg, rgba(255, 255, 255, 0.018) 0 80px, rgba(255, 255, 255, 0) 80px 160px),
    linear-gradient(160deg, #1F3360 0%, #16233F 100%);
  border-right: 1px solid rgba(63, 167, 214, 0.2); }
.wp-showcase::before { content: ''; position: absolute; left: 50%; top: 50%; width: 260px; height: 260px; transform: translate(-50%, -50%);
  border: 1px solid rgba(255, 255, 255, 0.06); border-radius: 50%; pointer-events: none; }
.wp-showcase-watermark { position: absolute; right: -90px; bottom: -110px; opacity: 0.06; pointer-events: none; }
.wp-showcase > *:not(.wp-showcase-watermark) { position: relative; }
.wp-showcase-brand { display: flex; align-items: center; gap: 14px; }
.wp-showcase-word { font-family: var(--wp-display); font-weight: 800; font-size: 26px; letter-spacing: 0.06em; color: #fff; line-height: 1; }
.wp-showcase-tag { font-size: 10px; font-weight: 600; letter-spacing: 0.22em; text-transform: uppercase; color: var(--wp-header-accent); margin-top: 4px; }
.wp-showcase-body { max-width: 580px; margin: auto 0; }
.wp-showcase-kicker { display: inline-flex; align-items: center; gap: 8px; font-size: 11px; font-weight: 700; letter-spacing: 0.22em; text-transform: uppercase; color: var(--wp-header-accent); }
.wp-showcase-kicker::before { content: ''; width: 7px; height: 7px; border-radius: 50%; background: var(--wp-header-accent); box-shadow: 0 0 10px var(--wp-header-accent); }
.wp-showcase h1 { font-family: var(--wp-display); font-weight: 800; font-size: clamp(44px, 5vw, 72px); line-height: 0.95; margin: 18px 0 18px; color: #fff; }
.wp-showcase h1 em { font-style: normal; color: var(--wp-header-accent); text-shadow: 0 0 30px rgba(63, 167, 214, 0.35); }
.wp-showcase p { font-size: 15.5px; line-height: 1.6; color: rgba(238, 243, 238, 0.78); margin: 0 0 28px; }
.wp-showcase-steps { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
.wp-showcase-step { display: flex; gap: 12px; padding: 14px; border-radius: 10px; background: rgba(255, 255, 255, 0.04); border: 1px solid rgba(255, 255, 255, 0.08); }
.wp-showcase-step-num { font-family: var(--wp-display); font-weight: 800; font-size: 15px; color: #16233F; background: var(--wp-header-accent); width: 28px; height: 28px; border-radius: 7px; display: inline-flex; align-items: center; justify-content: center; flex-shrink: 0; }
.wp-showcase-step-title { font-family: var(--wp-display); font-size: 18px; font-weight: 700; color: #fff; display: flex; align-items: center; }
.wp-showcase-step-text { font-size: 13px; line-height: 1.45; color: rgba(238, 243, 238, 0.7); margin-top: 3px; }
.wp-showcase-perks { display: flex; flex-wrap: wrap; gap: 8px 18px; margin-top: 24px; font-size: 13px; color: rgba(238, 243, 238, 0.75); }
.wp-showcase-perks span { display: inline-flex; align-items: center; }
@media (max-width: 1023px) {
  .wp-showcase { padding: 32px 24px; gap: 24px; border-right: none; border-bottom: 1px solid rgba(63, 167, 214, 0.2); }
  .wp-showcase-steps { grid-template-columns: 1fr; }
}
</style>
