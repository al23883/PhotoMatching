// How far through the questionnaire a set of grading answers is. Shared by the grading panel and the setup stepper,
// so both always show the same count.

export const PRE_CHECK_KEYS = [
  'ClubOrCountry', 'SeasonAndKit', 'ManufacturerAndDesign', 'SleeveLength',
  'NameAndNumber', 'CompetitionPatches', 'OneOffPrints',
]

/** { answered, required } for the given answers: a quick opinion needs 1; full authentication the pre-checks plus 4. */
export function gradingProgress(answers) {
  const a = answers || {}
  if (a.service === 'QuickOpinion') return { answered: a.quickOpinion ? 1 : 0, required: 1 }
  const pre = PRE_CHECK_KEYS.filter((k) => a.preChecks?.[k]).length
  const rest = [a.washed, a.wear, a.genuine, a.playerSpec].filter((x) => x != null).length
  return { answered: pre + rest, required: PRE_CHECK_KEYS.length + 4 }
}
