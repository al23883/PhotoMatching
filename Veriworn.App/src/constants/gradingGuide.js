// The grading scale (v2) and the customer grading guide: the plain-English guide for the website, the verification
// page and the last page of every report. Fixed wording: change it here and it changes everywhere. The server's
// Grades class holds the same scale (labels, names and meanings), so the report, the certificate and the verify page
// always agree.

/** The shirt grades, top of the scale first. `code` is how the report and grading results write the grade. */
export const GRADE_MEANINGS = [
  { grade: '10★', code: '10★', short: '10★', name: 'Iconic', headline: 'Photo-matched, 3+ images',
    text: 'Photo-matched in 3 or more match images, and unwashed.',
    ticks: [['ok', 'Photo-matched in 3 or more match images'], ['ok', 'Unwashed']] },
  { grade: '10', code: '10', short: '10', name: 'Proven', headline: 'Photo-matched, 1–2 images',
    text: 'Photo-matched in 1 or 2 match images, and unwashed.',
    ticks: [['ok', 'Photo-matched in 1 or 2 match images'], ['ok', 'Unwashed']] },
  { grade: '9', code: '9', short: '9', name: 'Matched', headline: 'Photo-matched, washed',
    text: 'Match worn and photo-matched, but has since been washed.',
    ticks: [['ok', 'Match worn and photo-matched'], ['no', 'Has since been washed']] },
  { grade: '8', code: '8', short: '8', name: 'Issued', headline: 'Match issued or player issue',
    text: 'Match issued or player issue: made for the player or a named game, not proven worn.',
    ticks: [['ok', 'Made for the player or a named game'], ['no', 'Not proven worn']] },
  { grade: 'Authentic', code: 'AUTHENTIC', short: 'A', name: 'Authentic', boxName: 'Shirt', headline: 'Genuine shirt',
    text: 'A genuine shirt, checked and confirmed, with no player or match link proven.',
    ticks: [['ok', 'Checked and confirmed genuine'], ['no', 'No player or match link proven']] },
]

export const SCALE_INTRO = 'Like a graded trading card: the higher the number, the stronger the proof it was used in a game. ' +
  'A shirt that is genuine but not tied to a match is graded Authentic.'

export const SIGNED_SHIRTS = 'Checked as an add-on, or on their own. A signature that passes is graded Authentic and shown next to the shirt grade, ' +
  'for example “10★ · Signature: Authentic”.'

export const SIGNATURE_ONLY = 'When only the signature is checked, the grade is AUTHENTIC under “Signature grade”, and the report says the shirt itself ' +
  'wasn’t graded.'

export const FAILS = 'Only items that pass are graded. A shirt or signature that fails gets no grade, no report and no certificate.'

export const HELPS = [
  { lead: 'Don’t wash your shirt.', text: 'Only an unwashed shirt can reach 10 or 10★. Once washed, a photo-matched shirt is graded 9.' },
  { lead: 'Tell us the game', text: 'if you know it, plus the date and competition. 10★ needs the shirt photo-matched in 3 or more match images.' },
  { lead: 'Send every document you have:', text: 'club issue sheets, letters, previous certificates, auction records. They can show a shirt was made for the player or a named game (grade 8).' },
  { lead: 'Send clear photos', text: 'following our photo guide. Unique details like print flaws, pattern placement and damage are what we match.' },
  { lead: 'Mention any repairs or replaced patches', text: 'upfront. Alterations after the match are always listed, and rule out 10 and 10★.' },
]

export const LIMITS = [
  { find: 'Shirt has been washed', effect: 'Highest possible grade is 9' },
  { find: 'Photo-matched in 1 or 2 match images', effect: 'Highest possible grade is 10' },
  { find: 'No photo match', effect: 'Highest possible grade is 8' },
  { find: 'Repair, replaced patch or reprint after the match', effect: 'Cannot score 10★ or 10, and is listed in the report' },
  { find: 'A detail that doesn’t fit the claimed game, season or player', effect: 'Fails: no grade, report or certificate' },
]

export const GO_UP = 'New match photos and documents come to light all the time. If you find new evidence, you can send your shirt back for a re-grade at a reduced fee. The new grade replaces the old one on your certificate and on the online verification page.'

export const QUICK_OPINION = 'The quick opinion is a photo-only check that your shirt is the correct player-spec version for the claimed player and season. It gives a written opinion only, Consistent with player spec or Concerns found, with no grade and no certificate of authenticity. You can upgrade to full authentication afterwards.'

/** The row of GRADE_MEANINGS a grade falls in ("10★", "9", "AUTHENTIC", "Authentic", "A"), or null. */
export function gradeRow(grade) {
  const g = String(grade ?? '').trim().toUpperCase()
  if (!g) return null
  return GRADE_MEANINGS.find((m) => m.code === g || m.grade.toUpperCase() === g || m.short === g) || null
}

/**
 * An issued report's headline ("10★ Iconic", "9 · Manually graded", or an older "Grade 9") as the grade for a badge and
 * the words after it. The grade is empty when there is none, such as a quick opinion.
 */
export function splitHeadline(headline) {
  if (/^authentic\b/i.test(headline || '')) return { grade: 'A', label: headline }
  const m = /^(?:Grade )?(\d+(?:\.\d+)?★?)(?=\s|$)[\s·]*(.*)$/.exec(headline || '')
  return m ? { grade: m[1], label: m[2] || `Grade ${m[1]}` } : { grade: '', label: headline || '' }
}

/** A grade's name on the scale: "10★" → "Iconic". Empty when it has none. */
export const gradeTitle = (grade) => gradeRow(grade)?.name || ''
