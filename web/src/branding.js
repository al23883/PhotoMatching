// A company's branding and document templates, and how they're applied to the report and the certificate.
//
// The company stores two templates as JSON (report and certificate). Their shape lives here: anything a company
// hasn't set falls back to the defaults below, which are the documents' original wording. When a report is built,
// the company's brand is copied into the report (b.branding), so documents that were already issued never change
// when the company later edits its branding. "Reload from company" in the report builder copies it again.
import { PRODUCT } from './product.js'
import { api } from './lib.js'
import { imageDataUrl } from './lib.js'

// ---- Fonts that can be picked for documents (all bundled with the app, or safe system fonts) ----
export const documentFonts = [
  { value: '', label: `${PRODUCT.name} Default` },
  { value: "'Barlow Condensed', 'Arial Narrow', sans-serif", label: 'Barlow Condensed (Bold, Narrow)' },
  { value: "Barlow, 'Segoe UI', sans-serif", label: 'Barlow (Clean, Sporty)' },
  { value: "Graduate, Georgia, serif", label: 'Graduate (Collegiate Headings)' },
  { value: "'Plus Jakarta Sans Variable', system-ui, sans-serif", label: 'Plus Jakarta Sans (Modern)' },
  { value: "'Inter Variable', system-ui, sans-serif", label: 'Inter (Clean)' },
  { value: "Georgia, 'Times New Roman', serif", label: 'Georgia (Classic Serif)' },
  { value: "'Palatino Linotype', Palatino, 'Book Antiqua', serif", label: 'Palatino (Elegant Serif)' },
  { value: "'Trebuchet MS', 'Segoe UI', sans-serif", label: 'Trebuchet (Friendly)' },
  { value: "'JetBrains Mono', monospace", label: 'JetBrains Mono (Technical)' },
]

// Words that are replaced in any template text.
export const placeholders = [
  { key: '{company}', help: 'Your company name (Details & Contact), e.g. Iconic Football Shirts' },
  { key: '{shortName}', help: 'Your short name (Authentication Report settings), e.g. Iconic; your company name when not set' },
  { key: '{shirt}', help: 'The report title (usually the shirt)' },
  { key: '{reportRef}', help: 'The report reference, e.g. TM-000123' },
  { key: '{certificateNumber}', help: 'The certificate number' },
  { key: '{date}', help: 'Today’s date' },
  { key: '{website}', help: 'Your website (Details & Contact)' },
  { key: '{contact}', help: 'How to reach you: the contact label and phone (e.g. WhatsApp 07000 000000), or your email' },
  { key: '{phone}', help: 'Your phone number (Details & Contact)' },
  { key: '{verifyUrl}', help: 'This document’s verify address, e.g. yoursite.co.uk/verify/IC-500101' },
  { key: '{verifyAddress}', help: 'Your verify page without the reference, e.g. yoursite.co.uk/verify' },
  { key: '{hologram}', help: 'The hologram label number and where it is, e.g. IC-500101, inside wash label' },
  { key: '**bold**', help: 'Wrap words in two asterisks to print them in bold' },
]

