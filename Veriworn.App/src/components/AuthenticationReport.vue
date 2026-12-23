<template>
  <!--
    The graded authentication report, as fixed A4 pages (each .wp-ar-page becomes one PDF page), laid out to the
    partner sample reports:
      Page 1  The grade box, how to verify it, the shirt photo, the player and shirt, the key evidence, the two
              signatories, and the Result and Shirt tables.
      Evidence (one page, or more when the photos need them): the photo match, one close-up pair per matching
              feature (your shirt beside the match photo, the feature ringed on both), then the physical inspection table. A shirt with no photo match, or a
              signature-only check, gets a panel saying so instead.
      Last    The grading scale with this shirt's row highlighted, signatures, how to check it's genuine, questions,
              and the small print.
    Facts and grade wording come from the server (GradingReportBuilder). Everything about the partner (name, website,
    contact, kicker, scale title, small print, co-signer, colours, fonts) comes from the company's details and report
    template, so any partner can issue reports under its own name. Sizes are A4 at 96 dpi (794 x 1123 px).
  -->
  <div ref="root" class="wp-ar" :style="brandStyle">
    <!-- Page 1 -->
    <section class="wp-ar-page">
      <header class="wp-ar-band">
        <img v-if="logoUrl && tpl.showLogo !== false" :src="logoUrl" class="wp-ar-logo" alt="" />
        <div v-if="!logoUrl || tpl.showLogo === false" class="wp-ar-company">{{ companyName }}</div>
        <div class="wp-ar-bandright">
          <div class="wp-ar-bandtitle">{{ quick ? 'Quick opinion' : 'Authentication Report' }}</div>
          <div class="wp-ar-bandref">{{ refLine }}</div>
          <div v-if="issuedOn" class="wp-ar-bandissued">Issued {{ issuedOn }}</div>
        </div>
      </header>
      <div v-if="tpl.showWatermark" class="wp-ar-watermark">Sample</div>

      <div class="wp-ar-body">
        <div class="wp-ar-hero">
          <!-- The grade -->
          <div class="wp-ar-gradebox" :class="{ 'is-fail': report.passed === false }">
            <div class="wp-ar-gbig" :class="{ 'is-word': isWordGrade }">{{ quick ? '–' : report.grade || '–' }}</div>
            <div class="wp-ar-gright">
              <template v-if="!quick">
                <div class="wp-ar-gk">{{ kicker }}</div>
                <div class="wp-ar-gname">{{ gradeNameText }}</div>
                <div v-if="report.gradeSummary" class="wp-ar-gsum">{{ report.gradeSummary }}</div>
                <div class="wp-ar-gchips">
                  <span v-if="report.passed" class="wp-ar-pass"><span class="wp-ar-tick">✓</span>Passed authentication</span>
                  <span v-else-if="report.passed === false" class="wp-ar-failchip">Failed: no grade</span>
                  <span v-if="signatureBadge" class="wp-ar-sigbadge"><span class="wp-ar-pen">✍</span>Signature: Authentic</span>
                </div>
              </template>
              <template v-else>
                <div class="wp-ar-gk">Quick opinion</div>
                <div class="wp-ar-gname">{{ report.headline || 'Quick opinion' }}</div>
                <div class="wp-ar-gsum">Written opinion only: no grade and no certificate</div>
              </template>
            </div>
          </div>

          <!-- How to verify it -->
          <div class="wp-ar-verify">
            <div class="wp-ar-vhead">Verify this report</div>
            <img v-if="qr" :src="qr" class="wp-ar-qr" alt="QR code to verify this report online" />
            <div v-else class="wp-ar-qr wp-ar-qr-blank">QR code added when issued</div>
            <div class="wp-ar-vtext">Scan or visit</div>
            <a v-if="isLink(verifyUrl)" :href="verifyUrl" target="_blank" rel="noopener noreferrer" class="wp-ar-vurl">{{ urlHost }}<br />{{ urlPath }}</a>
            <div v-else class="wp-ar-vurl">{{ verifyUrl || 'Available once issued' }}</div>
          </div>
        </div>

        <!-- The shirt, the player and the key evidence -->
        <div class="wp-ar-shirt">
          <div class="wp-ar-shirtpic">
            <img v-if="heroSrc" :src="heroSrc" alt="" />
            <div v-else class="wp-ar-phlabel">Shirt photo: front</div>
          </div>
          <div class="wp-ar-shirttext">
            <div class="wp-ar-player">{{ player || shirtTitle }}</div>
            <div v-if="shirtLine" class="wp-ar-shirtline">{{ shirtLine }}</div>
            <p class="wp-ar-key"><b>Key evidence.</b> {{ keyEvidence || report.sentence }}</p>
            <div class="wp-ar-signers">
              <div v-for="(s, i) in signers" :key="i" class="wp-ar-signer">
                <img v-if="s.image" :src="s.image" class="wp-ar-sigimg" alt="" />
                <div v-else class="wp-ar-script">{{ scriptName(s.name) }}</div>
                <div class="wp-ar-signame">{{ s.name }}</div>
                <div v-if="s.role" class="wp-ar-sigrole">{{ s.role }}</div>
              </div>
            </div>
          </div>
        </div>

        <!-- The details, in two tables -->
        <div class="wp-ar-tables">
          <div>
            <h3 class="wp-ar-h"><span class="wp-ar-dash" />Result</h3>
            <div v-for="f in resultFields" :key="f.label" class="wp-ar-row">
              <span class="wp-ar-rl">{{ f.label }}</span><span class="wp-ar-rv">{{ f.value }}</span>
            </div>
          </div>
          <div>
            <h3 class="wp-ar-h"><span class="wp-ar-dash" />Shirt</h3>
            <div v-for="f in shirtFields" :key="f.label" class="wp-ar-row">
              <span class="wp-ar-rl">{{ f.label }}</span><span class="wp-ar-rv">{{ f.value }}</span>
            </div>
          </div>
        </div>
      </div>
      <footer class="wp-ar-foot"><span>{{ footLeft }}</span><span>{{ refLine }} · Page 1 of {{ pageCount }}</span></footer>
    </section>

    <!-- Evidence -->
    <section v-for="(pg, pi) in evidencePages" :key="`ev${pi}`" class="wp-ar-page">
      <header class="wp-ar-band">
        <img v-if="logoUrl && tpl.showLogo !== false" :src="logoUrl" class="wp-ar-logo" alt="" />
        <div v-if="!logoUrl || tpl.showLogo === false" class="wp-ar-company">{{ companyName }}</div>
        <div class="wp-ar-bandright">
          <div class="wp-ar-bandtitle">Evidence</div>
          <div class="wp-ar-bandref">{{ refLine }}</div>
          <div v-if="issuedOn" class="wp-ar-bandissued">Issued {{ issuedOn }}</div>
        </div>
      </header>
      <div v-if="tpl.showWatermark" class="wp-ar-watermark">Sample</div>
      <div class="wp-ar-body">
        <template v-for="it in pg" :key="it.key">
          <h2 v-if="it.type === 'head'" class="wp-ar-h"><span class="wp-ar-dash" />{{ it.text }}<span v-if="it.more" class="wp-ar-cont"> (continued)</span></h2>

          <div v-else-if="it.type === 'panel'" class="wp-ar-panel">
            <div class="wp-ar-paneltitle">{{ it.title }}</div>
            <p v-for="(t, n) in it.lines" :key="n">{{ t }}</p>
          </div>

          <!-- One matching feature: the close-up of your shirt beside the close-up of the match photo, ringed on both -->
          <div v-else-if="it.type === 'pair'" class="wp-ar-cmp">
            <div v-if="it.title" class="wp-ar-feat wp-ar-cmphead">
              <span class="wp-ar-fno" :class="{ bad: !it.mark.matches }">{{ it.no }}</span>
              <div><div class="wp-ar-ft">{{ it.title }}</div><div v-if="it.detail" class="wp-ar-fd">{{ it.detail }}</div></div>
            </div>
            <div class="wp-ar-pair">
              <div v-for="side in ['shirt', 'match']" :key="side" class="wp-ar-fig">
                <div class="wp-ar-pic" :style="{ height: `${it.boxH}px` }">
                  <div v-if="gone.has(pairSrc(it, side))" class="wp-ar-phlabel">Photo no longer available</div>
                  <div v-else-if="pairSrc(it, side)" class="wp-ar-picwrap">
                    <img :src="pairSrc(it, side)" :style="{ maxHeight: `${it.boxH - 2}px` }" alt="" @load="(ev) => onPic(it, side, ev)"
                      @error="gone.add(pairSrc(it, side))" />
                    <span v-if="ringOn(it, side)" class="wp-ar-ring" :class="{ bad: !it.mark.matches }" :style="ringOn(it, side)"><i /></span>
                  </div>
                  <div v-else class="wp-ar-phlabel">{{ side === 'shirt' ? 'Your photo' : 'Match photo' }}</div>
                  <span class="wp-ar-chip">{{ side === 'shirt' ? 'Your shirt' : 'Match photo' }}</span>
                </div>
                <div v-if="side === 'shirt'" class="wp-ar-cap">Your photo</div>
                <div v-else class="wp-ar-cap wp-ar-cap--right">Match photo<template v-if="creditLine(it.e)">: <b>{{ creditLine(it.e) }}</b></template><template v-if="it.e.url"> · link in verify page</template></div>
              </div>
            </div>
          </div>

          <!-- The examiner's reason for a grade given by hand, when it is too long for page 1 -->
          <p v-else-if="it.type === 'reason'" class="wp-ar-reason">{{ it.text }}</p>

          <!-- Photos and links the examiner added to a shirt graded by hand -->
          <div v-else-if="it.type === 'added'" class="wp-ar-cmp">
            <div class="wp-ar-pair">
              <div v-for="p in it.photos" :key="p.src" class="wp-ar-fig">
                <div class="wp-ar-pic" :style="{ height: `${it.boxH}px` }">
                  <div v-if="gone.has(addedSrc(p))" class="wp-ar-phlabel">Photo no longer available</div>
                  <div v-else class="wp-ar-picwrap"><img :src="addedSrc(p)" :style="{ maxHeight: `${it.boxH - 2}px` }" :alt="p.caption || ''" @error="gone.add(addedSrc(p))" /></div>
                </div>
                <div v-if="p.caption" class="wp-ar-cap">{{ p.caption }}</div>
              </div>
            </div>
          </div>
          <div v-else-if="it.type === 'addedLink'" class="wp-ar-link">
            <span class="wp-ar-fno">{{ it.no }}</span>
            <div>
              <div v-if="it.e.caption" class="wp-ar-ft">{{ it.e.caption }}</div>
              <a v-if="isLink(it.e.url)" :href="it.e.url" target="_blank" rel="noopener noreferrer" class="wp-ar-linkurl">{{ it.e.url }}</a>
            </div>
          </div>

          <div v-else-if="it.type === 'link'" class="wp-ar-link">
            <span class="wp-ar-fno">{{ it.no }}</span>
            <div>
              <div class="wp-ar-ft">Match photo<template v-if="creditLine(it.e)">: {{ creditLine(it.e) }}</template><span v-if="it.e.result" class="wp-ar-linkres"> · {{ it.e.result }}</span></div>
              <a v-if="it.e.url" :href="it.e.url" target="_blank" rel="noopener noreferrer" class="wp-ar-linkurl">{{ it.e.url }}</a>
              <div v-else class="wp-ar-fd">No link entered for this photo.</div>
            </div>
          </div>

          <div v-else-if="it.type === 'features'" class="wp-ar-feats">
            <div v-for="f in it.rows" :key="f.n" class="wp-ar-feat">
              <span class="wp-ar-fno" :class="{ bad: !f.ok }">{{ f.n }}</span>
              <div><div class="wp-ar-ft">{{ f.title }}</div><div v-if="f.detail" class="wp-ar-fd">{{ f.detail }}</div></div>
            </div>
          </div>

          <table v-else-if="it.type === 'inspection'" class="wp-ar-insp">
            <thead><tr><th>Check</th><th>Result</th><th>What we found</th></tr></thead>
            <tbody>
              <tr v-for="(c, n) in it.rows" :key="n">
                <td class="wp-ar-ic">{{ c.check }}</td>
                <td class="wp-ar-ir" :class="{ bad: c.ok === false }"><span class="wp-ar-irmark">{{ c.ok === false ? '✕' : '✓' }}</span>{{ c.result }}</td>
                <td>{{ c.found }}</td>
              </tr>
            </tbody>
          </table>

          <div v-else-if="it.type === 'notes'" class="wp-ar-notes">
            <div v-if="report.provenanceNotes?.length"><div class="wp-ar-ft">Provenance</div>
              <ul><li v-for="(x, n) in report.provenanceNotes" :key="n">{{ x }}</li></ul></div>
            <div v-if="report.knownDifferences?.length"><div class="wp-ar-ft">Known differences</div>
              <ul><li v-for="(x, n) in report.knownDifferences" :key="n">{{ x }}</li></ul></div>
          </div>
        </template>
      </div>
      <footer class="wp-ar-foot"><span>{{ footLeft }}</span><span>{{ refLine }} · Page {{ pi + 2 }} of {{ pageCount }}</span></footer>
    </section>

    <!-- Grading and verification -->
    <section class="wp-ar-page">
      <header class="wp-ar-band">
        <img v-if="logoUrl && tpl.showLogo !== false" :src="logoUrl" class="wp-ar-logo" alt="" />
        <div v-if="!logoUrl || tpl.showLogo === false" class="wp-ar-company">{{ companyName }}</div>
        <div class="wp-ar-bandright">
          <div class="wp-ar-bandtitle">Grading and verification</div>
          <div class="wp-ar-bandref">{{ refLine }}</div>
          <div v-if="issuedOn" class="wp-ar-bandissued">Issued {{ issuedOn }}</div>
        </div>
      </header>
      <div v-if="tpl.showWatermark" class="wp-ar-watermark">Sample</div>
      <div class="wp-ar-body">
        <h2 class="wp-ar-h"><span class="wp-ar-dash" />{{ scaleTitle }}</h2>
        <p class="wp-ar-intro">{{ SCALE_INTRO }}<template v-if="thisRow"> Your shirt's grade is highlighted.</template><template v-if="report.manual"> It was set by hand from our inspection and the evidence supplied: your shirt hasn't been photo-matched.</template></p>
        <table class="wp-ar-scale">
          <tbody>
            <tr v-for="g in GRADE_MEANINGS" :key="g.code" :class="{ 'is-this': thisRow === g.code }">
              <td class="wp-ar-sg">{{ g.short }}</td>
              <td class="wp-ar-sn">{{ g.name }}</td>
              <td class="wp-ar-sd">{{ g.text }}</td>
              <td class="wp-ar-st">{{ thisRow === g.code ? (report.manual ? 'Set by hand' : 'This shirt') : '' }}</td>
            </tr>
          </tbody>
        </table>

        <div class="wp-ar-sigbox" :class="{ 'is-this': signaturePassed }">
          <div class="wp-ar-sigtitle">Signatures</div>
          <div class="wp-ar-sigtext">{{ sigParts[0] }}<b>Authentic</b>{{ sigParts[1] }}</div>
          <div v-if="signaturePassed" class="wp-ar-st">This {{ report.signatureGrade ? 'signature' : 'shirt' }}</div>
        </div>

        <div class="wp-ar-two">
          <div class="wp-ar-box">
            <h3 class="wp-ar-h wp-ar-h--box"><span class="wp-ar-dash" />{{ fill(tpl.checkGenuineHeading, ctx) }}</h3>
            <p><RichText :text="tpl.checkGenuineText" :ctx="ctx" /></p>
            <p v-if="hologram && tpl.hologramLine"><RichText :text="tpl.hologramLine" :ctx="ctx" /></p>
          </div>
          <div class="wp-ar-box">
            <h3 class="wp-ar-h wp-ar-h--box"><span class="wp-ar-dash" />{{ fill(tpl.questionsHeading, ctx) }}</h3>
            <p><RichText :text="tpl.questionsText" :ctx="ctx" /></p>
            <p v-if="website">{{ website }}</p>
          </div>
        </div>

        <p v-if="smallPrint" class="wp-ar-small">{{ smallPrint }}</p>
      </div>
      <footer class="wp-ar-foot"><span>{{ footLeft }}</span><span>{{ refLine }} · Page {{ pageCount }} of {{ pageCount }}</span></footer>
    </section>
  </div>
