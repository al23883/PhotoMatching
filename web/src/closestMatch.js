// Closest match: ranks the games a shirt was checked against by how many of its attributes the AI found matching,
// and builds the checklist behind it. This is a working ranking while the photo matching is developed, not the
// grading rules: it never says "photo-matched", it only puts the games in order, closest first.
import { UNKNOWN_GAME } from './reportDoc.js'

// The attributes checked, in checklist order (the grading spec's comparison areas). Kit design and details outside
// the list are the same on every shirt of the kit, so they say nothing about which shirt this is.
export const CHECKLIST = [
  { area: 'CrestPlacement', label: 'Crest placement' },
  { area: 'FrontSponsorPlacement', label: 'Front sponsor' },
  { area: 'BackSponsorPlacement', label: 'Back sponsor' },
  { area: 'SleeveSponsorAndPatchPlacement', label: 'Sleeve patches' },
  { area: 'NameAndNumberPrint', label: 'Name & number' },
  { area: 'FabricPattern', label: 'Fabric pattern' },
  { area: 'RipsPullsAndHoles', label: 'Rips & pulls' },
  { area: 'DamagedOrPeelingPrint', label: 'Peeling prints' },
  { area: 'MudAndStains', label: 'Mud & stains' },
]

const AI_CONF = { VeryLow: 1, Low: 2, Medium: 3, High: 4, VeryHigh: 5 }

// EvidenceScorer words the photos it sets aside with a fixed "Not used:" line, for one of two reasons.
// The sleeve length differs from the one recorded for the shirt. Only a warning here, never a reason to drop the photo:
// the recorded length can be wrong, and then every photo of the right shirt would be dropped with it.
export const sleeveDiffers = (c) => (c.scoringExplanation || '').includes('Not used: the sleeve length differs')
// Or the player and kit couldn't be confirmed: a photo of someone else, so it says nothing about this shirt.
export const anotherPlayer = (c) => (c.scoringExplanation || '').includes('Not used:') && !sleeveDiffers(c)
// Started as "Not a match" because no unique feature matched (InvestigationRunner.NoUniqueMatchNote): nobody decided it.
const autoRejected = (c) => c.review === 'Rejected' && (c.reviewNote || '').startsWith('Not a match automatically')

/**
 * One photo's grading evidence, counted the way the grading spec counts it (section 4), from the AI's clear
 * readings. Evidence only: nothing here confirms the photo. A photo meets the photo rule when the caption gives the
 * game and date, at least 2 different unique features match (at least one not mud), no permanent unique feature
 * clearly doesn't match, and the sleeve length isn't different from the shirt's.
 */
export function photoEvidence(c) {
  const unique = (f) => !f.rejected && CHECKLIST.some((x) => x.area === f.area)
  const matched = new Map()
  const contradicted = new Map()
  for (const f of c.findings || []) {
    if (!unique(f)) continue
    if (f.answer === 'Match') matched.set(f.shirtFeatureId, f)
    else if (f.answer === 'NoMatch' && f.area !== 'MudAndStains') contradicted.set(f.shirtFeatureId, f)
  }
  const nonMud = [...matched.values()].filter((f) => f.area !== 'MudAndStains').length
  const captionConfirmed = !!(c.image?.eventName && c.image?.eventDate)
  return {
    uniqueMatched: matched.size,
    nonMud,
    mud: matched.size - nonMud,
    contradictions: contradicted.size,
    captionConfirmed,
    // Plain wording for the photo's caption check: what the library photo's details give, or what they're missing.
    captionText: captionConfirmed ? 'Game & date known'
      : !c.image?.eventName && !c.image?.eventDate ? 'Photo has no game or date'
      : !c.image?.eventName ? 'Photo has no game name' : 'Photo has no match date',
    captionHelp: captionConfirmed
      ? 'This library photo\'s details name the game and its date, so it can count toward a photo match.'
      : 'A match photo only counts toward a photo match when its library details (the caption or file information) give both the game and the date it was taken. Add the missing details to this photo in Libraries.',
    meetsPhotoRule: captionConfirmed && matched.size >= 2 && nonMud >= 1 && contradicted.size === 0 && !sleeveDiffers(c),
  }
}

/**
 * Why a photo doesn't fit the shirt, as plain sentences ([] when nothing contradicts). Mirrors the grading rules: a
 * permanent unique detail clearly not matching, or (on an unwashed shirt) a mud or stain mark in the photo that isn't
 * on the shirt, or a sleeve length other than the one recorded. A photo of someone else (set aside) never contradicts, and a photo the examiner confirmed or rejected
 * has been decided, so it doesn't either.
 */
export function photoInconsistencies(c, washed) {
  if (anotherPlayer(c) || c.review === 'Confirmed' || c.review === 'Rejected') return []
  const out = []
  if (sleeveDiffers(c)) out.push("The sleeve length differs from the one recorded for your shirt (check the shirt's details are right)")
  for (const f of c.findings || []) {
    if (f.rejected || f.area === 'MudAndStains' || !CHECKLIST.some((x) => x.area === f.area)) continue
    if (f.answer === 'NoMatch') out.push(`${CHECKLIST.find((x) => x.area === f.area).label} doesn't match${f.featureDescription ? `: ${f.featureDescription}` : ''}`)
  }
  if (washed === false)
    for (const o of c.additionalObservations || [])
      if (o.category === 'MudOrStain') out.push(`A mark in the photo that isn't on the shirt (${[o.region, o.description].filter(Boolean).join(': ')})`)
  return out
}

