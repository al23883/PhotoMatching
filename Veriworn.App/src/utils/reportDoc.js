import { apiUrl } from '../stores/companyAddress.js'
import { notifyDataChanged } from '../stores/dataChanged.js'
// Shared logic for the report builder's final documents: what goes on each photo, the checks a report and
// certificate must pass before they can be generated, and the shirt photo used on the certificate.
// The company's brand and templates (wording, colours, what's shown) come from branding.js.
import { api } from '../services/api.js'
import { toPoints, imageDataUrl, splitWords, featureNo, eventGame, isUniqueMatch } from './lib.js'
import { mergeCircles } from './circles.js'
import { auth } from '../stores/auth.js'
import { blankBranding, normalizeBranding, brandFromCompany, loadCompany, fill, reportDefaults, certificateDefaults, syncCompanyLogo } from './branding.js'

export { imageDataUrl }
export const on = (list) => (list || []).filter((i) => i.include)
/** The colour matching details are circled in, unless the report picks another. */
export const DEFAULT_CIRCLE_COLOR = '#0B7A46'
export const uid = () => Math.random().toString(36).slice(2, 10)
export const item = (title, text, extra = {}) => ({ id: uid(), include: true, title, text, original: { title, text }, ...extra })
const today = () => new Date().toISOString().slice(0, 10)
const pad = (id) => String(id).padStart(6, '0')

/** The report's reference, e.g. "TM-000123", using the company's prefix when the report has one. */
export const reportRef = (run, b = null) => `${b?.branding?.report?.refPrefix ?? reportDefaults().refPrefix}${pad(run.id)}`
export const certificateNumber = (run, br) => `${br?.certificate?.numberPrefix ?? certificateDefaults().numberPrefix}${pad(run.id)}`

/** Words a template can use: {company}, {reportRef}... */
export const templateContext = (run, b) => ({
  company: b?.branding?.name || '', shirt: b?.title || run?.shirt?.title || '', reportRef: reportRef(run, b),
  certificateNumber: b?.certificate?.number || '', website: b?.branding?.website || '', date: new Date().toLocaleDateString('en-GB', { dateStyle: 'long' }),
})

export function newCertificate(run, br = null) {
  return {
    issue: false,
    number: certificateNumber(run, br),
    issuedOn: today(),
    game: '', // shown as "Comments"
    statement: (br?.certificate || certificateDefaults()).statement,
  }
}

// The builder's starting point: everything from the AI report, with the strongest evidence ticked.
export function builderFromReport(run) {
  const rep = run.report || {}
  const s = run.shirt
  const summary = rep.summary?.length ? rep.summary : toPoints(rep.conclusion).map((p) => ({ point: p.point.replace(/…$/, ''), detail: p.detail }))
  return {
    version: 1,
    title: s.title,
    subtitle: [s.club, s.season, s.kitType, s.playerName, s.squadNumber && `#${s.squadNumber}`, s.nameOnBack].filter(Boolean).join(' · '),
    headline: rep.headline || '',
    includeCover: true,
    includeMethod: true,
    // The colour of the circles round matching details (each photo item can also keep circles it moved, in circleMoves).
    circleColor: DEFAULT_CIRCLE_COLOR,
    // The shirt itself: its details and reference photos (photoIds null = every photo).
    shirtSection: { include: true, photoIds: null },
    // Older reports split into many sentence-points: tick the first few, the rest are there to add back.
    summary: summary.map((p, i) => item(p.point, p.detail || '', { include: rep.summary?.length ? true : i < 6 })),
    events: (rep.events || []).filter((e) => e.confidence !== 'Excluded')
      .map((e) => item(e.eventLabel, e.reasoning, { confidence: e.confidence, game: e.game ?? null })),
    photos: (run.comparisons || []).map((c) => item(
      [c.image.event, `Image ${c.image.id}`].filter(Boolean).join(' · '), c.assessment,
      { id: `c${c.id}`, comparisonId: c.id, imageId: c.image.id, verdict: c.verdict, score: c.score,
        include: c.verdict === 'Match' || c.verdict === 'ProbableMatch', includeDetails: true })),
    caveats: (rep.caveats || []).map((t) => item('', t)),
    nextSteps: (rep.recommendedNextSteps || []).map((t) => item('', t)),
    provenance: [],
    certificate: newCertificate(run),
    branding: blankBranding(),
    signature: {
      include: true,
      statement: reportDefaults().signatureStatement,
      name: auth.user?.displayName || '', role: '', date: today(), image: '', savedId: null,
    },
  }
}