</template>

<script setup>
import { apiUrl } from '../stores/companyAddress.js'
// report: the server's GradingReport (draft or issued). Images are crops served by /api/crop, or by photoSrc (the
// public verification page passes one that serves the issued crops without signing in).
import { ref, reactive, computed, watch } from 'vue'
import QRCode from 'qrcode'
import { GRADE_MEANINGS, SCALE_INTRO, SIGNED_SHIRTS, gradeRow } from '../constants/gradingGuide.js'
import { coverBackground, readableOn, isColour, reportTemplate, fill, bareUrl, gradedTones, brandContext } from '../utils/branding.js'
import { evidencePairs, closeUp, onPhoto, within, ringStyle } from '../utils/evidencePairs.js'
import RichText from './RichText.vue'

const props = defineProps({
  report: { type: Object, required: true },
  // Which version of the issued report this is (1 the first time, higher when re-issued); 0 for a draft.
  version: { type: Number, default: 0 },
  shirtTitle: { type: String, default: '' },
  companyName: { type: String, default: '' },
  logoUrl: { type: String, default: '' },
  signatureUrl: { type: String, default: '' },
  signerName: { type: String, default: '' },
  signerRole: { type: String, default: '' },
  // (n, side: 'shirt' | 'match' | 'hero', mark?, part?) => image URL. mark: set when the feature is on another of the
  // customer's photos. part: the piece of the crop to show, in thousandths of it. Default: the signed-in endpoints.
  photoSrc: { type: Function, default: null },
  // The company's brand (reportBranding): colours, name, website, phone, email and its report template.
  branding: { type: Object, default: null },
})

