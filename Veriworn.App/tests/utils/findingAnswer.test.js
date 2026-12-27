import { describe, expect, it } from 'vitest'
import * as a from '../../src/utils/findingAnswer.js'
import { on, sent } from '../support/server.js'

const base = '/api/comparisons/5/findings/8'
describe('answers', () => {
  it('uses the AI’s reading only when it is sure, and yours before it', () => {
    expect(a.aiAnswer({ certainty: 'High', result: 'Consistent' })).toBe('Match')
    expect(a.aiAnswer({ certainty: 'Medium', result: 'NotVisible' })).toBe('CantSee')
    expect(a.aiAnswer({ certainty: 'Low', result: 'Consistent' })).toBe('CantSee')
    expect(a.answerOf({ rejected: true, examinerAnswer: 'Match' })).toBe('CantSee')
    expect(a.answerOf({ examinerAnswer: 'Partial' })).toBe('Partial')
    expect(a.unproven({})).toBe(true)
    expect(a.answerInfo({ examinerAnswer: 'NoMatch' }).tone).toBe('mismatch')
  })
  it('saves an answer, and follows the server’s rescore', async () => {
    const f = { shirtFeatureId: 8 }, c = { id: 5 }
    on(`PUT ${base}/review`, { observation: 'o', aiObservation: 'ai', verdict: 'Match', score: 3 })
    await a.setAnswer(c, f, 'Match')
    expect(sent(`PUT ${base}/review`)).toEqual([{ rejected: false, answer: 'Match' }])
    expect([f, c]).toEqual([{ shirtFeatureId: 8, rejected: false, examinerAnswer: 'Match', answer: 'Match', observation: 'o', aiObservation: 'ai' }, { id: 5, verdict: 'Match', score: 3 }])
    on(`PUT ${base}/review`, undefined)
    await a.setAnswer(c, f, 'NoMatch')
    expect([f.answer, f.observation, c.score]).toEqual(['NoMatch', 'o', 3])
  })
  it('saves and drafts the words', async () => {
    const f = { shirtFeatureId: 8 }
    on(`PUT ${base}/text`, { featureDescription: 'd', observation: 'o', aiObservation: 'a' }); on(`POST ${base}/rewrite`, { observation: 'new' })
    await a.saveText({ id: 5 }, f, { description: 'd', observation: '' })
    expect(f).toMatchObject({ featureDescription: 'd', observation: 'o', aiObservation: 'a' })
    expect(await a.draftText({ id: 5 }, f)).toEqual({ observation: 'new' })
  })
})

describe('a photo’s details', () => {
  const list = [
    { shirtFeatureId: 3, refImageId: 1, refBox: 'b', weight: 1 }, { shirtFeatureId: 2, matchBox: 'b' }, { shirtFeatureId: 1, matchBox: 'b' }, { shirtFeatureId: 4 }, { matchBox: 'b' },
    { shirtFeatureId: 9, matchBox: 'b', certainty: 'High', result: 'Consistent' }, { shirtFeatureId: 6, matchBox: 'b', weight: -5, examinerAnswer: 'NoMatch' }, { shirtFeatureId: 7, matchBox: 'b', examinerAnswer: 'Partial' },
  ]
  it('lists matches first, then the strongest', () => {
    expect(a.photoDetails({ findings: list }).map((f) => f.shirtFeatureId)).toEqual([9, 6, 3, 1, 2, 7])
    expect(a.photoDetails(null)).toEqual([])
  })
  it('counts each answer', () => {
    const t = a.tallyOf([{ findings: list }])
    expect(t).toEqual({ match: 1, partial: 1, noMatch: 1, unverifiable: 3, total: 6 })
    expect([a.tallyRest(t), a.tallyRest(a.tallyOf(null))]).toEqual(['1 partial · 3 unverifiable', ''])
  })
  it('picks the shirt photo of the same side', () => {
    const refs = [{ id: 1, view: 'Back' }, { id: 2, view: 'Front' }, { id: 3, view: 'Front' }]
    expect(a.shirtPhotoFor({ sighting: { viewAngle: 'BackLeft' } }, refs)).toBe(1)
    expect(a.shirtPhotoFor({}, refs, { imageId: 3 })).toBe(3)
    expect(a.shirtPhotoFor({}, refs)).toBe(2)
    expect(a.shirtPhotoFor(null, [{ id: 7, view: 'Detail' }])).toBe(7)
    expect(a.shirtPhotoFor(null, null)).toBeNull()
  })
})
