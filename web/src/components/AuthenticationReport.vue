<template>
  <!--
    The authentication report of the grading spec (section 5): fixed A4 pages (the photo evidence runs over as many as
    its photos need; a quick opinion has none), plus the customer grading guide on the back. Every word comes from the server's
    fixed template (GradingReportBuilder); this component only lays it out. Each .wp-ar-page becomes one PDF page.
  -->
  <div ref="root" class="wp-ar" :style="tints">
    <!-- Page 1: summary box, the grade sentence, key evidence -->
    <section class="wp-ar-page">
      <header class="wp-ar-head">
        <img v-if="logoUrl" :src="logoUrl" class="wp-ar-logo" alt="" />
        <div class="wp-ar-company">{{ companyName }}</div>
        <q-space />
        <div class="wp-ar-ref">{{ refText }}</div>
      </header>
      <h1 class="wp-ar-title">{{ quick ? 'Quick Opinion' : 'Authentication Report' }}</h1>
      <div class="wp-ar-shirt">{{ shirtTitle }}</div>

      <div class="wp-ar-gradebox" :class="report.passed === false ? 'is-fail' : report.passed ? 'is-pass' : ''">
        <div v-if="!quick" class="wp-ar-grade">{{ report.grade ?? '–' }}<small>Grade</small></div>
        <div>
          <div class="wp-ar-gradename">{{ quick ? (report.headline || 'Quick opinion') : report.gradeName ?? 'Not graded' }}</div>
          <div class="wp-ar-result">{{ quick ? 'Written opinion only: no grade and no certificate of authenticity'
            : `${report.passed === true ? 'Passed' : report.passed === false ? 'Not passed' : 'Not confirmed'}${report.signature && report.signature !== 'No signature' ? ` · Signature: ${report.signature}` : ''}` }}</div>
        </div>
      </div>

      <!-- The summary: a table of two columns, the label on the left and its value on the right, one field per row -->
      <div class="wp-ar-summary">
        <div v-for="f in report.summary" :key="f.label" class="wp-ar-field">
          <span class="wp-ar-field-label">{{ f.label }}</span>
          <span class="wp-ar-field-value">{{ f.value }}</span>
        </div>
      </div>

      <p class="wp-ar-sentence">{{ report.sentence }}</p>
      <p v-if="report.signatureLine" class="wp-ar-sentence wp-ar-sig-line">{{ report.signatureLine }}</p>

      <template v-if="report.keyEvidence.length">
        <h2>Key evidence</h2>
        <ul class="wp-ar-bullets"><li v-for="(k, n) in report.keyEvidence" :key="n">{{ k }}</li></ul>
      </template>
    </section>

    <!-- Photo evidence: every matching photo (or, when the report is set to links, a link to each), a few to a page -->
    <template v-if="!quick">
    <section v-for="(pg, pi) in evidencePages" :key="`ev${pi}`" class="wp-ar-page">
      <h2>Photo evidence<span v-if="evidencePages.length > 1" class="wp-ar-cont"> · {{ pi + 1 }} of {{ evidencePages.length }}</span></h2>
      <p v-if="pi === 0" class="wp-ar-intro">{{ report.evidenceIntro }}</p>
      <template v-if="report.photosAsLinks">
        <template v-for="{ e, no, header, continued } in pg.items" :key="e.comparisonId">
          <div v-if="header" class="wp-ar-gamehead">{{ header }}<span v-if="continued" class="wp-ar-cont"> · continued</span></div>
          <div class="wp-ar-linkitem">
            <div class="wp-ar-linkhead"><span class="wp-ar-linkno">{{ no + 1 }}</span>Photo {{ no + 1 }}<template v-if="!multiGame"> · {{ e.game }}</template>{{ e.credit ? ` · Photo: ${e.credit}` : '' }}<span v-if="e.result" class="wp-ar-result" :class="resultTone(e.result)">{{ e.result }}</span></div>
            <a v-if="e.url" :href="e.url" target="_blank" rel="noopener noreferrer" class="wp-ar-linkurl">{{ e.url }}</a>
            <div v-else class="wp-ar-linknone">No link entered for this photo.</div>
            <ul class="wp-ar-captions" :aria-label="`Photo ${no + 1}`">
              <li v-for="m in e.marks" :key="m.number" :class="[m.matches ? 'ok' : 'bad', { 'is-confirmed': m.confirmed }]">{{ m.caption.replace(/^\d+\.\s*/, '') }}</li>
            </ul>
          </div>
        </template>
      </template>
      <template v-else>
        <template v-for="{ e, src, no, header, continued } in pg.items" :key="e.comparisonId">
          <div v-if="header" class="wp-ar-gamehead">{{ header }}<span v-if="continued" class="wp-ar-cont"> · continued</span></div>
          <div class="wp-ar-photo">
            <div class="wp-ar-pair">
              <figure v-if="e.shirtImageId">
                <BoxOverlay :src="photo(src, 'shirt', e)" :boxes="circles(e, 'refBox')" :ring-color="ring" />
                <figcaption>Your shirt</figcaption>
              </figure>
              <figure>
                <BoxOverlay :src="photo(src, 'match', e)" :boxes="circles(e, 'matchBox')" :ring-color="ring" />
                <figcaption>{{ e.game }}{{ e.credit ? ` · Photo: ${e.credit}` : '' }}<span v-if="e.result" class="wp-ar-result" :class="resultTone(e.result)">{{ e.result }}</span></figcaption>
              </figure>
            </div>
            <ol class="wp-ar-captions" :aria-label="`Photo ${no + 1}`">
              <li v-for="m in e.marks" :key="m.number" :class="[m.matches ? 'ok' : 'bad', { 'is-confirmed': m.confirmed }]">{{ m.caption }}</li>
            </ol>
          </div>
        </template>
      </template>
    </section>
    </template>

    <!-- Page 3: notes, how it works, signature -->
    <section class="wp-ar-page">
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
    <section class="wp-ar-page">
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

