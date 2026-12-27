// What the API answers for a graded shirt, for the pages that show one.
export const fact = (label, value) => ({ label, value })

/** A grading report (the server's GradingReport), with every kind of evidence. */
export const gradingReport = (more = {}) => ({
  kind: 'Full', headline: '10★ · Photo-matched', grade: '10★', gradeName: 'Photo-matched', gradeSummary: 'Sum', passed: true, sentence: 'It was worn.', signature: 'Authentic', signatureGrade: false,
  imagesAnalysed: 9, imagesLicensed: 2, shirtImageId: 5, keyEvidence: ['A crease.'],
  summary: [fact('Report reference', 'VW-1'), fact('Date issued', '1 May 2026'), fact('Verify online', 'https://v.test/verify/VW-1'), fact('Player', 'Sam Lee'), fact('Club', 'FC'), fact('Season and kit', '24/25 Home, Long'), fact('Name and number', 'Lee 9'),
    fact('Match date', '2 May 2026'), fact('Matched game', 'A v B'), fact('Signature', 'Authentic'), fact('Hologram label', 'H1'), fact('Authenticated by', 'Al Bee'), fact('Physically inspected on', 'x')],
  evidence: [
    { comparisonId: 1, sourceImageId: 11, matchCrop: [0, 0, 500, 500], shirtImageId: 5, shirtCrop: [0, 0, 500, 500], game: 'A v B', credit: 'Getty', marks: [
      { number: 1, featureId: 1, caption: '1. Crease: matches', matches: true, matchBox: [10, 10, 90, 90], refBox: [10, 10, 90, 90] },
      { number: 2, featureId: 2, caption: '2. Name: does not match', detail: 'Lower', matches: false, matchBox: [10, 10, 90, 90], refBox: [1, 1, 9, 9], shirtImageId: 6, shirtCrop: [1, 1, 9, 9] }] },
    { comparisonId: 2, sourceImageId: 12, matchCrop: null, shirtImageId: null, game: 'A v B', marks: [] },
    { comparisonId: 3, sourceImageId: 13, matchCrop: null, shirtImageId: 5, game: 'C v D', result: 'Match', url: 'https://p.test/1', marks: [{ caption: 'Mark', matches: true }, { caption: 'Mark', matches: true, detail: 'd' }, { featureId: 1, caption: 'Crease', detail: 'later', matches: true }] },
  ],
  inspection: [{ check: 'Label', result: 'Fine', found: 'ok', ok: true }, { check: 'Print', result: 'Bad', found: 'worn', ok: false }], provenanceNotes: ['Letter'], knownDifferences: ['Patch'], ...more,
})

/** A shirt's report from GET /shirts/{id}/report. */
export const shirtReport = (more = {}) => ({
  shirtId: 4, shirtTitle: 'My Shirt', companyName: 'Co', companyHasLogo: true, reference: 'VW-1', issue: 2, issuedUtc: '2026-05-01T10:00:00Z', signerName: 'Al Bee', signerRole: 'Owner', hasSignature: true,
  blockers: [], hologramMissing: false, hologramLocation: 'Hem', draft: gradingReport(), issued: gradingReport(), draftDiffersFromIssued: false, reviewNote: 'Checked',
  history: [{ issue: 2, headline: '10★', issuedUtc: '2026-05-01T10:00:00Z', signerName: 'Al Bee', signerRole: 'Owner' }, { issue: 1, headline: '9', issuedUtc: '2026-04-01T10:00:00Z', signerName: 'Al Bee', signerRole: '' }], ...more,
})

/** A report not issued yet. */
export const draftReport = (more = {}) => shirtReport({ issued: null, reference: null, issue: 0, issuedUtc: null, signerName: '', signerRole: '', hasSignature: false, history: [], reviewNote: null, ...more })

/** One version as issued, as the public verify page gets it. */
export const issuedVersion = (more = {}) => ({
  reference: 'VW-1', issue: 2, issuedUtc: '2026-05-01T10:00:00Z', companyName: 'Co', companyHasLogo: true, hasSignature: true, report: gradingReport(), history: shirtReport().history, ...more,
})

/** Every answer on the questionnaire, blank. */
export const blankAnswers = (more = {}) => ({
  service: 'Full', size: null, signed: null, signatureAddOn: false, signatureResult: null, signatureAuthenticator: '', quickOpinion: null, quickOpinionConcerns: [], gameKnown: null, declaredGame: null, declaredGameDate: null, competition: null,
  preChecks: {}, washed: null, wear: null, genuine: null, playerSpec: null, alterations: [], inconsistencies: [], provenanceDocuments: [], noProvenanceDocuments: false, provenanceLinksGame: false, provenanceGame: '', provenanceFitsEvidence: null, provenanceNotes: '', inspection: [], ...more,
})
export const fullAnswers = (more = {}) => blankAnswers({ size: 'L', signed: false, gameKnown: false, competition: 'Cup', washed: false, wear: 'None', genuine: 'Yes', playerSpec: 'Yes', provenanceDocuments: ['Letter'], provenanceFitsEvidence: 'Yes', ...more })

/** Gives every element a width, so previews that fit themselves to the page are drawn; returns a way to change it. */
export function widthOf(vi, width) {
  const w = { now: width }, seen = []
  vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockImplementation(() => w.now)
  vi.stubGlobal('ResizeObserver', class { constructor(fn) { this.fn = fn; seen.push(this) } observe() {} unobserve() {} disconnect() { this.gone = true } })
  return (now) => { w.now = now; seen.filter((s) => !s.gone).forEach((s) => s.fn([{ contentRect: { width: now }, target: document.body }])) }
}

/** What the server says about a shirt's grading: the answers so far and the grade they give. */
export const gradingOf = (answers = {}, result = {}, more = {}) => ({
  runId: 7, patternVaries: false, answers: fullAnswers(answers), runs: [{ id: 7, libraryName: 'Lib', createdUtc: '2026-01-01' }], games: [], updatedUtc: '2026-01-01', updatedBy: 'Al',
  result: { grade: '9', gradeName: 'Good', passed: true, photoMatch: 'Yes, 3 photos', summary: 'Sum', missing: [], caps: [], steps: [], reviewReasons: [], matchedGames: [], ...result }, ...more,
})