// ---- The user's profile: their saved signatures ----
export const loadProfile = () => api.get('/api/profile')

/** The company a report belongs to (its brand and templates). Null if it can't be loaded. */
export async function loadRunCompany(run) {
  if (!run?.companyId) return null
  try { return await loadCompany() } catch { return null }
}

/**
 * Copies the company's brand into a report. For a new report (`fresh`) the company's template also sets what the
 * report starts with: cover, "how this works", signature statement and certificate statement. Reloading an existing
 * report only refreshes the brand (and the certificate number's prefix), keeping the user's own wording.
 */
export async function applyCompanyBranding(b, run, company, { fresh = false } = {}) {
  b.branding = await brandFromCompany(company)
  b.certificate.number = certificateNumber(run, b.branding)
  if (fresh) {
    const t = b.branding.report
    b.includeCover = t.includeCover
    b.includeMethod = t.includeMethod
    b.signature.statement = fill(t.signatureStatement, templateContext(run, b))
    b.certificate.statement = b.branding.certificate.statement
  }
}

/** Signs a builder document with one of the user's saved signatures (fills the name and role from it too). */
export async function applySavedSignature(b, sig) {
  b.signature.image = await imageDataUrl(`/api/profile/signatures/${sig.id}/file`)
  b.signature.savedId = sig.id
  if (sig.signerName) b.signature.name = sig.signerName
  if (sig.signerRole) b.signature.role = sig.signerRole
}

/** A new report: brand it from the company, and sign it with the default signature if the profile says so. */
export async function applyNewReportDefaults(b, run, profile, company) {
  await applyCompanyBranding(b, run, company, { fresh: true })
  const def = profile?.signatures?.find((s) => s.isDefault)
  if (profile?.useDefaultSignature && def) {
    try { await applySavedSignature(b, def) } catch { /* they can still pick or draw one */ }
  }
}

// True for a brand that never came from a company (no company, name or colours): the results page used to save these.
const isUnbranded = (br) => !br.companyId && !br.stamp && !br.name && !br.organisation && !br.primary && !br.secondary

