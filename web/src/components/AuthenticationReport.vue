<template>
  <!--
    The authentication report of the grading spec (section 5), as fixed A4 pages: grade first, then the evidence, then
    the explanation, then the grading scale.
      Page 1: the grade (with its name on the scale), the verdict, who checked it and how to verify it (QR code), the
              Result and Shirt tables, the grade sentence, key evidence, and the provenance notes when they fit.
      Photo evidence: as many pages as the photos need, paged by their height so nothing runs into the page footer.
              Notes that didn't fit on page 1 follow the photos.
      Grading page: how it works and the customer grading guide, with the shirt's own grade highlighted.
    Every word comes from the server's fixed template (GradingReportBuilder); this component only lays it out. Each
    .wp-ar-page becomes one PDF page. The brand (colours, fonts) comes from the company's Logo & Colours and report template.
  -->
  <div ref="root" class="wp-ar" :style="brandStyle">
    <!-- Page 1 -->
    <section class="wp-ar-page">
      <header class="wp-ar-band">
        <img v-if="logoUrl" :src="logoUrl" class="wp-ar-logo" alt="" />
        <div v-if="!logoUrl || showName" class="wp-ar-company">{{ companyName }}</div>
        <q-space />
        <div class="wp-ar-kicker">
          <div>{{ quick ? 'Quick opinion' : 'Authentication report' }}</div>
          <div class="wp-ar-ref">{{ refText }}</div>
        </div>
      </header>
      <div class="wp-ar-strip" />
      <div class="wp-ar-body">
        <h1 v-if="shirtTitle" class="wp-ar-title">{{ shirtTitle }}</h1>

        <div class="wp-ar-hero">
          <!-- The grade and verdict -->
          <div class="wp-ar-gradebox" :class="report.passed === false ? 'is-fail' : report.passed ? 'is-pass' : ''">
            <template v-if="!quick">
              <div class="wp-ar-gradeline">{{ report.grade ? `${report.grade} ${title}`.trim() : 'Not graded' }}</div>
              <div class="wp-ar-gradename">{{ report.gradeName || 'Not graded yet' }}</div>
            </template>
            <template v-else>
              <div class="wp-ar-gradeline wp-ar-gradeline--quick">{{ report.headline || 'Quick opinion' }}</div>
              <div class="wp-ar-gradename">Written opinion only: no grade and no certificate of authenticity</div>
            </template>
            <div class="wp-ar-verdicts">
              <span v-if="!quick" class="wp-ar-chip" :class="report.passed === true ? 'ok' : report.passed === false ? 'bad' : ''">
                {{ report.passed === true ? 'Passed' : report.passed === false ? 'Not passed' : 'Not confirmed' }}</span>
              <span v-if="report.signature && report.signature !== 'No signature'" class="wp-ar-chip">Signature: {{ report.signature }}</span>
            </div>
          </div>

          <!-- Who checked it and how to verify it -->
          <div class="wp-ar-verify">
            <div class="wp-ar-qr">
              <img v-if="qr" :src="qr" alt="QR code to verify this report online" />
              <div v-else class="wp-ar-qr-blank">QR code added when issued</div>
            </div>
            <div class="wp-ar-verify-text">
              <div class="wp-ar-label">Verify this report</div>
              <div class="wp-ar-verify-ref">{{ refText }}</div>
              <a v-if="isLink(verifyUrl)" :href="verifyUrl" target="_blank" rel="noopener noreferrer" class="wp-ar-verify-url">{{ shortUrl }}</a>
              <div v-else class="wp-ar-muted">{{ verifyUrl || 'Available once issued' }}</div>
              <div class="wp-ar-label wp-ar-label--gap">Authenticated by</div>
              <img v-if="signatureUrl" :src="signatureUrl" alt="Signature" class="wp-ar-sigimg" />
              <div v-else class="wp-ar-sigblank">Not yet signed</div>
              <div class="wp-ar-signame">{{ signerName || authenticatedBy }}</div>
              <div v-if="signerRole" class="wp-ar-muted">{{ signerRole }}</div>
              <div class="wp-ar-muted">{{ field('Date issued') }}</div>
            </div>
          </div>
        </div>

        <p class="wp-ar-sentence">{{ report.sentence }}</p>
        <p v-if="report.signatureLine" class="wp-ar-sentence wp-ar-sig-line">{{ report.signatureLine }}</p>

        <!-- The details, in two tables: the result, and the shirt -->
        <div class="wp-ar-tables">
          <div>
            <h3 class="wp-ar-tablehead">Result</h3>
            <div class="wp-ar-summary">
              <div v-for="f in resultFields" :key="f.label" class="wp-ar-field">
                <span class="wp-ar-field-label">{{ f.label }}</span><span class="wp-ar-field-value">{{ f.value }}</span>
              </div>
            </div>
          </div>
          <div>
            <h3 class="wp-ar-tablehead">Shirt</h3>
            <div class="wp-ar-summary">
              <div v-for="f in shirtFields" :key="f.label" class="wp-ar-field">
                <span class="wp-ar-field-label">{{ f.label }}</span><span class="wp-ar-field-value">{{ f.value }}</span>
              </div>
            </div>
          </div>
        </div>

        <template v-if="report.keyEvidence.length">
          <h2>Key evidence</h2>
          <ul class="wp-ar-bullets"><li v-for="(k, n) in report.keyEvidence" :key="n">{{ k }}</li></ul>
        </template>

        <div v-if="notesOnFirstPage" class="wp-ar-notes">
          <div><h2>Provenance</h2><ul class="wp-ar-bullets"><li v-for="(x, n) in report.provenanceNotes" :key="n">{{ x }}</li></ul></div>
          <div>
            <h2>Known differences</h2>
            <ul v-if="report.knownDifferences.length" class="wp-ar-bullets"><li v-for="(x, n) in report.knownDifferences" :key="n">{{ x }}</li></ul>
            <p v-else class="wp-ar-none">None found.</p>
          </div>
        </div>
      </div>
    </section>

    <!-- Photo evidence: every matching photo (or, when the report is set to links, a link to each), paged by height -->
    <section v-for="(pg, pi) in evidencePages" :key="`ev${pi}`" class="wp-ar-page">
      <header class="wp-ar-band wp-ar-band--small">
        <img v-if="logoUrl" :src="logoUrl" class="wp-ar-logo" alt="" />
        <div v-if="!logoUrl || showName" class="wp-ar-company">{{ companyName }}</div>
        <q-space /><div class="wp-ar-ref">{{ refText }}</div>
      </header>
      <div class="wp-ar-strip" />
      <div class="wp-ar-body">
        <template v-if="pg.items.length || pi === 0 && !quick">
          <h2>Photo evidence<span v-if="photoPageCount > 1" class="wp-ar-cont"> · {{ pi + 1 }} of {{ photoPageCount }}</span></h2>
          <p v-if="pi === 0" class="wp-ar-intro">{{ report.evidenceIntro }}<span v-if="gamesChecked"> Checked: {{ gamesChecked }}.</span></p>
        </template>
        <template v-if="report.photosAsLinks">
          <template v-for="{ e, no, header, continued } in pg.items" :key="e.comparisonId">
            <div v-if="header" class="wp-ar-gamehead">{{ header }}<span v-if="continued" class="wp-ar-cont"> · continued</span></div>
            <div class="wp-ar-linkitem">
              <div class="wp-ar-linkhead"><span class="wp-ar-linkno">{{ no + 1 }}</span>Photo {{ no + 1 }}<template v-if="!multiGame"> · {{ e.game }}</template>{{ e.credit ? ` · Photo: ${e.credit}` : '' }}<span v-if="e.result" class="wp-ar-result" :class="resultTone(e.result)">{{ e.result }}</span></div>
              <a v-if="e.url" :href="e.url" target="_blank" rel="noopener noreferrer" class="wp-ar-linkurl">{{ e.url }}</a>
              <div v-else class="wp-ar-linknone">No link entered for this photo.</div>
              <ul class="wp-ar-captions" :aria-label="`Photo ${no + 1}`">
                <li v-for="m in e.marks" :key="m.number" :class="[m.matches ? 'ok' : 'bad', { 'is-confirmed': m.confirmed }]">
                  <span class="wp-ar-dot" :class="m.matches ? 'ok' : 'bad'">{{ m.number }}</span>{{ captionText(m) }}</li>
              </ul>
            </div>
          </template>
        </template>
        <template v-else>
          <template v-for="it in pg.items" :key="it.key">
            <div v-if="it.header" class="wp-ar-gamehead">{{ it.header }}<span v-if="it.continued" class="wp-ar-cont"> · continued</span></div>
            <div v-if="it.photoHead" class="wp-ar-linkhead wp-ar-photohead">
              <span class="wp-ar-linkno">{{ it.no + 1 }}</span>Photo {{ it.no + 1 }}<template v-if="!multiGame"> · {{ it.e.game }}</template>{{ it.e.credit ? ` · Photo: ${it.e.credit}` : '' }}<span v-if="it.photoHead === 'more'" class="wp-ar-cont"> · continued</span><span v-if="it.e.result && it.photoHead !== 'more'" class="wp-ar-result" :class="resultTone(it.e.result)">{{ it.e.result }}</span>
            </div>
            <!-- Each feature on its own: your shirt and the match photo, both zoomed in on it, with one circle each -->
            <div class="wp-ar-feats">
              <div v-for="m in it.marks" :key="m.number" class="wp-ar-feat">
                <div class="wp-ar-feat-pics">
                  <div v-for="z in zooms(it, m)" :key="z.side" class="wp-ar-zoom">
                    <template v-if="z.url">
                      <img :src="z.url" :style="z.img" alt="" @load="(ev) => onNatural(z.url, ev)" />
                      <div v-if="z.ring" class="wp-ar-ring" :class="m.matches ? 'ok' : 'bad'" :style="z.ring" />
                    </template>
                    <div v-else class="wp-ar-zoom-none">{{ z.side === 'shirt' ? 'Not located on your shirt photos' : 'Not located on this photo' }}</div>
                    <span class="wp-ar-zoom-label">{{ z.label }}</span>
                  </div>
                </div>
                <div class="wp-ar-feat-cap" :class="m.matches ? 'ok' : 'bad'">
                  <span class="wp-ar-dot" :class="m.matches ? 'ok' : 'bad'">{{ m.number }}</span>{{ captionText(m) }}
                </div>
              </div>
            </div>
          </template>
        </template>

        <!-- The notes follow the photos when page 1 had no room for them -->
        <div v-if="!notesOnFirstPage && pi === evidencePages.length - 1" class="wp-ar-notes wp-ar-notes--stack">
          <div><h2>Provenance</h2><ul class="wp-ar-bullets"><li v-for="(x, n) in report.provenanceNotes" :key="n">{{ x }}</li></ul></div>
          <div>
            <h2>Known differences</h2>
            <ul v-if="report.knownDifferences.length" class="wp-ar-bullets"><li v-for="(x, n) in report.knownDifferences" :key="n">{{ x }}</li></ul>
            <p v-else class="wp-ar-none">None found.</p>
          </div>
        </div>
      </div>
    </section>

    <!-- Grading page: how it works, then the grading scale with the shirt's own grade highlighted -->
    <section class="wp-ar-page">
      <header class="wp-ar-band wp-ar-band--small">
        <img v-if="logoUrl" :src="logoUrl" class="wp-ar-logo" alt="" />
        <div v-if="!logoUrl || showName" class="wp-ar-company">{{ companyName }}</div>
        <q-space /><div class="wp-ar-ref">{{ refText }}</div>
      </header>
      <div class="wp-ar-strip" />
      <div class="wp-ar-body wp-ar-body--guide">
        <h2>How it works</h2>
        <p v-for="(x, n) in report.howItWorks" :key="n" class="wp-ar-how">{{ x }}</p>
        <GradingGuide compact :highlight="quick ? '' : report.grade || ''" />
      </div>
    </section>
  </div>
