import { PRODUCT } from './product.js'
import { shallowRef } from 'vue'
import { Notify } from 'quasar'

// Called when the API returns 401 mid-session (e.g. the cookie expired), set from main.js.
let onUnauthorized = null
export const setUnauthorizedHandler = (fn) => { onUnauthorized = fn }

import { notifyDataChanged } from './dataChanged.js'

async function request(method, url, body, isForm = false) {
  const opts = { method, headers: {} }
  if (body !== undefined) {
    if (isForm) opts.body = body
    else {
      opts.headers['Content-Type'] = 'application/json'
      opts.body = JSON.stringify(body)
    }
  }
  const res = await fetch(url, opts)
  if (res.status === 401 && onUnauthorized && !url.startsWith('/api/auth/')) {
    onUnauthorized()
    throw new Error('Not signed in')
  }
  if (!res.ok) {
    let msg = `${res.status} ${res.statusText}`
    try {
      const text = await res.text()
      try {
        const j = JSON.parse(text)
        msg = typeof j === 'string' ? j : j.detail || j.title || text
      } catch { if (text) msg = text }
    } catch { /* ignore */ }
    Notify.create({ type: 'negative', message: msg, timeout: 6000 })
    throw new Error(msg)
  }
  if (method !== 'GET') notifyDataChanged(url)
  if (res.status === 204) return null
  const type = res.headers.get('content-type') || ''
  return type.includes('json') ? res.json() : res.text()
}

export const api = {
  get: (u) => request('GET', u),
  post: (u, b) => request('POST', u, b),
  put: (u, b) => request('PUT', u, b),
  del: (u) => request('DELETE', u),
  upload: (u, form) => request('POST', u, form, true),
  putForm: (u, form) => request('PUT', u, form, true),
}

