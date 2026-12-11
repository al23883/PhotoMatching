// How far through the questionnaire a set of grading answers is. Shared by the grading panel and the setup stepper,
// so both always show the same count.

export const PRE_CHECK_KEYS = [
  'ClubOrCountry', 'SeasonAndKit', 'ManufacturerAndDesign', 'SleeveLength',
  'NameAndNumber', 'CompetitionPatches', 'OneOffPrints',
]

/**
 * Whether the pre-checks are part of the questionnaire. Off for now: a person does them at human review, so the
 * grade doesn't wait for them (the server's GradeEngine.PreChecksRequired says the same).
 */
export const PRE_CHECKS_REQUIRED = false

/** { answered, required } for the given answers: a quick opinion needs 1; full authentication 4 (plus the pre-checks when required). */
export function gradingProgress(answers) {
  const a = answers || {}
  if (a.service === 'QuickOpinion') return { answered: a.quickOpinion ? 1 : 0, required: 1 }
  const pre = PRE_CHECKS_REQUIRED ? PRE_CHECK_KEYS.filter((k) => a.preChecks?.[k]).length : 0
  const rest = [a.washed, a.wear, a.genuine, a.playerSpec].filter((x) => x != null).length
  return { answered: pre + rest, required: (PRE_CHECKS_REQUIRED ? PRE_CHECK_KEYS.length : 0) + 4 }
}
