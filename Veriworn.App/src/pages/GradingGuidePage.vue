<template>
  <!-- The customer grading guide (grading spec section 9), public: for customers before they submit a shirt. -->
  <div class="wp-guide">
    <div class="text-h4 text-weight-bold">How grading works</div>
    <div class="text-body1 text-grey-8 q-mt-sm">
      Every shirt is graded by the same fixed rules, so the same evidence always gives the same grade. A named authenticator
      checks and signs every report before it is issued.
    </div>
    <GradingGuide class="q-mt-md" />
    <div class="q-mt-lg"><router-link to="/verify">Verify a report</router-link></div>
  </div>
</template>

<script setup>
import GradingGuide from '../components/GradingGuide.vue'
</script>

<style scoped>
.wp-guide { max-width: 820px; margin: 0 auto; padding: 32px 16px 64px; line-height: 1.55; }
</style>
