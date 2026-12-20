// How a company's pages look beyond its colours: the buttons, the setup stepper and the main menu. Saved as JSON on the
// company (App Style in its settings). The choices become data-… attributes and colour variables on the page, which
// css/company-style.css turns into the look. Anything not chosen, or not known here, is the standard look.
import { contrast, ensureContrast, readableOn } from './branding.js'

const WHITE = '#FFFFFF'
const STANDARD = { primaryColor: '#0B7A46', secondaryColor: '#0E2A24' }

// The first option of each list is the standard look. Colours: '' is the company's primary, 'secondary', or a hex.
export const styleOptions = {
  buttons: {
    shape: [{ value: 'standard', label: 'Soft Corners' }, { value: 'square', label: 'Square' }, { value: 'pill', label: 'Pill' }],
    fill: [{ value: 'solid', label: 'Solid' }, { value: 'outline', label: 'Outline' }, { value: 'tint', label: 'Tinted' }],
    text: [{ value: 'normal', label: 'Normal' }, { value: 'capitals', label: 'CAPITALS' }],
  },
  stepper: {
    layout: [{ value: 'highlight', label: 'Highlight' }, { value: 'boxes', label: 'Boxes' }, { value: 'underline', label: 'Underline' }, { value: 'stacked', label: 'Stacked' }],
    marker: [{ value: 'circle', label: 'Circle' }, { value: 'rounded', label: 'Rounded' }, { value: 'square', label: 'Square' }],
    line: [{ value: 'thick', label: 'Thick' }, { value: 'thin', label: 'Thin' }, { value: 'dotted', label: 'Dotted' }, { value: 'none', label: 'None' }],
  },
  menu: {
    active: [{ value: 'underline', label: 'Underline' }, { value: 'pill', label: 'Pill' }, { value: 'block', label: 'Block' }, { value: 'text', label: 'Text Only' }],
    text: [{ value: 'normal', label: 'Normal' }, { value: 'capitals', label: 'CAPITALS' }],
  },
}
// Things that are simply shown or not; all shown as standard.
const SWITCHES = { stepper: ['numbers', 'hints'], menu: ['icons'] }

const isHex = (v) => typeof v === 'string' && /^#[0-9a-f]{6}$/i.test(v)

/** A complete style from a saved one: every choice present, anything unknown put back to standard. */
export function appStyle(saved) {
  const out = {}
  for (const [part, choices] of Object.entries(styleOptions)) {
    const from = saved?.[part] || {}
    out[part] = Object.fromEntries(Object.entries(choices).map(([k, list]) => [k, list.some((o) => o.value === from[k]) ? from[k] : list[0].value]))
    for (const k of SWITCHES[part] || []) out[part][k] = from[k] !== false
    out[part].color = from.color === 'secondary' || isHex(from.color) ? from.color : ''
  }
  return out
}

/** The colour a choice stands for, for this company. */
export const styleColour = (company, choice) => {
  if (isHex(choice)) return choice
  const primary = company?.primaryColor || company?.secondaryColor || STANDARD.primaryColor
  return (choice === 'secondary' ? company?.secondaryColor || (company?.primaryColor ? primary : STANDARD.secondaryColor) : primary).slice(0, 7)
}

/** What the page needs for a company's style: { attributes, variables }. header: the header bar's colour. */
export function stylePage(company, header) {
  const { buttons, stepper, menu } = appStyle(company?.appStyle)
  const attributes = {
    btnShape: buttons.shape, btnFill: buttons.fill, btnText: buttons.text,
    stepLayout: stepper.layout, stepMarker: stepper.marker, stepLine: stepper.line, stepNumbers: stepper.numbers ? '' : 'off', stepHints: stepper.hints ? '' : 'off',
    // The plain underline in the brand colour is the standard look, so it needs nothing.
    menuActive: menu.active === 'underline' && !menu.color ? '' : menu.active, menuText: menu.text, menuIcons: menu.icons ? '' : 'off',
  }
  const variables = {}
  // A colour picked for the purpose is used exactly, with black or white lettering on it, whichever reads; as lettering
  // or a line on the white page it is deepened until it reads.
  const set = (name, choice) => {
    const c = styleColour(company, choice)
    Object.assign(variables, { [`--${name}-fill`]: c, [`--${name}-ink`]: readableOn(c), [`--${name}-line`]: ensureContrast(c, WHITE, 4.5) })
  }
  if (buttons.color) { set('wp-btn', buttons.color); attributes.btnColor = 'own' }
  if (stepper.color) set('wp-stp', stepper.color)
  // The menu sits on the header bar, so its highlight has to stand out from that.
  const highlight = ensureContrast(styleColour(company, menu.color), header || STANDARD.secondaryColor, contrast(header || STANDARD.secondaryColor, WHITE) > 3 ? 3 : 1.5)
  Object.assign(variables, { '--wp-menu-fill': highlight, '--wp-menu-ink': readableOn(highlight) })
  return { attributes, variables }
}
export const STYLE_ATTRIBUTES = ['btnShape', 'btnFill', 'btnText', 'btnColor', 'stepLayout', 'stepMarker', 'stepLine', 'stepNumbers', 'stepHints', 'menuActive', 'menuText', 'menuIcons']
