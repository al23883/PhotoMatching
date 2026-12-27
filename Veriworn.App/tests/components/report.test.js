import { beforeEach, describe, expect, it, vi } from 'vitest'
import { h, reactive } from 'vue'
import * as C from '../support/components.js'
import { on, refuse, requests, sent } from '../support/server.js'
import { told } from '../support/asked.js'
import { pdfWill, resetPdf, saved } from '../support/fakePdf.js'
import { buttons, press, says, settle, show, signIn, text } from '../support/page.js'
import { draftReport, fact, gradingReport, issuedVersion, shirtReport, widthOf } from '../support/samples.js'

vi.mock('../../src/utils/pdf.js', () => import('../support/fakePdf.js'))
const qr = vi.hoisted(() => ({ fail: false }))
vi.mock('qrcode', () => ({ default: { toDataURL: async () => { if (qr.fail) throw new Error(); return 'data:image/png;base64,eA==' } } }))
beforeEach(() => { signIn(); resetPdf(); qr.fail = false; on('POST /api/shirts/4/activity', undefined); on('GET /api/settings', { id: 1, name: 'Co' }) })
const srcs = () => [...document.querySelectorAll('.wp-ar img')].map((i) => i.getAttribute('src'))

describe('the authentication report', () => {
  const see = (report, props = {}) => show(C.AuthenticationReport, { props: { report, ...props } })
  it('sets out the grade, the shirt and the evidence', async () => {
    const w = await see(gradingReport(), { version: 2, shirtTitle: 'T', companyName: 'Co', signerName: 'Al Bee', signerRole: 'Owner', signatureUrl: '/sig', logoUrl: '/logo', branding: { name: 'Brand', website: 'https://b.co/', primary: '#112233', report: { showWatermark: true, headingFont: 'Arial', bodyFont: 'Arial', coSignerName: 'Cy Dee', coSignerRole: 'Judge' } } })
    for (const t of ['VW-1 · v.2', 'Issued 1 May 2026', 'Passed authentication', 'Signature: Authentic', 'v.test', 'SAM LEE', 'FC · 24/25 Home shirt · LEE 9', 'C. Dee', 'Judge', 'Sample', 'Photo match: A v B', 'Name: does not match', 'Lower', 'Physical inspection', 'Letter', 'Patch', 'Brand · b.co', 'This shirt', 'H1']) expect(text().toUpperCase()).toContain(t.toUpperCase()); expect(document.querySelector('.wp-ar-qr').src).toContain('data:')
    expect(w.vm.$.exposed.pages().length).toBeGreaterThan(2); expect(srcs().some((s) => s.includes('/api/c/co/crop?kind=shirt&id=6'))).toBe(true); const pics = w.findAll('.wp-ar-picwrap img'); Object.defineProperties(pics[1].element, { naturalWidth: { value: 200 }, naturalHeight: { value: 100 } }); await pics[1].trigger('load'); await pics[0].trigger('load'); expect(w.findAll('.wp-ar-ring')).toHaveLength(1); await pics[0].trigger('error'); expect(text()).toContain('Photo no longer available')
  })
  it('uses the public page’s own pictures', async () => { const photoSrc = vi.fn((n, side) => `/p/${n}/${side}`); await see(gradingReport({ manualEvidence: [{ fileId: 3 }] }), { photoSrc }); expect(srcs()).toContain('/p/0/hero'); expect(srcs()).toContain('/p/0/match'); expect(srcs()).toContain('/p/0/manual') })
  it('only links to web addresses', async () => {
    const link = (url) => gradingReport({ photosAsLinks: true, evidence: [{ sourceImageId: 1, game: 'A v B', credit: 'Getty', result: 'Match', url, marks: [] }], manualEvidence: [{ url, caption: 'Cap' }, { url }], summary: [fact('Verify online', url)] })
    await see(link('https://p.test/1')); expect(document.querySelectorAll('.wp-ar a[href="https://p.test/1"]')).toHaveLength(4); expect(text()).toContain('Match photo: Getty'); for (const bad of ['javascript:alert(1)', 'data:text/html,x', '']) { await see(link(bad)); expect(document.querySelectorAll('.wp-ar a')).toHaveLength(0); expect(text()).toContain('No link entered') }
  })
  it('explains a shirt without photos', async () => {
    const none = { evidence: [], summary: [fact('Provenance', 'Letter'), fact('Season', '24/25'), fact('Kit', 'Home'), fact('Manufacturer', 'Umbro'), fact('Size', 'L')], keyEvidence: null, inspection: null, provenanceNotes: null, knownDifferences: null, signature: 'No signature' }
    for (const [more, words] of [[{ grade: '9' }, 'We couldn\'t find published photos'], [{ grade: 'Authentic' }, 'graded Authentic'], [{ passed: false, grade: null, evidenceIntro: 'Why not' }, 'Failed: no grade'], [{ signatureGrade: true, passed: true }, 'signature-only check'], [{ grade: null, gradeName: null, passed: null }, 'Not graded yet'], [{ passed: false, gradeName: null, manual: true, manualReason: ['Bad print'], grade: null, evidenceIntro: null }, 'Why it failed'],
      [{ manual: true, grade: '8', manualReason: ['Because. '.repeat(400), 'x'.repeat(3000)], manualEvidence: [{ fileId: 1, caption: 'One' }, { fileId: 2 }, { fileId: 3, caption: 'c' }, { url: 'https://a.co' }] }, 'documents supplied']]) { await see(gradingReport({ ...none, ...more })); expect(text()).toContain(words) }
    document.querySelector('.wp-ar-picwrap img').dispatchEvent(new Event('error')); await settle(); expect(text()).toContain('no longer available'); expect(text()).toContain('(continued)'); await see(gradingReport({ ...none, grade: '9', summary: [fact('Provenance', 'None')] })); expect(text()).toContain('physical inspection below.'); await see(gradingReport({ ...none, manual: true, grade: '8', summary: null })); expect(text()).toContain('Draft')
  })
  it('gives an opinion, and copes with older reports', async () => {
    qr.fail = true; await see(gradingReport({ kind: 'QuickOpinion', headline: '', evidence: null, shirtImageId: null, inspection: [], provenanceNotes: [], knownDifferences: [] }), { shirtTitle: 'T' }); expect(text()).toContain('Written opinion only'); expect(text()).toContain('QR code added when issued')
    const many = Array.from({ length: 40 }, (_, i) => ({ check: `c${i}`, result: 'r', found: 'f'.repeat(200), ok: true })), e = gradingReport().evidence; await see(gradingReport({ shirtImageId: null, inspection: many, summary: [fact('Report reference', 'Assigned when issued'), fact('Date issued', 'Not yet issued'), fact('Authenticated by', 'Not yet signed'), fact('Name and number on back', 'None')], evidence: [...e, ...e.map((x) => ({ ...x, game: 'E v F' }))] }), { photoSrc: (n, s) => `/p/${n}/${s}` }); expect(text()).toContain('Authenticator'); expect(srcs()).toContain('/p/0/shirt'); expect(text()).toContain('continued'); await see(gradingReport({ shirtImageId: null, evidence: [{ sourceImageId: 1, game: 'A', marks: null }], summary: [fact('Authenticated by', 'Al'), fact('Season', '24')] })); expect(text()).toContain('Your photo')
  })
})

