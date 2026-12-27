import { afterEach, describe, expect, it } from 'vitest'
import * as d from '../../src/utils/reportDoc.js'
import { auth } from '../../src/stores/auth.js'
import { on, refuse, sent } from '../support/server.js'

const run = (more = {}) => ({
  id: 12, companyId: 1, shirt: { title: 'Shirt', club: 'FC', season: '25/26', kitType: 'Home', squadNumber: 9 },
  report: { headline: 'H', summary: [{ point: 'p' }], events: [{ eventLabel: 'E', reasoning: 'r', confidence: 'Strong', game: 'A' }, { eventLabel: 'X', confidence: 'Excluded' }], caveats: ['c'], recommendedNextSteps: ['n'] },
  comparisons: [
    { id: 1, image: { id: 5, event: 'A' }, assessment: 'yes', verdict: 'Match', score: 4, findings: [
      { shirtFeatureId: 1, answer: 'Match', area: 'FabricPattern', category: 'SeamOrStitching', observation: 'o1', matchBox: [0, 0, 100, 100] },
      { shirtFeatureId: 2, answer: 'Match', area: 'FabricPattern', category: 'Crease', observation: 'o2', matchBox: [500, 500, 10, 10] },
      { shirtFeatureId: 3, answer: 'Match', area: 'FabricPattern', category: 'Crease', observation: 'o3' },
      { shirtFeatureId: 4, answer: 'NoMatch', area: 'FabricPattern', observation: 'o4', matchBox: [1, 1, 1, 1] }] },
    { id: 2, image: { id: 6 }, verdict: 'NotMatch', score: 0 },
  ],
  games: [{ game: 'A', verdict: 'Match', score: 4, photosCombined: 1, photosSetAside: 1, distinctiveAgreements: 2, explanation: 'x' }], ...more,
})
const company = { id: 1, slug: 'co', name: 'Co', reportTemplate: { refPrefix: 'IC-', includeCover: false, signatureStatement: 'I, {company}' }, certificateTemplate: { numberPrefix: 'CC-' } }
const picture = () => new Response('x', { headers: { 'content-type': 'image/png' } })
afterEach(() => { auth.user = null })

describe('a new report', () => {
  it('starts from the AI’s report with the strongest evidence ticked', () => {
    auth.user = { displayName: 'Al' }
    const b = d.builderFromReport(run())
    expect(b.photos.map((p) => p.include)).toEqual([true, false])
    expect(b.photos.map((p) => p.title)).toEqual(['A · Image 5', 'Image 6'])
    expect(b.events.map((e) => e.title)).toEqual(['E'])
    expect(b).toMatchObject({ headline: 'H', subtitle: 'FC · 25/26 · Home · #9', signature: { name: 'Al' }, certificate: { number: 'TM-COA-000012' } })
    expect(d.on(b.photos)).toHaveLength(1); expect(d.on(null)).toEqual([])
  })
  it('manages without one, and ticks only the first sentences of an old one', () => {
    const b = d.builderFromReport({ id: 1, shirt: {} })
    expect([b.headline, b.photos, b.events, b.caveats]).toEqual(['', [], [], []])
    const old = d.builderFromReport({ id: 1, shirt: {}, report: { conclusion: 'A. B. C. D. E. F. G.', events: [{ eventLabel: 'E' }] } })
    expect(old.summary.map((s) => s.include)).toEqual([true, true, true, true, true, true, false])
    expect(old.events[0].game).toBeNull()
  })
  it('numbers and fills in its words', () => {
    expect([d.reportRef({ id: 3 }), d.reportRef({ id: 3 }, { branding: { report: { refPrefix: 'IC-' } } })]).toEqual(['TM-000003', 'IC-000003'])
    expect(d.certificateNumber({ id: 3 }, { certificate: { numberPrefix: 'Z' } })).toBe('Z000003')
    expect(d.templateContext({ id: 3 }, null)).toMatchObject({ company: '', shirt: '', certificateNumber: '' })
    expect(d.templateContext(run(), { branding: { name: 'Co', website: 'w' }, certificate: { number: 'n' } })).toMatchObject({ company: 'Co', shirt: 'Shirt', certificateNumber: 'n', website: 'w' })
  })
})

