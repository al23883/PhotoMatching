// How far through the questionnaire a set of grading answers is, and which required answers are still missing.
// Shared by the questionnaire (asterisks, red highlights, section ticks), the grading panel and the setup stepper, so
// they always agree. The server's GradeEngine holds back the grade until the same answers are in.

export const PRE_CHECK_KEYS = [
  'ClubOrCountry', 'SeasonAndKit', 'ManufacturerAndDesign', 'SleeveLength',
  'NameAndNumber', 'CompetitionPatches', 'OneOffPrints',
]

/**
 * Whether the pre-checks are part of the questionnaire. Off for now: a person does them at human review, so the
 * grade doesn't wait for them (the server's GradeEngine.PreChecksRequired says the same).
 */
export const PRE_CHECKS_REQUIRED = false

const blank = (v) => v == null || String(v).trim() === ''

/**
 * The required questions not answered yet, as answer keys (size, signed, gameKnown, declaredGame, competition, washed, wear,
 * genuine, playerSpec, provenanceDocuments, provenanceFitsEvidence; quickOpinion for a quick opinion; preCheck:<key>).
 */
export function missingAnswers(answers) {
  const a = answers || {}
  const m = []
  if (blank(a.size)) m.push('size')
  // Signed or not: no default, so it has to be picked.
  if (a.signed == null) m.push('signed')
  if (a.service === 'QuickOpinion') {
    if (!a.quickOpinion) m.push('quickOpinion')
    return m
  }
  // Signature only: the shirt isn't graded, so only the signature's result and who checked it.
  if (a.service === 'SignatureOnly') {
    if (blank(a.signatureResult)) m.push('signatureResult')
    if (blank(a.signatureAuthenticator)) m.push('signatureAuthenticator')
    return m
  }
  // The game: Yes or No must be picked, and Yes needs the game itself.
  if (a.gameKnown == null) m.push('gameKnown')
  else if (a.gameKnown && blank(a.declaredGame)) m.push('declaredGame')
  if (blank(a.competition)) m.push('competition')
  if (PRE_CHECKS_REQUIRED) for (const k of PRE_CHECK_KEYS) if (!a.preChecks?.[k]) m.push(`preCheck:${k}`)
  for (const k of ['washed', 'wear', 'genuine', 'playerSpec']) if (a[k] == null) m.push(k)
  if (!a.provenanceDocuments?.length && !a.noProvenanceDocuments) m.push('provenanceDocuments')
  if (a.provenanceFitsEvidence == null) m.push('provenanceFitsEvidence')
  return m
}

/**
 * { answered, required } for the given answers. A quick opinion asks 3 questions (opinion, size, signed); full authentication
 * 10 (size, game, competition, washed, wear, genuine, player spec, documents, provenance fits, signed), plus the pre-checks when
 * they are required. The game counts once, whether it's answered No or Yes with the game.
 */
export function gradingProgress(answers) {
  const a = answers || {}
  const required = a.service === 'QuickOpinion' ? 3 : a.service === 'SignatureOnly' ? 4 : 10 + (PRE_CHECKS_REQUIRED ? PRE_CHECK_KEYS.length : 0)
  return { answered: required - missingAnswers(a).length, required }
}
