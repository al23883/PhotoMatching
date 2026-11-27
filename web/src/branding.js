// A company's branding and document templates, and how they're applied to the report and the certificate.
//
// The company stores two templates as JSON (report and certificate). Their shape lives here: anything a company
// hasn't set falls back to the defaults below, which are the documents' original wording. When a report is built,
// the company's brand is copied into the report (b.branding), so documents that were already issued never change
// when the company later edits its branding. "Reload from company" in the report builder copies it again.
import { api } from './lib.js'
import { imageDataUrl } from './lib.js'

// ---- Fonts that can be picked for documents (all bundled with the app, or safe system fonts) ----
export const documentFonts = [
  { value: '', label: 'Testimonial Default' },
  { value: "'Barlow Condensed', 'Arial Narrow', sans-serif", label: 'Barlow Condensed (Bold, Narrow)' },
  { value: "'Plus Jakarta Sans Variable', system-ui, sans-serif", label: 'Plus Jakarta Sans (Modern)' },
  { value: "'Inter Variable', system-ui, sans-serif", label: 'Inter (Clean)' },
  { value: "Georgia, 'Times New Roman', serif", label: 'Georgia (Classic Serif)' },
  { value: "'Palatino Linotype', Palatino, 'Book Antiqua', serif", label: 'Palatino (Elegant Serif)' },
  { value: "'Trebuchet MS', 'Segoe UI', sans-serif", label: 'Trebuchet (Friendly)' },
  { value: "'JetBrains Mono', monospace", label: 'JetBrains Mono (Technical)' },
]

// Words that are replaced in any template text.
export const placeholders = [
  { key: '{company}', help: 'Your company name' },
  { key: '{shirt}', help: 'The report title (usually the shirt)' },
  { key: '{reportRef}', help: 'The report reference, e.g. TM-000123' },
  { key: '{certificateNumber}', help: 'The certificate number' },
  { key: '{date}', help: 'Today’s date' },
]

export const reportDefaults = () => ({
  // What's shown
  showLogo: true,            // the company logo on the cover and at the top
  showCompanyName: true,     // the company name next to the logo
  showProductBrand: true,    // the Testimonial mark and name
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

/** Replaces {company}, {reportRef}... in template text. */
export function fill(text, ctx = {}) {
  return String(text ?? '').replace(/\{(\w+)\}/g, (m, k) => (ctx[k] !== undefined && ctx[k] !== null ? String(ctx[k]) : m))
}

// ---- The brand copied into a report (b.branding) ----
export const blankBranding = () => ({
  companyId: null, name: '', legalName: '', tagline: '', registrationNumber: '',
  email: '', phone: '', website: '', address: '',
  primary: '', secondary: '', logo: '',
  report: reportDefaults(), certificate: certificateDefaults(),
})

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
  })
  if (company.hasLogo) {
    try { br.logo = await imageDataUrl(`/api/companies/${company.id}/logo?v=${company.logoVersion || ''}`) } catch { /* no logo then */ }
  }
  return br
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
const hex = (s) => {
  const m = /^#?([0-9a-f]{6})/i.exec(String(s || ''))
  return m ? [0, 2, 4].map((i) => parseInt(m[1].slice(i, i + 2), 16)) : null
}
const rgba = (s, a) => { const c = hex(s); return c ? `rgba(${c[0]}, ${c[1]}, ${c[2]}, ${a})` : '' }
const luminance = (s) => {
  const c = hex(s)
  if (!c) return 0
  const [r, g, b] = c.map((v) => { v /= 255; return v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4 })
  return 0.2126 * r + 0.7152 * g + 0.0722 * b
}
/** Near-black or white, whichever reads better on the colour. */
export const readableOn = (bg) => (luminance(bg) > 0.4 ? '#121614' : '#FFFFFF')
export const isLight = (bg) => luminance(bg) > 0.4

const DEFAULT_COVER = '#0A0F0C'
const DEFAULT_ACCENT = '#B8F04A'

/** CSS variables for the report (set as a style on its root). Empty when the company uses the default look. */
export function reportStyle(br) {
  const style = {}
  if (!br) return style
  const t = br.report || reportDefaults()
  if (br.primary) style['--q-primary'] = br.primary
  if (t.headingFont) style['--wp-display'] = t.headingFont
  if (t.bodyFont) style.fontFamily = t.bodyFont

  const coverBg = { secondary: br.secondary, primary: br.primary, dark: DEFAULT_COVER, light: '#FFFFFF' }[t.coverStyle] || br.secondary
  if (coverBg || br.primary) {
    const bg = coverBg || DEFAULT_COVER
    const ink = readableOn(bg)
    // The accent is the primary colour, unless it wouldn't show up on the cover (e.g. primary cover).
    let accent = br.primary || DEFAULT_ACCENT
    if (accent.toLowerCase() === bg.toLowerCase() || Math.abs(luminance(accent) - luminance(bg)) < 0.12) accent = ink
    Object.assign(style, {
      '--doc-cover-bg': bg,
      '--doc-cover-text': ink,
      '--doc-cover-title': ink,
      '--doc-cover-muted': ink === '#FFFFFF' ? 'rgba(255, 255, 255, 0.78)' : 'rgba(18, 22, 20, 0.7)',
      '--doc-cover-accent': accent,
      '--doc-cover-glow': rgba(accent, 0.22) || 'rgba(184, 240, 74, 0.22)',
    })
  }
  return style
}

/** CSS variables for the certificate. */
export function certificateStyle(br) {
  const t = br?.certificate || certificateDefaults()
  const style = {
    '--cert-paper': t.paperColor || '#FBF8EF',
    '--cert-ink': t.inkColor || '#15150E',
    '--cert-muted': rgba(t.inkColor || '#15150E', 0.62) || '#6B6F63',
  }
  if (br?.primary) {
    style['--q-primary'] = br.primary
    style['--cert-seal-ink'] = readableOn(br.primary)
  }
  if (br?.secondary) style['--cert-secondary'] = br.secondary
  if (t.headingFont) style['--wp-display'] = t.headingFont
  if (t.bodyFont) style.fontFamily = t.bodyFont
  return style
}
