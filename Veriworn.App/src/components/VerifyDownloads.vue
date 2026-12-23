<template>
  <!-- The verify page's downloads: a card for each issued document, with a small picture of it in the company's colours. -->
  <div class="wp-vdl" :style="colours">
    <article v-for="d in docs" :key="d.kind" class="wp-vdl-card">
      <div class="wp-vdl-art" aria-hidden="true">
        <div class="wp-vdl-sheet" :class="`is-${d.kind}`">
          <template v-if="d.kind === 'certificate'"><i class="wp-vdl-line" /><b>{{ v.report.grade }}</b><i class="wp-vdl-line is-short" /></template>
          <template v-else><div class="wp-vdl-band"><b>{{ v.report.grade || '✓' }}</b></div><i v-for="n in 5" :key="n" class="wp-vdl-row" /></template>
        </div>
      </div>
      <div class="wp-vdl-body">
        <div class="wp-vdl-name">{{ d.name }}</div>
        <div class="wp-vdl-meta">{{ d.about }}</div>
        <div class="wp-vdl-actions">
          <q-btn class="q-px-md" color="primary" unelevated no-caps icon="download" label="Download PDF" :aria-label="`Download the ${d.kind} as a PDF`" :disable="busy" @click="$emit('download', d.kind)" />
          <q-btn class="q-px-sm" flat color="primary" no-caps label="View" :aria-label="`Go to the ${d.kind} on this page`" @click="$emit('view', d.kind)" />
        </div>
      </div>
    </article>
  </div>
</template>

<script setup>
import { computed } from 'vue'
import { documentColours } from '../utils/issuedVersion.js'

// v: the issued version (ApiVerifyResponse). certificate: whether it has one. busy: a PDF is being made.
const props = defineProps({ v: { type: Object, required: true }, certificate: Boolean, busy: Boolean })
defineEmits(['download', 'view'])

const docs = computed(() => [
  ...(props.certificate ? [{ kind: 'certificate', name: 'Certificate of Authenticity', about: 'Front and back, A4 landscape' }] : []),
  { kind: 'report', name: 'Authentication Report', about: 'The full evidence, A4 portrait' },
])
const colours = computed(() => documentColours(props.v))
</script>

<style scoped>
.wp-vdl { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(300px, 100%), 1fr)); gap: 16px; margin-top: 16px; }
.wp-vdl-card { display: flex; overflow: hidden; border: 1px solid var(--wp-line); border-radius: 16px; background: var(--wp-surface);
  box-shadow: 0 1px 2px rgba(0, 0, 0, .05), 0 8px 24px rgba(14, 42, 36, .07); transition: transform .2s, box-shadow .2s; }
.wp-vdl-card:hover { transform: translateY(-3px); box-shadow: 0 2px 4px rgba(0, 0, 0, .06), 0 16px 36px rgba(14, 42, 36, .14); }
.wp-vdl-art { flex: 0 0 124px; display: grid; place-items: center; background: linear-gradient(145deg, color-mix(in srgb, var(--q-primary) 10%, #fff), color-mix(in srgb, var(--q-primary) 26%, #fff)); }
.wp-vdl-sheet { box-shadow: 0 6px 16px rgba(0, 0, 0, .28); transform: rotate(-4deg); transition: transform .25s; }
.wp-vdl-card:hover .wp-vdl-sheet { transform: rotate(0) scale(1.05); }
.wp-vdl-sheet b { font-family: Graduate, Georgia, serif; font-weight: 400; line-height: 1; white-space: nowrap; }
.wp-vdl-sheet.is-certificate { width: 96px; height: 68px; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 6px;
  background: var(--paper); color: var(--on-paper); outline: 1px solid var(--on-paper); outline-offset: -5px; }
.is-certificate b { max-width: 80px; overflow: hidden; font-size: 20px; }
.wp-vdl-line { width: 44px; height: 2px; background: currentColor; opacity: .7; }
.wp-vdl-line.is-short { width: 26px; }
.wp-vdl-sheet.is-report { width: 70px; height: 98px; background: #fff; }
.wp-vdl-band { display: grid; place-items: center; height: 36px; margin-bottom: 8px; overflow: hidden; background: var(--band); color: var(--on-band); }
.is-report b { font-size: 16px; }
.wp-vdl-row { display: block; height: 3px; margin: 0 9px 6px; border-radius: 2px; background: #D5DBD8; }
.wp-vdl-row:nth-child(odd) { margin-right: 22px; }
.wp-vdl-body { flex: 1; min-width: 0; padding: 18px; }
.wp-vdl-name { font-size: 16px; font-weight: 700; line-height: 1.3; }
.wp-vdl-meta { margin-top: 2px; font-size: 13px; color: var(--wp-muted); }
.wp-vdl-actions { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 14px; }
@media (max-width: 420px) { .wp-vdl-art { flex-basis: 96px; } .wp-vdl-sheet.is-certificate { width: 78px; height: 56px; } .wp-vdl-body { padding: 14px 10px 14px 14px; } .wp-vdl-actions { gap: 2px; }
  .wp-vdl-actions :deep(.q-btn) { padding-left: 10px; padding-right: 10px; } .wp-vdl-actions :deep(.on-left) { margin-right: 6px; } }
@media (prefers-reduced-motion: reduce) { .wp-vdl-card, .wp-vdl-sheet { transition: none; } }
</style>
