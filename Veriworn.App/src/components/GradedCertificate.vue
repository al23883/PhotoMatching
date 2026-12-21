<template>
  <!--
    The certificate of authenticity made from an issued, graded report: two landscape A4 sides, laid out to the
    partner's certificate template (measured at 1310 px wide, scaled to 1123 px, so positions are fixed in px).
      Front  Logo and title; the grade box (kicker, grade, name, summary, signature badge); the player, shirt,
             matched game, signature, date issued and inspection; the two signatories; the reference and QR code.
      Back   How to verify it (QR code, reference, address, text), the hologram that carries the same number, the
             small print with the partner's contact, and the motto with an optional partner line.
    The grade and facts come from the issued report (the same on the report, the certificate and the verify page).
    Every partner word (title, kicker, inspected line, motto, partner line, small print) and the colours come from the
    company's details and its certificate and report templates.
  -->
  <div ref="root" class="wp-gc" :style="style">
    <!-- Front -->
    <section class="wp-gc-page">
      <div class="wp-gc-border" />
      <div class="wp-gc-inner" />

      <img v-if="logo && tpl.showLogo" :src="logo" class="wp-gc-logo" alt="" />
      <div v-else class="wp-gc-company">{{ company }}</div>
      <h1 class="wp-gc-title">{{ fill(tpl.title, ctx) }}</h1>

      <div class="wp-gc-grade">
        <div class="wp-gc-gk">{{ kicker }}</div>
        <div class="wp-gc-gbig" :class="{ 'is-word': isWord }">{{ data.grade || '–' }}</div>
        <div class="wp-gc-gname">{{ data.gradeName }}</div>
        <div v-if="data.gradeSummary" class="wp-gc-gsum">{{ data.gradeSummary }}</div>
        <div v-if="data.signatureBadge && !data.signatureGrade" class="wp-gc-sig"><span class="wp-gc-pen">✍</span>Signature: {{ data.signatureBadge }}</div>
      </div>

      <div class="wp-gc-details">
        <div class="wp-gc-player">{{ data.player || '–' }}</div>
        <div v-if="shirtLine" class="wp-gc-shirt">{{ shirtLine }}</div>
        <div class="wp-gc-l wp-gc-l--game">Matched game</div>
        <div class="wp-gc-v wp-gc-v--game">{{ game }}</div>
        <div class="wp-gc-l wp-gc-l--sig">Signature</div>
        <div class="wp-gc-v wp-gc-v--sig">{{ data.signature || 'Not signed' }}</div>
        <div class="wp-gc-l wp-gc-l--issued">Issued</div>
        <div class="wp-gc-v wp-gc-v--issued">{{ issued }}</div>
        <div class="wp-gc-l wp-gc-l--insp">Inspected</div>
        <div class="wp-gc-v wp-gc-v--insp">{{ fill(tpl.inspectedText, ctx) }}</div>
      </div>

      <div v-for="(s, i) in signers.slice(0, 2)" :key="i" class="wp-gc-signer" :style="{ left: `${i ? 458 : 99}px` }">
        <div class="wp-gc-sigarea">
          <img v-if="s.image" :src="inked[s.image] || s.image" class="wp-gc-sigimg" alt="" />
          <div v-else class="wp-gc-script">{{ scriptName(s.name) }}</div>
        </div>
        <div class="wp-gc-signame">{{ s.name }}</div>
        <div v-if="s.role" class="wp-gc-sigrole">{{ s.role }}</div>
      </div>

      <div class="wp-gc-refblock" :class="{ 'has-version': data.version }">
        <div class="wp-gc-l">Reference</div>
        <div class="wp-gc-ref">{{ data.reference || 'Draft' }}</div>
        <div v-if="data.version" class="wp-gc-ver">Version {{ data.version }}</div>
        <div class="wp-gc-scan">Scan to verify</div>
      </div>
      <div class="wp-gc-qrsmall">
        <img v-if="qr" :src="qr" alt="" />
        <span v-else>QR code added when issued</span>
      </div>
    </section>

    <!-- Back -->
    <section class="wp-gc-page">
      <div class="wp-gc-border wp-gc-border--single" />
      <div class="wp-gc-vhead">{{ fill(tpl.verifyHeading, ctx) }}</div>
      <div class="wp-gc-qrbig">
        <img v-if="qr" :src="qr" alt="QR code to verify this certificate online" />
        <span v-else>QR code added when issued</span>
      </div>
      <div class="wp-gc-vtext">
        <div class="wp-gc-vref">{{ data.reference || 'Draft' }}{{ data.version ? ` · Version ${data.version}` : '' }}</div>
        <div v-if="tpl.verifyLead" class="wp-gc-vline"><RichText :text="tpl.verifyLead" :ctx="ctx" /></div>
        <a v-if="verifyBase" :href="verifyHref" class="wp-gc-vurl" target="_blank" rel="noopener noreferrer">{{ verifyBase }}</a>
        <p class="wp-gc-vline wp-gc-vpara"><RichText :text="tpl.verifyText" :ctx="ctx" /></p>
      </div>
      <div class="wp-gc-holo"><span>{{ data.reference || 'Draft' }}</span></div>
      <div class="wp-gc-holotext"><RichText :text="tpl.hologramText" :ctx="ctx" /></div>
      <p class="wp-gc-small"><RichText :text="tpl.gradedSmallPrint" :ctx="ctx" /><template v-if="tpl.questionsLine">{{ " " }}<RichText :text="tpl.questionsLine" :ctx="ctx" /></template></p>
      <div class="wp-gc-rule" />
      <div class="wp-gc-motto">
        <span>{{ fill(tpl.motto, ctx) }}</span>
        <span v-if="tpl.partnerLine" class="wp-gc-partner">{{ fill(tpl.partnerLine, ctx) }}</span>
      </div>
    </section>
  </div>