/**
 * The games, closest match first. For each game, every attribute on the checklist reads:
 *   match     - matched in at least one photo and contradicted in none,
 *   mixed     - matched in some photos, contradicted in others,
 *   nomatch   - contradicted, never matched,
 *   unseen    - never clearly seen (only "can't see" answers),
 *   none      - the shirt has no recorded detail in this area.
 * Only clear answers count (the AI's Medium or High certainty, or the examiner's own answer).
 * No game is ever dropped: every game with a checked photo is ranked, so there is always a closest one. Photos the
 * examiner rejected, or of another player, are left out of their game; a game with nothing else left is ranked on
 * those photos, after all the others (setAside). Ranking: attributes matching, then different details matching, then fewest attributes
 * contradicted, then photos with a match, then the AI's own confidence.
 */
export function rankGames(comparisons) {
  const groups = new Map()
  for (const c of comparisons || []) {
    const g = c.image?.event || UNKNOWN_GAME
    if (!groups.has(g)) groups.set(g, [])
    groups.get(g).push(c)
  }

  // Which areas the shirt has details in at all (so "none" can be told apart from "couldn't see").
  const shirtAreas = new Set()
  for (const c of comparisons || []) for (const f of c.findings || []) if (f.area) shirtAreas.add(f.area)

  const games = [...groups].map(([game, all]) => {
    const counted = all.filter((c) => !anotherPlayer(c) && (c.review !== 'Rejected' || autoRejected(c)))
    const setAside = !counted.length
    const photos = setAside ? all : counted
    const areas = Object.fromEntries(CHECKLIST.map((x) => [x.area, { matchIn: 0, noMatchIn: 0, seen: false }]))
    const details = new Map() // feature id -> { description, area, photos, observation }
    let photosWithMatch = 0, confirmedPhotos = 0
    for (const c of photos) {
      const matchedHere = new Set(), noMatchHere = new Set()
      for (const f of c.findings || []) {
        const a = areas[f.area]
        if (!a || f.rejected) continue
        if (f.answer === 'Match') {
          matchedHere.add(f.area)
          const d = details.get(f.shirtFeatureId) || { id: f.shirtFeatureId, area: f.area, description: f.featureDescription, observation: f.observation, photos: 0, best: f.certainty }
          d.photos++
          if (f.certainty === 'High') { d.best = 'High'; d.observation = f.observation }
          details.set(f.shirtFeatureId, d)
        } else if (f.answer === 'NoMatch') noMatchHere.add(f.area)
      }
      for (const a of matchedHere) areas[a].matchIn++
      for (const a of noMatchHere) areas[a].noMatchIn++
      if (matchedHere.size) photosWithMatch++
      if (matchedHere.size && c.review === 'Confirmed') confirmedPhotos++
    }

    const checklist = CHECKLIST.map((x) => {
      const a = areas[x.area]
      const status = a.matchIn && a.noMatchIn ? 'mixed' : a.matchIn ? 'match' : a.noMatchIn ? 'nomatch'
        : shirtAreas.has(x.area) ? 'unseen' : 'none'
      return { ...x, status, matchIn: a.matchIn, noMatchIn: a.noMatchIn }
    })
    const confs = photos.map((c) => AI_CONF[c.modelConfidence]).filter(Boolean)
    const first = photos[0]?.image
    return {
      game,
      date: first?.eventDate || null,
      photos,
      setAside,
      sleeveDiffers: photos.filter(sleeveDiffers).length,
      photosChecked: photos.length,
      photosWithMatch,
      confirmedPhotos,
      checklist,
      attributesMatched: checklist.filter((x) => x.status === 'match').length,
      attributesMixed: checklist.filter((x) => x.status === 'mixed').length,
      attributesContradicted: checklist.filter((x) => x.status === 'nomatch').length,
      attributesChecked: checklist.filter((x) => x.status !== 'none').length,
      details: [...details.values()].sort((a, b) => b.photos - a.photos || CHECKLIST.findIndex((x) => x.area === a.area) - CHECKLIST.findIndex((x) => x.area === b.area)),
      aiConfidence: confs.length ? confs.reduce((s, v) => s + v, 0) / confs.length : 0,
    }
  })

  // Closest first, as the grade weighs a game: the most photos you confirmed as a match, then the most photos with
  // matching features, then the most different features matching (and the fewest contradicted).
  return games.sort((a, b) =>
    a.setAside - b.setAside
    || b.confirmedPhotos - a.confirmedPhotos
    || b.photosWithMatch - a.photosWithMatch
    || b.details.length - a.details.length
    || b.attributesMatched - a.attributesMatched
    || a.attributesContradicted - b.attributesContradicted
    || b.photosWithMatch - a.photosWithMatch
    || b.aiConfidence - a.aiConfidence
    || a.game.localeCompare(b.game))
}
