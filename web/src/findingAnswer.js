// Setting whether one detail of the shirt matches in a match photo: the same rules wherever it is changed (the
// details cards on the results page, the side-by-side comparison). The answer is saved as the examiner's own (or as
// "the AI's reading stands"), the photo is rescored on the server, and f.answer, which every match count reads
// (the candidate, the photo rule, the circles), is updated here so the page follows at once.
import { api } from './lib.js'

/** The AI's own reading: only a Medium or High certainty reading counts either way. */
export const aiAnswer = (f) => ((f.certainty === 'Medium' || f.certainty === 'High')
  ? ({ Consistent: 'Match', Inconsistent: 'NoMatch' }[f.result] || 'CantSee') : 'CantSee')
/** The answer that counts: 'Match', 'NoMatch' or 'CantSee' (taken out, or never seen clearly). */
export const answerOf = (f) => (f.rejected ? 'CantSee' : f.examinerAnswer || aiAnswer(f))
export const isMatch = (f) => answerOf(f) === 'Match'

/**
 * Sets a detail to 'Match', 'NoMatch', or null (not counted either way). When the AI already reads it that way, its
 * reading simply stands; otherwise your answer replaces it. Returns the server's rescore of the photo.
 */
export async function setAnswer(comparison, f, want) {
  const ai = aiAnswer(f)
  const body = want === null
    ? (ai === 'CantSee' ? { rejected: false, answer: null } : { rejected: true, answer: null })
    : { rejected: false, answer: ai === want ? null : want }
  const res = await api.put(`/api/comparisons/${comparison.id}/findings/${f.shirtFeatureId}/review`, body)
  f.rejected = body.rejected
  f.examinerAnswer = body.answer
  f.answer = answerOf(f)
  // The photo's own verdict follows (shown on the comparison).
  if (res?.verdict) comparison.verdict = res.verdict
  if (res?.score !== undefined) comparison.score = res.score
  return res
}

/**
 * Every detail of the shirt checked in one photo (each shown as a pair of images: your shirt and the match photo),
 * whatever the AI read: its matches first, then the rest, strongest first. Only details with an image of your shirt
 * (a detail never placed on your shirt's photos has nothing to show, so it is left out). The same list on the results
 * page, in the side-by-side comparison and in every count, so the numbers always agree.
 */
export const photoDetails = (c) => (c?.findings || []).filter((f) => f.shirtFeatureId && f.refImageId && f.refBox)
  .sort((a, b) => (aiAnswer(a) === 'Match' ? 0 : 1) - (aiAnswer(b) === 'Match' ? 0 : 1)
    || Math.abs(b.weight || 0) - Math.abs(a.weight || 0) || a.shirtFeatureId - b.shirtFeatureId)

/** Image matches across photos: details set to Match, out of every detail shown. */
export function tallyOf(comparisons) {
  const t = { match: 0, noMatch: 0, total: 0 }
  for (const c of comparisons || []) for (const f of photoDetails(c)) {
    t.total++
    const a = answerOf(f)
    if (a === 'Match') t.match++
    else if (a === 'NoMatch') t.noMatch++
  }
  return t
}
