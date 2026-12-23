<template>
  <!-- The verify page's history: every version issued under this reference, newest first, as a timeline of grades. -->
  <section class="wp-vh" :style="documentColours(v)">
    <header class="wp-vh-head">
      <h2 class="wp-vh-title">Version history</h2>
      <span class="wp-vh-count">{{ v.history.length }} versions</span>
    </header>
    <ol id="wp-vh-list" class="wp-vh-list">
      <li v-for="h in rows" :key="h.issue" class="wp-vh-row" :class="{ 'is-current': h.issue === v.issue }">
        <div class="wp-vh-badge" :class="{ 'is-small': h.grade.length > 2 }"><template v-if="h.grade">{{ h.grade }}</template><q-icon v-else name="description" size="20px" /></div>
        <div class="wp-vh-text">
          <div class="wp-vh-name">{{ h.label }}</div>
          <div class="wp-vh-meta">{{ fmtDate(h.issuedUtc) }}<template v-if="h.signerName"> · Signed by {{ h.signerName }}{{ h.signerRole ? `, ${h.signerRole}` : '' }}</template></div>
        </div>
        <div class="wp-vh-tags">
          <span v-if="h.issue === v.issue" class="wp-vh-now"><q-icon name="check_circle" size="15px" />Current</span>
          <span class="wp-vh-ver">v.{{ h.issue }}</span>
        </div>
      </li>
    </ol>
    <q-btn v-if="v.history.length > SHOWN + 1" flat no-caps color="primary" class="wp-vh-more" :icon-right="all ? 'expand_less' : 'expand_more'" aria-controls="wp-vh-list" :aria-expanded="all"
      :label="all ? 'Show Fewer' : `Show ${v.history.length - SHOWN} Earlier Versions`" @click="all = !all" />
  </section>
</template>

<script setup>
import { ref, computed } from 'vue'
import { documentColours } from '../utils/issuedVersion.js'
import { fmtDate } from '../utils/lib.js'

// v: the issued version (ApiVerifyResponse), with its history newest first.
const props = defineProps({ v: { type: Object, required: true } })
const SHOWN = 3
const all = ref(false)

// A headline ("10★ Iconic", "9 · Manually graded", or an older "Grade 9") as the grade for the badge and the words after it.
function split(headline) {
  const m = /^(?:Grade )?(\d+(?:\.\d+)?★?)(?=\s|$)[\s·]*(.*)$/.exec(headline || '')
  return m ? { grade: m[1], label: m[2] || `Grade ${m[1]}` } : { grade: '', label: headline }
}
const rows = computed(() => {
  const list = props.v.history
  // One more is simply shown: a button to reveal a single row isn't worth having.
  return (all.value || list.length <= SHOWN + 1 ? list : list.slice(0, SHOWN)).map((h) => ({ ...h, ...split(h.headline) }))
})
</script>

<style scoped>
.wp-vh { margin-top: 32px; padding: 20px 24px; border: 1px solid var(--wp-line); border-radius: 16px; background: var(--wp-surface);
  box-shadow: 0 1px 2px rgba(0, 0, 0, .05), 0 8px 24px rgba(14, 42, 36, .07); }
.wp-vh-head { display: flex; align-items: center; justify-content: space-between; gap: 12px; margin-bottom: 12px; }
.wp-vh-title { margin: 0; font-size: 20px; font-weight: 700; line-height: 1.3; }
.wp-vh-count { font-size: 13px; color: var(--wp-muted); }
.wp-vh-list { margin: 0; padding: 0; list-style: none; }
.wp-vh-row { position: relative; display: flex; align-items: center; gap: 16px; padding: 10px 0; }
/* The line joining one version's badge to the next */
.wp-vh-row:not(:last-child)::after { content: ''; position: absolute; left: 22px; top: calc(50% + 23px); height: calc(100% - 46px); width: 2px; background: var(--wp-line-strong); }
.wp-vh-badge { flex: none; width: 46px; height: 46px; display: grid; place-items: center; border-radius: 50%; border: 2px solid var(--wp-line-strong); background: var(--wp-surface-2);
  color: var(--wp-muted); font-family: Graduate, Georgia, serif; font-size: 18px; line-height: 1; white-space: nowrap; }
.wp-vh-badge.is-small { font-size: 14px; }
.is-current .wp-vh-badge { border-color: var(--on-band); background: var(--band); color: var(--on-band); box-shadow: 0 4px 12px rgba(0, 0, 0, .2); }
.wp-vh-text { flex: 1; min-width: 0; }
.wp-vh-name { font-size: 15px; font-weight: 600; line-height: 1.35; }
.is-current .wp-vh-name { font-size: 16px; font-weight: 700; }
.wp-vh-meta { margin-top: 2px; font-size: 13px; line-height: 1.4; color: var(--wp-muted); }
.wp-vh-tags { flex: none; display: flex; align-items: center; gap: 10px; }
.wp-vh-now { display: inline-flex; align-items: center; gap: 4px; padding: 4px 10px 4px 7px; border-radius: 99px; background: #E3F4EA; color: #1B5E20; font-size: 12.5px; font-weight: 600; }
.wp-vh-ver { min-width: 32px; text-align: right; font-size: 13px; font-weight: 600; color: var(--wp-muted); }
.wp-vh-more { width: 100%; margin-top: 8px; }
@media (max-width: 480px) {
  .wp-vh { padding: 16px; }
  .wp-vh-row { gap: 12px; }
  .wp-vh-tags { flex-direction: column-reverse; align-items: flex-end; gap: 4px; }
}
</style>