// The colour of a photo's result: a match green, not a match red, anything else grey.
const resultTone = (r) => (/^(Match|Probable)/.test(r) ? 'ok' : r === 'Not a match' ? 'bad' : 'neutral')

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

const root = ref(null)
// Every page in order (each becomes one PDF page).
defineExpose({ pages: () => [...(root.value?.querySelectorAll(':scope > .wp-ar-page') || [])] })
const quick = computed(() => props.report.kind === 'QuickOpinion')
// The photo evidence grouped by game (games in the order they first appear), then split into A4 pages: 3 side-by-side
// pairs to a page, or 6 links. Always at least one page. Each item keeps its place in report.evidence (src, which the
// PDF's photo lookup goes by) and gets its number as shown (no). With more than one game, a game's name heads its
// first photo, and again at the top of a page it carries on to.
const multiGame = computed(() => new Set((props.report.evidence || []).map((e) => e.game)).size > 1)
const evidencePages = computed(() => {
  const groups = new Map()
  ;(props.report.evidence || []).forEach((e, src) => {
    if (!groups.has(e.game)) groups.set(e.game, [])
    groups.get(e.game).push({ e, src })
  })
  const list = [...groups.values()].flat().map((x, no) => ({ ...x, no }))
  const per = props.report.photosAsLinks ? 6 : 3
  const out = []
  for (let i = 0; i < list.length; i += per) {
    const items = list.slice(i, i + per).map((x, k, page) => {
      const prev = k > 0 ? page[k - 1] : list[i - 1]
      const starts = !prev || prev.e.game !== x.e.game
      return { ...x, header: multiGame.value && (starts || k === 0) ? x.e.game : null, continued: !starts }
    })
    out.push({ items })
  }
  return out.length ? out : [{ items: [] }]
})