// Turns a paragraph into bullet points for PointList (used for reports written before they had bullet points).
// Short sentences become a point on their own; long ones show their opening words, with the full sentence behind a click.
export function toPoints(text) {
  if (!text) return []
  return text.split(/(?<=[.!?])\s+(?=[A-Z0-9“"(])/).map((s) => s.trim()).filter(Boolean).map((s) => {
    if (s.length <= 130) return { point: s, detail: '' }
    const cut = s.slice(0, 100)
    const at = Math.max(cut.lastIndexOf(', '), cut.lastIndexOf('; '), cut.lastIndexOf(': '))
    const lead = (at > 40 ? cut.slice(0, at) : cut.slice(0, cut.lastIndexOf(' '))).replace(/[,;:]$/, '')
    return { point: `${lead}…`, detail: s }
  })
}

// OK / Cancel buttons (with icons) for $q.dialog confirmations: $q.dialog({ title, ...dialogButtons('Delete', 'delete', 'negative') })
export const dialogButtons = (label = 'OK', icon = 'check', color = 'primary') => ({
  ok: { label, icon, color, unelevated: true },
  cancel: { label: 'Cancel', icon: 'close', flat: true, color: 'grey-8' },
})

// A short name for a set of picked photos, from their top-level folders: "Season 24-25, Cup" / "Season 24-25 + 3 more folders".
export const photoSetLabel = (photos) => {
  const tops = [...new Set(photos.map((p) => p.top).filter(Boolean))]
  return tops.length ? (tops.length <= 2 ? tops.join(', ') : `${tops[0]} + ${tops.length - 1} more folders`) : 'Uploaded photos'
}

// Uploads photos from MatchPhotoPicker ([{ file, path, view }]) as a new saved set, keeping "<folder>/<event>/<photo>" so
// each sub-folder becomes an event, then indexes it. Sent in batches (by count and size) so big folders don't hit
// request limits. onProgress(fraction, message). Returns the new library's { id, summary }.
export async function uploadPhotoSet(name, photos, onProgress = () => {}) {
  onProgress(0, 'Preparing…')
  let id = null
  try {
    ;({ id } = await api.post('/api/libraries/upload/start', { name }))
    const total = photos.reduce((n, p) => n + p.file.size, 0) || 1
    let sent = 0
    for (let i = 0; i < photos.length;) {
      const fd = new FormData()
      let bytes = 0, n = 0
      while (i < photos.length && n < 50 && (n === 0 || bytes + photos[i].file.size <= 40_000_000)) {
        fd.append('files', photos[i].file)
        fd.append('paths', photos[i].path)
        fd.append('views', photos[i].view || '')
        bytes += photos[i].file.size; n++; i++
      }
      onProgress(sent / total, `Uploading photos… ${i} of ${photos.length}`)
      await api.upload(`/api/libraries/${id}/files`, fd)
      sent += bytes
      onProgress(sent / total, `Uploading photos… ${i} of ${photos.length}`)
    }
    onProgress(1, 'Indexing photos and events…')
    const summary = await api.post(`/api/libraries/${id}/index`)
    // Check the views picked were really saved before a run is paid for: without them every photo is compared with the
    // whole shirt. (An API that hasn't been restarted since an update ignores them without an error.)
    if (photos.some((p) => p.view) && !(await api.get(`/api/libraries/${id}/images`)).some((i) => i.view)) {
      const message = 'The views you picked weren’t saved, so nothing was started. Restart the Veriworn API, then try again.'
      Notify.create({ type: 'negative', message, timeout: 10000 })
      throw new Error(message)
    }
    return { id, summary }
  } catch (e) {
    // Don't leave a half-uploaded set behind.
    if (id) api.del(`/api/libraries/${id}`).catch(() => {})
    throw e
  }
}

export const categories = ['NamePlacement', 'NumberPlacement', 'LetteringDefect', 'BadgeOrCrest', 'SponsorPrint', 'SleevePatch',
  'PatternAlignment', 'SeamOrStitching', 'Crease', 'MudOrStain', 'DamageOrRepair', 'FabricWear', 'CollarOrCuff', 'Other']
  .sort((a, b) => a.localeCompare(b))
export const permanences = ['Permanent', 'SemiPermanent', 'MatchSpecific'].sort((a, b) => a.localeCompare(b))
export const views = ['Front', 'Back', 'Left', 'Right', 'Collar', 'ClubBadge', 'ManufacturerLogo', 'Sponsor', 'LeftSleeve', 'RightSleeve']
export const angles = ['Front', 'Back', 'Left', 'Right', 'Sleeve', 'Collar'].sort((a, b) => a.localeCompare(b))
const VIEW_LABELS = { Left: 'Left Side', Right: 'Right Side', ClubBadge: 'Club Badge', ManufacturerLogo: 'Manufacturer Logo', LeftSleeve: 'Left Sleeve', RightSleeve: 'Right Sleeve', Detail: 'Close-Up' }
export const viewLabel = (v) => VIEW_LABELS[v] ?? v

// Kit types offered in the shirt form (the field still accepts free text for anything unusual).
export const kitTypes = ['Home', 'Away', 'Third', 'Goalkeeper'].sort((a, b) => a.localeCompare(b))

// Kit manufacturers (the field still accepts free text for anything not listed).
export const manufacturers = [
  'Nike', 'adidas', 'Puma', 'Umbro', 'Castore', 'New Balance', 'Hummel', 'Macron', 'Kappa', 'Joma',
  'Erreà', 'Le Coq Sportif', 'Mizuno', 'Under Armour', 'Kelme', 'Lotto', 'Diadora', 'Uhlsport', 'Jako',
  'Admiral', 'Canterbury', 'Craft', 'Capelli Sport', 'Meyba', 'Luanvi', 'Givova', 'Acerbis', 'Saller',
  'Patrick', 'Legea', "O'Neills", 'Hind', 'Robey',
].sort((a, b) => a.localeCompare(b))

// The last 30 seasons, newest first, as "2026/27". A season is taken to start in July.
export const seasons = (() => {
  const now = new Date()
  const startYear = now.getMonth() >= 6 ? now.getFullYear() : now.getFullYear() - 1
  return Array.from({ length: 30 }, (_, i) => {
    const y = startYear - i
    return `${y}/${String((y + 1) % 100).padStart(2, '0')}`
  })
})()

// What the analyser should concentrate on when fingerprinting a shirt (optional emphasis hints).
// Keys must stay in step with Wornprint.Core.MatchTargets on the backend.
export const matchTargets = [
  { value: 'patterns', label: 'Patterns on shirt' },
  { value: 'badgeSponsor', label: 'Alignment of badge & sponsor' },
  { value: 'namesetNumbers', label: 'Alignment of namesets & numbers' },
  { value: 'mud', label: 'Mud & stains' },
  { value: 'creases', label: 'Creases & folds' },
  { value: 'pressFlaws', label: 'Heat-press & lettering flaws' },
  { value: 'patches', label: 'Sleeve patches' },
  { value: 'stitching', label: 'Stitching & seams' },
  { value: 'damage', label: 'Damage & repairs' },
  { value: 'wear', label: 'Fabric wear & pilling' },
  { value: 'collar', label: 'Collar & cuffs' },
].sort((a, b) => a.label.localeCompare(b.label))

export const verdictColor = (v) => ({ Match: 'primary', ProbableMatch: 'positive', Inconclusive: 'grey-7', NotMatch: 'negative' }[v] || 'grey')
export const verdictLabel = (v) => ({ Match: 'Match', ProbableMatch: 'Photo-matched, 1–2 photos', Inconclusive: 'Inconclusive', NotMatch: 'Not a match' }[v] || v)
export const resultColor = (r) => ({ Consistent: 'positive', Inconsistent: 'negative', NotVisible: 'grey-6' }[r] || 'grey')
export const confidenceColor = (c) => ({ Confirmed: 'primary', Strong: 'positive', Moderate: 'teal-7', Weak: 'grey-7', Excluded: 'negative' }[c] || 'grey')
/** The game (as named in run.games) a report event or builder event item is about, or null. */
export const eventGame = (run, e) =>
  e.game ?? (run?.report?.events || []).find((x) => x.eventLabel === (e.original?.title ?? e.title ?? e.eventLabel))?.game ?? null

export function eventResult(run, e) {
  const name = eventGame(run, e)
  const g = name && (run?.games || []).find((x) => x.game === name)
  return g ? { label: `${verdictLabel(g.verdict)} · ${g.score} feature${g.score === 1 ? '' : 's'}`, color: verdictColor(g.verdict), verdict: g.verdict }
    : { label: e.confidence, color: confidenceColor(e.confidence), verdict: null }
}
export const splitWords = (s) => (s || '').replace(/([a-z])([A-Z])/g, '$1 $2')
export const fmtDate = (d) => d ? new Date(d).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' }) : ''

// Feature boxes are stored as 'x,y,w,h' in thousandths of the image size.
export const parseBox = (s) => {
  if (!s) return null
  const v = String(s).split(',').map(Number)
  return v.length === 4 && v.every(Number.isFinite) ? v : null
}

// Names the browser tab: "Shirts · Veriworn".
export const setTabTitle = (t) => { document.title = t ? `${t} · ${PRODUCT.name}` : `${PRODUCT.name} — ${PRODUCT.tagline}` }

/** Fetches an image as a data URL, so it can be stored inside a report and the PDFs never depend on the original later. */
export async function imageDataUrl(url) {
  const res = await fetch(url, { cache: 'no-cache' })
  if (!res.ok) throw new Error(`Couldn't load the image (${res.status})`)
  const blob = await res.blob()
  return new Promise((resolve, reject) => {
    const r = new FileReader()
    r.onload = () => resolve(r.result)
    r.onerror = () => reject(r.error)
    r.readAsDataURL(blob)
  })
}

// ---- What an analysis is likely to cost ----
// Rough per-step prices at current Claude rates. How many players are worth a detailed check isn't known before
// scanning, so the estimate is a range: 10% to 25% of the photos.
const COST = {
  scan: { standard: 0.035, economy: 0.001 },
  compare: [0.35, 0.5],
  prescreen: [0.03, 0.06],
  economyKeeps: [0.3, 0.4], // share of candidates the economy pre-check passes on to the detailed check
  fixed: 1.1, // studying the shirt (when it hasn't been yet) and writing the report
}
// The main AI model a run can use (studying the shirt, the detailed checks and the report). The prices above are for
// Opus; `price` scales them for the others (Claude's per-token rates relative to Opus).
export const AI_MODELS = [
  { value: 'claude-opus-5-5', label: 'Claude Opus 5.5', caption: 'Most accurate, highest cost', price: 1 },
  { value: 'claude-sonnet-5-5', label: 'Claude Sonnet 5.5', caption: 'Good balance, about half the cost', price: 0.5 },
  { value: 'claude-haiku-5-5', label: 'Claude Haiku 5.5', caption: 'Fastest and cheapest, least reliable on fine detail', price: 0.025 },
]
export const DEFAULT_AI_MODEL = 'claude-sonnet-5-5'

/** { low, high } in US dollars for analysing `photos` photos, or null when there's nothing to estimate. */
export function estimateRunCost(photos, economy, model = DEFAULT_AI_MODEL) {
  if (!photos) return null
  const m = AI_MODELS.find((x) => x.value === model)?.price ?? 1
  const cands = [photos * 0.1, photos * 0.25]
  // Economy scans and pre-screens use their own small models, whichever main model is chosen.
  const scan = photos * (economy ? COST.scan.economy : COST.scan.standard * m)
  const [low, high] = [0, 1].map((i) => {
    const compared = economy ? cands[i] * COST.economyKeeps[i] : cands[i]
    const pre = economy ? cands[i] * COST.prescreen[i] : 0
    return COST.fixed * m + scan + pre + compared * COST.compare[i] * m
  })
  return { low, high }
}
export const dollars = (n) => (n < 10 ? `$${n.toFixed(2)}` : `$${Math.round(n)}`)

const featureNumbers = shallowRef(new Map())
export function numberFeatures(ids) {
  featureNumbers.value = new Map([...new Set((ids || []).filter((id) => id != null))].sort((a, b) => a - b).map((id, i) => [id, i + 1]))
}
export const runFeatureIds = (run) => (run?.comparisons || []).flatMap((c) => (c.findings || []).map((f) => f.shirtFeatureId))
export const featureNo = (id) => `#${featureNumbers.value.get(id) ?? id}`

// ---- Grading spec: fixed comparison areas (section 3) ----
export const FEATURE_AREAS = [
  { value: 'CrestPlacement', label: 'Crest placement' },
  { value: 'FrontSponsorPlacement', label: 'Front sponsor placement' },
  { value: 'BackSponsorPlacement', label: 'Back sponsor placement' },
  { value: 'SleeveSponsorAndPatchPlacement', label: 'Sleeve sponsor and patch placement' },
  { value: 'NameAndNumberPrint', label: 'Name and number print' },
  { value: 'FabricPattern', label: 'Fabric pattern' },
  { value: 'RipsPullsAndHoles', label: 'Rips, pulls and holes' },
  { value: 'DamagedOrPeelingPrint', label: 'Damaged or peeling patches and prints' },
  { value: 'MudAndStains', label: 'Mud and stains' },
  { value: 'KitDesign', label: 'Kit design (standard)' },
  { value: 'NotCompared', label: 'Not compared' },
]
export const areaLabel = (a) => FEATURE_AREAS.find((x) => x.value === a)?.label || splitWords(a)
/** Standard (kit design) and uncompared details never count towards a photo match. */
export const isStandardArea = (a) => a === 'KitDesign' || a === 'NotCompared'
/** A finding that counts towards a photo match: a clear Match on a unique feature. */
export const isUniqueMatch = (f) => !f.rejected && f.answer === 'Match' && !isStandardArea(f.area)
export const answerLabel = (a) => ({ Match: 'Match', NoMatch: 'No match', CantSee: 'Can’t see' }[a] || a)
export const answerColor = (a) => ({ Match: 'positive', NoMatch: 'negative', CantSee: 'grey-7' }[a] || 'grey')
