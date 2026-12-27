import { afterEach, describe, expect, it, vi } from 'vitest'
import { certificateBlocked, certificateFromReport } from '../../src/utils/certificateDoc.js'
import { mergeCircles } from '../../src/utils/circles.js'
import { closeUp, evidencePairs, onPhoto, ringStyle, within } from '../../src/utils/evidencePairs.js'
import { gradingProgress, missingAnswers } from '../../src/utils/gradingProgress.js'
import * as issued from '../../src/utils/issuedVersion.js'
import { capitalNameset, namesetSuggestions } from '../../src/utils/nameset.js'
import { safeRedirect } from '../../src/utils/safeRedirect.js'
import { sampleDocuments, samplePhoto } from '../../src/utils/sampleShirt.js'
import { shirtCover } from '../../src/utils/shirtCover.js'
import { checkPhotosBeforeRun, removalWarning } from '../../src/utils/shirtPhotos.js'
import { companySlug } from '../../src/stores/companyAddress.js'
import { reportDefaults } from '../../src/utils/branding.js'
import { fakeDialog, questions, willAnswer } from '../support/asked.js'
import { on } from '../support/server.js'

afterEach(() => { companySlug.value = '' })

describe('safeRedirect', () => {
  it('only ever goes to a page of this site', () => {
    expect(safeRedirect('/iconic/shirts?x=1')).toBe('/iconic/shirts?x=1')
    for (const bad of ['//evil.com', '/\\evil.com', 'https://evil.com', 'javascript:alert(1)', '', undefined, ['/a', '/b'], '/\t/evil.com'])
      expect(safeRedirect(bad)).toBe('/')
  })
})

describe('namesets', () => {
  it.each([
    ['John Smith', ['SMITH']], ['Trent Alexander - Arnold', ['ALEXANDER-ARNOLD']], ['Virgil van Dijk', ['VAN DIJK']],
    ['Emile Smith Rowe', ['SMITH ROWE', 'ROWE']], ['Neymar Jr', ['NEYMAR JR']], ['Richarlison', ['RICHARLISON']],
    ['A B C D', ['D', 'C D']], ['', []], [null, []],
  ])('%s', (name, expected) => expect(namesetSuggestions(name)).toEqual(expected))
  it('leaves blank names alone', () => expect([capitalNameset(null), capitalNameset('a')]).toEqual([null, 'A']))
})

describe('circles', () => {
  it('joins the ones on the same spot', () => {
    const box = (key, b, label = `#${key}`) => ({ key, box: b, label, tooltip: `t${key}` })
    const merged = mergeCircles([box(1, [0, 0, 100, 100]), box(2, [40, 40, 20, 20]), box(3, [500, 500, 10, 10]), box(4, [0, 0, 200, 200], '')])
    expect(merged).toHaveLength(2)
    expect(merged[0]).toMatchObject({ key: '1+2+4', label: '#1 #2', box: [0, 0, 200, 200], tooltip: 't1\nt2\nt4' })
  })
})

describe('evidence pairs', () => {
  it('cuts close-ups that stay on the photo', () => {
    expect(closeUp([0, 0, 100, 100])).toEqual([0, 0, 160, 160])
    expect(closeUp([900, 900, 100, 100])).toEqual([840, 840, 160, 160])
    expect(onPhoto([500, 500, 100, 100], [100, 100, 500, 500])).toEqual([350, 350, 50, 50])
    expect(onPhoto([500, 500, 100, 100])).toEqual([500, 500, 100, 100])
    expect(within([150, 150, 50, 50], [100, 100, 100, 100])).toEqual([500, 500, 500, 500])
  })
  it('keeps rings on the picture', () => {
    expect(ringStyle([400, 400, 200, 200], 1)).toEqual({ left: '35.5%', top: '35.5%', width: '29%', height: '29%' })
    expect(parseFloat(ringStyle([0, 0, 10, 10]).left)).toBeGreaterThan(0)
  })
  it('gives each feature its own photo, and drops no photo', () => {
    const mark = (f, extra = {}) => ({ featureId: f, matches: true, matchBox: [1, 1, 1, 1], refBox: [1, 1, 1, 1], ...extra })
    const pairs = evidencePairs([
      { game: 'A', marks: [mark(1), mark(2)] }, { game: 'B', marks: [mark(1), mark(2, { refBox: null })] },
      { game: 'A', marks: [mark(1), mark(2)] }, { game: 'B' }, { game: 'B', marks: [mark(1, { matchBox: null }), mark(1)] },
    ], (m) => m.featureId)
    expect(pairs.map((p) => p.src)).toEqual([0, 2, 1, 3, 4])
    expect(pairs.find((p) => p.src === 3)).toMatchObject({ mark: null, no: null })
    expect(new Set(pairs.map((p) => p.no))).toEqual(new Set([1, 2, null]))
  })
})

