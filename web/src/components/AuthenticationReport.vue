<template>
  <!--
    The authentication report of the grading spec (section 5): three fixed A4 pages (two for a quick opinion), plus the customer grading guide on the back. Every word comes from the server's
    fixed template (GradingReportBuilder); this component only lays it out. Each .wp-ar-page becomes one PDF page.
  -->
  <div class="wp-ar">
    <!-- Page 1: summary box, the grade sentence, key evidence -->
    <section ref="p1" class="wp-ar-page">
      <header class="wp-ar-head">
        <img v-if="logoUrl" :src="logoUrl" class="wp-ar-logo" alt="" />
        <div class="wp-ar-company">{{ companyName }}</div>
        <q-space />
        <div class="wp-ar-ref">{{ refText }}</div>
      </header>
      <h1 class="wp-ar-title">{{ quick ? 'Quick Opinion' : 'Authentication Report' }}</h1>
      <div class="wp-ar-shirt">{{ shirtTitle }}</div>

      <div class="wp-ar-gradebox" :class="report.passed === false ? 'is-fail' : report.passed ? 'is-pass' : ''">
        <div v-if="!quick" class="wp-ar-grade">{{ report.grade ?? '–' }}</div>
        <div>
          <div class="wp-ar-gradename">{{ quick ? (report.headline || 'Quick opinion') : report.gradeName ?? 'Not graded' }}</div>
          <div class="wp-ar-result">{{ quick ? 'Written opinion only: no grade and no certificate of authenticity'
            : `${report.passed === true ? 'Passed' : report.passed === false ? 'Not passed' : 'Not confirmed'}${report.signature && report.signature !== 'No signature' ? ` · Signature: ${report.signature}` : ''}` }}</div>
        </div>
      </div>

      <table class="wp-ar-summary">
        <tbody>
          <tr v-for="row in pairs" :key="row[0].label">
            <template v-for="f in row" :key="f.label"><th>{{ f.label }}</th><td>{{ f.value }}</td></template>
          </tr>
        </tbody>
      </table>

      <p class="wp-ar-sentence">{{ report.sentence }}</p>
      <p v-if="report.signatureLine" class="wp-ar-sentence wp-ar-sig-line">{{ report.signatureLine }}</p>

      <template v-if="report.keyEvidence.length">
        <h2>Key evidence</h2>
        <ul class="wp-ar-bullets"><li v-for="(k, n) in report.keyEvidence" :key="n">{{ k }}</li></ul>
      </template>
    </section>

    <!-- Page 2: evidence photos -->
    <section v-if="!quick" ref="p2" class="wp-ar-page">
      <h2>Photo evidence</h2>
      <p class="wp-ar-intro">{{ report.evidenceIntro }}</p>
      <div v-for="(e, n) in report.evidence" :key="e.comparisonId" class="wp-ar-photo">
        <div class="wp-ar-pair">
          <figure v-if="e.shirtImageId">
            <BoxOverlay :src="photo(n, 'shirt', e)" :boxes="circles(e, 'refBox')" :ring-color="ring" block />
            <figcaption>Your shirt</figcaption>
          </figure>
          <figure>
            <BoxOverlay :src="photo(n, 'match', e)" :boxes="circles(e, 'matchBox')" :ring-color="ring" block />
            <figcaption>{{ e.game }}{{ e.credit ? ` · Photo: ${e.credit}` : '' }}</figcaption>
          </figure>
        </div>
        <ol class="wp-ar-captions" :aria-label="`Photo ${n + 1}`">
          <li v-for="m in e.marks" :key="m.number" :class="m.matches ? 'ok' : 'bad'">{{ m.caption }}</li>
        </ol>
      </div>
    </section>

    <!-- Page 3: notes, how it works, signature -->
    <section ref="p3" class="wp-ar-page">
      <h2>Provenance</h2>
      <ul class="wp-ar-bullets"><li v-for="(x, n) in report.provenanceNotes" :key="n">{{ x }}</li></ul>
      <h2>Known differences</h2>
      <ul v-if="report.knownDifferences.length" class="wp-ar-bullets"><li v-for="(x, n) in report.knownDifferences" :key="n">{{ x }}</li></ul>
      <p v-else>None found.</p>
      <h2>How it works</h2>
      <p v-for="(x, n) in report.howItWorks" :key="n">{{ x }}</p>

      <div class="wp-ar-sign">
        <img v-if="signatureUrl" :src="signatureUrl" alt="Signature" class="wp-ar-sigimg" />
        <div v-else class="wp-ar-sigblank">Not yet signed</div>
        <div class="wp-ar-signame">{{ signerName || 'Authenticator' }}</div>
        <div v-if="signerRole">{{ signerRole }}</div>
        <div>{{ field('Date issued') }}</div>
      </div>
      <div class="wp-ar-foot">Report {{ field('Report reference') }} · Verify online: {{ field('Verify online') }}</div>
    </section>

    <!-- Back page: the customer grading guide, the same on every report -->
    <section ref="p4" class="wp-ar-page">
      <h1 class="wp-ar-title wp-ar-title--guide">How grading works</h1>
      <GradingGuide compact />
    </section>
  </div>
</template>

<script setup>
// report: the server's GradingReport (draft or issued). Images are crops served by /api/crop, or by photoSrc (the
// public verification page passes one that serves the issued crops without signing in).
import { ref, computed } from 'vue'
import BoxOverlay from './BoxOverlay.vue'
import GradingGuide from './GradingGuide.vue'

