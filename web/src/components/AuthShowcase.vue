<template>
  <!-- Left-hand panel on the sign-in and sign-up pages: what Wornsight is and how it works. -->
  <section class="wp-showcase">
    <div class="wp-showcase-scope" aria-hidden="true">
      <WornsightMark :size="440" tone="onDark" :glow="false" class="wp-showcase-scope-mark" />
      <span class="wp-scope-corner wp-scope-corner--tl" /><span class="wp-scope-corner wp-scope-corner--tr" />
      <span class="wp-scope-corner wp-scope-corner--bl" /><span class="wp-scope-corner wp-scope-corner--br" />
      <span class="wp-scope-scan" />
    </div>

    <div class="wp-showcase-brand">
      <div>
        <BrandWord class="wp-showcase-word" :size="38" />
        <div class="wp-showcase-tag">{{ PRODUCT.tagline }}</div>
      </div>
    </div>

    <div class="wp-showcase-body">
      <div class="wp-showcase-kicker">Match-Worn Photo Matching</div>
      <h1>Find the match <em>your shirt was worn in.</em></h1>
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
import { PRODUCT } from '../product.js'
import WornsightMark from './WornsightMark.vue'
import BrandWord from './BrandWord.vue'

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
.wp-showcase { position: relative; overflow: hidden; display: flex; flex-direction: column; gap: 40px; padding: 48px 56px; color: #EEF2EE;
  background: radial-gradient(55% 50% at 92% -4%, rgba(233, 185, 73, 0.26) 0%, rgba(233, 185, 73, 0) 62%),
    radial-gradient(50% 45% at 0% 100%, rgba(15, 122, 82, 0.28) 0%, rgba(15, 122, 82, 0) 65%),
    repeating-linear-gradient(90deg, rgba(255, 255, 255, 0.022) 0 90px, rgba(255, 255, 255, 0) 90px 180px),
    linear-gradient(165deg, #12261C 0%, #0A1410 55%, #070D0A 100%);
  border-right: 1px solid rgba(233, 185, 73, 0.22); }
.wp-showcase::before { content: ''; position: absolute; left: 50%; top: 50%; width: 280px; height: 280px; transform: translate(-50%, -50%);
  border: 1px solid rgba(255, 255, 255, 0.05); border-radius: 50%; pointer-events: none; }
.wp-showcase > *:not(.wp-showcase-scope) { position: relative; z-index: 1; }

.wp-showcase-scope { position: absolute; right: -150px; bottom: -150px; width: 440px; height: 440px; pointer-events: none; }
.wp-showcase-scope-mark { opacity: 0.08; display: block; }
.wp-scope-corner { position: absolute; width: 46px; height: 46px; border: 2px solid rgba(233, 185, 73, 0.3); }
.wp-scope-corner--tl { top: -18px; left: -18px; border-right: none; border-bottom: none; border-top-left-radius: 10px; }
.wp-scope-corner--tr { top: -18px; right: -18px; border-left: none; border-bottom: none; border-top-right-radius: 10px; }
.wp-scope-corner--bl { bottom: -18px; left: -18px; border-right: none; border-top: none; border-bottom-left-radius: 10px; }
.wp-scope-corner--br { bottom: -18px; right: -18px; border-left: none; border-top: none; border-bottom-right-radius: 10px; }
.wp-scope-scan { position: absolute; left: -10px; right: -10px; top: 0; height: 2px;
  background: linear-gradient(90deg, transparent, rgba(233, 185, 73, 0.9), transparent);
  box-shadow: 0 0 18px 4px rgba(233, 185, 73, 0.28); animation: wp-scan 5.5s cubic-bezier(0.45, 0, 0.55, 1) infinite; }
@keyframes wp-scan { 0% { transform: translateY(0); opacity: 0; } 10% { opacity: 1; } 50% { transform: translateY(440px); opacity: 1; } 60%, 100% { transform: translateY(440px); opacity: 0; } }
@media (prefers-reduced-motion: reduce) { .wp-scope-scan { animation: none; opacity: 0; } }

.wp-showcase-brand { display: flex; align-items: center; gap: 14px; }
.wp-showcase-word { line-height: 1; }
.wp-showcase-tag { font-size: 10px; font-weight: 600; letter-spacing: 0.26em; text-transform: uppercase; color: rgba(238, 242, 238, 0.62); margin-top: 6px; }
.wp-showcase-body { max-width: 600px; margin: auto 0; }
.wp-showcase-kicker { display: inline-flex; align-items: center; gap: 10px; font-size: 11px; font-weight: 700; letter-spacing: 0.24em; text-transform: uppercase; color: var(--wp-header-accent); }
.wp-showcase-kicker::before { content: ''; width: 7px; height: 7px; border-radius: 50%; background: var(--wp-header-accent); box-shadow: 0 0 12px var(--wp-header-accent); }
.wp-showcase h1 { font-family: var(--wp-display); font-weight: 700; font-size: clamp(44px, 5vw, 74px); line-height: 0.96; letter-spacing: -0.035em; margin: 18px 0 20px; color: #fff; }
.wp-showcase h1 em { font-style: normal; color: var(--wp-header-accent); text-shadow: 0 0 36px rgba(233, 185, 73, 0.3); }
.wp-showcase p { font-size: 15.5px; line-height: 1.6; color: rgba(238, 242, 238, 0.76); margin: 0 0 28px; }
.wp-showcase-steps { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
.wp-showcase-step { display: flex; gap: 12px; padding: 14px; border-radius: 12px; background: rgba(255, 255, 255, 0.035); border: 1px solid rgba(255, 255, 255, 0.08);
  backdrop-filter: blur(4px); transition: border-color 0.25s, background 0.25s; }
.wp-showcase-step:hover { border-color: rgba(233, 185, 73, 0.4); background: rgba(233, 185, 73, 0.05); }
.wp-showcase-step-num { font-family: var(--wp-display); font-weight: 700; font-size: 14px; color: #0A1410; background: var(--wp-header-accent); width: 28px; height: 28px; border-radius: 7px; display: inline-flex; align-items: center; justify-content: center; flex-shrink: 0; }
.wp-showcase-step-title { font-family: var(--wp-display); font-size: 17px; font-weight: 600; color: #fff; display: flex; align-items: center; }
.wp-showcase-step-text { font-size: 13px; line-height: 1.45; color: rgba(238, 242, 238, 0.68); margin-top: 3px; }
.wp-showcase-perks { display: flex; flex-wrap: wrap; gap: 8px 18px; margin-top: 24px; font-size: 13px; color: rgba(238, 242, 238, 0.72); }
.wp-showcase-perks span { display: inline-flex; align-items: center; }
@media (max-width: 1023px) {
  .wp-showcase { padding: 32px 24px; gap: 24px; border-right: none; border-bottom: 1px solid rgba(233, 185, 73, 0.22); }
  .wp-showcase-steps { grid-template-columns: 1fr; }
  .wp-showcase-scope { display: none; }
}
</style>
