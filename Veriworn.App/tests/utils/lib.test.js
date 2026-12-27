import { describe, expect, it, vi } from 'vitest'
import * as lib from '../../src/utils/lib.js'
import { told } from '../support/asked.js'
import { on, refuse, sent, requests } from '../support/server.js'

describe('lists and text', () => {
  it('sorts whatever the capitals, accents or numbers', () => {
    expect(lib.alphabetical(['b', 'Á', 'a10', 'a2'])).toEqual(['Á', 'a2', 'a10', 'b'])
    expect(lib.alphabetical([{ label: 'z' }, { label: 'y' }])[0].label).toBe('y')
  })

  it('turns a paragraph into points, shortening long sentences', () => {
    expect(lib.toPoints('')).toEqual([])
    expect(lib.toPoints('One. Two.')).toEqual([{ point: 'One.', detail: '' }, { point: 'Two.', detail: '' }])
    const comma = `${'word '.repeat(12)}here, ${'more '.repeat(30)}.`
    expect(lib.toPoints(comma)[0]).toEqual({ point: `${'word '.repeat(12)}here…`, detail: comma })
    expect(lib.toPoints('word '.repeat(40))[0].point).toMatch(/word…$/)
  })

  it('names a set of photos by its folders', () => {
    expect(lib.photoSetLabel([{ top: '' }])).toBe('Uploaded photos')
    expect(lib.photoSetLabel([{ top: 'A' }, { top: 'B' }, { top: 'A' }])).toBe('A, B')
    expect(lib.photoSetLabel([{ top: 'A' }, { top: 'B' }, { top: 'C' }])).toBe('A + 2 more folders')
  })

  it('labels things, keeping words it does not know', () => {
    expect(lib.viewLabel('Left')).toBe('Left Side')
    expect(lib.viewLabel('Front')).toBe('Front')
    expect([lib.verdictColor('Match'), lib.verdictColor('x')]).toEqual(['primary', 'grey'])
    expect([lib.verdictLabel('NotMatch'), lib.verdictLabel('x')]).toEqual(['Not a match', 'x'])
    expect([lib.resultColor('Consistent'), lib.resultColor('x')]).toEqual(['positive', 'grey'])
    expect([lib.confidenceColor('Weak'), lib.confidenceColor('x')]).toEqual(['grey-7', 'grey'])
    expect([lib.answerLabel('CantSee'), lib.answerLabel('x')]).toEqual(['Unverifiable', 'x'])
    expect([lib.answerColor('Partial'), lib.answerColor('x')]).toEqual(['amber-9', 'grey'])
    expect([lib.areaLabel('MudAndStains'), lib.areaLabel('SomeArea')]).toEqual(['Mud and stains', 'Some Area'])
    expect(lib.splitWords(null)).toBe('')
    expect(lib.dialogButtons()).toMatchObject({ ok: { label: 'OK' }, cancel: { label: 'Cancel' } })
  })

  it('writes dates, or nothing', () => {
    expect(lib.fmtDate('2026-05-17T15:00:00')).toContain('17 May 2026')
    expect(lib.fmtDateSeconds('2026-05-17T15:00:09')).toContain('15:00:09')
    expect([lib.fmtDate(null), lib.fmtDateSeconds(null)]).toEqual(['', ''])
  })

  it('reads boxes only when they are whole', () => {
    expect(lib.parseBox('1,2,3,4')).toEqual([1, 2, 3, 4])
    expect([lib.parseBox(''), lib.parseBox('1,2'), lib.parseBox('1,2,3,x')]).toEqual([null, null, null])
  })

  it('names the browser tab', () => {
    lib.setTabTitle('Shirts'); expect(document.title).toBe('Shirts · veriworn')
    lib.setTabTitle(''); expect(document.title).toContain('Seen. Matched. Proven.')
  })

  it.each([['2026-08-01', '2026/27'], ['2026-03-01', '2025/26']])('starts a season in July (%s)', async (now, newest) => {
    vi.useFakeTimers({ now: new Date(now) }); vi.resetModules()
    const { seasons } = await import('../../src/utils/lib.js')
    expect(seasons).toHaveLength(30)
    expect(seasons.at(-1)).toBe(newest)
  })

  it('numbers features in order', () => {
    const run = { comparisons: [{ findings: [{ shirtFeatureId: 9 }, { shirtFeatureId: 4 }] }, {}] }
    expect(lib.runFeatureIds(null)).toEqual([])
    lib.numberFeatures([...lib.runFeatureIds(run), null])
    expect([lib.featureNo(4), lib.featureNo(9), lib.featureNo(77)]).toEqual(['#1', '#2', '#77'])
    lib.numberFeatures(null); expect(lib.featureNo(4)).toBe('#4')
  })

  it('counts only clear matches on unique details', () => {
    expect(lib.isUniqueMatch({ answer: 'Match', area: 'FabricPattern' })).toBe(true)
    for (const f of [{ answer: 'Match', area: 'KitDesign' }, { answer: 'Match', area: 'NotCompared' }, { answer: 'NoMatch' }, { answer: 'Match', rejected: true }])
      expect(lib.isUniqueMatch(f)).toBe(false)
  })
})

