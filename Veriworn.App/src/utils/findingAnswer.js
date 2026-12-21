// Setting whether one detail of the shirt matches in a match photo: the same rules wherever it is changed (the
// details cards on the results page, the side-by-side comparison). The answer is saved as the examiner's own (or as
// "the AI's reading stands"), the photo is rescored on the server, and f.answer, which every match count reads
// (the candidate, the photo rule, the circles), is updated here so the page follows at once.
import { api } from '../services/api.js'

/** The AI's own reading: only a Medium or High certainty reading counts either way. */
export const aiAnswer = (f) => ((f.certainty === 'Medium' || f.certainty === 'High')
  ? ({ Consistent: 'Match', Inconsistent: 'NoMatch' }[f.result] || 'CantSee') : 'CantSee')
/** The answer that counts: 'Match', 'Partial' (only ever yours), 'NoMatch' or 'CantSee' (taken out, or never seen clearly). */
export const answerOf = (f) => (f.rejected ? 'CantSee' : f.examinerAnswer || aiAnswer(f))
/** Unverifiable: nothing clear was seen (or you said so), so it counts neither for nor against the shirt. */
export const unproven = (f) => answerOf(f) === 'CantSee'

/** The four answers a detail can have, in the order they are offered. tone: the colour of its circle and labels. */
export const ANSWERS = [
  { value: 'Match', label: 'Match', icon: 'check', tone: 'match', help: 'This detail matches your shirt' },
  { value: 'Partial', label: 'Partial match', icon: 'contrast', tone: 'partial', help: 'Looks alike but isn’t certain: counts neither for nor against the shirt' },
  { value: 'NoMatch', label: 'No match', icon: 'close', tone: 'mismatch', help: 'This detail does not match your shirt: it counts against it' },
  { value: 'CantSee', label: 'Unverifiable', icon: 'question_mark', tone: 'unverifiable', help: 'Can’t be checked in this photo (blurred, hidden or out of frame): counts neither for nor against the shirt' },
]
/** The answer that counts, with its label, icon and colour. */
export const answerInfo = (f) => ANSWERS.find((a) => a.value === answerOf(f))

/** Saves a detail's words (what it is, what was seen). A blank observation puts the standard text back. */
export async function saveText(comparison, f, { description, observation }) {
  const res = await api.put(`/api/comparisons/${comparison.id}/findings/${f.shirtFeatureId}/text`, { description, observation })
  f.featureDescription = res.featureDescription
  f.observation = res.observation
  f.aiObservation = res.aiObservation
}

/** An AI draft of what was seen, worded to fit the answer: { observation, supported }. Not saved until saveText. */
export const draftText = (comparison, f) => api.post(`/api/comparisons/${comparison.id}/findings/${f.shirtFeatureId}/rewrite`)

/**
 * Sets a detail to one of ANSWERS. Always saved as your own answer, even when the AI reads it the same way: the grade
 * counts a No match, or a mud or stain mark lining up, only when a person said so. Returns the server's rescore of the photo.
 */
export async function setAnswer(comparison, f, want) {
  const body = { rejected: false, answer: want }
  const res = await api.put(`/api/comparisons/${comparison.id}/findings/${f.shirtFeatureId}/review`, body)
  f.rejected = body.rejected
  f.examinerAnswer = body.answer
  f.answer = answerOf(f)
  // The text follows the answer, so what was seen never contradicts it.
  if (res?.observation !== undefined) { f.observation = res.observation; f.aiObservation = res.aiObservation }
  // The photo's own verdict follows (shown on the comparison).
  if (res?.verdict) comparison.verdict = res.verdict
  if (res?.score !== undefined) comparison.score = res.score
  return res
}

/**
 * Every detail of the shirt checked in one photo (each shown as a pair of images: your shirt and the match photo),
 * whatever the AI read: its matches first, then the rest, strongest first. A detail located on neither photo has nothing
 * to show, so it is left out; one located only on the match photo is shown beside a whole photo of your shirt (see
 * shirtPhotoFor). The same list on the results page, in the side-by-side comparison and in every count, so the numbers
 * always agree.
 */
export const photoDetails = (c) => (c?.findings || []).filter((f) => f.shirtFeatureId && ((f.refImageId && f.refBox) || f.matchBox))
  .sort((a, b) => (aiAnswer(a) === 'Match' ? 0 : 1) - (aiAnswer(b) === 'Match' ? 0 : 1)
    || Math.abs(b.weight || 0) - Math.abs(a.weight || 0) || a.shirtFeatureId - b.shirtFeatureId)

/**
 * The photo of your shirt (its id) to show for a detail with no place recorded on your shirt: one of the side the match
 * photo shows, the squarest front one where that is known. Null only when the shirt has no photos.
 */
export function shirtPhotoFor(comparison, referenceImages, shirtLandmarks = null) {
  const all = referenceImages || []
  const side = (comparison?.sighting?.viewAngle || '').startsWith('Back') ? 'Back' : 'Front'
  const squarest = side === 'Front' ? all.find((r) => r.id === shirtLandmarks?.imageId) : null
  return (squarest ?? all.find((r) => r.view === side) ?? all[0])?.id ?? null
}

/** Image matches across photos: how many details have each answer, out of every detail shown. */
export function tallyOf(comparisons) {
  const t = { match: 0, partial: 0, noMatch: 0, unverifiable: 0, total: 0 }
  for (const c of comparisons || []) for (const f of photoDetails(c)) {
    t.total++
    t[{ Match: 'match', Partial: 'partial', NoMatch: 'noMatch', CantSee: 'unverifiable' }[answerOf(f)]]++
  }
  return t
}

/** The details that count neither way, in words: "2 partial · 1 unverifiable" ('' when there are none). */
export const tallyRest = (t) => [t.partial && `${t.partial} partial`, t.unverifiable && `${t.unverifiable} unverifiable`].filter(Boolean).join(' · ')