const root = ref(null)
// Photos that wouldn't load: ones deleted from the shirt since the report was issued.
const gone = reactive(new Set())
// Every page in order (each becomes one PDF page). Each page prints its own footer.
defineExpose({ pages: () => [...(root.value?.querySelectorAll(':scope > .wp-ar-page') || [])], ownFooter: true })

const quick = computed(() => props.report.kind === 'QuickOpinion')
const summary = computed(() => props.report.summary || [])
const field = (...labels) => { for (const l of labels) { const v = summary.value.find((f) => f.label === l)?.value; if (v) return v } return '' }
const blank = (v) => !v || v === '–'
const refText = computed(() => { const r = field('Report reference'); return !r || r.startsWith('Assigned') ? 'Draft' : r })
const refLine = computed(() => (props.version ? `${refText.value} · v.${props.version}` : refText.value))
const issuedOn = computed(() => { const d = field('Date issued'); return /not yet|draft/i.test(d) ? '' : d })

// ---- The partner ----
const tpl = computed(() => reportTemplate(props.branding?.report || {}))
const br = computed(() => ({ ...(props.branding || {}), report: tpl.value }))
// {company} is always the company's name (Details & Contact), never the person signing; {shortName} is the shorter
// name set on the report template (e.g. "Iconic" for "Iconic Football Shirts"), else the company's name.
const companyName = computed(() => props.branding?.name || props.companyName || '')
const website = computed(() => bareUrl(props.branding?.website))
const ctx = computed(() => {
  const b = brandContext({ ...(props.branding || {}), name: companyName.value })
  return { ...b, website: website.value, reportRef: refText.value, verifyUrl: shortUrl.value || verifyHost.value, verifyAddress: verifyHost.value, hologram: hologram.value }
})
const kicker = computed(() => (props.report.signatureGrade ? 'Signature grade' : fill(tpl.value.gradeKicker, ctx.value)))
const scaleTitle = computed(() => fill(tpl.value.scaleTitle, ctx.value))
const smallPrint = computed(() => fill(tpl.value.reportSmallPrint, ctx.value))
const footLeft = computed(() => [companyName.value, website.value].filter(Boolean).join(' · '))
const sigParts = computed(() => { const i = SIGNED_SHIRTS.indexOf('Authentic'); return [SIGNED_SHIRTS.slice(0, i), SIGNED_SHIRTS.slice(i + 9).replace(/[“”]/g, '"')] })

