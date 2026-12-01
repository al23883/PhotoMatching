<template>
  <!--
    The finished report from the report builder: an optional green cover, then the report itself.
    Used for the Preview tab and, with `paper`, laid out at A4 width off-screen to make the PDF.
    Elements marked .pdf-block are never split across PDF pages.
  -->
  <div class="wp-final" :class="{ 'wp-final--paper': paper }" :style="docStyle">
    <div v-if="b.includeCover" ref="cover" class="wp-print-cover wp-final-cover">
      <div class="wp-print-cover-brand">
        <template v-if="t.showProductBrand">
          <WornsightMark :size="60" :tone="coverDark ? 'onDark' : 'onLight'" />
          <div class="wp-print-cover-word">{{ PRODUCT_WORD }}</div>
        </template>
        <!-- Who issued it: the user's own logo, on a white tile so any logo reads on the dark cover -->
        <div v-if="showLogo || companyName" class="wp-final-issuer wp-final-issuer--cover">
          <span v-if="t.preparedByLabel" class="wp-final-issuer-by">{{ t.preparedByLabel }}</span>
          <span v-if="showLogo" class="wp-final-issuer-tile"><img :src="br.logo" alt="" /></span>
          <span v-if="companyName" class="wp-final-issuer-name">{{ companyName }}<span v-if="br.tagline" class="wp-final-issuer-tag">{{ br.tagline }}</span></span>
        </div>
      </div>
      <div>
        <div class="wp-print-cover-kicker">{{ fillT(t.kicker) }}</div>
        <div class="wp-print-cover-title">{{ b.title }}</div>
        <div class="wp-print-cover-sub">{{ b.subtitle }}</div>
        <div class="wp-print-cover-verdict">{{ b.headline }}</div>
      </div>
      <div class="wp-print-cover-foot">
        <div>Ref {{ ref_ }}</div>
        <div>{{ fmtDate(run.finishedUtc || run.createdUtc) }}</div>
      </div>
    </div>

    <div ref="sheet" class="wp-final-sheet">
      <div class="pdf-block">
        <div class="row items-center no-wrap q-mb-md">
          <template v-if="t.showProductBrand">
            <WornsightMark :size="30" tone="onLight" />
            <div class="q-ml-sm">
              <div class="font-display text-weight-bold" style="letter-spacing: 0.18em">{{ PRODUCT_WORD }}</div>
              <div class="wp-eyebrow" style="font-size: 10px">{{ fillT(t.kicker) }}</div>
            </div>
          </template>
          <div v-else class="wp-eyebrow" style="font-size: 11px">{{ fillT(t.kicker) }}</div>
          <q-space />
          <div v-if="showLogo || companyName" class="wp-final-issuer">
            <img v-if="showLogo" :src="br.logo" alt="" class="wp-final-issuer-logo" />
            <span v-if="companyName" class="wp-final-issuer-name">{{ companyName }}</span>
          </div>
          <div class="wp-ref text-right">Ref {{ ref_ }}<br />{{ fmtDate(run.finishedUtc || run.createdUtc) }}</div>
        </div>
        <div class="wp-title" style="font-size: 30px">{{ b.title }}</div>
        <div class="text-body2 text-grey-7">{{ b.subtitle }}</div>
        <div v-if="t.introText" class="wp-final-point-text pre-wrap q-mt-sm">{{ fillT(t.introText) }}</div>
      </div>

      <!-- The shirt itself comes first: its reference photos, then its details -->
      <template v-if="b.shirtSection?.include">
        <div v-for="(row, i) in shirtPhotoRows" :key="i" class="pdf-block">
          <div v-if="i === 0" class="wp-final-h">{{ hd.shirt || 'Your Shirt' }}</div>
          <div class="wp-final-shirt-photos">
            <figure v-for="p in row" :key="p.id" class="wp-final-shirt-photo">
              <div class="wp-final-shirt-frame"><img :src="`/api/shirt-images/${p.id}/file`" :alt="viewLabel(p.view)" /></div>
              <figcaption>{{ viewLabel(p.view) }}</figcaption>
            </figure>
          </div>
        </div>
        <div v-if="facts.length" class="pdf-block">
          <div v-if="!shirtPhotoRows.length" class="wp-final-h">{{ hd.shirt || 'Your Shirt' }}</div>
          <div class="wp-final-facts">
            <div v-for="f in facts" :key="f.label" class="wp-final-fact">
              <div class="wp-final-fact-label">{{ f.label }}</div>
              <div class="wp-final-fact-value">{{ f.value }}</div>
            </div>
          </div>
        </div>
      </template>

      <div class="pdf-block">
        <div class="wp-final-h">{{ hd.shortAnswer }}</div>
        <div class="wp-verdict-line">{{ b.headline }}</div>
      </div>
      <div v-for="it in on(b.summary)" :key="it.id" class="wp-final-point pdf-block">
        <div class="wp-final-point-title">{{ it.title }}</div>
        <div v-if="it.text" class="wp-final-point-text">{{ it.text }}</div>
      </div>

      <template v-if="on(b.events).length">
        <div class="wp-final-h pdf-block">{{ hd.events }}</div>
        <div v-for="it in on(b.events)" :key="it.id" class="wp-final-block pdf-block">
          <div class="row items-center"><q-badge :color="eventResult(run, it).color" :label="eventResult(run, it).label" class="q-mr-sm" /><b>{{ it.title }}</b></div>
          <div class="wp-final-point-text pre-wrap">{{ it.text }}</div>
        </div>
      </template>

      <template v-if="on(b.photos).length">
        <div class="wp-final-h pdf-block">{{ hd.photos }}</div>
        <template v-for="g in photoGroups" :key="g.game">
          <!-- One game: its overall rating (all its photos combined), then the photos picked from it -->
          <div class="wp-final-game pdf-block">
            <div class="wp-final-game-name">{{ g.game }}</div>
            <div class="wp-final-game-rating">Combined verdict: <b>{{ g.label }}, {{ g.overall ?? '—' }}/100</b> · {{ g.combined }} photo{{ g.combined === 1 ? '' : 's' }} combined · {{ g.agreements }} distinctive detail{{ g.agreements === 1 ? '' : 's' }} agree<span v-if="g.setAside"> · {{ g.setAside }} photo{{ g.setAside === 1 ? '' : 's' }} set aside (possibly a different shirt, e.g. after half-time)</span></div>
          </div>
        <template v-for="it in g.items" :key="it.id">
          <div class="wp-final-photo pdf-block">
            <!-- The game photo as it was taken, no rings: the matching details are shown one at a time below it -->
            <img :src="`/api/source-images/${it.imageId}/file`" alt="" class="wp-final-photo-img" />
            <div>
              <div class="row items-center q-mb-xs">
                <q-badge :color="verdictColor(it.verdict)" :label="`${verdictLabel(it.verdict)} · ${it.score}/100`" class="q-mr-sm" />
                <b>{{ it.title }}</b>
              </div>
              <div class="wp-final-point-text pre-wrap">{{ it.text }}</div>
              <div v-if="it.includeDetails && h.matchingDetails(it.comparisonId).length" class="wp-final-details">
                <div v-for="f in h.matchingDetails(it.comparisonId)" :key="f.shirtFeatureId" class="wp-final-detail">
                  <span class="wp-final-detail-cat">{{ splitWords(f.category) }}</span>
                  <span>{{ f.observation }}</span>
                </div>
              </div>
            </div>
          </div>
          <!-- Then each matching detail on its own: your shirt next to the match photo, one ring on each picture.
               Photos whose close-ups were never picked show every matching detail. -->
          <CloseUpGallery v-if="comp(it) && (it.closeups === undefined || it.closeups.length)" compact report :zoomable="!paper"
            :only="it.closeups ?? null" :image-id="it.imageId"
            :landmark-regions="comp(it).landmarkRegions || []" :shirt-landmarks="run.shirtLandmarks" :findings="comp(it).findings"
            class="wp-final-closeups" />
        </template>
        </template>
        <div class="wp-final-game-note pdf-block">Combined verdict: each game's photos are pooled detail by detail and scored with the same rules as a single photo. Details seen in different photos add up; a detail seen in several photos counts once. Photos that don't match, or that were rejected on review, are set aside.</div>
      </template>

      <div class="row q-col-gutter-lg pdf-block" v-if="on(b.caveats).length || on(b.nextSteps).length">
        <div class="col-6" v-if="on(b.caveats).length">
          <div class="wp-final-h">{{ hd.caveats }}</div>
          <ul class="wp-final-list"><li v-for="it in on(b.caveats)" :key="it.id">{{ it.text }}</li></ul>
        </div>
        <div class="col-6" v-if="on(b.nextSteps).length">
          <div class="wp-final-h">{{ hd.nextSteps }}</div>
          <ul class="wp-final-list"><li v-for="it in on(b.nextSteps)" :key="it.id">{{ it.text }}</li></ul>
        </div>
      </div>

      <template v-if="provenance.length">
        <div class="wp-final-h pdf-block">{{ hd.provenance }}</div>
        <div v-for="p in provenance" :key="p.id" class="wp-final-block pdf-block">
          <b v-if="p.title">{{ p.title }}</b>
          <div class="wp-final-point-text pre-wrap">{{ p.text }}</div>
        </div>
      </template>

      <div v-if="b.signature.include" class="wp-final-sign pdf-block">
        <div class="wp-final-h">{{ hd.signed }}</div>
        <div class="wp-final-point-text pre-wrap q-mb-md">{{ b.signature.statement }}</div>
        <img v-if="b.signature.image" :src="b.signature.image" class="wp-final-sign-img" />
        <div v-else class="wp-final-sign-blank" />
        <div class="wp-final-sign-meta">
          <div><b>{{ b.signature.name || ' ' }}</b><span v-if="b.signature.role"> · {{ b.signature.role }}</span></div>
          <div>{{ b.signature.date ? new Date(b.signature.date).toLocaleDateString('en-GB', { dateStyle: 'long' }) : '' }}</div>
        </div>
      </div>

      <div v-if="b.includeMethod" class="pdf-block">
        <div class="wp-final-h">{{ hd.method }}</div>
        <div class="wp-final-point-text pre-wrap">{{ fillT(t.methodText) }}</div>
      </div>

      <!-- Who issued it: the company's details -->
      <div v-if="t.showContact && (contact.length || br.legalName || br.registrationNumber)" class="wp-final-contact pdf-block">
        <div class="wp-final-h">{{ hd.contact }}</div>
        <div class="wp-final-contact-body">
          <img v-if="br.logo" :src="br.logo" alt="" class="wp-final-contact-logo" />
          <div>
            <div class="text-weight-bold">{{ br.legalName || br.name }}</div>
            <div v-for="(l, i) in contact" :key="i">{{ l }}</div>
            <div v-if="br.registrationNumber" class="wp-final-contact-reg">{{ br.registrationNumber }}</div>
          </div>
        </div>
      </div>

      <div v-if="t.disclaimer" class="wp-final-disclaimer pdf-block pre-wrap">{{ fillT(t.disclaimer) }}</div>
    </div>
  </div>