describe('previews', () => {
  it('fit the page', async () => {
    const to = widthOf(vi, 400); let w = await show(C.ReportPreview, { props: { firstPage: true }, attrs: { report: gradingReport() } }); const zoom = () => w.findComponent(C.AuthenticationReport).vm.$attrs.style.zoom; expect(zoom()).toBe(400 / 794); to(800); await settle(); expect(zoom()).toBe(1); to(0)
    const data = { grade: '10★', signers: [], shirtLine: [] }, now = widthOf(vi, 400); w = await show(C.CertificatePreview, { props: { data } }); expect(w.find('.is-side').exists()).toBe(false); now(1000); await settle(); expect(w.find('.is-side').exists()).toBe(true); now(0); widthOf(vi, 0); w = await show(C.CertificatePreview, { props: { data } }); expect(w.find('.wp-certfit-sides').exists()).toBe(false)
  })
  it('draws the picture on the sign-in page', async () => { const w = await show(C.MatchPicture); for (const t of ['Match photo', 'Your shirt', 'Mud stain']) expect(text()).toContain(t); expect(w.html()).not.toContain('NaN') })
  it('points at a screenshot', async () => {
    const at = [[10, 10, 5, 5], [10, 90, 5, 9], [30, 1, 5, 98], [1, 1, 5, 98], [1, 1, 98, 98]], screen = { key: 'k', title: 'T', image: '/i.png', points: at.map((a, i) => ({ at: a, title: `P${i}` })) }, p = reactive({ screen, active: null }), picked = vi.fn(); const w = await show({ render: () => h(C.GuideShot, { ...p, onPick: picked }) }); expect(w.findAll('.wp-gs-outline')).toHaveLength(5); await press('2: P1'); expect(picked).toHaveBeenCalledWith(1)
    const sides = []; for (let i = 0; i < 5; i++) { p.active = i; await settle(); sides.push(w.find('.wp-gs-arrow').classes().at(-1)) } expect(sides).toEqual(['is-below', 'is-above', 'is-left', 'is-right', 'is-below']); const { sm } = w.vm.$q.screen.lt; w.vm.$q.screen.lt.sm = true; for (let i = 0; i < 5; i++) { p.active = i; await settle() } expect(w.find('.wp-gs-pan').attributes('style')).toContain('scale(2.3)'); w.vm.$q.screen.lt.sm = sm
  })
})

