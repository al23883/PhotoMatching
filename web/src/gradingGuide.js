// The customer grading guide (grading spec section 9): the plain-English guide for the website, the verification
// page and the back of every report. Fixed wording: change it here and it changes everywhere.

export const GRADE_MEANINGS = [
  { grade: '10★', text: 'The best possible result. Your shirt is proven in 3 match photos from one game and is still unwashed from that match.' },
  { grade: '10', text: 'Your shirt is proven in 3 match photos from one game.' },
  { grade: '9', text: 'Your shirt is proven in 1 or 2 match photos from one game.' },
  { grade: '8', text: 'Match worn and unwashed, backed by documents, but not yet found in match photos.' },
  { grade: '7', text: 'Match worn and washed, backed by documents, but not yet found in match photos.' },
  { grade: '6', text: 'Prepared for a specific game, backed by documents, with no evidence it was worn.' },
  { grade: '5', text: 'A genuine player-spec shirt for that player and season.' },
  { grade: '4', text: 'A genuine shirt, but we can’t confirm it was made for or used by the player.' },
  { grade: '1–3', text: 'Did not pass. The report explains exactly why.' },
]

export const SIGNED_SHIRTS = 'Signed shirts can have the signature authenticated for an extra fee. The signature gets its own result next to the grade, e.g. 10★ · Signature: Authentic.'

export const HELPS = [
  { lead: 'Don’t wash your shirt.', text: 'Match marks that line up with match photos are needed for 10★. Once washed, the highest grade is 10.' },
  { lead: 'Send every document you have:', text: 'letters, previous certificates, auction records, photos with the player, messages from club or kit staff. Without documents, a shirt that isn’t photo-matched can’t score above 5.' },
  { lead: 'Tell us the game', text: 'if you know it, plus the date and competition.' },
  { lead: 'Send clear photos', text: 'following our photo guide. Unique details like print flaws, pattern placement and damage are what we match.' },
  { lead: 'Mention any repairs or replaced patches', text: 'upfront. Undisclosed alterations count against the shirt.' },
]

export const LIMITS = [
  { find: 'Shirt has been washed', effect: 'Highest possible grade is 10' },
  { find: 'Fewer than 3 match photos found', effect: 'Highest possible grade is 9' },
  { find: 'No match photo and no documents', effect: 'Highest possible grade is 5' },
  { find: 'Repair, replaced patch or reprint after the match', effect: 'Cannot score 10★ or 10, and is listed in the report' },
  { find: 'A detail that doesn’t fit the claimed game, season or player', effect: 'Highest possible grade is 3 (not passed)' },
]

export const GO_UP = 'New match photos and documents come to light all the time. If you find new evidence, you can send your shirt back for a re-grade at a reduced fee. The new grade replaces the old one on your certificate and on our online verification page.'

export const QUICK_OPINION = 'The quick opinion is a photo-only check that your shirt is the correct player-spec version for the claimed player and season. It gives a written opinion only, Consistent with player spec or Concerns found, with no grade and no certificate of authenticity. You can upgrade to full authentication afterwards.'