</template>

<script setup>
import { PRODUCT, PRODUCT_WORD } from '../product.js'
import { ref, computed } from 'vue'
import { viewLabel, fmtDate, verdictColor, verdictLabel, confidenceColor, eventResult, splitWords } from '../lib.js'
import { on, reportHelpers, reportRef, groupByGame, templateContext, shirtFacts, shirtPhotos } from '../reportDoc.js'
import { normalizeBranding, reportStyle, contactLines, fill, isLight } from '../branding.js'
import WornsightMark from './WornsightMark.vue'
import CloseUpGallery from './CloseUpGallery.vue'

const props = defineProps({ run: { type: Object, required: true }, b: { type: Object, required: true }, paper: Boolean })
const h = computed(() => reportHelpers(props.run))
const ref_ = computed(() => reportRef(props.run, props.b))
// The company's brand and report template (copied into the report when it was built).
const br = computed(() => normalizeBranding(props.b.branding))
const t = computed(() => br.value.report)
const hd = computed(() => t.value.headings)
const docStyle = computed(() => reportStyle(br.value))
const coverDark = computed(() => !isLight(docStyle.value['--doc-cover-bg'] || '#0A1410'))
const showLogo = computed(() => !!(t.value.showLogo && br.value.logo))
const companyName = computed(() => (t.value.showCompanyName ? br.value.name : ''))
const contact = computed(() => contactLines(br.value))
const fillT = (s) => fill(s, templateContext(props.run, props.b))
const comp = (it) => props.run?.comparisons?.find((c) => c.id === it.comparisonId)
// The ticked photos grouped by game, each game rated from all of its photos in the report.
const photoGroups = computed(() => groupByGame(on(props.b.photos), (it) => comp(it)?.image.event, props.run))
const provenance = computed(() => (props.b.provenance || []).filter((p) => p.title?.trim() || p.text?.trim()))
// The shirt section: what's known about the shirt, and its reference photos three to a row (each row is kept
// whole on a PDF page).
const facts = computed(() => shirtFacts(props.run))
const shirtPhotoRows = computed(() => {
  const photos = shirtPhotos(props.run, props.b)
  const rows = []
  for (let i = 0; i < photos.length; i += 3) rows.push(photos.slice(i, i + 3))
  return rows
})