describe('opening a report', () => {
  const url = '/api/runs/12/builder'
  it('brands and signs a new one', async () => {
    on(`GET ${url}`, undefined); on('GET /api/settings', company); on('GET /api/profile/signatures/3/file', picture())
    const profile = { useDefaultSignature: true, signatures: [{ id: 3, isDefault: true, signerName: 'Sig', signerRole: 'Boss' }] }
    const { b, isNew } = await d.loadBuilder(run(), profile)
    expect(isNew).toBe(true)
    expect(b).toMatchObject({ includeCover: false, includeMethod: true, signature: { statement: 'I, Co', name: 'Sig', role: 'Boss', savedId: 3 }, certificate: { number: 'CC-000012' }, excludedGames: [] })
    on('GET /api/profile/signatures/3/file', refuse(404))
    expect((await d.loadBuilder(run(), profile, company)).b.signature.savedId).toBeNull()
    on('GET /api/profile/signatures/3/file', picture())
    const plain = { signature: {} }
    await d.applySavedSignature(plain, { id: 3 })
    expect(plain.signature).toEqual({ image: expect.stringMatching(/^data:/), savedId: 3 })
  })
  it('finds the company, or does without', async () => {
    expect(await d.loadRunCompany({})).toBeNull()
    expect(await d.loadRunCompany(run())).toBeNull()
    on('GET /api/profile', { a: 1 }); expect(await d.loadProfile()).toEqual({ a: 1 })
  })
  it('brings old saved ones up to date', async () => {
    const load = async (saved, c = company) => { on(`GET ${url}`, { version: 1, ...saved }); return (await d.loadBuilder(run(), null, c)).b }
    const old = await load({ signature: {}, photos: [{ comparisonId: 1, score: 1 }, { comparisonId: 99 }] })
    expect(old).toMatchObject({ circleColor: '#0B7A46', shirtSection: { include: true }, signature: { savedId: null }, branding: { name: 'Co' }, photos: [{ score: 4, verdict: 'Match' }, { comparisonId: 99 }] })
    const words = await load({ certificate: { statement: 'Seen from the game(s) listed below, at the confidence level shown.' }, branding: { name: 'Mine' }, circleColor: '#ABCDEF', excludedGames: ['A'], shirtSection: { include: false } })
    expect(words).toMatchObject({ certificate: { statement: 'Seen from the game named on this certificate.', game: '' }, branding: { name: 'Mine' }, circleColor: '#ABCDEF', excludedGames: ['A'], shirtSection: { include: false } })
    expect((await load({ branding: { logo: 'L', customLogo: true } })).branding).toMatchObject({ name: 'Co', logo: 'L', customLogo: true })
    expect((await load({ branding: { customLogo: true } })).branding.logo).toBe('')
    expect((await load({ branding: { logo: 'L' } })).branding).toMatchObject({ name: 'Co', logo: '' })
  })
  it('saves, and says when it could not', async () => {
    on(`PUT ${url}`, {}); await d.saveBuilder(12, { a: 1 }); expect(sent(`PUT ${url}`)).toEqual([{ a: 1 }])
    on(`PUT ${url}`, refuse(500)); await expect(d.saveBuilder(12, {})).rejects.toThrow()
  })
  it('refreshes scores and wording but keeps what the person wrote', () => {
    d.refreshScores({}, null)
    const b = d.builderFromReport(run()); b.headline = 'Old'
    b.summary[0].text = 'mine'; b.caveats = null; b.nextSteps.push({ title: 'x' })
    d.refreshFromReport(b, run(), 'Old')
    expect([b.headline, b.summary.length, b.caveats.length, b.nextSteps.length]).toEqual(['H', 2, 1, 1])
    b.headline = 'Mine'; b.events[0].original = {}; d.refreshFromReport(b, run(), 'Old')
    expect([b.headline, b.events.length]).toEqual(['Mine', 2])
  })
})