</template>

<script setup>
// report: the server's GradingReport (draft or issued). Images are crops served by /api/crop, or by photoSrc (the
// public verification page passes one that serves the issued crops without signing in).
import { ref, reactive, computed, watch } from 'vue'
import QRCode from 'qrcode'
import GradingGuide from './GradingGuide.vue'
import { gradeTitle } from '../gradingGuide.js'
import { docPrimary, coverBackground, readableOn, isColour, reportTemplate } from '../branding.js'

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
  // (n, side: 'shirt' | 'match', evidence, mark?) => image URL. Default: the signed-in crop endpoint. A mark is passed
  // for a feature shown on its own customer photo (mark.shirtImageId).
  photoSrc: { type: Function, default: null },
  // The company's brand: { primary, secondary, report: { headingFont, bodyFont, showCompanyName, coverStyle } }.
  // Without one the app's colour is used.
  branding: { type: Object, default: null },
})

const root = ref(null)
// Every page in order (each becomes one PDF page).
defineExpose({ pages: () => [...(root.value?.querySelectorAll(':scope > .wp-ar-page') || [])] })
const quick = computed(() => props.report.kind === 'QuickOpinion')
const title = computed(() => gradeTitle(props.report.grade))
const field = (label) => props.report.summary.find((f) => f.label === label)?.value ?? ''
const refText = computed(() => { const r = field('Report reference'); return !r || r.startsWith('Assigned') ? 'Draft' : r })
const authenticatedBy = computed(() => { const a = field('Authenticated by'); return a && a !== 'Not yet signed' ? a : 'Authenticator' })
const gamesChecked = computed(() => field('Games checked'))