export const reportDefaults = () => ({
  // What's shown
  showLogo: true,            // the company logo on the cover and at the top
  showCompanyName: true,     // the company name next to the logo
  showProductBrand: true,    // the Wornsight mark and name
  showContact: true,         // contact details at the end of the report
  includeCover: true,        // new reports start with a cover page
  includeMethod: true,       // new reports end with "How this works"
  // Look
  coverStyle: 'secondary',   // 'secondary' (brand colour 2), 'primary' (brand colour 1), 'dark', 'light'
  headingFont: '',
  bodyFont: '',
  // Wording
  kicker: 'Photo-Match Evidence Report',
  preparedByLabel: 'Prepared By',
  refPrefix: 'TM-',
  introText: '',             // optional paragraph under the title
  headings: {
    shortAnswer: 'The Short Answer',
    shirt: 'Your Shirt',
    events: 'Where Your Shirt Was Worn',
    photos: 'Photo Evidence, By Game',
    caveats: 'Worth Knowing',
    nextSteps: 'How To Make The Case Stronger',
    provenance: 'Provenance',
    signed: 'Signed',
    method: 'How This Works',
    contact: 'Contact',
  },
  signatureStatement: 'I have reviewed the photo evidence in this report and, to the best of my knowledge, it is accurate.',
  methodText: 'Your reference photos were used to list the details that make your shirt one of a kind. Every match photo was ' +
    'searched for a player in your kit, and each sighting was checked detail by detail by an AI vision model (Claude), ' +
    'allowing for angle, movement and photo quality. Scores come from fixed rules: matching unusual, permanent details ' +
    'counts most, a clear mismatch rules a photo out, and mud or stains never count against a match. The findings ' +
    'should be checked by a person before being relied on.',
  disclaimer: '',            // small print at the very end
  footerText: '{company} · Photo-match evidence report {reportRef}', // printed at the foot of every PDF page

  // ---- The graded authentication report (and its certificate). Everything partner-specific is here or on Details &
  // Contact, never in the code, so any partner can issue reports under its own name. ----
  // The short name used in the documents' own wording ("Iconic Grade", "Physically inspected by Iconic"), when the
  // company's full name is longer (e.g. "Iconic Football Shirts"). Empty: the company name.
  shortName: '',
  gradeKicker: '{shortName} Grade',            // above the grade: "Iconic Grade"
  scaleTitle: 'The {shortName} grading scale', // heading of the grading scale on the last page
  // The partner's own verification page, e.g. "partner.co.uk/verify": the report's QR code and address then point
  // there (followed by the reference). Empty uses this app's own verify page.
  verifyAddress: '',
  contactLabel: '',                          // how the phone is reached, e.g. "WhatsApp" ("message us on WhatsApp 07…")
  // The last page's two boxes. {contact} prints the contact label with the phone number in bold.
  checkGenuineHeading: 'Check it’s genuine',
  checkGenuineText: 'Scan the QR code on page 1, or go to **{verifyUrl}**. The page should show the same grade, shirt and reference number as this report.',
  hologramLine: 'The hologram label on the shirt carries the same number: **{hologram}**.',
  questionsHeading: 'Questions',
  questionsText: 'If anything doesn’t match the shirt in your hands, or you’d like us to talk you through the evidence, message us on {contact}.',
  reportSmallPrint: 'This report records the opinion of {company}’s authentication team, based on a physical inspection of the shirt and the ' +
    'evidence listed, on the date of issue. Match photos are credited to their owners and are shown under licence or linked to their source. ' +
    'If the shirt is altered, washed or repaired after the date of issue, the grade may no longer apply. Report {reportRef}.',
  // A second named signatory printed beside the person who signs off each report (e.g. the founder). Optional.
  coSignerName: '',
  coSignerRole: '',
  showWatermark: false,                      // "SAMPLE" across every page, for samples and drafts
  // The light gold used for text on the dark band and grade box (e.g. "#F0C46E"). Empty: the primary colour, lightened.
  highlightColor: '',
})

export const certificateDefaults = () => ({
  // What's shown
  showLogo: true,
  showCompanyName: true,
  showProductBrand: true,
  showSeal: true,
  showPhoto: true,
  showContact: true,
  // Look
  paperColor: '#FBF8EF',
  inkColor: '#15150E',
  border: 'double',          // 'double', 'single', 'none'
  photoShape: 'circle',      // 'circle', 'rounded', 'square'
  headingFont: '',
  bodyFont: '',
  // Wording
  title: 'Certificate Of Authenticity',
  kicker: 'Photo-Matched Match-Worn Shirt',
  statement: 'This is to certify that the shirt pictured has been examined by photo-matching. Details unique to this ' +
    'individual shirt were found in match photographs from the game named on this certificate. ' +
    'The full evidence is set out in the accompanying report.',
  commentsLabel: 'Comments',
  sealText: 'PHOTO\nMATCHED',
  numberPrefix: 'TM-COA-',
  numberLabel: 'Certificate No.',
  issuedLabel: 'Date Issued',
  reportLabel: 'Evidence Report',
  signatureLabel: 'Signature',
  smallPrint: 'Based on the photo-match evidence in report {reportRef}, which sets out every photo and detail checked.',

  // ---- The certificate made from a graded authentication report (front and back) ----
  inspectedText: 'In person by {shortName}', // the "Inspected" line on the front
  motto: 'Examined. Verified. Authenticated.', // across the foot of the back
  partnerLine: '',                           // beside the motto, e.g. "Proud partner of …"
  // The back: check it's genuine (verify heading, the line before the address, the text under it, the hologram) and questions.
  verifyHeading: 'Verify this certificate',
  verifyLead: 'Scan, or enter the reference at',
  verifyText: 'The online record shows this shirt, the evidence we examined and the full authentication report.',
  hologramText: 'The hologram label on the shirt carries the same number',
  questionsLine: 'Questions: {contact}.',      // after the small print; empty leaves it out
  gradedSmallPrint: 'This certificate records the opinion of {company} following a physical examination of the item and its supporting evidence. ' +
    'It is valid only with a matching online record and hologram. Grades: 10★ Iconic, 10 Proven, 9 Matched, 8 Issued, Authentic.',
})