// ---- Brand colours ----
// The band is the company's dark colour; accent, gold, pale and ink come from its primary colour (gradedTones).
function appPrimary() {
  const v = getComputedStyle(document.documentElement).getPropertyValue('--q-primary').trim()
  return isColour(v) ? v : '#E08A2A'
}
const brandStyle = computed(() => {
  const t = gradedTones(isColour(props.branding?.primary) ? props.branding.primary : appPrimary(), tpl.value.highlightColor)
  const band = coverBackground(br.value)
  const style = { '--ar-accent': t.accent, '--ar-gold': t.gold, '--ar-pale': t.pale, '--ar-ink': t.ink, '--ar-band': band, '--ar-band-ink': readableOn(band) }
  if (tpl.value.headingFont) style['--ar-head'] = tpl.value.headingFont
  if (tpl.value.bodyFont) style['--ar-body'] = tpl.value.bodyFont
  return style
})

// ---- The grade box ----
const isWordGrade = computed(() => !/\d/.test(props.report.grade || ''))
const gradeNameText = computed(() => props.report.gradeName || (props.report.passed === false ? 'Not graded' : 'Not graded yet'))
const signatureOk = (s) => /^Authentic/i.test(s || '')
const signatureBadge = computed(() => !props.report.signatureGrade && signatureOk(props.report.signature))
const signaturePassed = computed(() => props.report.signatureGrade ? props.report.passed === true : signatureBadge.value)
const thisRow = computed(() => (props.report.signatureGrade || quick.value ? '' : gradeRow(props.report.grade)?.code || ''))

// ---- Verification ----
const isLink = (v) => /^https?:\/\//i.test(v || '')
const verifyUrl = computed(() => field('Verify online'))
const shortUrl = computed(() => bareUrl(verifyUrl.value))
const urlHost = computed(() => shortUrl.value.split('/')[0])
const urlPath = computed(() => shortUrl.value.slice(urlHost.value.length))
const verifyHost = computed(() => bareUrl(tpl.value.verifyAddress) || website.value)
const qr = ref('')
watch(verifyUrl, async (url) => {
  qr.value = ''
  if (!isLink(url)) return
  try { qr.value = await QRCode.toDataURL(url, { margin: 0, width: 360, errorCorrectionLevel: 'M', color: { dark: '#111111', light: '#FFFFFF' } }) } catch { /* the address is still printed */ }
}, { immediate: true })
const hologram = computed(() => { const h = field('Hologram label'); return blank(h) ? '' : h })

// ---- The shirt ----
// Reports issued before the shirt's main photo was kept show the first evidence photo of the shirt instead.
const heroSrc = computed(() => {
  const r = props.report
  if (r.shirtImageId) return props.photoSrc ? props.photoSrc(0, 'hero') : apiUrl(`/api/shirt-images/${r.shirtImageId}/file`)
  const i = (r.evidence || []).findIndex((e) => e.shirtImageId)
  return i < 0 ? '' : pairSrc({ e: r.evidence[i], src: i }, 'shirt')
})
const player = computed(() => { const p = field('Player'); return blank(p) ? '' : p })
const seasonKit = computed(() => field('Season and kit') || [field('Season'), field('Kit')].filter(Boolean).join(' '))
const shirtLine = computed(() => {
  const kit = seasonKit.value.split(',')[0].trim()
  const nameNo = field('Name and number', 'Name and number on back')
  return [field('Club', 'Club or country'), kit ? `${kit} shirt` : '', !blank(nameNo) && !/^none/i.test(nameNo) ? nameNo.toUpperCase() : '']
    .filter((x) => !blank(x)).join(' · ')
})
const keyEvidence = computed(() => (props.report.keyEvidence || []).join(' '))
// A signatory without a signature image is written as initial and surname ("J. Crowley").
const scriptName = (n) => { const p = String(n || '').trim().split(/\s+/); return p.length > 1 ? `${p[0][0]}. ${p[p.length - 1]}` : p[0] || '' }
const signers = computed(() => {
  const main = props.signerName || (() => { const a = field('Authenticated by'); return a && !/not yet/i.test(a) ? a : '' })()
  const list = [{ name: main || 'Authenticator', role: props.signerRole, image: props.signatureUrl }]
  if (tpl.value.coSignerName?.trim()) list.push({ name: tpl.value.coSignerName.trim(), role: tpl.value.coSignerRole?.trim(), image: '' })
  return list
})

// ---- The two tables (labels from older reports are mapped to today's) ----
const RESULT = ['Grade', 'Photo match', 'Washed', 'Autograph', 'Signature', 'Provenance', 'Alterations', 'Service', 'Opinion', 'Hologram label']
const resultFields = computed(() => summary.value
  .filter((f) => RESULT.includes(f.label) || f.label.startsWith('Physically inspected'))
  .map((f) => ({ label: f.label === 'Signature' ? 'Autograph' : f.label, value: f.value })))
const shirtFields = computed(() => {
  const out = []
  const add = (label, value) => { if (value) out.push({ label, value }) }
  add('Player', field('Player'))
  add('Club', field('Club', 'Club or country'))
  add('Season and kit', field('Season and kit') || [[field('Season'), field('Kit')].filter(Boolean).join(' '), field('Sleeve')].filter(Boolean).join(', '))
  add('Manufacturer and size', field('Manufacturer and size') || [field('Manufacturer'), field('Size')].filter(Boolean).join(', '))
  add('Name and number', field('Name and number', 'Name and number on back'))
  if (!quick.value) {
    add('Competition', field('Competition') || '–')
    add('Matched game', field('Matched game') || 'Not matched')
    add('Match date', field('Match date') || '–')
  }
  return out
})

