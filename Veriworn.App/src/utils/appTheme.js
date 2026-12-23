// The app in a company's own colours and style while one of its pages is open. Site pages (the dashboard, profile, administration)
// keep Veriworn's, as does a company that hasn't picked any. Colours with a meaning never change: green for a match, red
// for a mismatch, amber for warnings, gold for grades.
import { ensureContrast, isColour } from './branding.js'
import { stylePage, STYLE_ATTRIBUTES } from './appStyle.js'

const WHITE = '#FFFFFF'
const rgb = (hex) => [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16)).join(', ')

/** The app's colour variables (see the top of app.sass) for a company, or null to keep Veriworn's. */
export function appColours(company) {
  const own = [company?.primaryColor, company?.secondaryColor].filter(isColour)
  if (!own.length) return null
  // Buttons carry white text and links sit on white, so both need a colour that reads against white.
  const accent = ensureContrast(own[0], WHITE, 4.5)
  // The header is the second colour, or a deep shade of the only one.
  const header = isColour(company.secondaryColor) ? ensureContrast(company.secondaryColor, WHITE, 6) : ensureContrast(own[0], WHITE, 11)
  const line = ensureContrast(own[0], header, 3)
  const tint = rgb(accent)
  return {
    '--q-primary': accent, '--q-accent': accent, '--q-secondary': header, '--q-dark': header,
    '--wp-lime': accent, '--wp-lime-rgb': tint, '--wp-tint': `rgba(${tint}, 0.10)`, '--wp-lime-soft': `rgba(${tint}, 0.18)`,
    '--wp-fill': accent, '--wp-teal': accent, '--wp-teal-deep': accent, '--wp-teal-tint': `rgba(${tint}, 0.16)`, '--wp-teal-soft': `rgba(${tint}, 0.22)`,
    '--wp-header': header, '--wp-header-accent': line,
  }
}

/** A company's own header colours, for the tile its logo sits on wherever companies are listed. */
export const companyBand = (c) => {
  const colours = appColours(c)
  return { '--co-band': colours?.['--wp-header'] || 'var(--wp-header)', '--co-line': colours?.['--wp-header-accent'] || 'var(--wp-header-accent)' }
}
/** Shown on the tile until the company has a logo: "Iconic Football Shirts" is "IF". */
export const companyInitials = (name) => name.split(/\s+/).filter(Boolean).slice(0, 2).map((w) => w[0]).join('').toUpperCase()

/**
 * Puts the company's colours, and its buttons, stepper and menu, on the page; null goes back to Veriworn's. Colours are for
 * the screen only (printing keeps its black on white).
 */
export function applyAppColours(company) {
  const id = 'wp-company-colours'
  const colours = appColours(company)
  const style = company ? stylePage(company, colours?.['--wp-header']) : null
  const page = document.documentElement.dataset
  for (const k of STYLE_ATTRIBUTES) { if (style?.attributes[k]) page[k] = style.attributes[k]; else delete page[k] }
  const all = { ...colours, ...style?.variables }
  let el = document.getElementById(id)
  if (!Object.keys(all).length) { el?.remove(); return }
  if (!el) { el = document.createElement('style'); el.id = id; document.head.append(el) }
  el.textContent = `@media screen { :root:root { ${Object.entries(all).map(([k, v]) => `${k}: ${v};`).join(' ')} } }`
}