/** Saved values over the defaults (one level deep for nested groups such as headings). Unknown keys are dropped. */
function merge(defaults, saved) {
  const out = { ...defaults }
  if (!saved || typeof saved !== 'object') return out
  for (const k of Object.keys(defaults)) {
    const v = saved[k]
    if (v === undefined || v === null) continue
    if (defaults[k] && typeof defaults[k] === 'object') out[k] = { ...defaults[k], ...Object.fromEntries(Object.entries(v).filter(([, x]) => typeof x === 'string')) }
    else if (typeof v === typeof defaults[k]) out[k] = v
  }
  return out
}
export const reportTemplate = (saved) => merge(reportDefaults(), saved)
export const certificateTemplate = (saved) => merge(certificateDefaults(), saved)

/** Only what differs from the defaults, so a company that changes nothing follows future default wording. */
export function changedOnly(defaults, value) {
  const out = {}
  for (const [k, d] of Object.entries(defaults)) {
    const v = value[k]
    if (d && typeof d === 'object') {
      const sub = Object.fromEntries(Object.entries(v || {}).filter(([sk, sv]) => sv !== d[sk]))
      if (Object.keys(sub).length) out[k] = sub
    } else if (v !== d) out[k] = v
  }
  return out
}

/** "{contactLabel} {phone}" (e.g. "WhatsApp 07000 000000"), else the email, else the website: what {contact} stands for. */
export const contactOf = (br) => {
  const phone = String(br?.phone || '').trim()
  if (phone) return [br?.report?.contactLabel?.trim(), phone].filter(Boolean).join(' ')
  return String(br?.email || bareUrl(br?.website)).trim()
}