describe('questionnaire progress', () => {
  it('counts what each service still needs', () => {
    expect(gradingProgress(null)).toEqual({ answered: 0, required: 10 })
    expect(missingAnswers({ service: 'QuickOpinion', size: 'M', signed: false })).toEqual(['quickOpinion'])
    expect(missingAnswers({ service: 'QuickOpinion', size: 'M', signed: false, quickOpinion: 'x' })).toEqual([])
    expect(gradingProgress({ service: 'QuickOpinion' })).toEqual({ answered: 0, required: 3 })
    expect(missingAnswers({ service: 'SignatureOnly', size: 'M', signed: true })).toEqual(['signatureResult', 'signatureAuthenticator'])
    expect(gradingProgress({ service: 'SignatureOnly', size: 'M', signed: true, signatureResult: 'a', signatureAuthenticator: 'b' })).toEqual({ answered: 4, required: 4 })
    const all = { size: 'M', signed: false, gameKnown: true, declaredGame: 'A v B', competition: 'Cup', washed: false, wear: 'None', genuine: 'Yes', playerSpec: 'Yes', noProvenanceDocuments: true, provenanceFitsEvidence: 'Yes' }
    expect(missingAnswers(all)).toEqual([])
    expect(missingAnswers({ ...all, declaredGame: ' ', noProvenanceDocuments: false, provenanceDocuments: [] })).toEqual(['declaredGame', 'provenanceDocuments'])
  })
})

describe('certificate', () => {
  const sum = (o) => Object.entries(o).map(([label, value]) => ({ label, value }))
  it('says why there is none', () => {
    expect(certificateBlocked(null).text).toContain('no report')
    expect(certificateBlocked({ kind: 'QuickOpinion' }).text).toContain('quick opinion')
    expect(certificateBlocked({ passed: false }).text).toContain('failed')
    expect(certificateBlocked({ passed: true }).text).toContain('no grade')
    expect(certificateBlocked({ grade: '9' })).toBeNull()
  })
  it('takes its facts from an issued report', () => {
    const c = certificateFromReport({ grade: '9', gradeName: 'Matched', gradeSummary: 's', signature: 'Authentic (JSA)', summary: sum({ Player: 'Sam', Club: 'FC', 'Season and kit': '25/26 Home, Short', 'Name and number': 'Sam 9', 'Matched game': 'A v B', 'Match date': 'd', 'Verify online': 'u', 'Authenticated by': 'Al' }) },
      { reference: 'R', version: 2, issuedOn: 'x', template: { coSignerName: 'Co' } })
    expect(c).toMatchObject({ player: 'Sam', shirtLine: ['FC', '25/26 Home', 'Short', 'SAM 9'], matchedGame: 'A v B', signature: 'Authentic', signatureBadge: 'Authentic', verifyUrl: 'u', issuedOn: 'x' })
    expect(c.signers).toEqual([{ name: 'Al', role: '', image: '' }, { name: 'Co', role: '' }])
  })
  it('manages with a bare draft', () => {
    const c = certificateFromReport({ summary: sum({ Season: '25/26', Kit: '–', Sleeve: 'Long', 'Name and number': 'None', 'Matched game': 'Not matched' }), signature: 'No signature' })
    expect(c).toMatchObject({ player: '', shirtLine: ['', '25/26', 'Long', ''], matchedGame: '', signature: 'Not signed', signatureBadge: '', signers: [], verifyUrl: '', issuedOn: 'Not yet issued' })
    expect(certificateFromReport({ signature: 'Failed' }, { title: 'T' })).toMatchObject({ signature: 'Failed', player: 'T' })
    expect(certificateFromReport({ signatureGrade: true, signature: 'Authentic' })).toMatchObject({ signature: 'Authentic', signatureBadge: '' })
  })
})