const ring = '#0F7A52'
// Brand tints as plain rgb() colours: the PDF capture (html2canvas) can't read color-mix(), so they're worked out here
// from the brand colour (--q-primary) and passed in as CSS variables.
function brandRgb() {
  const v = getComputedStyle(document.documentElement).getPropertyValue('--q-primary').trim()
  const h = /^#?([0-9a-f]{6})$/i.exec(v)?.[1] || /^#?([0-9a-f]{3})$/i.exec(v)?.[1].replace(/./g, (c) => c + c)
  if (h) return [0, 2, 4].map((i) => parseInt(h.slice(i, i + 2), 16))
  const m = v.match(/\d+(\.\d+)?/g)
  return m && m.length >= 3 ? m.slice(0, 3).map(Number) : [169, 132, 47]
}
const tint = (rgb, p) => `rgb(${rgb.map((c) => Math.round(255 - (255 - c) * p)).join(', ')})`
const tints = computed(() => { const c = brandRgb(); return { '--ar-tint-4': tint(c, 0.04), '--ar-tint-7': tint(c, 0.07), '--ar-tint-35': tint(c, 0.35), '--ar-tint-45': tint(c, 0.45) } })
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
/* Brand: the company's colour (--q-primary) for the rule, title, grade medal and section marks; the rest stays quiet
   so the report reads cleanly when printed. */