/** A website as printed: no https:// and no trailing slash. */
export const bareUrl = (u) => String(u || '').trim().replace(/^https?:\/\//i, '').replace(/\/$/, '')

/** Replaces {company}, {reportRef}... in template text. */
export function fill(text, ctx = {}) {
  return String(text ?? '').replace(/\{(\w+)\}/g, (m, k) => (ctx[k] !== undefined && ctx[k] !== null ? String(ctx[k]) : m))
}

// ---- The brand copied into a report (b.branding) ----
export const blankBranding = () => ({
  companyId: null, name: '', legalName: '', tagline: '', registrationNumber: '',
  email: '', phone: '', website: '', address: '',
  primary: '', secondary: '', logo: '',
  logoVersion: null,  // which version of the company's logo `logo` is
  customLogo: false,  // true when this report's logo was picked (or removed) for this report only
  report: reportDefaults(), certificate: certificateDefaults(),
  stamp: '', // which version of the company's branding this copy is (see brandStamp)
})

/** A fingerprint of a company's branding, to tell when a report's copy of it is out of date. */
export const brandStamp = (c) => (c ? JSON.stringify([c.name, c.legalName, c.tagline, c.registrationNumber, c.email, c.phone, c.website,
  c.address, c.primaryColor, c.secondaryColor, c.hasLogo ? c.logoVersion : null, c.reportTemplate ?? null, c.certificateTemplate ?? null]) : '')

/**
 * Brings any b.branding up to the current shape. Reports built before companies existed saved
 * { logo, organisation, onReport, onCertificate }; those keep their logo and choices.
 */
export function normalizeBranding(br) {
  const out = blankBranding()
  if (!br) return out
  Object.assign(out, Object.fromEntries(Object.entries(br).filter(([k]) => k in out && k !== 'report' && k !== 'certificate')))
  out.report = reportTemplate(br.report)
  out.certificate = certificateTemplate(br.certificate)
  if (br.organisation !== undefined && !br.name) out.name = br.organisation
  if (br.onReport !== undefined && !br.report) out.report.showLogo = !!br.onReport
  if (br.onCertificate !== undefined && !br.certificate) out.certificate.showLogo = !!br.onCertificate
  return out
}

export const loadCompany = (id) => api.get(`/api/companies/${id}`)

/** A company's settings as the brand stored in a report (the logo is embedded, so the PDFs never depend on it later). */
export async function brandFromCompany(company) {
  const br = blankBranding()
  if (!company) return br
  Object.assign(br, {
    companyId: company.id, name: company.name || '', legalName: company.legalName || '', tagline: company.tagline || '',
    registrationNumber: company.registrationNumber || '', email: company.email || '', phone: company.phone || '',
    website: company.website || '', address: company.address || '',
    primary: company.primaryColor || '', secondary: company.secondaryColor || '',
    report: reportTemplate(company.reportTemplate), certificate: certificateTemplate(company.certificateTemplate),
    stamp: brandStamp(company),
  })
  if (company.hasLogo) {
    try { br.logo = await imageDataUrl(`/api/companies/${company.id}/logo?v=${company.logoVersion || ''}`); br.logoVersion = company.logoVersion ?? null } catch { /* no logo then */ }
  }
  return br
}

/**
 * Keeps a report's logo the company's current one (from Logo & Colours), unless a logo was picked for this report
 * only. Only the logo follows the company: colours and templates still change only on "Reload From Company".
 */
export async function syncCompanyLogo(br, company) {
  if (!br || !company || br.customLogo) return
  if (!company.hasLogo) { br.logo = ''; br.logoVersion = null; return }
  if (br.logo && br.logoVersion === (company.logoVersion ?? null)) return
  try {
    br.logo = await imageDataUrl(`/api/companies/${company.id}/logo?v=${company.logoVersion || ''}`)
    br.logoVersion = company.logoVersion ?? null
  } catch { /* keep the logo it has */ }
}

/** Contact lines for the documents, in order, leaving out anything blank. */
export function contactLines(br) {
  if (!br) return []
  return [
    ...(br.address ? br.address.split(/\r?\n/).map((s) => s.trim()).filter(Boolean) : []),
    br.phone, br.email, br.website,
  ].filter(Boolean)
}

// ---- Colours ----
// A company picks one or two brand colours. They're used in three places with different backgrounds: the app
// (pitch-dark), the report and certificate (white / cream paper) and the report cover (a solid colour). A colour
// that looks right on one can vanish on another, so each use is adjusted for contrast: lightened for the dark app,
// darkened for text on paper, and text placed on a colour is always near-black or white, whichever reads.
const hex = (s) => {
  const m = /^#?([0-9a-f]{6})/i.exec(String(s || '').trim())
  return m ? [0, 2, 4].map((i) => parseInt(m[1].slice(i, i + 2), 16)) : null
}
const toHex = (c) => `#${c.map((v) => Math.round(Math.min(255, Math.max(0, v))).toString(16).padStart(2, '0')).join('')}`.toUpperCase()
const rgba = (s, a) => { const c = hex(s); return c ? `rgba(${c[0]}, ${c[1]}, ${c[2]}, ${a})` : '' }
/** "r, g, b" for use as rgba(var(--x-rgb), alpha). */
const rgbList = (s) => (hex(s) || [0, 0, 0]).join(', ')
const luminance = (s) => {
  const c = hex(s)
  if (!c) return 0
  const [r, g, b] = c.map((v) => { v /= 255; return v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4 })
  return 0.2126 * r + 0.7152 * g + 0.0722 * b
}
/** WCAG contrast ratio between two colours (1 to 21). */
export const contrast = (a, b) => {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x)
  return (hi + 0.05) / (lo + 0.05)
}
const toHsl = ([r, g, b]) => {
  r /= 255; g /= 255; b /= 255
  const max = Math.max(r, g, b), min = Math.min(r, g, b), l = (max + min) / 2
  if (max === min) return [0, 0, l]
  const d = max - min
  const s = l > 0.5 ? d / (2 - max - min) : d / (max + min)
  const h = max === r ? (g - b) / d + (g < b ? 6 : 0) : max === g ? (b - r) / d + 2 : (r - g) / d + 4
  return [h / 6, s, l]
}
const fromHsl = ([h, s, l]) => {
  if (s === 0) return toHex([l, l, l].map((v) => v * 255))
  const q = l < 0.5 ? l * (1 + s) : l + s - l * s, p = 2 * l - q
  const f = (t) => { t = (t + 1) % 1; return t < 1 / 6 ? p + (q - p) * 6 * t : t < 1 / 2 ? q : t < 2 / 3 ? p + (q - p) * (2 / 3 - t) * 6 : p }
  return toHex([f(h + 1 / 3), f(h), f(h - 1 / 3)].map((v) => v * 255))
}
/**
 * The colour itself if it stands out enough against the background, otherwise the nearest lighter (on a dark
 * background) or darker (on a light one) shade of the same hue that does.
 */