// ---- Brand ----
// Plain hex / rgb() colours only: the PDF capture (html2canvas) can't read color-mix().
const hexRgb = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16))
const tint = (rgb, p) => `rgb(${rgb.map((c) => Math.round(255 - (255 - c) * p)).join(', ')})`
function appPrimary() {
  const v = getComputedStyle(document.documentElement).getPropertyValue('--q-primary').trim()
  return isColour(v) ? (v.length === 4 ? `#${[...v.slice(1)].map((c) => c + c).join('')}` : v) : '#A9842F'
}
const brand = computed(() => {
  const b = props.branding || {}
  return { ...b, primary: isColour(b.primary) ? b.primary : appPrimary(), report: reportTemplate(b.report || {}) }
})
const showName = computed(() => brand.value.report.showCompanyName !== false)
const brandStyle = computed(() => {
  const br = brand.value
  const accent = br.primary.length === 4 ? `#${[...br.primary.slice(1)].map((c) => c + c).join('')}` : br.primary
  const rgb = hexRgb(accent)
  const ink = docPrimary(br) // the brand colour, darkened where needed to read on white
  const band = coverBackground(br)
  const style = {
    '--q-primary': ink,
    '--ar-accent': accent,
    '--ar-band': band,
    '--ar-band-ink': readableOn(band),
    '--ar-strip': `linear-gradient(90deg, ${accent} 0%, ${tint(rgb, 0.55)} 55%, ${tint(rgb, 0.25)} 100%)`,
    '--ar-tint-5': tint(rgb, 0.05),
    '--ar-tint-12': tint(rgb, 0.12),
    '--ar-tint-40': tint(rgb, 0.4),
    '--wp-gg-mark': accent,
    '--wp-gg-mark-bg': tint(rgb, 0.16),
    '--wp-gg-mark-ink': ink,
  }
  if (br.report.headingFont) style['--ar-heading'] = br.report.headingFont
  if (br.report.bodyFont) style.fontFamily = br.report.bodyFont
  return style
})