describe('downloading a version', () => {
  const see = async () => { const w = await show(C.VersionPdf); return (more) => w.vm.$.exposed.download({ v: issuedVersion(), kind: 'report', base: '/b', logoUrl: '/l', title: 'My Shirt', ...more }) }
  it('makes the report or certificate', async () => { const get = await see(); const first = get(); expect(await get()).toBe(false); expect(await first).toBe(true); expect(await get({ kind: 'certificate' })).toBe(true); expect(await get({ v: issuedVersion({ hasSignature: false, companyHasLogo: false }) })).toBe(true); expect(saved).toEqual(['My Shirt - Authentication Report VW-1 v2.pdf', 'My Shirt - Certificate Of Authenticity VW-1 v2.pdf', 'My Shirt - Authentication Report VW-1 v2.pdf']) })
  it('says when it can’t', async () => { const get = await see(); expect(await get({ kind: 'certificate', v: issuedVersion({ report: gradingReport({ passed: false }) }) })).toBe(false); expect(told()[0]).toContain('issued without one'); pdfWill.fail = true; expect(await get()).toBe(false); expect(told()[1]).toContain('No room') })
})

describe('the issued documents', () => {
  const copies = (works) => { document.execCommand = () => works; Object.defineProperty(navigator, 'clipboard', { value: { writeText: async () => { if (!works) throw new Error() } }, configurable: true }) }
  it('gives the links and downloads', async () => {
    const said = { onDownloadCertificate: vi.fn(), onDownloadReport: vi.fn() }; await show(C.IssuedDocuments, { props: { report: shirtReport({ draftDiffersFromIssued: true }) }, ...said }); for (const t of ['Issued as VW-1 · v.2', 'Review decision: Checked', 'has changed since', 'v.test/verify/VW-1#certificate']) expect(text()).toContain(t); copies(true); await press('Copy the link: Authentication report'); expect(told().at(-1)).toBe('Link copied.'); copies(false); await press('Copy the link: Authentication report'); expect(told().at(-1)).toContain('Couldn’t copy'); await press('Download the PDF: Certificate of authenticity'); await press('Download the PDF: Authentication report'); expect(said.onDownloadCertificate).toHaveBeenCalled(); expect(said.onDownloadReport).toHaveBeenCalled()
    await show(C.IssuedDocuments, { props: { report: shirtReport({ issued: gradingReport({ kind: 'QuickOpinion', summary: [] }), history: [], signerRole: '', reviewNote: '' }) } }); expect(buttons('Download the PDF: Certificate of authenticity')).toHaveLength(0); expect(text()).toContain('localhost/verify/VW-1#report')
  })
  it('downloads versions issued before', async () => {
    const V = 'GET /api/shirts/4/report/versions/1'; on(V, issuedVersion({ issue: 1 })); await show(C.PreviousVersions, { props: { report: shirtReport() } }); await press(/Previous versions/); await press('Download the v.1 certificate'); await vi.waitFor(() => expect(saved).toHaveLength(1)); await settle(); const both = [press('Download the v.1 report'), press('Download the v.1 report')]; await Promise.all(both); await vi.waitFor(() => expect(saved).toHaveLength(2)); await settle(); expect(sent('POST /api/shirts/4/activity').map((a) => a.activity)).toEqual(['CertificateDownloaded', 'ReportDownloaded']); on(V, refuse(404, 'Gone')); await press('Download the v.1 report'); expect(told()).toContain('Gone'); expect(requests.filter((r) => r.what === V)).toHaveLength(3)
  })
  it('congratulates, with the link', async () => {
    const said = { onDownloadCertificate: vi.fn(), onDownloadReport: vi.fn(), 'onUpdate:modelValue': vi.fn() }; await show(C.IssuedDialog, { props: { modelValue: true, report: shirtReport(), certificate: { grade: '9', signers: [], shirtLine: [] } }, ...said }); expect(text()).toContain('Report and certificate issued'); await press('Certificate PDF'); await press('Report PDF'); expect(said.onDownloadCertificate).toHaveBeenCalled(); expect(said.onDownloadReport).toHaveBeenCalled(); copies(false); await press('Copy Link'); expect(told().at(-1)).toContain('Couldn’t copy the link'); copies(true); vi.useFakeTimers(); await press('Copy Link'); expect(text()).toContain('Link Copied'); await vi.advanceTimersByTimeAsync(2600); await settle(); expect(text()).not.toContain('Link Copied'); await press('Done'); await vi.advanceTimersByTimeAsync(500); expect(said['onUpdate:modelValue']).toHaveBeenCalledWith(false)
    vi.useRealTimers(); await show(C.IssuedDialog, { props: { modelValue: true, report: shirtReport() } }); expect(text()).toContain('Report issued')
  })
})