export function ensureContrast(color, bg, ratio) {
  if (!hex(color)) return color
  if (contrast(color, bg) >= ratio) return toHex(hex(color))
  const [h, s, l] = toHsl(hex(color))
  const lighter = luminance(bg) < 0.5
  for (let step = 1; step <= 40; step++) {
    const nl = lighter ? l + (1 - l) * step / 40 : l * (1 - step / 40)
    const c = fromHsl([h, s, nl])
    if (contrast(c, bg) >= ratio) return c
  }
  return lighter ? '#FFFFFF' : '#000000'
}
/** Near-black or white, whichever reads better on the colour. */
export const readableOn = (bg) => (contrast('#FFFFFF', bg) >= contrast('#121614', bg) ? '#FFFFFF' : '#121614')
export const isLight = (bg) => readableOn(bg) !== '#FFFFFF'
export const isColour = (s) => !!hex(s)

// Wornsight's own colours (black pitch, emerald and floodlight gold), used when a company hasn't picked any.
export const APP_BG = '#FFFFFF'         // cards and fields: what the accent has to read against
export const APP_ACCENT = '#0F7A52'     // emerald: buttons, links, focus
export const APP_HEADER = '#0A1410'     // the near-black header bar
export const APP_HEADER_ACCENT = '#E9B949'
const DOC_DEFAULT = '#0F3324'           // pitch green: headings, borders and the seal on paper
const COVER_DEFAULT = '#0A1410'
const COVER_ACCENT = '#E9B949'
const PAPER = '#FFFFFF'

/**
 * The app in a company's colours: the primary colour becomes the accent exactly as picked (darkened only when it's so
 * pale it would vanish on the white pages). Lettering on it, and button and step labels in it, turn dark when the
 * colour is too light for them to read. A dark enough secondary colour becomes the header bar. Returns the CSS variables to put on
 * :root, or null for Wornsight's own pitch black and emerald.
 */
export function appTheme(primary, secondary = null) {
  if (!isColour(primary) && !isColour(secondary)) return null
  const vars = {}
  if (isColour(primary)) {
    const accent = ensureContrast(primary, APP_BG, 1.5)
    Object.assign(vars, {
      '--q-primary': accent,
      '--wp-lime': accent,
      '--wp-lime-rgb': rgbList(accent),
      '--wp-tint': rgba(accent, 0.10),
      '--wp-lime-soft': rgba(accent, 0.18),
      '--wp-ink': readableOn(accent),
      '--wp-accent-text': contrast(accent, APP_BG) >= 4.5 ? accent : 'var(--wp-text)',
    })
  }
  // The header: the secondary colour when white text reads on it, otherwise the near-black.
  const header = isColour(secondary) && readableOn(secondary) === '#FFFFFF' ? toHex(hex(secondary)) : APP_HEADER
  const headerAccent = ensureContrast([primary, APP_HEADER_ACCENT].find((c) => isColour(c) && contrast(c, header) >= 3) || primary || APP_HEADER_ACCENT, header, 3)
  Object.assign(vars, { '--wp-header': header, '--wp-header-accent': headerAccent })
  return vars
}

/** The colour a document uses for headings, borders and badges on paper (the company's, made readable). */
export function docPrimary(br, paper = PAPER) {
  return isColour(br?.primary) ? ensureContrast(br.primary, paper, 4.5) : DOC_DEFAULT
}