// ---- Verification: the QR code links to the report's public verification page ----
const isLink = (v) => /^https?:\/\//i.test(v || '')
const verifyUrl = computed(() => field('Verify online'))
const shortUrl = computed(() => verifyUrl.value.replace(/^https?:\/\//i, '').replace(/\/$/, ''))
const qr = ref('')
watch(verifyUrl, async (url) => {
  qr.value = ''
  if (!isLink(url)) return
  try { qr.value = await QRCode.toDataURL(url, { margin: 0, width: 360, errorCorrectionLevel: 'M', color: { dark: '#111111', light: '#FFFFFF' } }) } catch { /* the link is still printed */ }
}, { immediate: true })

// ---- The details, in two tables ----
// Grouped by label, so reports issued before the split still show the same way. Labels are shortened for the table.
const RESULT = ['Grade', 'Signature', 'Photo match', 'Washed', 'Provenance', 'Alterations', 'Service', 'Opinion']
const SHIRT = {
  Player: 'Player', 'Club or country': 'Club', Season: 'Season', Kit: 'Kit', Sleeve: 'Sleeve', Manufacturer: 'Manufacturer',
  Size: 'Size', 'Name and number on back': 'Name and number', Competition: 'Competition', 'Matched game': 'Matched game', 'Match date': 'Date',
}
const resultFields = computed(() => props.report.summary.filter((f) => RESULT.includes(f.label) || f.label.startsWith('Physically inspected')))
const shirtFields = computed(() => props.report.summary.filter((f) => SHIRT[f.label] && !(quick.value && ['Competition', 'Matched game', 'Match date'].includes(f.label)))
  .map((f) => ({ label: SHIRT[f.label], value: f.value })))

// ---- Fitting the pages ----
// Pages are a fixed A4 size, so the photo evidence is paged by an estimate of each block's height (photos have a fixed
// frame; caption lines are counted from their length), leaving the bottom of every page clear for the PDF footer.
const BODY = 1123 - 51 - 30 - 64 // page height, less the band and strip, the top gap and the footer space
const LINE = 17
const lines = (text, perLine) => Math.max(1, Math.ceil(String(text || '').length / perLine))
const bulletsHeight = (list, perLine) => (list || []).reduce((h, t) => h + lines(t, perLine) * LINE + 2, 0)
const notesHeight = computed(() => 44 + Math.max(bulletsHeight(props.report.provenanceNotes, 52), bulletsHeight(props.report.knownDifferences, 52) || LINE))
// Page 1 without the notes: band, title, hero, sentences, the two tables (the Shirt table is the longer), key evidence.
const firstPageHeight = computed(() => {
  const r = props.report
  return (props.shirtTitle ? 44 : 0) + 172 + lines(r.sentence, 100) * 20 + (r.signatureLine ? lines(r.signatureLine, 100) * 20 + 6 : 0) + 16
    + 30 + Math.max(resultFields.value.length, shirtFields.value.length) * 23 + 10
    + (r.keyEvidence.length ? 44 + bulletsHeight(r.keyEvidence, 105) : 0)
})
const notesOnFirstPage = computed(() => firstPageHeight.value + notesHeight.value <= BODY)

const captionText = (m) => m.caption.replace(/^\d+\.\s*/, '')
// Caption rows: two to a row under the photos (each half the width), one to a row for links.
function captionsHeight(marks, perRow, perLine) {
  let h = 0
  for (let i = 0; i < marks.length; i += perRow) h += Math.max(...marks.slice(i, i + perRow).map((m) => lines(captionText(m), perLine))) * 16 + 2
  return h
}
const itemHeight = (e, header) => (header ? 34 : 0) + 26 + 22 + captionsHeight(e.marks, 1, 85) + 16
// Photos: a line naming the photo, then its features two to a row, each a pair of close-ups with its caption under.
const PHOTO_HEAD = 30
const featRowHeight = (marks) => ZOOM + 8 + Math.max(...marks.map((m) => lines(captionText(m), 50))) * 15 + 18

// The photo evidence grouped by game (games in the order they first appear), then paged. Each item keeps its place in
// report.evidence (src, which the PDF's photo lookup goes by) and gets its number as shown (no). With more than one
// game, a game's name heads its first photo, and again at the top of a page it carries on to.
const multiGame = computed(() => new Set((props.report.evidence || []).map((e) => e.game)).size > 1)
const evidencePages = computed(() => {
  if (quick.value) return notesOnFirstPage.value ? [] : [{ items: [] }]
  const groups = new Map()
  ;(props.report.evidence || []).forEach((e, src) => {
    if (!groups.has(e.game)) groups.set(e.game, [])
    groups.get(e.game).push({ e, src })
  })
  const list = [...groups.values()].flat().map((x, no) => ({ ...x, no }))
  const intro = 40 + lines(props.report.evidenceIntro, 100) * 18 + 10
  const pages = []
  let page = null, left = 0
  const newPage = () => { page = { items: [] }; pages.push(page); left = BODY - (pages.length === 1 ? intro : 44) }
  // A block is one item on the page; it may not be split. Starting a new page names the game again (and the photo).
  list.forEach((x, k) => {
    const startsGame = k === 0 || list[k - 1].e.game !== x.e.game
    if (props.report.photosAsLinks) {
      let item = { ...x, key: `l${x.no}`, header: multiGame.value && startsGame ? x.e.game : null, continued: !startsGame }
      let h = itemHeight(x.e, item.header)
      if (!page || (h > left && page.items.length)) {
        newPage()
        if (!item.header && multiGame.value) { item = { ...item, header: x.e.game }; h = itemHeight(x.e, item.header) }
      }
      page.items.push(item)
      left -= h
      return
    }
    const rows = []
    for (let i = 0; i < x.e.marks.length; i += 2) rows.push(x.e.marks.slice(i, i + 2))
    if (!rows.length) rows.push([])
    rows.forEach((marks, r) => {
      const fresh = !page || !page.items.length
      let item = { ...x, key: `p${x.no}-${r}`, marks, photoHead: r === 0 ? 'first' : null,
        header: multiGame.value && startsGame && r === 0 ? x.e.game : null, continued: !(startsGame && r === 0) }
      const height = (it) => (it.header ? 34 : 0) + (it.photoHead ? PHOTO_HEAD : 0) + (marks.length ? featRowHeight(marks) : 0)
      // A photo's name always comes with at least its first row of features.
      if (!page || (height(item) > left && !fresh)) {
        newPage()
        if (!item.photoHead) item = { ...item, photoHead: 'more' }
        if (!item.header && multiGame.value) item = { ...item, header: x.e.game }
      }
      page.items.push(item)
      left -= height(item)
    })
  })
  if (!pages.length) newPage()
  // Notes that didn't fit on page 1 follow the photos, on a page of their own if there's no room left.
  if (!notesOnFirstPage.value && notesHeight.value > left) pages.push({ items: [] })
  return pages
})
const photoPageCount = computed(() => evidencePages.value.filter((p) => p.items.length).length)

const crop = (kind, id, box) => `/api/crop?kind=${kind}&id=${id}&box=${(box || [0, 0, 1000, 1000]).join(',')}`
const photo = (n, side, e, m = null) => props.photoSrc ? props.photoSrc(n, side, e, m)
  : side !== 'shirt' ? crop('source', e.sourceImageId, e.matchCrop)
    : m ? crop('shirt', m.shirtImageId, m.shirtCrop) : crop('shirt', e.shirtImageId, e.shirtCrop)

// ---- Close-ups ----
// Each feature is shown zoomed in on both photos: the photo's crop is enlarged in a square frame so the feature sits in
// the middle with some of the shirt around it, and one circle marks it. Done with plain positioning (no transforms or
// object-fit) so the PDF capture draws it the same. The crop's own size is needed, so it is read when it loads.
const ZOOM = 150 // the close-up frame, in px
const natural = reactive({}) // url => [width, height]
function onNatural(url, ev) {
  const i = ev.target
  if (i.naturalWidth && !natural[url]) natural[url] = [i.naturalWidth, i.naturalHeight]
}
function zooms(it, m) {
  return [['shirt', 'Your shirt', 'refBox'], ['match', 'Match photo', 'matchBox']].map(([side, label, which]) => {
    const box = m[which]
    // A feature found on another of your photos (a close-up, say) is shown on that photo.
    const own = side === 'shirt' && m.shirtImageId && m.shirtCrop ? m : null
    const url = box && (side === 'match' || own || it.e.shirtImageId) ? photo(it.src, side, it.e, own) : null
    if (!url) return { side, label, url: null }
    const size = natural[url]
    // Until its size is known the photo loads out of sight.
    if (!size) return { side, label, url, img: { width: `${ZOOM}px`, left: 0, top: 0, opacity: 0 } }
    const [iw, ih] = size
    const fw = box[2] * iw / 1000, fh = box[3] * ih / 1000
    const cx = box[0] * iw / 1000 + fw / 2, cy = box[1] * ih / 1000 + fh / 2
    // The square shown: about 2.6 times the feature, never smaller than a fifth of the photo or larger than the photo.
    const side2 = Math.min(Math.max(Math.max(fw, fh) * 2.6, Math.min(iw, ih) * 0.2), iw, ih)
    const vx = Math.min(Math.max(cx - side2 / 2, 0), iw - side2), vy = Math.min(Math.max(cy - side2 / 2, 0), ih - side2)
    const k = ZOOM / side2
    // The circle rings the feature, but always fits wholly inside the frame (a large feature fills the close-up).
    const d = Math.min(Math.max(Math.max(fw, fh) * 1.3 * k, 24), ZOOM - 6)
    const rx = Math.min(Math.max((cx - vx) * k, d / 2 + 3), ZOOM - d / 2 - 3)
    const ry = Math.min(Math.max((cy - vy) * k, d / 2 + 3), ZOOM - d / 2 - 3)
    const px = (v) => `${Math.round(v * 10) / 10}px`
    return {
      side, label, url,
      img: { width: px(iw * k), height: px(ih * k), left: px(-vx * k), top: px(-vy * k) },
      ring: { left: px(rx - d / 2), top: px(ry - d / 2), width: px(d), height: px(d) },
    }
  })
}
</script>

<style scoped>
.wp-ar { display: flex; flex-direction: column; gap: 24px; align-items: center; --ar-heading: var(--wp-display, inherit); }
/* A4 at 794 px wide (96 dpi), fixed height, so every report has the same pages. The body stops short of the bottom,
   which is kept clear for the PDF's footer (reference and page number). */
.wp-ar-page { width: 794px; height: 1123px; overflow: hidden; background: #fff; color: #1d1d1f; box-sizing: border-box;
  box-shadow: 0 2px 12px rgba(0,0,0,.12); font-size: 12.5px; line-height: 1.45; position: relative; display: flex; flex-direction: column; }
.wp-ar-body { flex: 1; min-height: 0; overflow: hidden; padding: 26px 56px 0; margin-bottom: 64px; }

/* Brand band: the company's dark colour (or near-black) with its logo, then a strip shading through the brand colour. */
.wp-ar-band { flex: none; display: flex; align-items: center; gap: 14px; height: 92px; padding: 0 56px; background: var(--ar-band); color: var(--ar-band-ink); }
.wp-ar-band--small { height: 46px; }
.wp-ar-strip { flex: none; height: 5px; background: var(--ar-strip); }
.wp-ar-logo { height: 58px; max-width: 220px; object-fit: contain; }
.wp-ar-band--small .wp-ar-logo { height: 28px; max-width: 140px; }
.wp-ar-company { font-family: var(--ar-heading); font-weight: 700; font-size: 16px; letter-spacing: .02em; }
.wp-ar-band--small .wp-ar-company { font-size: 13px; }
.wp-ar-kicker { text-align: right; font-family: var(--ar-heading); font-size: 13px; font-weight: 700; letter-spacing: .14em; text-transform: uppercase; color: var(--ar-accent); }
.wp-ar-ref { font-family: 'JetBrains Mono', monospace; font-size: 11px; letter-spacing: .04em; text-transform: none; opacity: .9; }
.wp-ar-band--small .wp-ar-ref { color: var(--ar-accent); }

h1, h2, h3, .wp-ar-gradeline { font-family: var(--ar-heading); }
.wp-ar-title { font-size: 24px; line-height: 1.2; margin: 0 0 14px; font-weight: 700; letter-spacing: .01em; }
h2 { font-size: 14px; line-height: 1.3; margin: 14px 0 6px; font-weight: 700; text-transform: uppercase; letter-spacing: .06em;
  padding-bottom: 4px; border-bottom: 1px solid var(--ar-tint-40); color: #1d1d1f; }

/* The hero: the grade with its name, beside who checked it and how to verify it */
.wp-ar-hero { display: grid; grid-template-columns: 1fr 268px; gap: 14px; margin-bottom: 10px; }
.wp-ar-gradebox { border-radius: 10px; padding: 16px 20px; background: var(--ar-band); color: var(--ar-band-ink); display: flex; flex-direction: column; justify-content: center;
  border-bottom: 5px solid var(--ar-accent); }
.wp-ar-gradeline { font-size: 40px; line-height: 1.05; font-weight: 700; color: var(--ar-accent); letter-spacing: .01em; }
.wp-ar-gradeline--quick { font-size: 24px; }
.wp-ar-gradename { font-size: 16px; font-weight: 600; margin-top: 6px; }
.wp-ar-verdicts { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 12px; }
.wp-ar-chip { display: inline-block; padding: 2px 10px; border-radius: 999px; font-size: 11px; font-weight: 700; letter-spacing: .04em;
  border: 1px solid currentColor; opacity: .95; }
.wp-ar-chip.ok { background: #DCFCE7; color: #166534; border-color: #DCFCE7; }
.wp-ar-chip.bad { background: #FEE2E2; color: #991B1B; border-color: #FEE2E2; }
.wp-ar-verify { display: flex; gap: 12px; padding: 12px; border-radius: 10px; border: 1px solid var(--ar-tint-40); background: var(--ar-tint-5); }
.wp-ar-qr { flex: none; width: 92px; }
.wp-ar-qr img { width: 92px; height: 92px; display: block; }
.wp-ar-qr-blank { width: 92px; height: 92px; border: 1px dashed #999; border-radius: 6px; display: flex; align-items: center; justify-content: center;
  text-align: center; font-size: 10px; color: #888; padding: 6px; box-sizing: border-box; }
.wp-ar-verify-text { min-width: 0; font-size: 11px; line-height: 1.35; }
.wp-ar-label { font-size: 9.5px; font-weight: 700; letter-spacing: .08em; text-transform: uppercase; color: #6B6A63; }
.wp-ar-label--gap { margin-top: 8px; }
.wp-ar-verify-ref { font-family: 'JetBrains Mono', monospace; font-weight: 700; color: var(--q-primary); }
.wp-ar-verify-url { color: var(--q-primary); word-break: break-all; text-decoration: none; }
.wp-ar-muted { color: #6B6A63; word-break: break-word; }
.wp-ar-sigimg { height: 36px; max-width: 150px; object-fit: contain; display: block; margin: 2px 0; }
.wp-ar-sigblank { height: 30px; width: 140px; border-bottom: 1px dashed #999; color: #999; display: flex; align-items: flex-end; font-size: 10px; }
.wp-ar-signame { font-weight: 700; color: #1d1d1f; }

.wp-ar-sentence { font-size: 13px; margin: 6px 0; } .wp-ar-sig-line { color: #444; }

/* The two tables, side by side: the label on the left and its value on the right, one field per row. */
.wp-ar-tables { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; margin-top: 10px; }
.wp-ar-tablehead { margin: 0; padding: 5px 8px; font-size: 12px; line-height: 1.3; font-weight: 700; letter-spacing: .1em; text-transform: uppercase;
  background: var(--ar-band); color: var(--ar-accent); border-radius: 6px 6px 0 0; }
.wp-ar-summary { font-size: 11px; line-height: 1.3; }
.wp-ar-field { display: grid; grid-template-columns: 44% 1fr; align-items: baseline; gap: 8px; padding: 4px 8px; border-bottom: 1px solid #ECEAE3; }
.wp-ar-field:nth-child(even) { background: var(--ar-tint-5); }
.wp-ar-field-label { color: #6B6A63; font-size: 9.5px; font-weight: 700; letter-spacing: .05em; text-transform: uppercase; }
.wp-ar-field-value { font-weight: 600; word-break: break-word; min-width: 0; }

.wp-ar-bullets { margin: 0; padding-left: 18px; } .wp-ar-bullets li { margin-bottom: 2px; }
.wp-ar-bullets li::marker { color: var(--ar-accent); }
.wp-ar-notes { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; }
.wp-ar-notes--stack { margin-top: 6px; }
.wp-ar-none { margin: 0; }
.wp-ar-intro { color: #444; margin: 0 0 8px; }

/* Photo evidence: each photo named, then each of its features close up on your shirt and the match photo. */
.wp-ar-gamehead { margin: 12px 0 8px; padding-bottom: 4px; border-bottom: 1px solid var(--ar-tint-40); font-size: 12.5px; font-weight: 700;
  text-transform: uppercase; letter-spacing: .06em; color: var(--q-primary); }
.wp-ar-photohead { margin: 6px 0 8px; }
.wp-ar-feats { display: grid; grid-template-columns: 1fr 1fr; gap: 0 14px; }
.wp-ar-feat { margin-bottom: 14px; padding: 6px; border-radius: 8px; background: var(--ar-tint-5); border: 1px solid #ECEAE3; }
.wp-ar-feat-pics { display: flex; gap: 6px; justify-content: center; }
.wp-ar-zoom { position: relative; width: 150px; height: 150px; overflow: hidden; border-radius: 6px; background: #E9E6DD; flex: none; }
.wp-ar-zoom img { position: absolute; max-width: none !important; max-height: none !important; }
/* Border only: the PDF renderer fills a circle that has a box-shadow. */
.wp-ar-ring { position: absolute; border: 2.5px solid #0F7A52; border-radius: 50%; }
.wp-ar-ring.bad { border-color: #E5484D; }
.wp-ar-zoom-label { position: absolute; left: 4px; bottom: 4px; padding: 1px 6px; border-radius: 4px; font-size: 9.5px; font-weight: 600;
  background: rgba(14, 16, 18, .72); color: #fff; }
.wp-ar-zoom-none { position: absolute; inset: 0; display: grid; place-items: center; padding: 12px; text-align: center; font-size: 10.5px; color: #777; }
.wp-ar-feat-cap { display: flex; gap: 6px; align-items: flex-start; margin-top: 6px; font-size: 11.5px; line-height: 1.3; }
.wp-ar-feat-cap.ok { color: #166534; } .wp-ar-feat-cap.bad { color: #991B1B; }
.wp-ar-feat-cap .wp-ar-dot { color: #fff; }
.wp-ar-captions { margin: 6px 0 0; padding-left: 0; list-style: none; font-size: 11.5px; line-height: 1.4; }
.wp-ar-captions li { display: flex; gap: 6px; align-items: flex-start; }
.wp-ar-dot { flex: none; width: 16px; height: 16px; border-radius: 50%; color: #fff; font-size: 9.5px; font-weight: 700; line-height: 16px; text-align: center; margin-top: 0; }
.wp-ar-captions .wp-ar-dot.ok, .wp-ar-captions .wp-ar-dot.bad { color: #fff; }
.wp-ar-dot.ok { background: #0F7A52; } .wp-ar-dot.bad { background: #E5484D; }
.wp-ar-captions .ok { color: #166534; } .wp-ar-captions .bad { color: #991B1B; }
.wp-ar-result { display: inline-block; margin-left: 8px; padding: 0 7px; border-radius: 999px; font-size: 0.85em; font-weight: 700; }
.wp-ar-result.ok { background: #DCFCE7; color: #166534; }
.wp-ar-result.bad { background: #FEE2E2; color: #991B1B; }
.wp-ar-result.neutral { background: #F1F5F9; color: #475569; }
.wp-ar-cont { font-weight: 500; color: #777; font-size: 11px; text-transform: none; letter-spacing: 0; }
.wp-ar-linkitem { margin-bottom: 12px; padding: 8px 12px; border: 1px solid #ECEAE3; border-radius: 8px; background: var(--ar-tint-5); }
.wp-ar-linkhead { display: flex; align-items: center; gap: 8px; font-weight: 700; font-size: 12.5px; }
.wp-ar-linkno { flex: none; width: 20px; height: 20px; border-radius: 50%; display: grid; place-items: center; font-size: 11px;
  background: var(--ar-band); color: var(--ar-band-ink); }
.wp-ar-linkurl { display: block; margin: 4px 0 2px 28px; color: var(--q-primary); word-break: break-all; font-size: 11.5px; }
.wp-ar-linknone { margin: 4px 0 2px 28px; color: #888; font-style: italic; font-size: 11.5px; }
.wp-ar-linkitem .wp-ar-captions { margin-left: 28px; }

/* Grading page */
.wp-ar-body--guide h2:first-child { margin-top: 0; }
.wp-ar-how { margin: 0 0 4px; font-size: 11px; line-height: 1.4; }
.wp-ar-body--guide :deep(.wp-gg h2) { font-family: var(--ar-heading); font-size: 13px; text-transform: uppercase; letter-spacing: .06em;
  margin: 10px 0 4px; padding-bottom: 3px; border-bottom: 1px solid var(--ar-tint-40); }
</style>