</template>

<script setup>
import { ref, reactive, computed, watch } from 'vue'
import QRCode from 'qrcode'
import { certificateTemplate, reportTemplate, fill, bareUrl, isColour, ensureContrast, gradedTones, brandContext } from '../utils/branding.js'
import RichText from './RichText.vue'

// branding: the company's brand ({ name, website, phone, email, primary, logo, report, certificate }).
// data: { grade, gradeName, gradeSummary, signatureBadge, signatureGrade, player, shirtLine (text or list), matchedGame,
//   matchDate, signature, issuedOn, reference, version, verifyUrl, signers: [{ name, role, image }], imageUrl }.
const props = defineProps({
  branding: { type: Object, default: null },
  data: { type: Object, required: true },
  logoUrl: { type: String, default: '' },
})
const root = ref(null)
// Both sides, in order (each becomes one landscape PDF page).
defineExpose({ pages: () => [...(root.value?.querySelectorAll(':scope > .wp-gc-page') || [])] })

const tpl = computed(() => certificateTemplate(props.branding?.certificate || {}))
const rtpl = computed(() => reportTemplate(props.branding?.report || {}))
const company = computed(() => props.branding?.name || '')
const logo = computed(() => props.logoUrl || props.branding?.logo || '')
const issued = computed(() => {
  const d = props.data.issuedOn
  if (!d) return ''
  const t = new Date(d)
  return /^\d{4}-\d{2}-\d{2}/.test(String(d)) && !isNaN(t) ? t.toLocaleDateString('en-GB', { day: 'numeric', month: 'long', year: 'numeric' }) : String(d)
})
// {company} is the company's name, {shortName} its short name (report template), never the person who signed.
const ctx = computed(() => ({
  ...brandContext(props.branding), reportRef: props.data.reference || '', certificateNumber: props.data.reference || '', date: issued.value,
  verifyUrl: bareUrl(props.data.verifyUrl) || verifyBase.value, verifyAddress: verifyBase.value, hologram: props.data.reference || '',
}))
const kicker = computed(() => (props.data.signatureGrade ? 'Signature grade' : fill(rtpl.value.gradeKicker, ctx.value)))
const isWord = computed(() => !/\d/.test(props.data.grade || ''))
const shirtLine = computed(() => (Array.isArray(props.data.shirtLine) ? props.data.shirtLine.filter((x) => x && x !== '–').join(' · ') : props.data.shirtLine || ''))
const game = computed(() => [props.data.matchedGame || 'Not matched', props.data.matchedGame ? props.data.matchDate : ''].filter((x) => x && x !== '–').join(' · '))
const signers = computed(() => (props.data.signers || []).filter((s) => s?.name))
const scriptName = (n) => { const p = String(n || '').trim().split(/\s+/); return p.length > 1 ? `${p[0][0]}. ${p[p.length - 1]}` : p[0] || '' }
// The verify address without the reference ("partner.co.uk/verify"), as printed on the back.
const verifyHref = computed(() => (/^https?:/i.test(props.data.verifyUrl || '') ? props.data.verifyUrl : ''))
const verifyBase = computed(() => {
  const u = bareUrl(props.data.verifyUrl)
  const ref = props.data.reference
  if (u) return ref && u.endsWith(`/${ref}`) ? u.slice(0, -ref.length - 1) : u
  const site = bareUrl(props.branding?.website)
  return bareUrl(rtpl.value.verifyAddress) || (site ? `${site}/verify` : '')
})