describe('issued versions', () => {
  const v = { reference: 'R 1', issue: 2, issuedUtc: 'd', hasSignature: true, companyHasLogo: true, companyPrimaryColor: '#112233', companySecondaryColor: '#445566',
    history: [{ issue: 2, signerName: 'Al', signerRole: 'Boss' }], report: { grade: '9', summary: [] } }
  it('links to the address that was printed, if it is a web address', () => {
    expect(issued.verifyLink({ reference: 'R', issued: { summary: [{ label: 'Verify online', value: 'https://p.co/R' }] } })).toBe('https://p.co/R')
    expect(issued.verifyLink({ reference: 'R 1', issued: { summary: [{ label: 'Verify online', value: 'javascript:alert(1)' }] } })).toBe('http://localhost/verify/R%201')
    expect(issued.verifyLink({ reference: 'R', issued: {} })).toBe('http://localhost/verify/R')
  })
  it('names photos, signer, logo and colours', () => {
    const src = issued.versionPhotoSrc('/b')
    expect([src(0, 'match'), src(1, 'shirt', { number: 3 }, [1, 2, 3, 4])]).toEqual(['/b/photos/0/match', '/b/photos/1/shirt?mark=3&part=1,2,3,4'])
    expect(issued.versionSigner(v)).toEqual({ name: 'Al', role: 'Boss' })
    expect(issued.versionSigner({})).toEqual({ name: '', role: '' })
    expect([issued.versionBranding(v, '/l').logo, issued.versionBranding({}, '/l').logo]).toEqual(['/l', ''])
    expect(issued.documentColours(v)['--band']).toBe('#445566')
    const plain = issued.documentColours({ companyCertificateTemplate: '{"paperColor":"none"}' })
    expect([plain['--paper'], plain['--band']]).toEqual(['#0E0E0E', '#0E2A24'])
    expect(issued.documentColours({ companyCertificateTemplate: '{"paperColor":"#FFFFFF"}' })['--paper']).toBe('#FFFFFF')
  })
  it('has a certificate only when the report has one', () => {
    expect(issued.versionCertificate({ report: {} }, '/b')).toBeNull()
    expect(issued.versionCertificate(v, '/b').signers[0]).toEqual({ name: 'Al', role: 'Boss', image: '/b/signature' })
    expect(issued.versionCertificate({ ...v, hasSignature: false }, '/b').signers[0].image).toBe('')
  })
})

describe('the sample shirt', () => {
  it('draws its photos and describes one shirt in both documents', () => {
    expect(samplePhoto(0, 'match')).toMatch(/^data:image\/svg/)
    expect(samplePhoto(1, 'shirt', null, [0, 0, 500, 250])).toContain(encodeURIComponent('viewBox="0 0 500 250"'))
    const a = sampleDocuments({ ...reportDefaults(), shortName: 'Ic', verifyAddress: 'https://p.co/verify/' }, 'Iconic')
    expect(a.certificate.verifyUrl).toBe('https://p.co/verify/TM-000123')
    expect(a.report.summary.some((f) => f.label === 'Physically inspected by Ic')).toBe(true)
    const b = sampleDocuments(reportDefaults(), 'Iconic')
    expect(b.certificate.verifyUrl).toBe('http://localhost/verify/TM-000123')
    expect(b.report.summary.some((f) => f.label === 'Physically inspected by Iconic')).toBe(true)
  })
})

describe('a shirt’s photos', () => {
  it('is shown by the picked photo, or the first', () => {
    companySlug.value = 'co'
    expect(shirtCover({ images: [{ id: 1 }, { id: 2, isDefault: true }] })).toBe('/api/c/co/shirt-images/2/file')
    expect(shirtCover({ images: [{ id: 1 }] })).toBe('/api/c/co/shirt-images/1/file')
    expect([shirtCover(null), shirtCover({ images: [] })]).toEqual(['', ''])
  })
  it('warns what removing one loses', () => {
    const f = { refImageId: 1, refBox: '1,1,1,1' }
    expect(removalWarning({ fingerprintStatus: 'None' }, 1)).toBe('')
    expect(removalWarning({ fingerprintStatus: 'Ready' }, 1)).toContain('No details')
    expect(removalWarning({ fingerprintStatus: 'Ready', features: [f] }, 1)).toContain('1 detail is')
    expect(removalWarning({ fingerprintStatus: 'Ready', features: [f, f] }, 1)).toContain('2 details are')
  })
  it('asks before a paid run on an old reading', async () => {
    const $q = { dialog: fakeDialog }
    const shirt = (s) => on('GET /api/shirts/1', s)
    shirt({ notes: ' ' }); expect(await checkPhotosBeforeRun($q, 1)).toBeNull(); expect(questions[0].title).toContain('What To Look For')
    shirt({}); expect(await checkPhotosBeforeRun($q, 1)).toBeNull()
    shirt({ notes: 'x' }); expect(await checkPhotosBeforeRun($q, 1)).toEqual({ reanalyse: false })
    expect(await checkPhotosBeforeRun($q, 1, true)).toEqual({ reanalyse: true })
    shirt({ notes: 'x', photosChanged: true })
    willAnswer({ ok: 'reanalyse' }, { ok: 'keep' }, 'cancel')
    expect(await checkPhotosBeforeRun($q, 1)).toEqual({ reanalyse: true })
    expect(await checkPhotosBeforeRun($q, 1)).toEqual({ reanalyse: false })
    shirt({ notes: 'x', notesChanged: true }); expect(await checkPhotosBeforeRun($q, 1)).toBeNull()
    expect(questions.at(-1).title).toBe('What To Look For Has Changed')
  })
})