.wp-ar-page::before { content: ''; position: absolute; left: 0; right: 0; top: 0; height: 8px; background: var(--q-primary); }
.wp-ar-head { display: flex; align-items: center; gap: 12px; border-bottom: 1px solid #E4E1D8; padding-bottom: 12px; }
.wp-ar-logo { height: 38px; max-width: 170px; object-fit: contain; }
.wp-ar-company { font-weight: 700; font-size: 15px; letter-spacing: .01em; }
.wp-ar-ref { font-family: 'JetBrains Mono', monospace; font-size: 11.5px; color: var(--q-primary); font-weight: 600;
  padding: 3px 10px; border: 1px solid var(--q-primary); border-radius: 999px; }
.wp-ar-title { font-family: var(--wp-display, inherit); font-size: 30px; line-height: 1.15; margin: 22px 0 2px; font-weight: 700; color: var(--q-primary); letter-spacing: -.01em; }
.wp-ar-shirt { color: #4A4A45; font-size: 14px; font-weight: 600; margin-bottom: 16px; }

/* The grade: a medal in the brand colour beside its name, on a soft tint. */
.wp-ar-gradebox { display: flex; align-items: center; gap: 18px; border-radius: 12px; padding: 12px 18px; margin-bottom: 14px;
  background: var(--ar-tint-7); border: 1px solid var(--ar-tint-35); }
.wp-ar-gradebox.is-pass .wp-ar-result { color: #0F7A52; } .wp-ar-gradebox.is-fail .wp-ar-result { color: #B3261E; }
.wp-ar-grade { flex: none; width: 78px; height: 78px; border-radius: 50%; display: flex; flex-direction: column; align-items: center; justify-content: center;
  background: var(--q-primary); color: #fff; font-family: var(--wp-display, inherit); font-size: 32px; font-weight: 800; line-height: 1;
  box-shadow: 0 0 0 4px #fff, 0 0 0 5px var(--ar-tint-45); }
.wp-ar-grade small { font-size: 9px; font-weight: 700; letter-spacing: .14em; text-transform: uppercase; margin-top: 3px; opacity: .85; }
.wp-ar-gradebox.is-fail .wp-ar-grade { background: #B3261E; }
.wp-ar-gradename { font-size: 18px; font-weight: 700; } .wp-ar-result { color: #555; font-weight: 600; margin-top: 2px; }
.wp-ar-sentence { font-size: 13.5px; margin: 8px 0; } .wp-ar-sig-line { color: #444; }

/* The summary: two columns of fields, each a row with the label on the left and the value on the right. */
.wp-ar-summary { display: grid; grid-template-columns: 1fr; margin: 4px 0 8px; font-size: 11.5px; line-height: 1.3;
  border-top: 2px solid var(--q-primary); padding-top: 4px; }
.wp-ar-field { display: grid; grid-template-columns: 38% 1fr; align-items: baseline; gap: 12px; padding: 3px 8px; border-bottom: 1px solid #ECEAE3; }
.wp-ar-field:nth-child(even) { background: var(--ar-tint-4); }
.wp-ar-field-label { color: #6B6A63; font-size: 10px; font-weight: 700; letter-spacing: .06em; text-transform: uppercase; }
.wp-ar-field-value { font-weight: 600; word-break: break-word; min-width: 0; }
h2 { font-size: 15px; line-height: 1.3; margin: 18px 0 8px; font-weight: 700; padding-left: 10px; border-left: 4px solid var(--q-primary); }
.wp-ar-bullets { margin: 0; padding-left: 18px; } .wp-ar-bullets li { margin-bottom: 3px; }
.wp-ar-intro { color: #444; }
.wp-ar-photo { margin-bottom: 12px; }
/* A game's name over its photos, when the report covers more than one game */
.wp-ar-gamehead { margin: 14px 0 8px; padding-bottom: 4px; border-bottom: 1px solid var(--ar-tint-35); font-size: 13px; font-weight: 700;
  text-transform: uppercase; letter-spacing: .06em; color: var(--q-primary); }
.wp-ar-pair { display: flex; gap: 10px; }
/* Each photo keeps its own shape: sized by max-width / max-height only (the PDF renderer ignores object-fit, so a
   fixed width plus a height cap stretched it), with the circles' frame shrinking to the photo. */
.wp-ar-pair figure { flex: 1; min-width: 0; margin: 0; text-align: center; background: #F4F2EC; border-radius: 8px; padding: 6px; }
.wp-ar-pair :deep(.wp-boxes) { display: inline-block; vertical-align: top; }
.wp-ar-pair :deep(img) { width: auto !important; height: auto !important; max-width: 100%; max-height: 205px; }
.wp-ar-pair figcaption { font-size: 11px; color: #555; margin-top: 2px; }
.wp-ar-captions { margin: 4px 0 0; padding-left: 0; list-style: none; font-size: 12px; }
.wp-ar-result { display: inline-block; margin-left: 8px; padding: 0 7px; border-radius: 999px; font-size: 0.85em; font-weight: 700; }
.wp-ar-result.ok { background: #DCFCE7; color: #166534; }
.wp-ar-result.bad { background: #FEE2E2; color: #991B1B; }
.wp-ar-result.neutral { background: #F1F5F9; color: #475569; }
.wp-ar-captions .ok { color: #166534; } .wp-ar-captions .bad { color: #991B1B; }
.wp-ar-cont { font-weight: 500; color: #777; font-size: 12px; }
.wp-ar-linkitem { margin-bottom: 14px; padding: 10px 14px; border: 1px solid #ECEAE3; border-radius: 8px; background: var(--ar-tint-4); }
.wp-ar-linkhead { display: flex; align-items: center; gap: 8px; font-weight: 700; font-size: 13px; }
.wp-ar-linkno { flex: none; width: 20px; height: 20px; border-radius: 50%; display: grid; place-items: center; font-size: 11px;
  background: var(--q-primary); color: #fff; }
.wp-ar-linkurl { display: block; margin: 4px 0 2px 28px; color: var(--q-primary); word-break: break-all; font-size: 12px; }
.wp-ar-linknone { margin: 4px 0 2px 28px; color: #888; font-style: italic; font-size: 12px; }
.wp-ar-linkitem .wp-ar-captions { margin-left: 28px; list-style: disc; padding-left: 16px; }
.wp-ar-sign { margin-top: 28px; }
.wp-ar-sigimg { height: 60px; max-width: 240px; object-fit: contain; display: block; }
.wp-ar-sigblank { height: 60px; width: 240px; border-bottom: 1px dashed #999; color: #999; display: flex; align-items: flex-end; }
.wp-ar-signame { font-weight: 700; margin-top: 4px; }
.wp-ar-foot { position: absolute; left: 60px; right: 60px; bottom: 40px; font-size: 11px; color: #777; border-top: 2px solid var(--q-primary); padding-top: 6px; }
</style>
