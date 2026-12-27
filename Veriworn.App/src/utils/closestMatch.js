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

// EvidenceScorer words the photos it sets aside with a fixed "Not used:" line, for one of three reasons.
// The sleeve length differs from the one recorded for the shirt. Only a warning here, never a reason to drop the photo:
// the recorded length can be wrong, and then every photo of the right shirt would be dropped with it.
export const sleeveDiffers = (c) => (c.scoringExplanation || '').includes('Not used: the sleeve length differs')
// Only one of the two shirts has a Remembrance poppy on its front: a different shirt, so the photo is left out of its
// game, unless you confirmed it. It is still listed, with the reason, so a wrong reading can be put right.
export const poppyDiffers = (c) => c.review !== 'Confirmed' && (c.scoringExplanation || '').includes('Not used: only one of the shirts has a Remembrance poppy')
// Or the player and kit couldn't be confirmed: a photo of someone else, so it says nothing about this shirt.
export const anotherPlayer = (c) => (c.scoringExplanation || '').includes('Not used:') && !sleeveDiffers(c)
  && !(c.scoringExplanation || '').includes('Not used: only one of the shirts has a Remembrance poppy')
// Started as "Not a match" because no unique feature matched (InvestigationRunner.NoUniqueMatchNote): nobody decided it.
const autoRejected = (c) => c.review === 'Rejected' && (c.reviewNote || '').startsWith('Not a match automatically')

/**
 * How many unique features these findings make (FeatureAreas.CountUnique on the server): each mark, flaw, damage or
 * pattern detail counts as one; the alignment details (where a badge or print sits) together count as one at most, and
 * only when at least two of them agree.
 */
export function countUnique(findings) {
  const alignment = findings.filter((f) => f.alignment).length
  return findings.length - alignment + (alignment >= 2 ? 1 : 0)
}
/** The details that rule a photo out: one alignment detail the AI reads as different isn't enough on its own. */
function rulingOut(noMatch) {
  const alignment = noMatch.filter((f) => f.alignment).length
  return noMatch.filter((f) => !f.alignment || alignment >= 2 || f.examinerAnswer === 'NoMatch')
}

/**
 * One photo's grading evidence, counted the way the grading spec counts it (section 4), from the AI's clear
 * readings. Evidence only: nothing here confirms the photo. A photo meets the photo rule when at least 2
 * different unique features match (at least one not mud; alignment counts for less, see countUnique), nothing rules it out, and the sleeve length isn't different from the shirt's.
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
  const all = [...matched.values()]
  const count = countUnique(all)
  const nonMud = countUnique(all.filter((f) => f.area !== 'MudAndStains'))
  return {
    uniqueMatched: count,
    alignment: all.filter((f) => f.alignment).length,
    nonMud,
    mud: all.filter((f) => f.area === 'MudAndStains').length,
    contradictions: contradicted.size,
    // Clearly not this shirt (GameScorer's contradiction), unless you confirmed the photo.
    ruledOut: c.review !== 'Confirmed' && rulingOut([...contradicted.values()]).length > 0,
    meetsPhotoRule: count >= 2 && nonMud >= 1 && !rulingOut([...contradicted.values()]).length && !sleeveDiffers(c) && !poppyDiffers(c),
  }
}

/**
 * The photos of one game that look like another shirt (GameScorer on the server): a player can wear more than one shirt
 * in a game, so once one photo of it matches, the ones that clearly don't fit are left out instead of counting against
 * the shirt. confirmedOnly: only a photo you confirmed excuses them, as on the grade. Returns a Set of comparison ids.
 */
export function otherShirtPhotos(photos, confirmedOnly = false) {
  const matches = (c) => c.review === 'Confirmed' || (!confirmedOnly && c.review !== 'Rejected' && photoEvidence(c).meetsPhotoRule)
  return new Set(photos.some(matches) ? photos.filter((c) => photoEvidence(c).ruledOut).map((c) => c.id) : [])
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
  if (poppyDiffers(c)) out.push('Only one of the shirts has a Remembrance poppy on the front, so this photo is discounted')
  const noMatch = (c.findings || []).filter((f) => !f.rejected && f.answer === 'NoMatch' && f.area !== 'MudAndStains' && CHECKLIST.some((x) => x.area === f.area))
  for (const f of rulingOut(noMatch))
    out.push(`${CHECKLIST.find((x) => x.area === f.area).label} doesn't match${f.featureDescription ? `: ${f.featureDescription}` : ''}`)
  // Real marks on the shirt itself, picked out by the server (MissingMarks).
  if (washed === false)
    for (const o of c.missingMarks || [])
      out.push(`A mark in the photo that isn't on the shirt (${[o.region, o.description].filter(Boolean).join(': ')})`)
  return out
}