// Loads a report's builder document (or starts one from the report), bringing older saved ones up to date.
export async function loadBuilder(run, profile = null, company = null) {
  const saved = await api.get(`/api/runs/${run.id}/builder`)
  // Every page gets the company's brand, whether or not it passed the company in.
  company ||= await loadRunCompany(run)
  const b = saved && saved.version ? saved : builderFromReport(run)
  if (!b.certificate) b.certificate = newCertificate(run, b.branding)
  if (b.certificate.game === undefined) b.certificate.game = ''
  const old = 'from the game(s) listed below, at the confidence level shown.'
  if (b.certificate.statement?.includes(old)) b.certificate.statement = b.certificate.statement.replace(old, 'from the game named on this certificate.')
  if (!saved) await applyNewReportDefaults(b, run, profile, company)
  // Reports saved before branding existed pick up the company's brand once; older brands are brought up to date.
  else if (!b.branding) await applyCompanyBranding(b, run, company)
  else if (company && isUnbranded(b.branding)) {
    const { logo, customLogo } = b.branding
    await applyCompanyBranding(b, run, company)
    if (customLogo) Object.assign(b.branding, { logo: logo || '', customLogo })
  } else b.branding = normalizeBranding(b.branding)
  // The logo always follows the company's Logo & Colours, unless one was picked for this report only.
  await syncCompanyLogo(b.branding, company)
  if (b.signature && b.signature.savedId === undefined) b.signature.savedId = null
  // Reports saved before the shirt section existed get it too.
  if (!b.shirtSection) b.shirtSection = { include: true, photoIds: null }
  if (!Array.isArray(b.excludedGames)) b.excludedGames = []
  if (!/^#[0-9a-f]{6}$/i.test(b.circleColor || '')) b.circleColor = DEFAULT_CIRCLE_COLOR
  refreshScores(b, run)
  return { b, isNew: !saved }
}

// Each photo's verdict and score as they are now. They were copied in when the builder was first made, so without
// this a detail removed on the evidence page (which rescores the photo) never showed in the builder or the report.
export function refreshScores(b, run) {
  const byId = Object.fromEntries((run?.comparisons || []).map((c) => [c.id, c]))
  for (const p of b.photos || []) {
    const c = byId[p.comparisonId]
    if (c) { p.verdict = c.verdict; p.score = c.score }
  }
}

// After the report is rewritten, the builder's AI-written text (headline, short answer, where worn, worth knowing,
// next steps) is replaced with the new wording, so e.g. a game excluded before the rewrite no longer appears.
// Anything the user wrote or edited themselves is kept, after the new items. `oldHeadline` is the headline before
// the rewrite: the builder's headline is only replaced if the user hadn't changed it.
const edited = (it) => !!it.original && ((it.title ?? '') !== (it.original.title ?? '') || (it.text ?? '') !== (it.original.text ?? ''))
export function refreshFromReport(b, run, oldHeadline) {
  const fresh = builderFromReport(run)
  if (!b.headline || b.headline === oldHeadline) b.headline = fresh.headline
  for (const section of ['summary', 'events', 'caveats', 'nextSteps']) {
    b[section] = [...fresh[section], ...(b[section] || []).filter(edited)]
  }
}

// ---- Games left out of the report entirely ----
// The examiner can exclude a whole game on the evidence page. It then drops out of the summary at the top of the
// evidence page, the report builder and the final report: its "where worn" entry and all its photos.
export const isGameExcluded = (b, game) => !!game && (b?.excludedGames || []).includes(game)
const photoGame = (run, p) => (run?.comparisons || []).find((c) => c.id === p.comparisonId)?.image.event ?? null
export const photoExcluded = (b, run, p) => isGameExcluded(b, photoGame(run, p))
export const eventExcluded = (b, run, e) => isGameExcluded(b, eventGame(run, e))

/** Excludes a game from the report, or brings it back (its strong photos and its entry ticked again). */
export function setGameExcluded(b, run, game, excluded) {
  const rest = (b.excludedGames || []).filter((g) => g !== game)
  b.excludedGames = excluded ? [...rest, game] : rest
  for (const p of b.photos || []) {
    if (photoGame(run, p) === game) p.include = !excluded && (p.verdict === 'Match' || p.verdict === 'ProbableMatch')
  }
  for (const e of b.events || []) {
    if (eventGame(run, e) === game) e.include = !excluded
  }
}

export async function saveBuilder(runId, b) {
  const res = await fetch(apiUrl(`/api/runs/${runId}/builder`), { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(b) })
  if (!res.ok) throw new Error(res.statusText)
  // Leaving a game out of the report changes the grade.
  notifyDataChanged(`/api/runs/${runId}/builder`)
}


export function reportHelpers(run) {
  const comparisonsById = Object.fromEntries((run?.comparisons || []).map((c) => [c.id, c]))

  // Findings on a photo that agree with the shirt and are distinctive enough to be worth listing.
  const matchingDetails = (cid) => (comparisonsById[cid]?.findings || [])
    .filter((f) => !f.rejected && isUniqueMatch(f) && f.observation)
  // The circles: those same details, where they were located on the match photo.
  const circlesFor = (cid) => (comparisonsById[cid]?.findings || [])
    .filter((f) => f.matchBox && !f.rejected && isUniqueMatch(f))
  // The circles kept for a photo (feature ids). Photos saved before this existed keep all of them.
  const chosen = (it) => it.circles ?? circlesFor(it.comparisonId).map((f) => f.shirtFeatureId)
  const circleBox = (f, kept) => ({
    key: f.shirtFeatureId, label: featureNo(f.shirtFeatureId), box: f.matchBox, shape: 'circle', tone: kept ? 'match' : 'neutral',
    tooltip: `${splitWords(f.category)}: ${f.observation}`,
  })
  const pickerBoxes = (it) => circlesFor(it.comparisonId).map((f) => circleBox(f, chosen(it).includes(f.shirtFeatureId)))
  // In the report itself, details on the same spot share one ring (the picker keeps them apart so each can be toggled).
  const finalBoxes = (it) => mergeCircles(circlesFor(it.comparisonId).filter((f) => chosen(it).includes(f.shirtFeatureId)).map((f) => circleBox(f, true)))
  // Matching details listed under a photo: a circled detail is listed only if its circle was kept.
  function detailsFor(it) {
    const circled = new Set(circlesFor(it.comparisonId).map((f) => f.shirtFeatureId))
    return matchingDetails(it.comparisonId).filter((f) => !circled.has(f.shirtFeatureId) || chosen(it).includes(f.shirtFeatureId))
  }
  return { matchingDetails, circlesFor, chosen, pickerBoxes, finalBoxes, detailsFor }
}

// ---- Evidence grouped by game, with each game's combined verdict ----
// The combined verdict and score come from the server (GameScorer): the game's photos are pooled detail by detail and
// scored with the same rules as a single photo, so details seen in different photos add up, a detail seen twice counts
// once (but more surely), and photos that don't match (a different shirt, e.g. after half-time, or a different
// player) or that the examiner rejected are set aside instead of dragging the genuine evidence down.
export const UNKNOWN_GAME = 'Game not known'
const VERDICT = {
  Match: { label: 'Match', color: 'primary' },
  ProbableMatch: { label: 'Probable Match', color: 'positive' },
  Inconclusive: { label: 'Inconclusive', color: 'grey-7' },
  NotMatch: { label: 'Not A Match', color: 'negative' },
}

/** Groups items by game (best first), each with its combined result from run.games. */
export function groupByGame(items, game, run) {
  const results = Object.fromEntries((run?.games || []).map((g) => [g.game, g]))
  const groups = new Map()
  for (const it of items) {
    const g = game(it) || UNKNOWN_GAME
    if (!groups.has(g)) groups.set(g, [])
    groups.get(g).push(it)
  }
  const rank = { Match: 0, ProbableMatch: 1, Inconclusive: 2, NotMatch: 3 }
  return [...groups].map(([name, list]) => {
    const r = results[name]
    const v = VERDICT[r?.verdict] || VERDICT.Inconclusive
    return {
      game: name, items: list, overall: r ? r.score : null, verdict: r?.verdict, label: v.label, color: v.color,
      photoCount: (r?.photosCombined ?? 0) + (r?.photosSetAside ?? 0), combined: r?.photosCombined ?? 0, setAside: r?.photosSetAside ?? 0,
      agreements: r?.distinctiveAgreements ?? 0, explanation: r?.explanation || '',
      matchCount: list.length,
    }
  }).sort((a, b) => (rank[a.verdict] ?? 2) - (rank[b.verdict] ?? 2) || (b.overall ?? -1) - (a.overall ?? -1) || a.game.localeCompare(b.game))
}

// The shirt section of the report: the shirt's details, blank ones left out.
export function shirtFacts(run) {
  const s = run?.shirt || {}
  return [
    [s.isCountry ? 'Country' : 'Club', s.club], ['Season', s.season], ['Kit', s.kitType], ['Manufacturer', s.manufacturer],
    ['Player', s.playerName], ['Number', s.squadNumber], ['Name On Back', s.nameOnBack],
  ].filter(([, v]) => String(v ?? '').trim()).map(([label, value]) => ({ label, value }))
}

// The reference photos shown in the report's shirt section, in the shirt's own order (photoIds null = all of them).
export function shirtPhotos(run, b) {
  const refs = run?.referenceImages || []
  const ids = b?.shirtSection?.photoIds
  return Array.isArray(ids) ? refs.filter((r) => ids.includes(r.id)) : refs
}

// The shirt's thumbnail photo (the one starred on the shirt page), otherwise its front photo, otherwise its first.
export function certificateImageId(run) {
  const refs = run?.referenceImages || []
  return (refs.find((i) => i.isDefault) || refs.find((i) => i.view === 'Front') || refs[0])?.id ?? null
}

const blank = (s) => !String(s ?? '').trim()

/**
 * Everything that must be right before the documents can be generated.
 * Each issue: { field, doc: 'report' | 'certificate', section (element id to scroll to), message }.
 * `field` matches the field on the page that shows the error.
 */
export function validateBuilder(b, run) {
  const issues = []
  const add = (doc, field, section, message) => issues.push({ doc, field, section, message })
  if (!b) return issues

  // ---- The report ----
  // Its content (grade, summary box, wording, evidence photos, provenance) comes from the fixed grading template,
  // so only the signature is checked here.
  const sig = b.signature || {}
  if (sig.include) {
    if (blank(sig.name)) add('report', 'sigName', 'sec-signature', 'Type the name of the person signing.')
    if (blank(sig.date)) add('report', 'sigDate', 'sec-signature', 'Pick the date of signing.')
    if (blank(sig.image)) add('report', 'sigImage', 'sec-signature', 'Sign in the signature box.')
  }

  // ---- The certificate (only when it's being issued) ----
  const cert = b.certificate || {}
  if (cert.issue) {
    if (blank(cert.game)) add('certificate', 'certComments', 'sec-cert', 'Add the comments for the certificate.')
    if (blank(cert.issuedOn)) add('certificate', 'certDate', 'sec-cert', 'Pick the date the certificate is issued.')
    if (blank(cert.statement)) add('certificate', 'certStatement', 'sec-cert', 'Write the certificate statement.')
    if (!sig.include) add('certificate', 'certSigned', 'sec-signature', 'A certificate must be signed: turn on “Sign This Report”.')
    if (!certificateImageId(run)) add('certificate', 'certPhoto', 'sec-cert', 'The shirt has no reference photo to show on the certificate.')
  }
  return issues
}
