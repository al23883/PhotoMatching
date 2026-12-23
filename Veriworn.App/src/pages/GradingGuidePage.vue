<template>
  <!-- The customer grading guide (grading spec section 9), public: for customers before they submit a shirt. -->
  <div class="wp-guide">
    <header class="wp-guide-hero">
      <BrandLogo v-if="!auth.user" :height="32" tone="onDark" class="wp-guide-logo" />
      <h1>How grading works</h1>
      <p>
        Every shirt is graded by the same fixed rules, so the same evidence always gives the same grade. A named authenticator
        checks and signs every report before it is issued.
      </p>
    </header>
    <GradingGuide />
    <router-link to="/verify" class="wp-guide-verify">
      <q-icon name="verified" size="30px" />
      <span><b>Have a certificate or report?</b>Enter its reference to check it’s genuine</span>
      <q-icon name="arrow_forward" size="24px" />
    </router-link>
  </div>
</template>

<script setup>
import BrandLogo from '../components/BrandLogo.vue'
import GradingGuide from '../components/GradingGuide.vue'
import { auth } from '../stores/auth.js'
</script>

<style scoped>
.wp-guide { max-width: 900px; margin: 0 auto; padding: 32px 16px 64px; line-height: 1.55; }
.wp-guide-hero, .wp-guide-verify { color: #fff; border-radius: 20px; background: radial-gradient(110% 130% at 90% 0%, rgba(46, 160, 95, .38), transparent 60%),
    repeating-linear-gradient(90deg, rgba(255, 255, 255, .025) 0 80px, transparent 80px 160px), #0E2A24; }
.wp-guide-hero { padding: 40px; box-shadow: 0 2px 4px rgba(0, 0, 0, .1), 0 20px 48px rgba(14, 42, 36, .25); }
.wp-guide-logo { margin-bottom: 26px; }
.wp-guide-hero h1 { margin: 0; font-family: var(--wp-display); font-size: clamp(30px, 6vw, 46px); font-weight: 800; line-height: 1.12; letter-spacing: -.02em; }
.wp-guide-hero p { margin: 12px 0 0; max-width: 620px; font-size: 16.5px; color: rgba(255, 255, 255, .82); }
.wp-guide-verify { display: flex; align-items: center; gap: 18px; margin-top: 32px; padding: 22px 24px; text-decoration: none; transition: transform .2s; }
.wp-guide-verify:hover { transform: translateY(-2px); }
.wp-guide-verify span { flex: 1; font-size: 14.5px; color: rgba(255, 255, 255, .82); }
.wp-guide-verify b { display: block; font-size: 18px; color: #fff; }
@media (max-width: 599px) { .wp-guide-hero { padding: 28px 20px; } .wp-guide-verify { padding: 18px; gap: 14px; } }
@media (prefers-reduced-motion: reduce) { .wp-guide-verify { transition: none; } }
</style>