/**
 * The games, closest match first. For each game, every attribute on the checklist reads:
 *   match     - matched in at least one photo and contradicted in none,
 *   mixed     - matched in some photos, contradicted in others,
 *   nomatch   - contradicted, never matched,
 *   partial   - you said it partly matches, and nothing settles it either way,
 *   unseen    - never clearly seen (only "can't see" answers),
 *   none      - the shirt has no recorded detail in this area.
 * Only clear answers count (the AI's Medium or High certainty, or the examiner's own answer).
 * No game is ever dropped: every game with a checked photo is ranked, so there is always a closest one. Photos the
 * examiner rejected, of another player, or of another shirt (otherShirtPhotos) are left out of their game; a game with nothing else left is ranked on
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
    const counted = all.filter((c) => !anotherPlayer(c) && !poppyDiffers(c) && (c.review !== 'Rejected' || autoRejected(c)))
    const setAside = !counted.length
    const listed = setAside ? all : counted
    // Photos of another shirt the player wore stay listed, but only the rest are counted.
    const otherShirt = otherShirtPhotos(listed)
    const photos = listed.filter((c) => !otherShirt.has(c.id))
    const areas = Object.fromEntries(CHECKLIST.map((x) => [x.area, { matchIn: 0, partialIn: 0, noMatchIn: 0, seen: false }]))
    const details = new Map() // mark (one mark recorded as several details counts once) -> { description, area, photos, observation }
    let photosWithMatch = 0, photosWithEvidence = 0, confirmedPhotos = 0
    for (const c of photos) {
      const matchedHere = new Set(), partialHere = new Set(), noMatchHere = new Set()
      for (const f of c.findings || []) {
        const a = areas[f.area]
        if (!a || f.rejected) continue
        if (f.answer === 'Match') {
          matchedHere.add(f.area)
          const d = details.get(f.mark ?? f.shirtFeatureId) || { id: f.shirtFeatureId, area: f.area, alignment: !!f.alignment, description: f.featureDescription, observation: f.observation, photos: 0, best: f.certainty }
          d.photos++
          if (f.certainty === 'High') { d.best = 'High'; d.observation = f.observation }
          details.set(f.mark ?? f.shirtFeatureId, d)
        } else if (f.answer === 'NoMatch') noMatchHere.add(f.area)
        else if (f.answer === 'Partial') partialHere.add(f.area)
      }
      for (const a of matchedHere) areas[a].matchIn++
      for (const a of partialHere) areas[a].partialIn++
      for (const a of noMatchHere) areas[a].noMatchIn++
      if (matchedHere.size) photosWithMatch++
      if (photoEvidence(c).uniqueMatched) photosWithEvidence++
      if (matchedHere.size && c.review === 'Confirmed') confirmedPhotos++
    }

    const checklist = CHECKLIST.map((x) => {
      const a = areas[x.area]
      const status = a.matchIn && a.noMatchIn ? 'mixed' : a.matchIn ? 'match' : a.noMatchIn ? 'nomatch' : a.partialIn ? 'partial'
        : shirtAreas.has(x.area) ? 'unseen' : 'none'
      return { ...x, status, matchIn: a.matchIn, partialIn: a.partialIn, noMatchIn: a.noMatchIn }
    })
    const confs = photos.map((c) => AI_CONF[c.modelConfidence]).filter(Boolean)
    const first = photos[0]?.image
    return {
      game,
      date: first?.eventDate || null,
      photos: listed,
      countedPhotos: photos,
      otherShirt,
      setAside,
      sleeveDiffers: photos.filter(sleeveDiffers).length,
      poppyDiffers: all.filter(poppyDiffers).length,
      photosChecked: photos.length,
      photosWithMatch,
      photosWithEvidence,
      evidence: countUnique([...details.values()]),
      confirmedPhotos,
      checklist,
      attributesMatched: checklist.filter((x) => x.status === 'match').length,
      attributesMixed: checklist.filter((x) => x.status === 'mixed').length,
      attributesContradicted: checklist.filter((x) => x.status === 'nomatch').length,
      attributesChecked: checklist.filter((x) => x.status !== 'none').length,
      details: [...details.values()].sort((a, b) => a.alignment - b.alignment || b.photos - a.photos || CHECKLIST.findIndex((x) => x.area === a.area) - CHECKLIST.findIndex((x) => x.area === b.area)),
      aiConfidence: confs.length ? confs.reduce((s, v) => s + v, 0) / confs.length : 0,
    }
  })

  // Closest first, as the grade weighs a game: the most photos you confirmed as a match, then the most photos with
  // matching features, then the most different features matching (and the fewest contradicted). Alignment details count
  // for less in both (countUnique).
  return games.sort((a, b) =>
    a.setAside - b.setAside
    || b.confirmedPhotos - a.confirmedPhotos
    || b.photosWithEvidence - a.photosWithEvidence
    || b.evidence - a.evidence
    || b.details.length - a.details.length
    || b.attributesMatched - a.attributesMatched
    || a.attributesContradicted - b.attributesContradicted
    || b.photosWithMatch - a.photosWithMatch
    || b.aiConfidence - a.aiConfidence
    || a.game.localeCompare(b.game))
}