const props = defineProps({
  report: { type: Object, required: true },
  shirtTitle: { type: String, default: '' },
  companyName: { type: String, default: '' },
  logoUrl: { type: String, default: '' },
  signatureUrl: { type: String, default: '' },
  signerName: { type: String, default: '' },
  signerRole: { type: String, default: '' },
  // (n, side: 'shirt' | 'match', evidence) => image URL. Default: the signed-in crop endpoint.
  photoSrc: { type: Function, default: null },
})

const p1 = ref(null), p2 = ref(null), p3 = ref(null), p4 = ref(null)
defineExpose({ pages: () => [p1.value, p2.value, p3.value, p4.value].filter(Boolean) })
const quick = computed(() => props.report.kind === 'QuickOpinion')

const ring = '#16A34A'
const field = (label) => props.report.summary.find((f) => f.label === label)?.value ?? ''
const refText = computed(() => { const r = field('Report reference'); return r.startsWith('Assigned') ? 'Draft' : r })
// Two fields to a row, in the fixed order.
const pairs = computed(() => {
  const s = props.report.summary, out = []
  for (let i = 0; i < s.length; i += 2) out.push(s.slice(i, i + 2))
  return out
})
const crop = (kind, id, box) => `/api/crop?kind=${kind}&id=${id}&box=${(box || [0, 0, 1000, 1000]).join(',')}`
const photo = (n, side, e) => props.photoSrc ? props.photoSrc(n, side, e)
  : side === 'shirt' ? crop('shirt', e.shirtImageId, e.shirtCrop) : crop('source', e.sourceImageId, e.matchCrop)
const circles = (e, which) => e.marks.filter((m) => m[which]).map((m) => ({
  key: `${which}-${m.number}`, label: String(m.number), box: m[which], shape: 'circle', tone: m.matches ? 'match' : 'mismatch',
}))
</script>

<style scoped>
.wp-ar { display: flex; flex-direction: column; gap: 24px; align-items: center; }
/* A4 at 794 px wide (96 dpi), fixed height, so every report has the same pages. */
.wp-ar-title--guide { margin-top: 0 !important; margin-bottom: 4px !important; }
.wp-ar-page { width: 794px; height: 1123px; overflow: hidden; background: #fff; color: #1d1d1f; padding: 56px 60px; box-sizing: border-box;
  box-shadow: 0 2px 12px rgba(0,0,0,.12); font-size: 13px; line-height: 1.5; position: relative; }
.wp-ar-head { display: flex; align-items: center; gap: 12px; border-bottom: 2px solid var(--q-primary); padding-bottom: 10px; }
.wp-ar-logo { height: 36px; max-width: 160px; object-fit: contain; }
.wp-ar-company { font-weight: 700; font-size: 15px; }
.wp-ar-ref { font-family: 'JetBrains Mono', monospace; font-size: 12px; color: #555; }
.wp-ar-title { font-size: 26px; line-height: 1.2; margin: 22px 0 2px; font-weight: 700; }
.wp-ar-shirt { color: #555; margin-bottom: 14px; }
.wp-ar-gradebox { display: flex; align-items: center; gap: 16px; border: 2px solid #999; border-radius: 10px; padding: 10px 16px; margin-bottom: 10px; }
.wp-ar-gradebox.is-pass { border-color: #16A34A; } .wp-ar-gradebox.is-fail { border-color: #C62828; }
.wp-ar-grade { font-size: 40px; font-weight: 800; min-width: 70px; text-align: center; }
.wp-ar-gradename { font-size: 17px; font-weight: 700; } .wp-ar-result { color: #555; }
.wp-ar-sentence { font-size: 14px; margin: 6px 0; } .wp-ar-sig-line { color: #444; }
.wp-ar-summary { width: 100%; border-collapse: collapse; margin: 10px 0 4px; font-size: 12px; }
.wp-ar-summary th { text-align: left; font-weight: 600; color: #555; width: 19%; padding: 3px 6px; background: #f5f5f5; border: 1px solid #e3e3e3; }
.wp-ar-summary td { width: 31%; padding: 3px 6px; border: 1px solid #e3e3e3; word-break: break-word; }
h2 { font-size: 16px; line-height: 1.3; margin: 16px 0 6px; font-weight: 700; }
.wp-ar-bullets { margin: 0; padding-left: 18px; } .wp-ar-bullets li { margin-bottom: 3px; }
.wp-ar-intro { color: #444; }
.wp-ar-photo { margin-bottom: 12px; }
.wp-ar-pair { display: flex; gap: 10px; }
.wp-ar-pair figure { flex: 1; margin: 0; }
.wp-ar-pair :deep(img) { max-height: 215px; width: 100%; object-fit: contain; background: #f2f2f2; }
.wp-ar-pair figcaption { font-size: 11px; color: #555; margin-top: 2px; }
.wp-ar-captions { margin: 4px 0 0; padding-left: 0; list-style: none; font-size: 12px; }
.wp-ar-captions .ok { color: #166534; } .wp-ar-captions .bad { color: #991B1B; }
.wp-ar-sign { margin-top: 28px; }
.wp-ar-sigimg { height: 60px; max-width: 240px; object-fit: contain; display: block; }
.wp-ar-sigblank { height: 60px; width: 240px; border-bottom: 1px dashed #999; color: #999; display: flex; align-items: flex-end; }
.wp-ar-signame { font-weight: 700; margin-top: 4px; }
.wp-ar-foot { position: absolute; left: 60px; right: 60px; bottom: 40px; font-size: 11px; color: #777; border-top: 1px solid #ddd; padding-top: 6px; }
</style>