const R = 'GET /api/shirts/4/report', sigs = { signatures: [{ id: 1, label: 'Full', signerName: 'Al', signerRole: 'Boss', isDefault: true }, { id: 2, label: 'Short' }] }
describe('the documents step', () => {
  const see = async (r) => { on(R, r); const changed = vi.fn(); const w = await show(C.ShirtDocumentsStep, { props: { shirtId: 4 }, onChanged: changed }); await settle(); return { w, changed } }
  it('issues, then downloads both documents', async () => {
    widthOf(vi, 1000); on('GET /api/profile', sigs); on('POST /api/shirts/4/report/issue', shirtReport()); const { w, changed } = await see(draftReport()); expect(text()).toContain('issues both together'); expect(buttons('Download Certificate')[0].disabled).toBe(true); await w.vm.$.setupState.download(); expect(saved).toEqual([]); await press('Sign Off & Issue Both'); await press('Issue'); expect(sent('POST /api/shirts/4/report/issue')[0].signatureId).toBe(1); expect(text()).toContain('Report and certificate issued'); expect(changed).toHaveBeenCalledTimes(2)
    await says(C.IssuedDialog, 'update:modelValue', false); await says(C.IssuedDialog, 'update:modelValue', true); await says(C.IssuedDialog, 'download-certificate'); await vi.waitFor(() => expect(saved).toEqual(['My Shirt - Certificate Of Authenticity VW-1 v2.pdf'])); await says(C.IssuedDialog, 'download-report'); await vi.waitFor(() => expect(saved).toHaveLength(2)); await settle(); await says(C.IssuedDocuments, 'download-report'); await vi.waitFor(() => expect(saved).toHaveLength(3)); pdfWill.fail = true; await press('Download Certificate'); await vi.waitFor(() => expect(told().at(-1)).toContain('Couldn\'t make the certificate'))
  })
  it('says why there is no certificate, or that it’s out of date', async () => { on('GET /api/settings', refuse(500)); await see(draftReport({ draft: gradingReport({ passed: false }) })); expect(text()).toContain('failed authentication'); await see(shirtReport({ draftDiffersFromIssued: true, hasSignature: false })); expect(text()).toContain('Until then, v.2 is the one customers see') })
})