// The PDF generator needs the cover and the report body as separate elements.
const cover = ref(null)
const sheet = ref(null)
defineExpose({ cover, sheet })
</script>

<style scoped>
.wp-final-cover { display: flex !important; min-height: 560px; margin-bottom: 16px; }
.wp-final-sheet { background: #fff; border-radius: 16px; padding: 24px 28px; box-shadow: 0 1px 2px rgba(14, 16, 18, 0.06); }
.wp-final-h { font-weight: 700; font-size: 13px; letter-spacing: 0.14em; text-transform: uppercase; color: var(--q-primary); margin: 26px 0 8px; }
.wp-final-point { margin: 10px 0; padding-left: 14px; border-left: 3px solid var(--wp-line-strong); }
.wp-final-point-title { font-weight: 600; }
.wp-final-point-text { font-size: 14px; line-height: 1.55; color: #3F443B; margin-top: 2px; }
.wp-final-block { margin: 10px 0 14px; }
/* align-items: start keeps the photo (and its circles) its own height instead of stretching to the text beside it. */
.wp-final-photo { display: grid; grid-template-columns: 220px 1fr; gap: 16px; margin: 14px 0; break-inside: avoid; align-items: start; }
.wp-final-photo-img { display: block; width: 100%; height: auto; border-radius: 10px; }
.wp-final-facts { display: grid; grid-template-columns: repeat(4, 1fr); gap: 8px 16px; margin: 4px 0 6px; }
.wp-final-fact-label { font-size: 10px; font-weight: 700; letter-spacing: 0.1em; text-transform: uppercase; color: #6B7068; }
.wp-final-fact-value { font-size: 14px; color: #1F231D; }
.wp-final-shirt-photos { display: grid; grid-template-columns: repeat(3, 1fr); gap: 12px; margin: 10px 0; }
.wp-final-shirt-photo { margin: 0; }
/* No object-fit: the PDF capture (html2canvas) ignores it and would stretch the photo. The frame centres it instead. */
.wp-final-shirt-frame { height: 220px; display: flex; align-items: center; justify-content: center; background: #F3F4F1; border-radius: 10px; overflow: hidden; }
.wp-final-shirt-frame img { display: block; max-width: 100%; max-height: 220px; width: auto; height: auto; }
.wp-final-shirt-photo figcaption { font-size: 12px; color: #6B7068; text-align: center; margin-top: 4px; }
.wp-final-closeups { margin: -4px 0 18px; }
.wp-final-game { margin: 18px 0 6px; padding: 8px 12px; border-radius: 10px; background: #F2F6F1; border-left: 4px solid var(--q-primary); }
.wp-final-game-name { font-weight: 700; font-size: 16px; }
.wp-final-game-rating { font-size: 13px; color: #3F443B; margin-top: 2px; }
.wp-final-game-rating b { color: var(--q-primary); }
.wp-final-game-note { font-size: 11px; color: #8A8D82; margin-top: 6px; }
.wp-final-details { margin: 8px 0 0; display: grid; gap: 5px; font-size: 13px; color: #3F443B; }
.wp-final-detail { display: flex; gap: 8px; align-items: baseline; line-height: 1.45; }
.wp-final-detail-cat { flex: none; font-size: 10px; font-weight: 700; letter-spacing: 0.04em; text-transform: uppercase; color: var(--q-primary); background: var(--wp-tint); border-radius: 5px; padding: 2px 7px; }
.wp-final-list { margin: 0; padding-left: 18px; font-size: 14px; line-height: 1.55; color: #3F443B; }
.wp-final-sign { break-inside: avoid; }
.wp-final-sign-img { display: block; max-width: 320px; height: 100px; object-fit: contain; object-position: left; }
.wp-final-sign-blank { width: 320px; height: 70px; }
.wp-final-sign-meta { width: 320px; max-width: 100%; border-top: 1px solid #15150E; padding-top: 6px; display: flex; justify-content: space-between; font-size: 13px; }
@media (max-width: 599px) { .wp-final:not(.wp-final--paper) .wp-final-photo { grid-template-columns: 1fr; } }

/* Laid out as A4 paper for the PDF: 794 x 1123 px is A4 at 96 dpi. */
.wp-final--paper { width: 794px; }
.wp-final--paper .wp-final-cover { width: 794px; height: 1123px; min-height: 0; margin: 0 0 40px; border-radius: 0; padding: 120px 76px 80px; box-sizing: border-box; }
.wp-final--paper .wp-final-sheet { width: 794px; box-sizing: border-box; padding: 0 53px; border-radius: 0; box-shadow: none; }

@media print {
  .wp-final-cover { min-height: 0; margin: 0; }
  .wp-final-sheet { box-shadow: none; padding: 0; }
}
/* Who issued the report: the user's logo (from their profile) */
.wp-final-issuer { display: flex; align-items: center; gap: 10px; margin-right: 18px; padding-right: 18px; border-right: 1px solid var(--wp-line); }
.wp-final-issuer-logo { height: 44px; max-width: 160px; object-fit: contain; }
.wp-final-issuer-name { font-weight: 600; font-size: 13px; max-width: 180px; line-height: 1.25; }
.wp-final-issuer--cover { margin: 0 0 0 auto; padding: 0; border: none; gap: 14px; }
.wp-final-issuer--cover .wp-final-issuer-name { font-size: 15px; max-width: 220px; }
.wp-final-issuer-by { font-size: 11px; font-weight: 700; letter-spacing: 0.2em; text-transform: uppercase; }
.wp-final-issuer-tile { display: flex; align-items: center; justify-content: center; background: #fff; border-radius: 10px; padding: 10px 14px; }
.wp-final-issuer-tile img { height: 56px; max-width: 200px; object-fit: contain; display: block; }
.wp-print-cover-brand { width: 100%; }
.wp-final-issuer--cover .wp-final-issuer-name { color: var(--doc-cover-text, #FFFFFF); }
.wp-final-issuer--cover .wp-final-issuer-by { color: var(--doc-cover-accent, #E9B949); }
/* Badges in the brand colour carry whichever text colour reads on it. */
.wp-final :deep(.q-badge.bg-primary) { color: var(--doc-on-primary, #FFFFFF) !important; }
.wp-final-issuer-tag { display: block; font-weight: 400; font-size: 0.85em; opacity: 0.8; }
.wp-final-contact-body { display: flex; gap: 16px; align-items: flex-start; font-size: 13px; line-height: 1.5; color: #3F443B; }
.wp-final-contact-logo { height: 48px; max-width: 140px; object-fit: contain; }
.wp-final-contact-reg { font-size: 12px; color: #8A8D82; margin-top: 4px; }
.wp-final-disclaimer { font-size: 11px; line-height: 1.5; color: #8A8D82; margin-top: 22px; border-top: 1px solid var(--wp-line); padding-top: 10px; }
</style>