/** The cover's background, from the template's cover style, falling back sensibly when a colour isn't set. */
export function coverBackground(br) {
  const t = br?.report || reportDefaults()
  const primary = isColour(br?.primary) ? br.primary : null
  const secondary = isColour(br?.secondary) ? br.secondary : null
  switch (t.coverStyle) {
    case 'dark': return COVER_DEFAULT
    case 'light': return '#FFFFFF'
    case 'primary': return primary || secondary || COVER_DEFAULT
    // 'secondary' (the default): the second colour; with only one colour, use it when it's deep enough to carry
    // white text, otherwise keep the dark cover and let the colour be its accent.
    default: return secondary || (primary && readableOn(primary) === '#FFFFFF' ? primary : COVER_DEFAULT)
  }
}

/** CSS variables for the report (set as a style on its root). */
export function reportStyle(br) {
  const t = br?.report || reportDefaults()
  const primary = docPrimary(br)
  const style = {
    '--q-primary': primary,
    '--doc-on-primary': readableOn(primary), // text on primary badges
    '--doc-primary-rgb': rgbList(primary),
  }
  if (t.headingFont) style['--wp-display'] = t.headingFont
  if (t.bodyFont) style.fontFamily = t.bodyFont

  const bg = coverBackground(br)
  const ink = readableOn(bg)
  // The cover's accent (kicker, verdict rule, "prepared by"): whichever brand colour stands out on the cover; if
  // neither does (e.g. the cover is the only brand colour), a lighter/darker shade of it. Lime only for no brand.
  const brand = [br?.primary, br?.secondary].filter(isColour)
  const fallback = brand.length ? (bg === COVER_DEFAULT || bg === '#FFFFFF' ? brand[0] : bg) : (ink === '#FFFFFF' ? COVER_ACCENT : DOC_DEFAULT)
  const accent = ensureContrast(brand.find((c) => contrast(c, bg) >= 3) || fallback, bg, 3)
  Object.assign(style, {
    '--doc-cover-bg': bg,
    '--doc-cover-text': ink,
    '--doc-cover-title': ink,
    '--doc-cover-muted': ink === '#FFFFFF' ? 'rgba(255, 255, 255, 0.78)' : 'rgba(18, 22, 20, 0.7)',
    '--doc-cover-accent': accent,
    '--doc-cover-glow': rgba(accent, bg === COVER_DEFAULT ? 0.22 : 0.18),
  })
  return style
}

/** CSS variables for the certificate. */
export function certificateStyle(br) {
  const t = br?.certificate || certificateDefaults()
  const paper = isColour(t.paperColor) ? t.paperColor : '#FBF8EF'
  const ink = isColour(t.inkColor) ? ensureContrast(t.inkColor, paper, 7) : '#15150E'
  const primary = docPrimary(br, paper)
  const style = {
    '--cert-paper': paper,
    '--cert-ink': ink,
    '--cert-muted': rgba(ink, 0.65),
    '--q-primary': primary,
    '--cert-seal-ink': readableOn(primary),
    '--doc-primary-rgb': rgbList(primary),
  }
  if (isColour(br?.secondary)) style['--cert-secondary'] = br.secondary
  if (t.headingFont) style['--wp-display'] = t.headingFont
  if (t.bodyFont) style.fontFamily = t.bodyFont
  return style
}

/**
 * Colours the app in a company's brand: its primary colour becomes the accent (buttons, tabs, highlights) and a
 * dark secondary colour the header bar.
 * Screen only, so printing keeps its own colours. No colours puts back Wornsight's own colours.
 */
export function applyAppTheme(primary, secondary = null) {
  let el = document.getElementById('wp-company-theme')
  const vars = appTheme(primary, secondary)
  if (!vars) { el?.remove(); return }
  if (!el) {
    el = document.createElement('style')
    el.id = 'wp-company-theme'
    document.head.appendChild(el)
  }
  el.textContent = `@media screen { :root { ${Object.entries(vars).map(([k, v]) => `${k}: ${v};`).join(' ')} } }`
}