describe('leaving a game out', () => {
  it('takes its photos and entry with it, and brings them back', () => {
    const r = run(), b = d.builderFromReport(r)
    d.setGameExcluded(b, r, 'A', true)
    expect([b.excludedGames, b.photos[0].include, b.events[0].include]).toEqual([['A'], false, false])
    expect([d.isGameExcluded(b, 'A'), d.photoExcluded(b, r, b.photos[0]), d.photoExcluded(b, r, b.photos[1]), d.eventExcluded(b, r, b.events[0])]).toEqual([true, true, false, true])
    d.setGameExcluded(b, r, 'A', false)
    expect([b.excludedGames, b.photos[0].include, b.events[0].include]).toEqual([[], true, true])
    const bare = {}; d.setGameExcluded(bare, null, 'A', true); expect(bare.excludedGames).toEqual(['A'])
    expect([d.isGameExcluded(null, 'A'), d.photoExcluded(b, null, {})]).toEqual([false, false])
  })
})

describe('what the report shows', () => {
  it('circles and lists the matching details that were kept', () => {
    const h = d.reportHelpers(run()), it1 = { comparisonId: 1 }
    expect(h.matchingDetails(1).map((f) => f.shirtFeatureId)).toEqual([1, 2, 3])
    expect([h.matchingDetails(99), h.circlesFor(99)]).toEqual([[], []])
    expect(h.finalBoxes(it1)).toHaveLength(2)
    expect(h.pickerBoxes({ ...it1, circles: [1] }).map((x) => x.tone)).toEqual(['match', 'neutral'])
    expect(h.finalBoxes({ ...it1, circles: [1] })[0].tooltip).toBe('Seam Or Stitching: o1')
    expect(h.detailsFor({ ...it1, circles: [1] }).map((f) => f.shirtFeatureId)).toEqual([1, 3])
    expect(d.reportHelpers(null).circlesFor(1)).toEqual([])
  })
  it('groups by game, best first', () => {
    const r = run({ games: [{ game: 'A', verdict: 'Match', score: 4, photosCombined: 1, photosSetAside: 1 }, { game: 'B', verdict: 'Match', score: 9 }, { game: 'D', verdict: 'NotMatch', score: 0 }] })
    const g = d.groupByGame(['D', null, 'A', 'B', 'A', 'C'], (x) => x, r)
    expect(g.map((x) => x.game)).toEqual(['B', 'A', 'C', 'Game not known', 'D'])
    expect(g[1]).toMatchObject({ label: 'Match', photoCount: 2, matchCount: 2 })
    expect(g[2]).toMatchObject({ label: 'Inconclusive', overall: null })
    expect(d.groupByGame(['A'], (x) => x, null)[0].photoCount).toBe(0)
  })
  it('gives the shirt’s facts and photos', () => {
    expect(d.shirtFacts({ shirt: { isCountry: true, club: 'England', season: ' ' } })).toEqual([{ label: 'Country', value: 'England' }])
    expect(d.shirtFacts(null)).toEqual([])
    const refs = [{ id: 1 }, { id: 2, view: 'Front' }, { id: 3, isDefault: true }]
    expect(d.shirtPhotos({ referenceImages: refs }, { shirtSection: { photoIds: [2] } })).toEqual([refs[1]])
    expect(d.shirtPhotos({ referenceImages: refs }, null)).toBe(refs)
    expect(d.shirtPhotos(null, null)).toEqual([])
    expect([refs, refs.slice(0, 2), refs.slice(0, 1), []].map((r) => d.certificateImageId({ referenceImages: r }))).toEqual([3, 2, 1, null])
    expect(d.certificateImageId(null)).toBeNull()
  })
  it('lists what is missing before it can be made', () => {
    const fields = (b, r) => d.validateBuilder(b, r).map((i) => i.field)
    expect([fields(null), fields({})]).toEqual([[], []])
    expect(fields({ signature: { include: true }, certificate: { issue: true } }, null)).toEqual(['sigName', 'sigDate', 'sigImage', 'certComments', 'certDate', 'certStatement', 'certPhoto'])
    expect(fields({ certificate: { issue: true, game: 'g', issuedOn: 'd', statement: 's' } }, { referenceImages: [{ id: 1 }] })).toEqual(['certSigned'])
    expect(fields({ signature: { include: true, name: 'a', date: 'b', image: 'c' } })).toEqual([])
  })
})