describe('the report page', () => {
  const see = async (r, props = {}) => { on(R, r); const w = await show(C.ShirtReportPage, { props: { id: '4', ...props } }); await settle(); return w }
  it('shows the issued report or the draft', async () => {
    const w = await see(shirtReport({ draftDiffersFromIssued: true })); for (const t of ['Issued as VW-1, v.2', 'has changed since it was issued', 'Version history (2', 'Review decision: Checked']) expect(text()).toContain(t); expect(buttons('Download PDF')[0].disabled).toBe(true); await w.vm.$.setupState.download(); await press('Issued'); await press('Download PDF'); await vi.waitFor(() => expect(saved).toEqual(['My Shirt - Authentication Report VW-1 v2.pdf'])); await vi.waitFor(() => expect(text()).not.toContain('Making the PDF')); pdfWill.fail = true; await press('Download PDF'); await vi.waitFor(() => expect(told().at(-1)).toContain('Couldn\'t make the PDF'))
    await see(draftReport({ blockers: ['Answer more'], hologramMissing: true, companyHasLogo: false })); expect(text()).toContain('Answer more'); expect(buttons('Sign Off & Issue Both')[0].disabled).toBe(true); expect(text()).toContain('Draft. Photos analysed: 9'); expect(await w.vm.$.exposed).toBeTruthy()
  })
  it('signs off and issues', async () => {
    const I = 'POST /api/shirts/4/report/issue'; on('GET /api/profile', { signatures: null }); const w = await see(draftReport({ draft: gradingReport({ kind: 'QuickOpinion', gradeName: '' }) })); await press('Sign Off & Issue'); expect(text()).toContain('Add a signature in My Profile first'); expect(buttons('Issue')[0].disabled).toBe(true); on('GET /api/profile', sigs); w.vm.$.setupState.issueDialog = false; await settle(); await press('Sign Off & Issue'); on(I, refuse(400, 'Not ready')); await press('Issue'); expect(told()).toContain('Not ready'); on(I, shirtReport()); await press('Issue'); expect(told().at(-1)).toBe('Report and certificate issued as VW-1, v.2.'); await press('Re-issue Both'); expect(text()).toContain('keeps reference VW-1')
    const H = 'PUT /api/shirts/4/hologram'; await see(draftReport({ hologramMissing: true })); await says(C.HologramLocation, 'saved', shirtReport({ draftDiffersFromIssued: true })); expect(text()).toContain('has changed since'); await says(C.HologramLocation, 'saved', shirtReport()); on(H, refuse(500)); const v = await see(shirtReport()); vi.spyOn(v.findComponent(C.HologramLocation).vm.$.exposed, 'save').mockResolvedValue(false); await v.vm.$.setupState.openIssue(); v.vm.$.setupState.hologram = null; v.vm.$.setupState.r.hologramMissing = true; await v.vm.$.setupState.openIssue(); expect(v.vm.$.setupState.issueDialog).toBe(false)
  })
  it('lists links instead of photos', async () => {
    const O = 'PUT /api/shirts/4/report/options', withLinks = draftReport({ draft: gradingReport({ photosAsLinks: true }) }); on(O, withLinks); const w = await see(draftReport()); await press('Show Links'); expect(sent(O)[0]).toMatchObject({ photosAsLinks: true }); expect(sent(O)[0].links[2]).toEqual({ sourceImageId: 13, url: 'https://p.test/1' }); const input = w.findAll('input[type=url]')[0]; const enter = async (v) => { await input.setValue(v); await input.trigger('keyup.enter'); await input.trigger('blur'); await settle() }
    for (const bad of ['http://a b', 'http://']) await enter(bad); expect(sent(O)).toHaveLength(1); await enter('www.a.co/x'); expect(sent(O).at(-1).links[0].url).toBe('https://www.a.co/x'); on(O, refuse(400, 'No good')); await enter('b.co'); expect(told()).toContain('No good'); await see(draftReport({ draft: gradingReport({ photosAsLinks: true, evidence: [] }) })); expect(text()).toContain('no matched photos to link to')
  })
  it('fits inside the setup', async () => {
    const w = await see(shirtReport(), { id: 4, embedded: true }); await press('Preview Report'); expect(document.querySelector('.wp-rep-preview')).toBeTruthy(); await press('Download PDF', -1); await vi.waitFor(() => expect(saved).toHaveLength(1)); await w.vm.$.exposed.downloadIssued(); on(R, draftReport({ draft: gradingReport({ passed: false, grade: null, headline: '', gradeName: '' }), blockers: ['x'], hologramMissing: true })); const d = await show(C.ShirtReportPage, { props: { id: 4, embedded: true } }); expect(text()).toContain('Not graded yet'); await press('Preview Report'); expect(text()).toContain('Authentication report · draft'); await d.vm.$.exposed.downloadIssued(); expect(saved).toHaveLength(2)
  })
})