describe('events', () => {
  const run = { report: { events: [{ eventLabel: 'Cup final', game: 'A v B' }] }, games: [{ game: 'A v B', verdict: 'Match', score: 1 }, { game: 'C', verdict: 'Match', score: 2 }] }
  it('finds the game of an event', () => {
    expect(lib.eventGame(run, { game: 'X' })).toBe('X')
    expect(lib.eventGame(run, { original: { title: 'Cup final' } })).toBe('A v B')
    expect(lib.eventGame(run, { title: 'Cup final' })).toBe('A v B')
    expect(lib.eventGame({}, { eventLabel: 'Cup final' })).toBeNull()
  })
  it('gives its result, or else its confidence', () => {
    expect(lib.eventResult(run, { game: 'A v B' }).label).toBe('Match · 1 feature')
    expect(lib.eventResult(run, { game: 'C' }).label).toBe('Match · 2 features')
    expect(lib.eventResult(run, { game: 'none', confidence: 'Strong' })).toEqual({ label: 'Strong', color: 'positive', verdict: null })
    expect(lib.eventResult({}, { game: 'none' }).verdict).toBeNull()
    expect(lib.eventResult(null, {}).verdict).toBeNull()
  })
})

describe('cost', () => {
  it('estimates a range, scaled by the model', () => {
    expect(lib.estimateRunCost(0)).toBeNull()
    const full = lib.estimateRunCost(100, false, 'claude-opus-5-5'), half = lib.estimateRunCost(100, false), eco = lib.estimateRunCost(100, true)
    expect(full.low).toBeLessThan(full.high)
    expect(half.low).toBeCloseTo(full.low / 2)
    expect(eco.high).toBeLessThan(half.high)
    expect(lib.estimateRunCost(100, false, 'other')).toEqual(full)
    expect([lib.dollars(1.234), lib.dollars(12.6)]).toEqual(['$1.23', '$13'])
  })
})

describe('imageDataUrl', () => {
  it('reads a picture, and says when it cannot', async () => {
    on('GET /logo', new Response('abc', { headers: { 'content-type': 'image/png' } }))
    expect(await lib.imageDataUrl('/logo')).toMatch(/^data:.*base64,/)
    await expect(lib.imageDataUrl('/gone')).rejects.toThrow('404')
    vi.stubGlobal('FileReader', class { readAsDataURL() { this.error = new Error('broken'); this.onerror() } })
    await expect(lib.imageDataUrl('/logo')).rejects.toThrow('broken')
  })
})

describe('uploadPhotoSet', () => {
  const photo = (size, view) => ({ file: Object.assign(new File(['x'], 'a.jpg'), {}), size, path: 'S/G/a.jpg', view })
  const sized = (size, view) => { const p = photo(size, view); Object.defineProperty(p.file, 'size', { value: size }); return p }
  const url = '/api/libraries/7'
  it('sends photos in batches, then indexes them', async () => {
    on('POST /api/libraries/upload/start', { id: 7 }); on(`POST ${url}/files`, {}); on(`POST ${url}/index`, { photos: 3 }); on(`GET ${url}/images`, [{ view: 'Front' }])
    const seen = []
    const made = await lib.uploadPhotoSet('Set', [sized(30_000_000, 'Front'), sized(30_000_000), sized(1)], (f, m) => seen.push([f, m]))
    expect(made).toEqual({ id: 7, summary: { photos: 3 } })
    expect(sent(`POST ${url}/files`).map((f) => f.getAll('files').length)).toEqual([1, 2])
    expect(sent(`POST ${url}/files`)[0].get('views')).toBe('Front')
    expect(seen.at(-1)[0]).toBe(1)
    expect((await lib.uploadPhotoSet('Set', [sized(0)])).id).toBe(7)
  })
  it('stops when the views were not saved, and removes the half-made set', async () => {
    on('POST /api/libraries/upload/start', { id: 7 }); on(`POST ${url}/files`, {}); on(`POST ${url}/index`, {}); on(`GET ${url}/images`, [{}])
    await expect(lib.uploadPhotoSet('Set', [sized(1, 'Front')])).rejects.toThrow('weren’t saved')
    expect(told()[0]).toContain('weren’t saved')
    await vi.waitFor(() => expect(requests.some((r) => r.what === `DELETE ${url}`)).toBe(true))
  })
  it('removes nothing when it never started', async () => {
    on('POST /api/libraries/upload/start', refuse(400))
    await expect(lib.uploadPhotoSet('Set', [])).rejects.toThrow('No.')
    expect(requests).toHaveLength(1)
  })
})