// ---- Evidence ----
const crop = (kind, id, box) => apiUrl(`/api/crop?kind=${kind}&id=${id}&box=${(box || [0, 0, 1000, 1000]).join(',')}`)
// What one side of a comparison shows: the crop it is cut from, the part of it round the feature, and the feature's box.
function view(it, side) {
  const { e, mark: m } = it
  if (side === 'match') return { id: e.sourceImageId, crop: e.matchCrop, box: m?.matchBox, part: m?.matchBox ? closeUp(m.matchBox) : null }
  // Found on another of the customer's photos: that photo, already cropped round the feature.
  if (m?.shirtImageId && m.shirtCrop) return { id: m.shirtImageId, crop: m.shirtCrop, box: m.refBox, part: null, own: m }
  // A confirmed photo with no detail answered in it has no close-up of the shirt: its main photo is shown, never a blank.
  if (!e.shirtImageId && props.report.shirtImageId) return { id: props.report.shirtImageId, crop: null, box: null, part: null, hero: true }
  return { id: e.shirtImageId, crop: e.shirtCrop, box: m?.refBox, part: m?.refBox ? closeUp(m.refBox) : null }
}
function pairSrc(it, side) {
  const v = view(it, side)
  if (!v.id) return ''
  if (props.photoSrc) return v.hero ? props.photoSrc(0, 'hero') : props.photoSrc(it.src, side, v.own || null, v.part)
  return crop(side === 'shirt' ? 'shirt' : 'source', v.id, v.part ? onPhoto(v.part, v.crop) : v.crop)
}
// A photo the examiner added (src: its place in the report's list).
const addedSrc = (p) => (props.photoSrc ? props.photoSrc(p.src, 'manual') : apiUrl(`/api/files/${p.fileId}`))
// The ring round the feature, drawn once the picture's shape is known (so it is a true circle).
const shapes = ref({})
const onPic = (it, side, ev) => { const i = ev.target; if (i.naturalHeight) shapes.value[`${it.key}:${side}`] = i.naturalWidth / i.naturalHeight }
function ringOn(it, side) {
  const { box, part } = view(it, side)
  const shape = shapes.value[`${it.key}:${side}`]
  return box && shape ? ringStyle(part ? within(box, part) : box, shape) : null
}
const featureTitle = (m) => String(m.caption || '').replace(/^\d+\.\s*/, '').replace(/:\s*(matches|does not match|doesn['’]t match|no match)\.?$/i, '').trim()
// One number per feature across the whole report (the same feature on two photos keeps its number). Reports issued
// before features were kept by id go by the feature's name, and its place among same-named marks on the photo.
const markKeys = computed(() => {
  const keys = new Map()
  for (const e of props.report.evidence || []) {
    const seen = {}
    for (const m of e.marks || []) {
      if (m.featureId != null) { keys.set(m, `f${m.featureId}`); continue }
      const t = featureTitle(m).toLowerCase()
      seen[t] = (seen[t] || 0) + 1
      keys.set(m, `${t}#${seen[t]}`)
    }
  }
  return keys
})
const features = computed(() => {
  const map = new Map()
  for (const e of props.report.evidence || []) {
    for (const m of e.marks || []) {
      const key = markKeys.value.get(m)
      if (!map.has(key)) map.set(key, { n: map.size + 1, title: featureTitle(m), detail: m.detail || '', ok: !!m.matches })
      else if (!map.get(key).detail && m.detail) map.get(key).detail = m.detail
    }
  }
  return map
})
const matchDate = computed(() => { const d = field('Match date'); return blank(d) ? '' : d })
const creditLine = (e) => [e.credit, matchDate.value].filter(Boolean).join(', ')

// The panel shown instead of photos: no photo match, or a signature-only check.
const documented = computed(() => !/^supplied by owner|^none|^not documented/i.test(field('Provenance')))
const noMatchLines = computed(() => {
  const r = props.report
  if (r.signatureGrade) return ['This was a signature-only check. We checked the signature, not whether the shirt was worn or issued for a game.',
    'The grade is based on our physical inspection below.']
  if (r.passed === false) return [r.evidenceIntro]
  if (r.manual) return ["This shirt was graded by hand. It was not compared with match photos, so we haven't claimed a photo match.",
    `The grade is based on ${[r.manualEvidence?.length ? 'our physical inspection' : 'our physical inspection below', r.manualEvidence?.length && 'the supporting evidence below', documented.value && 'the documents supplied'].filter(Boolean).join(', ').replace(/, ([^,]*)$/, ' and $1')}.`]
  if (gradeRow(r.grade)?.code === 'AUTHENTIC') return ['We found no photos or documents that tie this shirt to the player or to a game, so it is graded Authentic.',
    'The grade is based on our physical inspection below.']
  return ["We couldn't find published photos that show this shirt being worn in a game, so we haven't claimed it was worn.",
    documented.value ? 'The grade is based on our physical inspection below and the documents supplied.' : 'The grade is based on our physical inspection below.']
})

// Fixed A4 pages: the evidence is a list of blocks, each with an estimated height, packed into pages.
const BODY = 1123 - 90 - 50 - 27 // page, less the band, the footer and the body's top padding
const lines = (t, perLine) => Math.max(1, Math.ceil(String(t || '').length / perLine))
const splitText = (t, max = 1200) => {
  const out = []
  while (t.length > max) {
    const cut = [t.lastIndexOf('. ', max) + 1, t.lastIndexOf(' ', max)].find((i) => i > max / 3) || max
    out.push(t.slice(0, cut).trim())
    t = t.slice(cut).trim()
  }
  return [...out, t].filter(Boolean)
}
const evidencePages = computed(() => {
  const r = props.report
  const blocks = []
  const head = (text, key) => blocks.push({ type: 'head', text, key, h: 33 })
  if (r.signatureGrade || (!quick.value && !(r.evidence || []).length)) {
    const ls = noMatchLines.value.filter(Boolean)
    blocks.push({ type: 'panel', key: 'panel', title: r.signatureGrade ? 'Signature check' : r.manual ? 'Graded by hand' : 'No photo match for this shirt', lines: ls,
      h: 78 + ls.reduce((s, t) => s + lines(t, 110) * 22, 0) + 20 })
  } else if (!quick.value) {
    const ev = r.evidence || []
    const boxH = 205
    // One comparison per matching feature, each with its own pair of photos.
    const pairs = r.photosAsLinks ? [] : evidencePairs(ev, (m) => markKeys.value.get(m))
    const games = [...new Set(ev.map((e) => e.game))]
    for (const g of games) {
      head(`Photo match: ${g}${matchDate.value && games.length === 1 ? `, ${matchDate.value}` : ''}`, `h${g}`)
      ev.forEach((e, src) => {
        if (e.game !== g) return
        if (r.photosAsLinks) blocks.push({ type: 'link', key: `l${src}`, e, src, no: src + 1, h: 52 })
      })
      pairs.forEach((p, n) => {
        if (p.e.game !== g) return
        const title = p.mark ? featureTitle(p.mark) + (p.mark.matches ? '' : ': does not match') : '', detail = p.mark?.detail || ''
        blocks.push({ type: 'pair', key: `p${n}`, ...p, title, detail, boxH, h: boxH + 35 + (title ? 8 + (lines(title, 105) + (detail ? lines(detail, 110) : 0)) * 16 : 0) })
      })
    }
    // Photos listed as links carry no pictures, so their features are listed instead.
    const list = r.photosAsLinks ? [...features.value.values()] : []
    if (list.length) {
      head(`Matching features (${list.length})`, 'hfeat')
      for (let i = 0; i < list.length; i += 2) {
        const row = list.slice(i, i + 2)
        blocks.push({ type: 'features', key: `f${i}`, rows: row, h: Math.max(...row.map((f) => lines(f.title, 44) + (f.detail ? lines(f.detail, 48) : 0))) * 16 + 9 })
      }
    }
  }
  // The reason in full. A very long paragraph is split between sentences, so it can carry on over the page.
  if (r.manualReason?.length) head(r.passed === false ? 'Why it failed' : 'What the grade is based on', 'hreason')
  ;(r.manualReason || []).flatMap((t) => splitText(t)).forEach((text, n) => blocks.push({ type: 'reason', key: `r${n}`, text, h: lines(text, 105) * 17.5 + 10 }))
  // What the examiner added to a shirt graded by hand: the photos two to a row, then the links.
  const added = (r.manualEvidence || []).map((e, src) => ({ ...e, src }))
  const addedPhotos = added.filter((e) => e.fileId), addedLinks = added.filter((e) => e.url)
  if (addedPhotos.length) head('Supporting photos', 'hadded')
  for (let i = 0; i < addedPhotos.length; i += 2) {
    const photos = addedPhotos.slice(i, i + 2)
    blocks.push({ type: 'added', key: `a${i}`, photos, boxH: 205, h: 205 + 22 + Math.max(...photos.map((p) => (p.caption ? lines(p.caption, 60) * 13 + 8 : 0))) })
  }
  if (addedLinks.length) head('Supporting links', 'haddedl')
  addedLinks.forEach((e, n) => blocks.push({ type: 'addedLink', key: `al${n}`, e, no: n + 1, h: 20 + (e.caption ? lines(e.caption, 100) * 16 : 0) + lines(e.url, 100) * 15 }))
  const insp = r.inspection || []
  if (insp.length) {
    head('Physical inspection', 'hinsp')
    insp.forEach((c, i) => blocks.push({ type: 'inspection', key: `i${i}`, rows: [c], first: i === 0, h: (i === 0 ? 26 : 0) + Math.max(lines(c.found, 66), lines(c.check, 24)) * 17 + 12 }))
  }
  if (r.provenanceNotes?.length || r.knownDifferences?.length) {
    const h = 36 + Math.max(...[r.provenanceNotes, r.knownDifferences].map((l) => (l || []).reduce((s, t) => s + lines(t, 50) * 16, 0)))
    blocks.push({ type: 'notes', key: 'notes', h })
  }
  if (!blocks.length) return []

  // Pack: a heading never ends a page, and a list carried onto a new page gets its heading again.
  const pages = []
  let page = null, left = 0, lastHead = null
  const newPage = () => { page = []; pages.push(page); left = BODY }
  blocks.forEach((b, i) => {
    if (b.type === 'head') lastHead = b
    const next = blocks[i + 1]
    const need = b.type === 'head' && next ? b.h + next.h : b.h
    if (!page || (need > left && page.length)) {
      newPage()
      if (b.type !== 'head' && lastHead && ['features', 'inspection', 'pair', 'link', 'reason', 'added', 'addedLink'].includes(b.type)) {
        page.push({ ...lastHead, key: `${lastHead.key}-more${pages.length}`, more: true })
        left -= lastHead.h
      }
      if (b.type === 'inspection' && !b.first) b = { ...b, h: b.h + 30 }
    }
    page.push(b)
    left -= b.h
  })
  // Inspection rows on one page are drawn as one table.
  return pages.map((p) => p.reduce((out, b) => {
    const prev = out[out.length - 1]
    if (b.type === 'inspection' && prev?.type === 'inspection') prev.rows = [...prev.rows, ...b.rows]
    else out.push(b.type === 'inspection' ? { ...b, rows: [...b.rows] } : b)
    return out
  }, []))
})
const pageCount = computed(() => 2 + evidencePages.value.length)
</script>

<style scoped>
/* Measured from the partner samples (A4 at 924 px), scaled to 794 px. */
.wp-ar { display: flex; flex-direction: column; gap: 24px; align-items: center;
  --ar-head: Graduate, Georgia, serif; --ar-body: 'Inter Variable', Inter, 'Segoe UI', sans-serif; --ar-cond: 'Barlow Condensed', 'Arial Narrow', sans-serif;
  --ar-line: #DDD8CB; --ar-muted: #6B6A63; --ar-beige: #EFEAE0; --ar-beige-line: #DDD6C6; --ar-cream: #F7F5F0; --ar-black: #111111; }
.wp-ar-page { width: 794px; height: 1123px; overflow: hidden; background: #fff; color: #161616; box-sizing: border-box; position: relative;
  box-shadow: 0 2px 12px rgba(0,0,0,.12); font-family: var(--ar-body); font-size: 11px; line-height: 1.5; display: flex; flex-direction: column; }
.wp-ar-body { flex: 1; min-height: 0; overflow: hidden; padding: 27px 53px 0; position: relative; z-index: 1; }

/* The band: logo on the left; the page's title, the reference and the date on the right; an accent rule under it. */
.wp-ar-band { flex: none; display: flex; align-items: center; justify-content: space-between; height: 86px; padding: 0 53px; box-sizing: border-box;
  background: var(--ar-band); color: var(--ar-band-ink); border-bottom: 4px solid var(--ar-accent); }
.wp-ar-logo { height: 50px; max-width: 200px; object-fit: contain; }
.wp-ar-company { font-family: var(--ar-head); font-size: 18px; color: var(--ar-gold); }
.wp-ar-bandright { text-align: right; }
.wp-ar-bandtitle { font-family: var(--ar-head); font-size: 19px; line-height: 1.1; letter-spacing: .02em; color: var(--ar-gold); }
.wp-ar-bandref { font-family: var(--ar-cond); font-weight: 700; font-size: 15px; line-height: 1.3; letter-spacing: .02em; color: var(--ar-gold); margin-top: 1px; }
.wp-ar-bandissued { font-family: var(--ar-cond); font-weight: 600; font-size: 9.5px; letter-spacing: .2em; text-transform: uppercase; color: #CFCAC0; margin-top: 1px; }
.wp-ar-foot { flex: none; height: 50px; margin: 0 53px; box-sizing: border-box; padding-top: 11px; border-top: 1px solid var(--ar-line);
  display: flex; justify-content: space-between; font-family: var(--ar-cond); font-weight: 500; font-size: 9.5px; letter-spacing: .14em; text-transform: uppercase; color: var(--ar-muted); }
.wp-ar-watermark { position: absolute; top: 590px; left: 50%; transform: translate(-50%, -50%) rotate(-36deg); font-family: var(--ar-head); font-size: 172px;
  letter-spacing: .02em; text-transform: uppercase; color: rgba(224, 138, 42, .08); pointer-events: none; z-index: 2; white-space: nowrap; }

/* Section heading: a short gradient dash, then the title in the slab face */
.wp-ar-h { display: flex; align-items: center; gap: 10px; margin: 0 0 12px; font-family: var(--ar-head); font-weight: 400; font-size: 15.5px; line-height: 1.2;
  letter-spacing: .02em; color: #161616; }
.wp-ar-dash { flex: none; width: 24px; height: 3.5px; background: linear-gradient(90deg, var(--ar-accent), var(--ar-pale)); }
.wp-ar-cont { font-family: var(--ar-body); font-size: 10px; color: var(--ar-muted); letter-spacing: 0; }

/* Page 1: the grade box beside the verify card */
.wp-ar-hero { display: grid; grid-template-columns: 472px 1fr; gap: 20px; height: 207px; }
.wp-ar-gradebox { position: relative; background: var(--ar-black); border-radius: 9px; padding: 0 80px 0 30px; display: flex; align-items: center; gap: 24px; }
.wp-ar-gradebox::before { content: ''; position: absolute; inset: 6px; border: 1px solid rgba(224, 168, 80, .45); border-radius: 5px; pointer-events: none; }
.wp-ar-gbig { flex: none; font-family: var(--ar-head); font-size: 68px; line-height: 1; color: var(--ar-gold); letter-spacing: -.01em; }
.wp-ar-gbig.is-word { font-size: 34px; letter-spacing: .01em; }
.wp-ar-gright { min-width: 0; color: #fff; }
.wp-ar-gk { font-family: var(--ar-cond); font-weight: 700; font-size: 9px; letter-spacing: .2em; text-transform: uppercase; color: var(--ar-accent); }
.wp-ar-gname { font-family: var(--ar-head); font-size: 22px; line-height: 1.2; color: var(--ar-pale); margin-top: 2px; }
.wp-ar-gsum { font-family: var(--ar-cond); font-weight: 700; font-size: 15.5px; line-height: 1.4; color: #fff; margin-top: 3px; }
.wp-ar-gchips { display: flex; flex-direction: column; align-items: flex-start; gap: 9px; margin-top: 9px; }
.wp-ar-pass { display: inline-flex; align-items: center; gap: 6px; padding: 0 12px; height: 25px; border-radius: 3px; font-family: var(--ar-cond); font-weight: 700;
  font-size: 10px; letter-spacing: .14em; text-transform: uppercase; color: #161616; background: linear-gradient(90deg, var(--ar-accent), var(--ar-pale)); }
.wp-ar-tick { font-size: 11px; letter-spacing: 0; }
.wp-ar-failchip { display: inline-flex; align-items: center; padding: 0 12px; height: 25px; border-radius: 3px; background: #FEE2E2; color: #991B1B;
  font-family: var(--ar-cond); font-weight: 700; font-size: 10px; letter-spacing: .14em; text-transform: uppercase; }
.wp-ar-sigbadge { display: inline-flex; align-items: center; gap: 7px; margin-left: 8px; padding: 0 12px; height: 25px; border-radius: 3px; border: 1px solid var(--ar-gold);
  font-family: var(--ar-cond); font-weight: 700; font-size: 10px; letter-spacing: .16em; text-transform: uppercase; color: var(--ar-gold); }
.wp-ar-pen { font-size: 12px; letter-spacing: 0; }
.wp-ar-verify { border: 1px solid var(--ar-line); border-radius: 9px; display: flex; flex-direction: column; align-items: center; justify-content: center; text-align: center; }
.wp-ar-vhead { font-family: var(--ar-cond); font-weight: 700; font-size: 9px; letter-spacing: .2em; text-transform: uppercase; color: var(--ar-ink); margin-bottom: 8px; }
.wp-ar-qr { width: 108px; height: 108px; display: block; }
.wp-ar-qr-blank { border: 1px dashed #999; display: grid; place-items: center; font-size: 9.5px; color: #888; padding: 8px; box-sizing: border-box; }
.wp-ar-vtext { font-size: 9.6px; color: var(--ar-muted); margin-top: 9px; line-height: 1.35; }
.wp-ar-vurl { font-size: 9.6px; color: var(--ar-muted); text-decoration: none; line-height: 1.35; word-break: break-all; padding: 0 8px; }

/* Page 1: the shirt */
.wp-ar-shirt { display: grid; grid-template-columns: 180px 1fr; gap: 20px; margin-top: 20px; min-height: 226px; align-items: start; }
.wp-ar-shirtpic { position: relative; height: 226px; background: var(--ar-beige); border: 1px solid var(--ar-beige-line); border-radius: 7px; overflow: hidden;
  display: flex; align-items: center; justify-content: center; }
.wp-ar-shirtpic img { max-width: 100%; max-height: 100%; display: block; }
.wp-ar-phlabel { position: absolute; left: 0; right: 0; bottom: 12px; text-align: center; font-family: var(--ar-cond); font-weight: 600; font-size: 9.5px;
  letter-spacing: .04em; color: #8F8A7D; }
.wp-ar-player { font-family: var(--ar-head); font-size: 24px; line-height: 1.15; color: #161616; margin-top: 1px; }
.wp-ar-shirtline { font-family: var(--ar-cond); font-weight: 700; font-size: 14px; color: var(--ar-ink); margin-top: 3px; }
.wp-ar-key { overflow-wrap: anywhere; margin: 13px 0 0; padding: 9px 14px; background: var(--ar-cream); border-left: 3px solid var(--ar-accent); font-size: 11px; line-height: 1.55; }
.wp-ar-key b { font-weight: 700; }
.wp-ar-signers { display: grid; grid-template-columns: 1fr 1fr; gap: 15px; margin-top: 13px; }
.wp-ar-signer { border-top: 1.5px solid #161616; padding-top: 29px; min-width: 0; }
.wp-ar-script { font-family: var(--ar-body); font-style: italic; font-size: 20px; line-height: 1; color: #2E3E6E; white-space: nowrap; }
.wp-ar-sigimg { height: 32px; max-width: 160px; object-fit: contain; object-position: left bottom; display: block; margin-top: -12px; }
.wp-ar-signame { font-weight: 700; font-size: 10.6px; line-height: 1.3; margin-top: 1px; }
.wp-ar-sigrole { font-size: 9.8px; color: var(--ar-muted); line-height: 1.35; }

/* Page 1: the tables */
.wp-ar-tables { display: grid; grid-template-columns: 1fr 1fr; gap: 19px; margin-top: 28px; }
.wp-ar-tables .wp-ar-h { margin-bottom: 14px; }
.wp-ar-row { display: grid; grid-template-columns: 141px 1fr; gap: 0; padding: 6px 0 6px; border-bottom: 1px solid var(--ar-line); font-size: 11px; line-height: 1.45; min-height: 17px; }
.wp-ar-rl { color: var(--ar-muted); padding-right: 8px; }
.wp-ar-rv { font-weight: 600; color: #161616; word-break: break-word; }

/* Evidence */
.wp-ar-pair { display: grid; grid-template-columns: 1fr 1fr; gap: 15px; margin-bottom: 14px; }
.wp-ar-cmp + .wp-ar-h { margin-top: 4px; }
.wp-ar-pic { position: relative; background: var(--ar-beige); border: 1px solid var(--ar-beige-line); border-radius: 7px; overflow: hidden;
  display: flex; align-items: center; justify-content: center; }
.wp-ar-picwrap { position: relative; display: inline-block; line-height: 0; }
.wp-ar-picwrap img { display: block; max-width: 334px; }
.wp-ar-chip { position: absolute; left: 7px; top: 8px; z-index: 2; background: var(--ar-black); color: var(--ar-gold); border-radius: 3px; padding: 4px 8px;
  font-family: var(--ar-cond); font-weight: 700; font-size: 9px; line-height: 1.2; letter-spacing: .12em; text-transform: uppercase; }
/* The ring: green where it matches, red where it doesn't, edged in white to read on any photo. Its middle is clear, so
   the feature itself is never covered. No box-shadow: the PDF capture (html2canvas) would fill the circle in. */
.wp-ar-ring { position: absolute; box-sizing: border-box; border: 4px solid rgba(255, 255, 255, .9); border-radius: 50%; background: transparent; }
.wp-ar-ring i { position: absolute; inset: -3px; box-sizing: border-box; border: 2px solid #12A150; border-radius: 50%; background: transparent; }
.wp-ar-ring.bad i { border-color: #E5484D; }
.wp-ar-cmphead { margin-bottom: 8px; }
.wp-ar-cap { font-size: 9.6px; color: var(--ar-muted); margin-top: 8px; line-height: 1.3; }
.wp-ar-cap b { color: #161616; font-weight: 600; }
.wp-ar-cap--right { text-align: right; }
.wp-ar-link { display: flex; gap: 12px; align-items: flex-start; padding: 8px 0; border-bottom: 1px solid var(--ar-line); }
.wp-ar-linkres { font-weight: 400; color: var(--ar-muted); }
.wp-ar-linkurl { color: #161616; word-break: break-all; font-size: 10.5px; }
.wp-ar-feats { display: grid; grid-template-columns: 1fr 1fr; gap: 0 26px; margin-bottom: 7px; }
.wp-ar-feat { display: flex; gap: 12px; align-items: flex-start; }
.wp-ar-fno { flex: none; width: 19px; height: 19px; border-radius: 50%; background: var(--ar-black); color: #fff; margin-top: -1px;
  font-family: var(--ar-cond); font-weight: 700; font-size: 9.5px; display: grid; place-items: center; }
.wp-ar-fno.bad { background: #B3261E; }
.wp-ar-ft { font-weight: 600; font-size: 11px; line-height: 1.4; }
.wp-ar-fd { font-size: 10.6px; line-height: 1.45; color: #3A3934; }
.wp-ar-h + .wp-ar-insp { margin-top: -2px; }
.wp-ar-feats + .wp-ar-h, .wp-ar-panel + .wp-ar-h { margin-top: 22px; }
.wp-ar-insp { width: 100%; border-collapse: collapse; font-size: 11px; margin-bottom: 8px; }
.wp-ar-insp th { text-align: left; font-family: var(--ar-cond); font-weight: 700; font-size: 9px; letter-spacing: .12em; text-transform: uppercase; color: var(--ar-ink);
  padding: 0 0 7px; border-bottom: 1.5px solid var(--ar-ink); }
.wp-ar-insp td { padding: 7px 0 6px; border-bottom: 1px solid var(--ar-line); vertical-align: top; line-height: 1.4; }
.wp-ar-ic { width: 150px; color: var(--ar-muted); }
.wp-ar-ir { width: 91px; font-weight: 700; color: #161616; white-space: nowrap; }
.wp-ar-irmark { color: #1E7B3A; font-weight: 400; margin-right: 4px; }
.wp-ar-ir.bad .wp-ar-irmark { color: #B3261E; }
.wp-ar-panel { background: var(--ar-cream); border: 1px solid var(--ar-line); border-radius: 9px; padding: 22px 24px 18px; }
.wp-ar-paneltitle { font-family: var(--ar-head); font-size: 15.5px; line-height: 1.2; margin-bottom: 10px; }
.wp-ar-reason { margin: 0 0 10px; font-size: 11px; line-height: 1.55; overflow-wrap: anywhere; }
.wp-ar-panel p { margin: 0 0 8px; font-size: 11px; }
.wp-ar-notes { display: grid; grid-template-columns: 1fr 1fr; gap: 26px; margin-top: 14px; }
.wp-ar-notes ul { margin: 2px 0 0; padding-left: 16px; }

/* Grading and verification */
.wp-ar-intro { margin: -2px 0 15px; color: var(--ar-muted); font-size: 11px; line-height: 1.55; }
.wp-ar-scale { width: 100%; border-collapse: collapse; margin-bottom: 12px; }
.wp-ar-scale td { height: 39px; padding: 3px 0; border-bottom: 1px solid var(--ar-line); vertical-align: middle; }
.wp-ar-scale tr:first-child td { border-top: 0; }
.wp-ar-sg { width: 64px; padding-left: 12px !important; font-family: var(--ar-head); font-size: 17px; color: #161616; white-space: nowrap; }
.wp-ar-sn { width: 129px; font-family: var(--ar-cond); font-weight: 700; font-size: 13.7px; color: #161616; }
.wp-ar-sd { font-size: 10.6px; line-height: 1.45; padding-right: 40px !important; }
.wp-ar-st { width: 80px; text-align: right; padding-right: 12px !important; font-family: var(--ar-cond); font-weight: 700; font-size: 9.5px; letter-spacing: .12em;
  text-transform: uppercase; color: var(--ar-gold); white-space: nowrap; }
.wp-ar-scale tr.is-this { background: var(--ar-black); }
.wp-ar-scale tr.is-this td { background: var(--ar-black); color: #fff; border-bottom-color: var(--ar-black); }
.wp-ar-scale tr.is-this .wp-ar-sg { color: var(--ar-gold); }
.wp-ar-scale tr.is-this .wp-ar-sn { color: var(--ar-pale); }
.wp-ar-sigbox { display: flex; align-items: center; gap: 0; border: 1px solid var(--ar-line); border-radius: 9px; padding: 13px 18px 13px 15px; margin-bottom: 20px; }
.wp-ar-sigtitle { flex: none; width: 129px; font-family: var(--ar-head); font-size: 13.7px; letter-spacing: .02em; }
.wp-ar-sigtext { flex: 1; font-size: 11px; line-height: 1.5; }
.wp-ar-sigbox .wp-ar-st { width: auto; padding: 0 0 0 16px !important; }
.wp-ar-sigbox.is-this { background: var(--ar-black); border-color: var(--ar-black); color: #fff; }
.wp-ar-sigbox.is-this .wp-ar-sigtitle { color: var(--ar-gold); }
.wp-ar-two { display: grid; grid-template-columns: 1fr 1fr; gap: 20px; }
.wp-ar-box { border: 1px solid var(--ar-line); border-radius: 9px; padding: 19px 20px 14px; min-height: 174px; box-sizing: border-box; }
.wp-ar-h--box { font-size: 14.6px; margin-bottom: 14px; }
.wp-ar-box p { margin: 0 0 7px; font-size: 11px; line-height: 1.55; }
.wp-ar-small { margin: 18px 0 0; font-size: 9.8px; color: var(--ar-muted); line-height: 1.6; font-weight: 500; }
</style>
