import { describe, expect, it } from 'vitest'
import * as m from '../../src/utils/closestMatch.js'

let id = 0
const f = (area, answer, more = {}) => ({ area, answer, shirtFeatureId: ++id, certainty: 'Medium', featureDescription: `d${id}`, observation: `o${id}`, ...more })
const photo = (event, findings, more = {}) => ({ id: ++id, image: { event, eventDate: '2026-05-17' }, findings, ...more })
const not = (why) => ({ scoringExplanation: `Not used: ${why}` })
const SLEEVE = not('the sleeve length differs'), POPPY = not('only one of the shirts has a Remembrance poppy'), OTHER = not('the player could not be confirmed')

describe('one photo', () => {
  it('knows why a photo was set aside', () => {
    expect([m.sleeveDiffers(SLEEVE), m.sleeveDiffers({})]).toEqual([true, false])
    expect([m.poppyDiffers(POPPY), m.poppyDiffers({ ...POPPY, review: 'Confirmed' }), m.poppyDiffers({})]).toEqual([true, false, false])
    expect([m.anotherPlayer(OTHER), m.anotherPlayer(SLEEVE), m.anotherPlayer(POPPY), m.anotherPlayer({})]).toEqual([true, false, false, false])
  })
  it('meets the photo rule with two unique details, not only mud', () => {
    expect(m.photoEvidence(photo('A', [f('FabricPattern', 'Match'), f('MudAndStains', 'Match')]))).toMatchObject({ uniqueMatched: 2, nonMud: 1, mud: 1, meetsPhotoRule: true, ruledOut: false })
    expect(m.photoEvidence(photo('A', [f('MudAndStains', 'Match'), f('MudAndStains', 'Match')])).meetsPhotoRule).toBe(false)
    expect(m.photoEvidence({}).uniqueMatched).toBe(0)
  })
  it('counts places only when two agree, and ignores removed and standard details', () => {
    const place = () => f('CrestPlacement', 'Match', { alignment: true })
    expect(m.countUnique([place()])).toBe(0)
    expect(m.photoEvidence(photo('A', [place(), place(), f('KitDesign', 'Match'), f('FabricPattern', 'Match', { rejected: true })]))).toMatchObject({ uniqueMatched: 1, alignment: 2 })
  })
  it('is ruled out by a clear difference, but not by one misplaced badge', () => {
    const away = (more) => f('CrestPlacement', 'NoMatch', { alignment: true, ...more })
    const out = (fs, more) => m.photoEvidence(photo('A', fs, more)).ruledOut
    expect(out([f('FabricPattern', 'NoMatch')])).toBe(true)
    expect(out([f('FabricPattern', 'NoMatch')], { review: 'Confirmed' })).toBe(false)
    expect([out([away()]), out([away(), away()]), out([away({ examinerAnswer: 'NoMatch' })]), out([f('MudAndStains', 'NoMatch')])]).toEqual([false, true, true, false])
  })
  it('explains what does not fit', () => {
    const say = (more, washed) => m.photoInconsistencies(photo('A', more.findings || [], more), washed)
    expect(say(OTHER)).toEqual([])
    expect(say({ ...SLEEVE, review: 'Rejected' })).toEqual([])
    expect(say({ ...SLEEVE, review: 'Confirmed' })).toEqual([])
    expect(say(SLEEVE)[0]).toContain('sleeve length')
    expect(say(POPPY)[0]).toContain('poppy')
    expect(say({ findings: [f('FabricPattern', 'NoMatch', { featureDescription: 'Stripe' }), f('RipsPullsAndHoles', 'NoMatch', { featureDescription: '' })] }))
      .toEqual(['Fabric pattern doesn\'t match: Stripe', 'Rips & pulls doesn\'t match'])
    expect(m.photoInconsistencies({ missingMarks: [{ region: 'Hem', description: 'mud' }, { description: 'x' }] }, false)).toEqual(["A mark in the photo that isn't on the shirt (Hem: mud)", "A mark in the photo that isn't on the shirt (x)"])
    expect(m.photoInconsistencies({}, false)).toEqual([])
    expect(m.photoInconsistencies({ missingMarks: [{ description: 'x' }] }, true)).toEqual([])
  })
})

describe('games', () => {
  it('leaves out the photos of another shirt once one matches', () => {
    const good = photo('A', [f('FabricPattern', 'Match'), f('RipsPullsAndHoles', 'Match')]), bad = photo('A', [f('FabricPattern', 'NoMatch')])
    expect([...m.otherShirtPhotos([good, bad])]).toEqual([bad.id])
    expect(m.otherShirtPhotos([good, bad], true).size).toBe(0)
    expect([...m.otherShirtPhotos([{ ...good, review: 'Confirmed' }, bad], true)]).toEqual([bad.id])
    expect(m.otherShirtPhotos([{ ...good, review: 'Rejected' }, bad]).size).toBe(0)
  })
  it('ranks the closest first and never drops a game', () => {
    expect(m.rankGames(null)).toEqual([])
    const p = f('FabricPattern', 'Match'), r = f('RipsPullsAndHoles', 'Match')
    const games = m.rankGames([
      photo('Far', [f('FabricPattern', 'NoMatch'), f('CrestPlacement', 'CantSee')]),
      photo('Near', [p, r, f('MudAndStains', 'Partial'), f('Unknown', 'Match')], { modelConfidence: 'High' }),
      photo('Near', [{ ...p, certainty: 'High', observation: 'clear' }, { ...r, answer: 'NoMatch', shirtFeatureId: 999, alignment: true }, f('FabricPattern', 'Match', { rejected: true })], { review: 'Confirmed', modelConfidence: 'Low' }),
      photo('Aside', [p], { review: 'Rejected' }),
      photo('Auto', [p], { review: 'Rejected', reviewNote: 'Not a match automatically: x' }),
      { ...photo(null, null), image: null }, photo('Poppy', [p], POPPY),
    ])
    expect(games.map((g) => g.game).slice(0, 2)).toEqual(['Near', 'Auto'])
    expect(games.filter((g) => g.setAside).map((g) => g.game).sort()).toEqual(['Aside', 'Poppy'])
    const near = games[0]
    expect(Object.fromEntries(near.checklist.map((c) => [c.area, c.status]))).toMatchObject({ FabricPattern: 'match', RipsPullsAndHoles: 'mixed', MudAndStains: 'partial', CrestPlacement: 'unseen', FrontSponsorPlacement: 'none' })
    expect(near).toMatchObject({ confirmedPhotos: 1, photosWithMatch: 2, aiConfidence: 3 })
    expect(near.details[0]).toMatchObject({ photos: 2, best: 'High', observation: 'clear' })
    expect(games.find((g) => g.game === 'Far').checklist.find((c) => c.area === 'FabricPattern').status).toBe('nomatch')
    expect(games.find((g) => g.game === 'Game not known').date).toBeNull()
  })
  it('puts equal games in name order', () => {
    expect(m.rankGames([photo('B', []), photo('A', [])]).map((g) => g.game)).toEqual(['A', 'B'])
  })
})

describe('one mark recorded as several details', () => {
  it('counts once for the game', () => {
    const seen = (id, mark) => f('MudAndStains', 'Match', { shirtFeatureId: id, mark })
    const [g] = m.rankGames([photo('A', [seen(881, 881)]), photo('A', [seen(883, 881)])])
    expect(g).toMatchObject({ evidence: 1 }); expect(g.details).toHaveLength(1); expect(g.details[0]).toMatchObject({ id: 881, photos: 2 })
  })
})
