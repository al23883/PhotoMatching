// The certificate of authenticity is always made from an authentication report (issued or draft), so the two agree
// wherever they are shown together: the Documents step and the public verify page.

/** Why a report has no certificate ({ icon, text }), or null when it has one. */
export function certificateBlocked(report) {
  if (!report) return { icon: 'approval', text: 'There is no report to make a certificate from yet.' }
  if (report.kind === 'QuickOpinion') return { icon: 'block', text: 'A quick opinion is a written opinion only: it has no certificate of authenticity.' }
  if (report.passed === false) return { icon: 'block', text: 'This item failed authentication: only items that pass are graded and given a certificate.' }
  if (!report.grade) return { icon: 'hourglass_empty', text: 'The report has no grade yet, so no certificate can be made.' }
  return null
}

/**
 * The certificate's facts, all from the report.
 * o: { title (used when no player is named), reference, version (0 for a draft), issuedOn, signerName, signerRole,
 *      signatureUrl, template (the company's report template, for its second signatory) }
 */
export function certificateFromReport(report, o = {}) {
  // A field of the report, by label (older reports used other labels, tried in turn). '–' counts as blank.
  const field = (...labels) => {
    for (const l of labels) { const v = report.summary?.find((f) => f.label === l)?.value; if (v && v !== '–') return v }
    return ''
  }
  const seasonKit = field('Season and kit') || [[field('Season'), field('Kit')].filter(Boolean).join(' '), field('Sleeve')].filter(Boolean).join(', ')
  const nameNo = field('Name and number', 'Name and number on back')
  const sigOk = /^Authentic/i.test(report.signature || '')
  const tpl = o.template || {}
  return {
    grade: report.grade, gradeName: report.gradeName || '', gradeSummary: report.gradeSummary || '', signatureGrade: !!report.signatureGrade,
    signatureBadge: sigOk && !report.signatureGrade ? 'Authentic' : '',
    player: field('Player') || o.title || '',
    shirtLine: [field('Club', 'Club or country'), ...seasonKit.split(',').map((x) => x.trim()), nameNo && !/^none/i.test(nameNo) ? nameNo.toUpperCase() : ''],
    matchedGame: /^not matched|^none/i.test(field('Matched game')) ? '' : field('Matched game'),
    matchDate: field('Match date'),
    signature: sigOk || report.signatureGrade ? 'Authentic' : report.signature && report.signature !== 'No signature' ? report.signature : 'Not signed',
    issuedOn: o.version ? o.issuedOn : 'Not yet issued', reference: o.reference || '', version: o.version || 0,
    // A draft's code would open the version issued before it.
    verifyUrl: o.version ? field('Verify online') : '',
    // Nobody has signed a draft.
    signers: o.version ? [
      { name: o.signerName || field('Authenticated by'), role: o.signerRole || '', image: o.signatureUrl || '' },
      ...(tpl.coSignerName ? [{ name: tpl.coSignerName, role: tpl.coSignerRole || '' }] : []),
    ] : [],
  }
}