const style = computed(() => {
  const t = tpl.value
  const paper = isColour(t.paperColor) ? t.paperColor : '#0E0E0E'
  const ink = isColour(t.inkColor) ? ensureContrast(t.inkColor, paper, 7) : '#EDEAE3'
  const tones = gradedTones(props.branding?.primary, rtpl.value.highlightColor)
  const s = { '--gc-paper': paper, '--gc-ink': ink, '--gc-accent': ensureContrast(tones.accent, paper, 3), '--gc-gold': ensureContrast(tones.gold, paper, 3) }
  if (t.headingFont) s['--gc-head'] = t.headingFont
  if (t.bodyFont) s['--gc-body'] = t.bodyFont
  return s
})

// Signatures are dark ink on white or clear: redrawn in the certificate's ink colour (the PDF capture can't apply CSS
// filters), with white turned clear, so they read on any paper.
const inked = reactive({})
watch([() => signers.value.map((s) => s.image).join('|'), () => style.value['--gc-ink']], () => {
  const ink = style.value['--gc-ink']
  const [r, g, b] = [1, 3, 5].map((i) => parseInt(ink.slice(i, i + 2), 16))
  for (const s of signers.value) {
    if (!s.image) continue
    const img = new Image()
    img.crossOrigin = 'anonymous'
    img.onload = () => {
      try {
        const c = document.createElement('canvas')
        c.width = img.naturalWidth; c.height = img.naturalHeight
        const x = c.getContext('2d')
        x.drawImage(img, 0, 0)
        const d = x.getImageData(0, 0, c.width, c.height)
        for (let i = 0; i < d.data.length; i += 4) {
          const lum = (d.data[i] * 0.299 + d.data[i + 1] * 0.587 + d.data[i + 2] * 0.114)
          d.data[i + 3] = Math.round(d.data[i + 3] * (1 - lum / 255))
          d.data[i] = r; d.data[i + 1] = g; d.data[i + 2] = b
        }
        x.putImageData(d, 0, 0)
        inked[s.image] = c.toDataURL('image/png')
      } catch { /* shown as it is */ }
    }
    img.src = s.image
  }
}, { immediate: true })