// The colours of the company the user is working in, as saved (the company page previews unsaved ones on top).
let savedTheme = { primary: null, secondary: null }
// The last company's brand is remembered so the public sign-in page can show it too.
const BRAND_KEY = 'wp_brand'
function persistBrand(t) {
  try {
    if (isColour(t.primary) || isColour(t.secondary)) localStorage.setItem(BRAND_KEY, JSON.stringify({ primary: t.primary ?? null, secondary: t.secondary ?? null }))
    else localStorage.removeItem(BRAND_KEY)
  } catch { /* storage may be unavailable */ }
}
/** The remembered brand from the last company worked in, or null. */
export function readPersistedBrand() {
  try { const s = localStorage.getItem(BRAND_KEY); return s ? JSON.parse(s) : null } catch { return null }
}
/** Loads the company's colours and themes the app with them; with no company, shows the last remembered brand. */
export async function loadAppTheme(companyId) {
  savedTheme = { primary: null, secondary: null }
  if (companyId) {
    try {
      const c = await loadCompany(companyId)
      savedTheme = { primary: c.primaryColor, secondary: c.secondaryColor }
      persistBrand(savedTheme)
    } catch { /* keep Wornsight's colours */ }
    applyAppTheme(savedTheme.primary, savedTheme.secondary)
  } else {
    // The sign-in page (not in a company yet): brand it with the last company worked in, if any.
    const b = readPersistedBrand()
    applyAppTheme(b?.primary ?? null, b?.secondary ?? null)
  }
}
/** Puts back the saved colours after a preview. */
export const restoreAppTheme = () => applyAppTheme(savedTheme.primary, savedTheme.secondary)

/** The brand for the authentication report from a report or verification response (its company's colours and report template). */
export function reportBranding(r) {
  if (!r) return null
  let report = null
  try { report = r.companyReportTemplate ? JSON.parse(r.companyReportTemplate) : null } catch { /* the defaults then */ }
  let certificate = null
  try { certificate = r.companyCertificateTemplate ? JSON.parse(r.companyCertificateTemplate) : null } catch { /* the defaults then */ }
  return {
    primary: r.companyPrimaryColor || '', secondary: r.companySecondaryColor || '',
    name: r.companyName || '', legalName: r.companyLegalName || '',
    website: r.companyWebsite || '', phone: r.companyPhone || '', email: r.companyEmail || '',
    report: reportTemplate(report), certificate: certificateTemplate(certificate),
  }
}

/**
 * The graded documents' colours from a brand: accent (the primary colour: rules, kickers, gradient start), gold (light
 * text on dark: the template's highlight colour, or the accent lightened), pale (the gradient's end) and ink (the
 * accent darkened to read on white).
 */
export function gradedTones(primary, highlight) {
  const full = (c) => (c.length === 4 ? `#${[...c.slice(1)].map((x) => x + x).join('')}` : c)
  const rgbOf = (h) => [1, 3, 5].map((i) => parseInt(full(h).slice(i, i + 2), 16))
  const hexOf = (rgb) => `#${rgb.map((c) => Math.round(Math.min(255, Math.max(0, c))).toString(16).padStart(2, '0')).join('')}`
  const mix = (a, b, p) => hexOf(rgbOf(a).map((c, i) => c * (1 - p) + rgbOf(b)[i] * p))
  const accent = full(isColour(primary) ? primary : '#E08A2A')
  const gold = isColour(highlight) ? full(highlight) : mix(accent, '#FFF1C2', 0.45)
  return { accent, gold, pale: mix(gold, '#FFF6BF', 0.6), ink: ensureContrast(mix(accent, '#000000', 0.31), '#FFFFFF', 4.5) }
}

/**
 * Template text as printed: placeholders filled and **bold** marked, as parts [{ t, b }] for a template to render (no
 * HTML from settings is ever trusted). {contact} prints the contact label with the phone number in bold.
 */
export function richText(text, ctx = {}) {
  let src = String(text ?? '')
  if (!ctx.contact) src = src.replace(/\s*\b(?:on|at|via)?\s*\*{0,2}\{contact\}\*{0,2}/g, '')
  else if (!src.includes('**{contact}**')) src = src.replaceAll('{contact}', ctx.phone ? `${ctx.contactLabel ? `${ctx.contactLabel} ` : ''}**{phone}**` : '**{contact}**')
  return fill(src, ctx).split('**').map((t, i) => ({ t, b: i % 2 === 1 })).filter((p) => p.t)
}

/** The placeholder values for a brand: {company}, {shortName}, {website}, {phone}, {contactLabel}, {contact}. */
export function brandContext(br) {
  const report = reportTemplate(br?.report || {})
  const company = String(br?.name || '').trim()
  return {
    company, shortName: report.shortName?.trim() || company, website: bareUrl(br?.website),
    phone: String(br?.phone || '').trim(), contactLabel: report.contactLabel?.trim() || '', contact: contactOf({ ...(br || {}), report }),
  }
}
