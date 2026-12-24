<template>
  <!-- Beside the form on the sign-in and first-time setup pages: what Veriworn does, as a picture, and the four steps. -->
  <section class="wp-showcase">
    <div>
      <BrandLogo :height="44" />
      <div class="wp-showcase-tag">{{ PRODUCT.tagline }}</div>
    </div>
    <div class="wp-showcase-body">
      <h1>Was it really worn? <em>See the proof.</em></h1>
      <p>{{ PRODUCT.name }} finds your shirt in match photos and shows you the creases, stains and marks that prove it.</p>
      <div class="wp-showcase-picture"><MatchPicture /><ReportPicture /></div>
      <ol class="wp-showcase-steps">
        <li v-for="s in steps" :key="s.title">
          <q-icon :name="s.icon" size="22px" />
          <div><b>{{ s.title }}</b><span>{{ s.text }}</span></div>
        </li>
      </ol>
    </div>
  </section>
</template>

<script setup>
import { PRODUCT } from '../constants/product.js'
import BrandLogo from './BrandLogo.vue'
import MatchPicture from './MatchPicture.vue'
import ReportPicture from './ReportPicture.vue'

const steps = [
  { icon: 'add_a_photo', title: 'Add Your Shirt', text: 'A few clear photos of it' },
  { icon: 'photo_library', title: 'Add Match Photos', text: 'Folders from the games to check' },
  { icon: 'travel_explore', title: 'We Search And Compare', text: 'Detail by detail, photo by photo' },
  { icon: 'description', title: 'Get Your Report', text: 'Evidence you can share' },
]
</script>

<style scoped>
.wp-showcase { display: flex; flex-direction: column; gap: 24px; padding: 36px clamp(32px, 4.5vw, 80px); color: #fff;
  background: radial-gradient(70% 60% at 78% 70%, rgba(27, 107, 80, 0.55) 0%, rgba(27, 107, 80, 0) 100%),
    repeating-linear-gradient(90deg, rgba(255, 255, 255, 0.028) 0 90px, rgba(255, 255, 255, 0) 90px 180px), var(--wp-header); }
.wp-showcase-tag { margin-top: 6px; font-size: 14px; color: rgba(255, 255, 255, 0.68); }
.wp-showcase-body { width: 100%; max-width: 720px; margin: auto 0; container-type: inline-size; }
/* Sized to its column, so it always fits on one line. */
.wp-showcase h1 { margin: 0; font-family: var(--wp-display); font-weight: 700; font-size: 6.7cqw; white-space: nowrap; line-height: 1.08; letter-spacing: -0.035em; }
/* The brand green is too dark to read as text here, so it underlines white text instead. */
.wp-showcase h1 em { display: inline-block; white-space: nowrap; font-style: normal; text-decoration: underline; text-decoration-color: #12B76A;
  text-decoration-thickness: 0.08em; text-underline-offset: 0.13em; text-decoration-skip-ink: none; padding-bottom: 0.12em; }
.wp-showcase p { margin: 10px 0 22px; font-size: 16.5px; line-height: 1.5; color: rgba(255, 255, 255, 0.8); }
/* On one line, sized to its column like the headline; narrower screens wrap it, as it would be too small to read. */
@media (min-width: 1200px) { .wp-showcase p { font-size: 2.24cqw; white-space: nowrap; } }
/* The picture gives way on short screens, so nothing scrolls. */
.wp-showcase-picture { display: grid; grid-template-columns: 496fr 236fr; gap: calc(100% * 24 / 756); max-width: max(400px, calc((100vh - 475px) * 1.9)); }
.wp-showcase-steps { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; margin: 22px 0 0; padding: 0; list-style: none; }
.wp-showcase-steps li { display: flex; align-items: center; gap: 12px; padding: 10px 14px; border-radius: 12px; background: rgba(255, 255, 255, 0.06); }
.wp-showcase-steps .q-icon { color: #5FDDA2; }
.wp-showcase-steps b { display: block; font-family: var(--wp-display); font-size: 15.5px; font-weight: 650; line-height: 1.3; }
.wp-showcase-steps span { display: block; font-size: 13.5px; line-height: 1.35; color: rgba(255, 255, 255, 0.72); }
@media (min-width: 1024px) and (max-height: 800px) { .wp-showcase-steps span, .wp-showcase-tag { display: none; } .wp-showcase { gap: 16px; padding-block: 24px; } .wp-showcase-steps { margin-top: 14px; }
  .wp-showcase-picture { max-width: max(380px, calc((100vh - 385px) * 1.9)); } }
@media (max-width: 1023px) {
  .wp-showcase { padding: 48px 20px 56px; }
  .wp-showcase > div:first-child { display: none; }
  .wp-showcase-body { max-width: 560px; margin: auto; }
  .wp-showcase-picture { max-width: none; }
}
/* On a phone one line would be tiny, so it takes two. */
@media (max-width: 599px) { .wp-showcase h1 { font-size: 34px; white-space: normal; }
  .wp-showcase-picture { grid-template-columns: 1fr; gap: 20px; } .wp-showcase-picture > :last-child { width: calc(100% * 236 / 496); margin: 0 auto; }
  .wp-showcase-steps { grid-template-columns: 1fr; } }
</style>