const qr = ref('')
watch(() => props.data.verifyUrl, async (url) => {
  qr.value = ''
  if (!/^https?:\/\//i.test(url || '')) return
  try { qr.value = await QRCode.toDataURL(url, { margin: 2, width: 420, errorCorrectionLevel: 'M', color: { dark: '#111111', light: '#FFFFFF' } }) } catch { /* the address is still printed */ }
}, { immediate: true })
</script>

<style scoped>
/* Measured from the partner's certificate template (1310 x 923 px), scaled to landscape A4 at 96 dpi (1123 x 794). */
.wp-gc { display: flex; flex-direction: column; gap: 24px; align-items: center;
  --gc-head: Graduate, Georgia, serif; --gc-body: 'Inter Variable', Inter, 'Segoe UI', sans-serif; --gc-cond: 'Barlow Condensed', 'Arial Narrow', sans-serif;
  --gc-muted: #A9A49A; }
.wp-gc-page { position: relative; flex: none; width: 1123px; height: 794px; overflow: hidden; box-sizing: border-box; background: var(--gc-paper); color: var(--gc-ink);
  box-shadow: 0 2px 12px rgba(0,0,0,.18); font-family: var(--gc-body); line-height: 1.3; }
.wp-gc-border { position: absolute; inset: 33px; border: 2.5px solid var(--gc-gold); }
.wp-gc-border--single { border-width: 1.5px; }
.wp-gc-inner { position: absolute; inset: 41px; border: 1px solid var(--gc-gold); opacity: .45; }

.wp-gc-logo { position: absolute; left: 50%; top: 84px; transform: translateX(-50%); height: 59px; max-width: 320px; object-fit: contain; }
.wp-gc-company { position: absolute; left: 0; right: 0; top: 96px; text-align: center; font-family: var(--gc-head); font-size: 28px; color: var(--gc-gold); }
.wp-gc-title { position: absolute; left: 0; right: 0; top: 168px; margin: 0; text-align: center; font-family: var(--gc-head); font-weight: 400; font-size: 23px;
  line-height: 1; letter-spacing: .42em; text-indent: .42em; text-transform: uppercase; color: var(--gc-accent); }

/* The grade box: a gold frame with a dimmer inner line */
.wp-gc-grade { position: absolute; left: 99px; top: 260px; width: 279px; height: 281px; box-sizing: border-box; border: 1.5px solid var(--gc-gold);
  display: flex; flex-direction: column; align-items: center; justify-content: center; text-align: center; padding: 0 18px; }
.wp-gc-grade::before { content: ''; position: absolute; inset: 8px; border: 1px solid var(--gc-gold); opacity: .45; pointer-events: none; }
.wp-gc-gk { font-family: var(--gc-cond); font-weight: 700; font-size: 10px; letter-spacing: .22em; text-transform: uppercase; color: var(--gc-accent); }
.wp-gc-gbig { font-family: var(--gc-head); font-size: 64px; line-height: 1; color: var(--gc-gold); margin: 14px 0 6px; }
.wp-gc-gbig.is-word { font-size: 34px; margin: 18px 0 8px; }
.wp-gc-gname { font-family: var(--gc-head); font-size: 21px; line-height: 1.2; color: var(--gc-gold); }
.wp-gc-gsum { font-family: var(--gc-cond); font-weight: 600; font-size: 13px; line-height: 1.35; color: var(--gc-ink); opacity: .85; margin-top: 6px; }
.wp-gc-sig { display: inline-flex; align-items: center; gap: 8px; margin-top: 14px; height: 26px; padding: 0 12px; border: 1px solid var(--gc-gold); border-radius: 3px;
  font-family: var(--gc-cond); font-weight: 700; font-size: 11px; letter-spacing: .16em; text-transform: uppercase; color: var(--gc-gold); white-space: nowrap; }
.wp-gc-pen { font-size: 13px; letter-spacing: 0; }

/* The details to the right of the grade box */
.wp-gc-details { position: absolute; left: 426px; top: 0; right: 80px; bottom: 0; }
.wp-gc-details > * { position: absolute; left: 0; }
.wp-gc-player { top: 268px; right: 0; font-family: var(--gc-head); font-size: 26px; line-height: 1.15; color: var(--gc-ink); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.wp-gc-shirt { top: 308px; right: 0; font-family: var(--gc-cond); font-weight: 600; font-size: 14px; color: var(--gc-ink); opacity: .8; }
.wp-gc-l { font-family: var(--gc-cond); font-weight: 700; font-size: 12px; line-height: 1; letter-spacing: .24em; text-transform: uppercase; color: var(--gc-accent); }
.wp-gc-v { font-size: 18px; line-height: 1.2; color: var(--gc-ink); }
.wp-gc-l--game { top: 364px; } .wp-gc-v--game { top: 386px; right: 0; }
.wp-gc-l--sig { top: 436px; } .wp-gc-v--sig { top: 458px; }
.wp-gc-l--issued { top: 436px; left: 213px !important; } .wp-gc-v--issued { top: 458px; left: 213px !important; }
.wp-gc-l--insp { top: 507px; } .wp-gc-v--insp { top: 529px; }

/* Signatories: the signature over a gold line, then the name and role */
.wp-gc-signer { position: absolute; top: 620px; width: 314px; }
.wp-gc-sigarea { height: 40px; border-bottom: 1px solid var(--gc-gold); display: flex; align-items: flex-end; padding-bottom: 4px; box-sizing: border-box; }
.wp-gc-script { font-family: var(--gc-body); font-style: italic; font-size: 22px; line-height: 1; color: var(--gc-ink); white-space: nowrap; }
.wp-gc-sigimg { max-height: 36px; max-width: 220px; object-fit: contain; object-position: left bottom; }
.wp-gc-signame { margin-top: 9px; font-weight: 600; font-size: 12px; color: var(--gc-ink); }
.wp-gc-sigrole { margin-top: 4px; font-size: 10.5px; color: var(--gc-muted); }

.wp-gc-refblock { position: absolute; right: 223px; top: 652px; text-align: right; }
.wp-gc-refblock.has-version { top: 635px; }
.wp-gc-ver { font-family: var(--gc-cond); font-weight: 600; font-size: 14px; line-height: 1.1; color: var(--gc-gold); margin-top: 3px; letter-spacing: .02em; }
.wp-gc-ref { font-family: var(--gc-cond); font-weight: 700; font-size: 20px; line-height: 1.1; color: var(--gc-gold); margin-top: 8px; letter-spacing: .02em; }
.wp-gc-scan { font-size: 12px; color: var(--gc-muted); margin-top: 3px; }
.wp-gc-qrsmall { position: absolute; left: 917px; top: 607px; width: 106px; height: 106px; display: grid; place-items: center; text-align: center;
  font-size: 10px; color: var(--gc-gold); box-sizing: border-box; }
.wp-gc-qrsmall img, .wp-gc-qrbig img { width: 100%; height: 100%; display: block; }
.wp-gc-qrsmall span, .wp-gc-qrbig span { padding: 8px; }
.wp-gc-qrsmall:has(span), .wp-gc-qrbig:has(span) { border: 1.5px dashed var(--gc-gold); }

/* Back */
.wp-gc-vhead { position: absolute; left: 0; right: 0; top: 106px; text-align: center; font-family: var(--gc-cond); font-weight: 700; font-size: 13px;
  letter-spacing: .3em; text-indent: .3em; text-transform: uppercase; color: var(--gc-accent); }
.wp-gc-qrbig { position: absolute; left: 117px; top: 219px; width: 192px; height: 192px; display: grid; place-items: center; text-align: center;
  font-size: 11px; color: var(--gc-gold); box-sizing: border-box; }
.wp-gc-vtext { position: absolute; left: 351px; top: 242px; width: 390px; }
.wp-gc-vref { font-family: var(--gc-cond); font-weight: 700; font-size: 26px; line-height: 1.1; color: var(--gc-gold); }
.wp-gc-vline { font-size: 15px; line-height: 1.45; color: var(--gc-ink); margin-top: 10px; }
.wp-gc-vurl { display: block; font-weight: 700; font-size: 15px; line-height: 1.45; color: var(--gc-gold); text-decoration: none; }
.wp-gc-vpara { margin: 8px 0 0; }
.wp-gc-holo { position: absolute; left: 857px; top: 221px; width: 117px; height: 117px; border-radius: 50%; display: grid; place-items: center;
  background: radial-gradient(circle at 28% 32%, #CFF3E6 0%, rgba(207, 243, 230, 0) 52%), radial-gradient(circle at 74% 30%, #F7EDB8 0%, rgba(247, 237, 184, 0) 52%),
    radial-gradient(circle at 52% 82%, #E6CDF2 0%, rgba(230, 205, 242, 0) 58%), radial-gradient(circle at 50% 50%, #FFFFFF 0%, #DCE7F6 70%); }
.wp-gc-holo span { background: #2A2416; color: var(--gc-gold); font-family: var(--gc-cond); font-weight: 700; font-size: 10px; padding: 2px 4px; border-radius: 2px; }
.wp-gc-holotext { position: absolute; left: 831px; top: 349px; width: 170px; text-align: center; font-size: 12.5px; line-height: 1.6; color: var(--gc-muted); }
.wp-gc-small { position: absolute; left: 167px; right: 167px; top: 507px; margin: 0; text-align: center; font-size: 12.5px; line-height: 1.6; color: var(--gc-muted); }
.wp-gc-rule { position: absolute; left: 147px; right: 147px; top: 664px; height: 1px; background: var(--gc-gold); opacity: .45; }
.wp-gc-motto { position: absolute; left: 0; right: 0; top: 683px; display: flex; justify-content: center; align-items: baseline; gap: 33px; }
.wp-gc-motto > span:first-child { font-family: var(--gc-head); font-size: 17px; letter-spacing: .24em; text-transform: uppercase; color: var(--gc-gold); }
.wp-gc-partner { font-size: 14px; color: var(--gc-muted); }
</style>
