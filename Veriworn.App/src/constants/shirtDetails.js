// The shirt details that must be filled in before a shirt moves past step 1, in the order the form shows them:
// [field, how it's named in "Missing: …" messages]. Used by the details form (asterisks, errors) and by the wizard
// (step status, Next hint) so the two always agree.
export const SHIRT_REQUIRED = [
  ['club', 'club or country'],
  ['season', 'season'],
  ['kitType', 'kit'],
  ['manufacturer', 'manufacturer'],
  ['sleeveLength', 'sleeves'],
  ['playerName', 'player'],
  ['squadNumber', 'number'],
  ['nameOnBack', 'nameset'],
  ['notes', 'what the AI should look for'],
]

/** The labels of the required details that are blank in a shirt or form. */
export const missingDetails = (shirt) => SHIRT_REQUIRED.filter(([k]) => !String(shirt?.[k] ?? '').trim()).map(([, label]) => label)
