<template>
  <!-- The grading scale as cards, top grade first. -->
  <div class="wp-gc-grid">
    <article v-for="(g, i) in GRADE_MEANINGS" :key="g.grade" class="wp-gcard" :class="{ 'is-top': i === 0 }">
      <div class="wp-gcard-badge" :class="`is-${i}`" aria-hidden="true">{{ g.short }}</div>
      <div class="wp-gcard-body">
        <h3><span v-if="g.grade !== g.name">{{ g.grade }}</span> {{ g.name }}</h3>
        <ul>
          <li v-for="[kind, text] in g.ticks" :key="text"><q-icon :name="kind === 'ok' ? 'check_circle' : 'remove_circle_outline'" :class="`is-${kind}`" size="19px" />{{ text }}</li>
        </ul>
      </div>
    </article>
  </div>
</template>

<script setup>
import { GRADE_MEANINGS } from '../constants/gradingGuide.js'
</script>

<style scoped>
.wp-gc-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; }
.wp-gcard { display: flex; align-items: center; gap: 18px; padding: 18px; border: 1px solid var(--wp-line); border-radius: 16px; background: var(--wp-surface);
  box-shadow: 0 1px 2px rgba(0, 0, 0, .05), 0 8px 24px rgba(14, 42, 36, .07); }
.wp-gcard-badge { flex: none; width: 80px; height: 80px; display: grid; place-items: center; border-radius: 16px; font-family: Graduate, Georgia, serif; font-size: 34px; line-height: 1; white-space: nowrap; }
.wp-gcard-badge.is-1 { background: linear-gradient(150deg, #1A8A55, #0A5E37); color: #fff; }
.wp-gcard-badge.is-2 { background: linear-gradient(150deg, #3C7F62, #235C45); color: #fff; }
.wp-gcard-badge.is-3 { background: linear-gradient(150deg, #DCEBE3, #BCD8CA); color: #154533; }
.wp-gcard-badge.is-4 { border: 2px solid #9DB5A9; background: #fff; color: #35594A; }
.wp-gcard h3 { margin: 0 0 6px; font-family: var(--wp-display); font-size: 19px; font-weight: 700; line-height: 1.25; }
.wp-gcard ul { margin: 0; padding: 0; list-style: none; }
.wp-gcard li { display: flex; gap: 7px; margin-top: 4px; font-size: 14.5px; line-height: 1.4; }
.wp-gcard .q-icon { flex: none; margin-top: 1px; }
.wp-gcard .is-ok { color: #1E7B46; } .wp-gcard .is-no { color: var(--wp-muted); }
/* The top grade: the full width, in black and gold */
.wp-gcard.is-top { grid-column: 1 / -1; gap: 26px; padding: 26px; border-color: transparent; background: radial-gradient(120% 160% at 95% 0%, rgba(242, 194, 124, .24), transparent 60%), #111; color: #fff; box-shadow: 0 16px 40px rgba(0, 0, 0, .24); }
.wp-gcard.is-top .wp-gcard-badge { width: 118px; height: 118px; border: 2px solid #F2C27C; background: linear-gradient(150deg, #4A3819, #15110A 70%); color: #F2C27C; font-size: 44px; }
.wp-gcard.is-top h3 { font-size: 26px; color: #F2C27C; }
.wp-gcard.is-top li { font-size: 16px; }
.wp-gcard.is-top .is-ok { color: #6FCF97; }
@media (max-width: 719px) {
  .wp-gc-grid { grid-template-columns: 1fr; }
  .wp-gcard, .wp-gcard.is-top { gap: 16px; padding: 16px; }
  .wp-gcard-badge { width: 68px; height: 68px; font-size: 29px; }
  .wp-gcard.is-top .wp-gcard-badge { width: 86px; height: 86px; font-size: 33px; }
  .wp-gcard.is-top h3 { font-size: 21px; } .wp-gcard.is-top li { font-size: 14.5px; }
}
</style>
