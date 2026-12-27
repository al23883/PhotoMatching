import { beforeEach, describe, expect, it, vi } from 'vitest'
import { h, reactive } from 'vue'
import { QColor, QSelect } from 'quasar'
import QRCode from 'qrcode'
import * as C from '../support/components.js'
import { requests, on, refuse, sent } from '../support/server.js'
import { questions, told, willAnswer } from '../support/asked.js'
import { buttons, closed, pick, press, pressIcon, says, settle, show, signIn, text, tick, type } from '../support/page.js'

beforeEach(() => signIn())
const emitted = (w, e) => w.emitted(e)?.at(-1)
const point = (el, what, x, y, more = {}) => { const e = Object.assign(new Event(what, { bubbles: true, cancelable: true }), { clientX: x, clientY: y, pointerId: 1, button: 0, ...more }); el.dispatchEvent(e); return e }
const rect = (left, top, width, height) => ({ left, top, width, height, right: left + width, bottom: top + height })

describe('the grading scale', () => {
  const caps = ['Washed: highest possible grade is 9', 'highest possible grade is ODD', 'Other', 'highest possible grade is 10']
  it('explains each grade for this shirt', async () => {
    const w = await show(C.GradeLadder, { props: { grade: '8', caps, steps: ['Because'], explain: true } }); const rung = (n) => w.findAll('.wp-rung')[n]
    expect(w.findAll('.is-locked')).toHaveLength(2); await rung(2).trigger('click'); await settle(); expect(text()).toContain('current grade'); expect(text()).toContain('Because'); await press('Higher'); expect(text()).toContain('possible if more evidence'); await press('Higher'); expect(text()).toContain('Why it\'s locked'); expect(text()).toContain('highest possible grade is 9')
    await rung(1).trigger('click'); await settle(); expect(text()).toContain('already does better'); await press('Lower'); expect(text()).toContain('What makes a shirt fail'); w.findComponent({ name: 'QDialog' }).vm.$emit('update:modelValue', false); w.findComponent({ name: 'QDialog' }).vm.$emit('update:modelValue', true); await settle()
  })
  it('shows a shirt that failed, one not graded, and a small one', async () => {
    let w = await show(C.GradeLadder, { props: { passed: false, caps: ['This fails'], explain: true } }); await w.findAll('.wp-rung')[0].trigger('click'); await settle(); expect(text()).toContain('gets no grade, report'); w = await show(C.GradeLadder, { props: { explain: true, steps: ['s'] } }); await w.findAll('.wp-rung')[5].trigger('click'); await settle(); expect(text()).toContain('Not graded yet')
    w = await show(C.GradeLadder, { props: { compact: true, grade: 'zz' } }); await w.findAll('.wp-rung')[1].trigger('click'); expect(document.querySelector('.wp-why')).toBeNull()
  })
})

describe('reference data', () => {
  const L = '/api/admin/lookups', all = [{ id: 1, kind: 'ClubCountry', value: 'FC', color1: '#111111', used: 2, country: 'England' }, { id: 2, kind: 'ClubCountry', value: 'England', isCountry: true, color1: '#222222', color2: '#333333', sizeRecords: 4 }, { id: 4, kind: 'ClubCountry', value: 'Albania', isCountry: true }, { id: 3, kind: 'KitType', value: 'Home' }, { id: 5, kind: 'Competition', value: 'Cup' }]
  beforeEach(() => { on(`GET ${L}`, all); on('GET /api/lookups', { kitTypes: [], manufacturers: [], clubCountries: [] }) })
  it('adds and edits clubs with their colours', async () => {
    const p = reactive({ kind: 'clubs-countries' }); const w = await show({ render: () => h(C.LookupList, p) }); expect(text()).toContain('3 values'); expect(text()).toContain('#222222 / #333333'); on(`POST ${L}`, undefined); on(`PUT ${L}/1`, undefined); on(`DELETE ${L}/1`, undefined)
    await press('Add Club Or Country'); await press('Add'); expect(text()).toContain('Name is required'); await type('Name', 'New'); await type('Primary Colour', 'red'); await type('Secondary Colour', ''); expect(text()).toContain('Enter a hex colour'); await pressIcon('palette'); await says(QColor, 'update:modelValue', '#abcdef')
    const s = w.findComponent(C.LookupList).findAllComponents(QSelect).find((x) => x.props('label') === 'Country (Optional)'); s.vm.$emit('filter', 'ENG', (fn) => fn()); await settle(); expect(s.props('options')).toEqual([{ label: 'England', value: 2 }]); s.vm.$emit('filter', undefined, (fn) => fn()); await settle(); expect(s.props('options')).toHaveLength(2); await pick('Country (Optional)', 2); await press('Add'); expect(sent(`POST ${L}`)).toEqual([{ kind: 'ClubCountry', value: 'New', color1: '#ABCDEF', color2: '', isCountry: false, countryId: 2 }])
    await closed(); await pressIcon('edit', 0); await tick('This is a national team (country)', true); await press('Save'); expect(requests.some((r) => r.what.startsWith(`PUT ${L}`) || r.what.startsWith(`GET ${L}`))).toBe(true)
    await closed(); willAnswer({ ok: 1 }); const icons = () => [...document.querySelectorAll('tbody tr')].map((t) => t.textContent); await pressIcon('delete', icons().findIndex((t) => t.includes('FC'))); expect(questions.at(-1).message).toContain('2 shirt(s) use it'); expect(sent(`DELETE ${L}/1`)).toHaveLength(1); await pressIcon('delete', icons().findIndex((t) => t.includes('#222222'))); expect(told().at(-1)).toContain('4 player shirt-size')
    await type('Search clubs & countries', 'x'); p.kind = 'kit-types'; await settle(); expect(text()).toContain('1 value'); willAnswer('cancel'); await pressIcon('delete'); expect(questions.at(-1).message).toBe('Remove “Home” from the dropdown?')
  })
  it('gives a competition its country, and shows the first list for an unknown one', async () => { await show(C.LookupList, { props: { kind: 'competitions' } }); await press('Add Competition'); expect(text()).toContain('Country (Optional)'); await show(C.LookupList, { props: { kind: 'nope' } }); expect(buttons('Add Kit Type')).toHaveLength(1) })
})

const comparison = (more = {}) => reactive({ id: 5, image: { id: 9, event: 'A v B', externalKey: 'f/a.jpg' }, sighting: { shirtBox: '100,100,500,500' }, landmarkRegions: [{ key: 'k', label: 'K', box: '1,1,10,10' }, { key: 'none', label: 'N', box: '1,1,1,1' }], findings: [
  { shirtFeatureId: 1, area: 'FabricPattern', category: 'Crease', answer: 'Match', certainty: 'High', result: 'Consistent', refImageId: 3, refBox: [400, 400, 50, 50], matchBox: [300, 300, 50, 50], observation: 'o1', featureDescription: 'd1', weight: 2 },
  { shirtFeatureId: 2, area: 'RipsPullsAndHoles', category: 'DamageOrRepair', answer: 'Partial', examinerAnswer: 'Partial', refImageId: 3, refBox: '0,0,20,20', weight: 1 }, { shirtFeatureId: 3, area: null, category: 'SeamOrStitching', answer: 'NoMatch', certainty: 'High', result: 'Inconsistent', matchBox: '900,900,90,90' }], ...more })
const landmarks = { imageId: 3, regions: [{ key: 'k', box: '5,5,10,10' }] }

describe('a photo’s details', () => {
  it('pairs each with your shirt, and saves your answer', async () => {
    const c = comparison(); const w = await show(C.PhotoDetails, { props: { comparison: c, shirtLandmarks: landmarks, referenceImages: [{ id: 3, view: 'Front' }] } }); expect(w.findAll('.wp-pd-card')).toHaveLength(4); for (const t of ['1 of 3 match', 'Pattern K', 'Your shirt · whole photo', 'Match photo · look for it', 'your answer', 'Seam Or Stitching']) expect(text()).toContain(t)
    await w.find('.wp-pd-pair').trigger('click'); expect(emitted(w, 'open')).toEqual([1]); await w.findAll('.wp-pd-pair').at(-1).trigger('keydown.enter'); expect(emitted(w, 'open')).toEqual([null]); await w.findAll('.wp-pd-pair').at(-1).trigger('click'); await w.find('.wp-pd-pair').trigger('keydown.enter'); expect(emitted(w, 'open')).toEqual([1])
    on('PUT /api/comparisons/5/findings/1/review', { verdict: 'X' }); await press('No match'); expect(c.findings[0].answer).toBe('NoMatch'); await press('No match'); expect(sent('PUT /api/comparisons/5/findings/1/review')).toHaveLength(1); on('PUT /api/comparisons/5/findings/1/review', refuse(500)); await press('Match'); expect(c.findings[0].answer).toBe('NoMatch')
  })
  it('says when nothing could be read', async () => { await show(C.PhotoDetails, { props: { comparison: { id: 1, image: { id: 1 }, findings: [] } } }); expect(text()).toContain('No detail of your shirt'); const w = await show(C.PhotoDetails, { props: { comparison: comparison({ sighting: null, landmarkRegions: null }) } }); expect(w.findAll('.wp-pd-card')).toHaveLength(2) })
})

describe('zooming a photo', () => {
  const sized = (cw = 200, w = 200) => { vi.spyOn(Element.prototype, 'getBoundingClientRect').mockReturnValue(rect(0, 0, cw, cw)); for (const [k, v] of Object.entries({ clientWidth: cw, clientHeight: cw })) vi.spyOn(Element.prototype, k, 'get').mockReturnValue(v); for (const [k, v] of Object.entries({ offsetWidth: w, offsetHeight: w })) vi.spyOn(HTMLElement.prototype, k, 'get').mockReturnValue(v) }
  const level = (w) => w.find('.wp-zoom-level').text()
  it('by button, wheel, double click and drag', async () => {
    sized(); const inside = vi.fn(); const w = await show(C.ZoomPane, { slots: { default: () => h('img', { onClick: inside }) } }), el = w.find('.wp-zoom').element, img = w.find('img').element
    point(el, 'pointerdown', 0, 0); point(el, 'pointermove', 50, 50); await pressIcon('add'); expect(level(w)).toBe('150%'); await pressIcon('remove'); expect(level(w)).toBe('100%'); point(el, 'wheel', 10, 10, { deltaY: -1 }); point(el, 'wheel', 10, 10, { deltaY: 1 }); await settle(); expect(level(w)).toBe('100%'); point(el, 'dblclick', 100, 100); await settle(); expect(level(w)).toBe('300%')
    const before = w.find('.wp-zoom-inner').attributes('style'); point(el, 'pointerdown', 0, 0); point(el, 'pointermove', 1, 1); point(el, 'pointermove', 30, 30); await settle(); expect(w.find('.wp-zoom').classes()).toContain('wp-zoom--dragging'); expect(w.find('.wp-zoom-inner').attributes('style')).not.toBe(before); point(el, 'pointerup', 30, 30); img.click(); expect(inside).not.toHaveBeenCalled(); img.click(); expect(inside).toHaveBeenCalledOnce(); point(el, 'dragstart', 0, 0)
    point(el, 'dblclick', 0, 0); await settle(); expect(level(w)).toBe('100%'); await pressIcon('add'); await pressIcon('fit_screen'); expect(level(w)).toBe('100%')
  })
  it('onto one detail, and leaves the wheel to the page when it’s part of it', async () => {
    sized(200, 100); const p = reactive({ focusBox: null, fluid: true }); const w = await show({ render: () => h(C.ZoomPane, p, () => h('img')) }); const el = w.find('.wp-zoom').element; expect(point(el, 'wheel', 1, 1, { deltaY: -1 }).defaultPrevented).toBe(false); expect(point(el, 'wheel', 1, 1, { deltaY: -1, ctrlKey: true }).defaultPrevented).toBe(true); p.focusBox = [500, 500, 10, 10]; await settle(); expect(level(w)).toBe('500%'); p.focusBox = null; await settle(); expect(level(w)).toBe('100%')
  })
  it('does nothing before it has a size', async () => { const p = reactive({ focusBox: null }); const w = await show({ render: () => h(C.ZoomPane, p) }); p.focusBox = [1, 1, 1, 1]; await settle(); expect(level(w)).toBe('100%') })
})

describe('circles on a photo', () => {
  const size = (el) => { el.getBoundingClientRect = () => (el.classList.contains('wp-boxes') ? rect(0, 0, 1000, 1000) : rect(400, 400, 100, 100)) }
  const at = async (boxes, more) => { const w = await show(C.BoxOverlay, { props: { src: '/a', boxes, movable: true, resizable: true, ...more } }); size(w.find('.wp-boxes').element); w.findAll('.wp-box').forEach((b) => size(b.element)); return w }
  const drag = async (w, from, to, el = w.find('.wp-box').element) => { point(el, 'pointerdown', ...from); point(el, 'pointermove', ...to); await new Promise((r) => requestAnimationFrame(r)); point(el, 'pointermove', ...to); point(el, 'pointerup', ...to); el.click(); await settle() }
  const circle = { key: 'c', label: '1', box: [400, 400, 100, 100], shape: 'circle', tooltip: 't' }, square = { key: 's', label: '2', box: [400, 400, 100, 100] }
  it('are moved by the middle and resized by the edge', async () => {
    let w = await at([circle]); await drag(w, [450, 450], [550, 470]); expect([emitted(w, 'move'), emitted(w, 'change')]).toEqual([['c', [550, 470]], ['c', [500, 420, 100, 100]]]); expect(w.emitted('select')).toBeUndefined(); w.find('.wp-box').element.click(); expect(emitted(w, 'select')).toEqual(['c']); await drag(w, [499, 450], [549, 450]); expect(emitted(w, 'change')[1][2]).toBeGreaterThan(190)
    w = await at([square]); const last = () => emitted(w, 'change')[1]; await drag(w, [401, 401], [351, 351]); expect(last()).toEqual([350, 350, 150, 150]); await drag(w, [499, 499], [549, 549]); expect(last()).toEqual([400, 400, 150, 150]); await drag(w, [450, 450], [470, 450]); expect(emitted(w, 'move')).toEqual(['s', [470, 450]])
  })
  it('leaves a circle alone once another is taken hold of', async () => {
    const w = await at([circle, { ...square, box: [100, 100, 100, 100] }]), [a, b] = w.findAll('.wp-box').map((x) => x.element); point(a, 'pointerdown', 450, 450); point(a, 'pointermove', 550, 470); const was = a.style.left; point(b, 'pointerdown', 150, 150); await new Promise((r) => requestAnimationFrame(r)); expect(a.style.left).toBe(was)
  })
  it('show what a press would do, and ignore the rest', async () => {
    let w = await at([square]); const el = w.find('.wp-box').element, cursor = (x, y) => { point(el, 'pointermove', x, y); return el.style.cursor }; expect([cursor(450, 450), cursor(401, 401), cursor(499, 401), cursor(401, 450), cursor(450, 401)]).toEqual(['move', 'nwse-resize', 'nesw-resize', 'ew-resize', 'ns-resize'])
    point(el, 'pointerdown', 450, 450, { button: 2 }); point(el, 'pointerdown', 450, 450); point(el, 'pointermove', 451, 450); point(el, 'pointermove', 600, 600, { pointerId: 9 }); point(el, 'pointerup', 0, 0, { pointerId: 9 }); point(el, 'pointerup', 451, 450); expect(w.emitted('change')).toBeUndefined()
    w = await at([circle]); point(w.find('.wp-box').element, 'pointermove', 499, 450); expect(w.find('.wp-box').element.style.cursor).toBe('nwse-resize'); w = await at([circle], { resizable: false }); await drag(w, [499, 450], [520, 450]); expect(emitted(w, 'move')).toBeTruthy(); w = await at([{ ...circle, shape: 'marker' }]); point(w.find('.wp-box').element, 'pointermove', 1, 1); await drag(w, [450, 450], [500, 500]); expect(w.emitted('change')).toBeUndefined()
    w = await at([square]); const e2 = w.find('.wp-box').element; point(e2, 'pointerdown', 450, 450); point(e2, 'pointermove', 480, 450); point(e2, 'pointerup', 480, 450); await new Promise((r) => requestAnimationFrame(r)); expect(emitted(w, 'change')).toBeTruthy()
  })
  it('are round whatever the photo’s shape, in the colour chosen, with labels kept on it', async () => {
    const w = await at([{ ...circle, tone: 'match' }, { ...square, tone: 'match', box: [0, 10, 5, 5] }, { ...circle, key: 'top', box: [0, 0, 10, 10], active: true }, { ...circle, key: 'full', box: [0, 0, 1000, 1000] }], { ringColor: '#112233', ringWidth: 2, movable: false }); const img = w.find('img'); Object.defineProperties(img.element, { naturalWidth: { value: 200 }, naturalHeight: { value: 100 } }); await img.trigger('load'); await img.trigger('error'); expect(w.emitted('load')).toHaveLength(2); await settle()
    const s = w.find('.wp-box').element.style; expect(parseFloat(s.height)).toBeCloseTo(parseFloat(s.width) * 2); expect(s.borderColor).toBe('rgb(17, 34, 51)'); expect(w.findAll('.wp-box-tag').map((t) => t.classes().join(' '))).toEqual(['wp-box-tag', 'wp-box-tag inside', 'wp-box-tag inside', 'wp-box-tag within']); await at([{ ...circle, tone: 'match' }], { ringColor: '#FFFFFF', dimmed: true })
  })
  it('are drawn', async () => {
    const p = reactive({ src: '/a', drawing: true, drawTone: 'match' }), draw = vi.fn(); const w = await show({ render: () => h(C.BoxOverlay, { ...p, onDraw: draw }) }); size(w.find('.wp-boxes').element); const sheet = w.find('.wp-box-sheet').element; point(sheet, 'pointerdown', 1, 1, { button: 1 }); point(sheet, 'pointermove', 1, 1); point(sheet, 'pointerup', 1, 1); expect(draw).not.toHaveBeenCalled()
    point(sheet, 'pointerdown', 500, 500); point(sheet, 'pointermove', 501, 500); point(sheet, 'pointerup', 501, 500); expect(draw).toHaveBeenLastCalledWith([470, 470, 60, 60]); point(sheet, 'pointerdown', 500, 500); point(sheet, 'pointermove', 565, 500); await settle(); expect(w.find('.wp-box--match').exists()).toBe(true); point(sheet, 'pointerup', 565, 500); expect(draw).toHaveBeenLastCalledWith([450, 450, 100, 100]); point(sheet, 'pointerdown', 500, 500); point(sheet, 'pointercancel', 500, 500); point(sheet, 'pointerdown', 5, 5); p.drawing = false; await settle(); expect(draw).toHaveBeenCalledTimes(2)
  })
})

describe('close-ups', () => {
  const c = comparison(), found = c.findings.map((f, i) => (i === 1 ? { ...f, answer: 'Match', matchBox: [600, 600, 20, 20], refBox: [600, 600, 20, 20], weight: 1 } : f)), base = { imageId: 9, findings: found, landmarkRegions: c.landmarkRegions, shirtLandmarks: landmarks }
  it('shows and picks pairs for the report', async () => {
    let w = await show(C.CloseUpGallery, { props: { ...base, selectable: true, reviewable: true, movable: true, moves: { 'f-1:ref:1': [100, 100], 'f-1:match:1': null } } }); expect(w.findAll('.wp-closeup-pair')).toHaveLength(3); w.findAllComponents({ name: 'QCheckbox' })[0].vm.$emit('update:modelValue', true); expect(emitted(w, 'toggle')).toEqual(['lm-k', ['f-1', 'f-2']]); await press('Not right'); expect(emitted(w, 'reject')).toEqual([1]); await press('Reset Circles'); expect(w.emitted('move')).toEqual([['f-1:ref:1', null], ['f-1:match:1', null]])
    const o = w.findAllComponents(C.BoxOverlay); o[2].vm.$emit('move', 1, [5, 5]); o[3].vm.$emit('move', 1, [6, 6]); expect(w.emitted('move').slice(2)).toEqual([['f-1:ref:1', [5, 5]], ['f-1:match:1', [6, 6]]]); w = await show(C.CloseUpGallery, { props: { ...base, selected: ['lm-k'], selectable: true, zoomable: true } }); expect(w.findAll('.wp-closeup-card--on')).toHaveLength(1); expect(w.findAllComponents(C.ZoomPane)).toHaveLength(6)
  })
  it('shows only the details in the report', async () => { let w = await show(C.CloseUpGallery, { props: { ...base, report: true, compact: true } }); expect(w.findAll('.wp-closeup-pair')).toHaveLength(2); w = await show(C.CloseUpGallery, { props: { ...base, report: true, only: ['lm-k'], movable: true } }); expect(w.findComponent(C.BoxOverlay).props('boxes')).toEqual([]); w.findAllComponents(C.BoxOverlay).forEach((b) => b.vm.$emit('move', 1, null)); expect((await show(C.CloseUpGallery, { props: { imageId: 1 } })).find('.wp-closeups').exists()).toBe(false) })
})

describe('the closest match', () => {
  const f = (id, area, answer, more) => ({ shirtFeatureId: id, area, answer, category: 'Crease', certainty: 'High', matchBox: [1, 1, 9, 9], refImageId: 3, refBox: [1, 1, 9, 9], observation: id % 2 ? 'seen' : '', featureDescription: `d${id}`, ...more }), photo = (id, event, findings, more) => ({ id, image: { id: id + 100, event, externalKey: `x/${id}.jpg` }, findings, ...more })
  const games = () => reactive([photo(1, 'A', [f(1, 'FabricPattern', 'Match'), f(2, 'RipsPullsAndHoles', 'Match'), f(8, 'MudAndStains', 'Partial')]), photo(2, 'A', [f(1, 'FabricPattern', 'NoMatch')]), photo(3, 'B', [f(1, 'FabricPattern', 'Match'), f(2, 'RipsPullsAndHoles', 'NoMatch')], { scoringExplanation: 'Not used: the sleeve length differs' }), photo(4, 'C', [f(1, 'FabricPattern', 'NoMatch')]), photo(5, 'D', [f(1, 'FabricPattern', 'NoMatch'), f(2, 'RipsPullsAndHoles', 'NoMatch')], { image: { id: 1, event: 'D' } }), photo(6, 'E', []), photo(7, 'F', [f(1, 'FabricPattern', 'Match'), f(3, 'RipsPullsAndHoles', 'Match'), f(4, 'NameAndNumberPrint', 'NoMatch'), f(5, 'DamagedOrPeelingPrint', 'NoMatch')]), photo(9, 'E', [], { scoringExplanation: 'Not used: only one of the shirts has a Remembrance poppy' })])
  it('ranks the games and opens their photos', async () => {
    const w = await show(C.ClosestMatch, { props: { comparisons: games(), referenceImages: [{ id: 3, view: 'Front' }] } }); for (const t of ['Candidate match', 'look', 'Sleeve length differs', 'discounted']) expect(text()).toContain(t); await press('Show all 6 games'); for (const g of w.findAll('.wp-cm-head')) await g.trigger('click'); await settle(); for (const t of ['2 unique features match', '1 unique feature doesn\'t match', '2 unique features don\'t match', 'No unique feature could be matched', 'Counts as a match', 'different shirt: not counted']) expect(text()).toContain(t)
    const cmp = () => w.findComponent(C.MatchCompare); await press('Compare with my shirt'); expect(cmp().props('comparison').id).toBe(1); cmp().vm.$emit('close'); await settle(); expect(cmp().props('comparison')).toBeNull(); w.findAllComponents(C.BoxOverlay).find((b) => b.element.closest('.wp-cm-photo')).vm.$emit('select', 2); await settle(); expect(cmp().props('initialFeature')).toBe(2); await w.find('.wp-cm-photo').trigger('click'); await w.find('.wp-cm-photo').trigger('keydown.enter'); w.findComponent(C.PhotoDetails).vm.$emit('open', 1); await settle(); expect(cmp().props('initialFeature')).toBe(1)
    cmp().vm.$emit('close'); await settle(); await w.findAll('.wp-cm-head')[0].trigger('click'); await press('Show fewer games'); await press('Details'); expect(text()).toContain('Matches in 1 photo'); await press('Details', 3); w.findAllComponents({ name: 'QDialog' }).forEach((d) => d.vm.$emit('update:modelValue', false)); await settle()
  })
  it('says when nothing has been checked', async () => { await show(C.ClosestMatch); expect(text()).toContain('No photo has been checked') })
})

describe('the AI log', () => {
  const row = (id, more) => ({ id, stage: 'scan', turn: 0, callId: 'c', kind: 'message', costUsd: 0.5, startedUtc: '2026-01-01', durationMs: 1500, model: 'claude-x', runId: 4, sourceImageId: 5, ...more }), A = 'GET /api/ai-logs'
  it('lists requests and shows what was sent and came back', async () => {
    on(A, { total: 3, inputTokens: 2e6, outputTokens: 1500, costUsd: 2, errors: 1, items: [row(1), row(2, { turn: 1, error: 'Bad', durationMs: 90000, sightingId: 6, comparisonId: 7 })] }); const w = await show(C.AiLogDialog, { props: { filter: { shirtId: 3, runId: null }, title: 'T' } }); for (const t of ['2.00M', '1.5k', '$2.00', '1 failed', 'newest 2', 'turn 2', '1.5 min', 'Run #4', 'Sighting #6', 'Comparison #7']) expect(text()).toContain(t); expect(requests[0].url).toBe('/api/ai-logs?shirtId=3')
    on(`${A}/1`, { summary: row(1, { stopReason: 'end', inputTokens: 5 }), messageId: 'm', batchId: 'b', itemId: 'i', requestJson: JSON.stringify({ system: 'SYS', messages: [{ role: 'user', content: [{ type: 'text', text: 'ask' }] }, { role: 'assistant' }] }), responseJson: '{"content":[{"type":"text","text":"reply"}]}' }); document.querySelector('.wp-ailog-row').click(); await settle(); for (const t of ['SYS', 'ask', 'reply', 'AI (earlier turn)', 'stop: end', 'b / i']) expect(text()).toContain(t)
    document.execCommand = () => true; await press('Request JSON'); await press('Copy'); expect(told()).toEqual(['Copied']); await press('Response JSON'); await press('Copy'); expect(text()).toContain('"reply"'); await press('open results'); expect(w.emitted('close')).toBeTruthy(); await pick('Stage', 'scan'); expect(requests.at(-1).url).toContain('stage=scan'); await pressIcon('refresh')
  })
  it('manages without an answer', async () => {
    on(A, { total: 1, items: [row(1, { kind: 'batch', model: null, error: 'x' })] }); on(`${A}/1`, { summary: row(1, { error: 'Broke' }), requestJson: '{bad', responseJson: null }); const p = reactive({ filter: { runId: 4, sourceImageId: 5 } }), shut = vi.fn(); const w = await show({ render: () => h(C.AiLogDialog, { ...p, onClose: shut }) }); expect(text()).toContain('batch'); document.querySelector('.wp-ailog-row').click(); await settle(); expect(text()).toContain('the request failed'); await press('Response JSON'); expect(text()).toContain('(none)'); await press('Request JSON'); expect(text()).toContain('{bad'); await pressIcon('close'); w.findComponent({ name: 'QDialog' }).vm.$emit('update:modelValue', false); w.findComponent({ name: 'QDialog' }).vm.$emit('update:modelValue', true); expect(shut).toHaveBeenCalledTimes(2)
    on(`${A}/1`, { summary: row(1) }); await press('Conversation'); document.querySelector('.wp-ailog-row').click(); await settle(); expect(text()).toContain('No response.'); on(A, { total: 0, items: [] }); p.filter = { shirtId: 1 }; await settle(); expect(text()).toContain('No AI requests logged'); p.filter = null; await settle(); const n = requests.length; w.findComponent(C.AiLogDialog).vm.$.setupState.stage = 'scan'; await settle(); expect(requests).toHaveLength(n)
  })
})

describe('the certificate', () => {
  const data = { grade: '10★', gradeName: 'Iconic', gradeSummary: 's', signatureBadge: 'Authentic', player: 'Sam', shirtLine: ['FC', '–', '', 'Home'], matchedGame: 'A v B', matchDate: '17 May', signature: 'Authentic', issuedOn: '2026-05-17', reference: 'R1', version: 2, verifyUrl: 'https://p.co/verify/R1', signers: [{ name: 'Al Bee', role: 'Boss', image: '/sig' }, { name: 'Cher' }, null] }
  it('prints the facts, with the signature in its own ink', async () => {
    let img; vi.stubGlobal('Image', class { naturalWidth = 2; naturalHeight = 1; constructor() { img = this } }); vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue({ drawImage() {}, getImageData: () => ({ data: [255, 255, 255, 255, 0, 0, 0, 255] }), putImageData() {} }); const w = await show(C.GradedCertificate, { props: { data, branding: { name: 'Co', logo: '/l', primary: '#112233', certificate: { headingFont: 'H', bodyFont: 'B', partnerLine: 'P', paperColor: 'x', inkColor: 'x' }, report: {} } } }); await vi.waitFor(() => expect(w.findAll('img[src^="data:image/png"]').length).toBeGreaterThan(0))
    for (const t of ['17 May 2026', 'FC · Home', 'A v B · 17 May', 'R1 · v.2', 'p.co/verify', 'Signature: Authentic', 'Cher']) expect(text()).toContain(t); img.onload(); await settle(); expect(w.find('.wp-gc-sigimg').attributes('src')).toMatch(/^data:/); HTMLCanvasElement.prototype.getContext.mockReturnValue(null); img.onload(); expect(w.vm.$.exposed.pages()).toHaveLength(2)
  })
  it('manages with a draft', async () => {
    await show(C.GradedCertificate, { props: { data: { grade: 'Authentic', signatureGrade: true, shirtLine: 'Line', issuedOn: 'Not yet', signers: [{ name: 'Al Bee' }] }, branding: { website: 'https://c.co', certificate: { verifyLead: '', questionsLine: '' } } } }); for (const t of ['Signature grade', 'Draft', 'Line', 'Not matched', 'A. Bee', 'QR code added when issued', 'c.co/verify']) expect(text()).toContain(t); vi.spyOn(QRCode, 'toDataURL').mockRejectedValue(new Error()); const p = reactive({ data: { verifyUrl: 'javascript:alert(1)' }, logoUrl: '/l' }); const w = await show({ render: () => h(C.GradedCertificate, p) }); expect(w.find('.wp-gc-vurl').attributes('href')).toBe(''); p.data = { verifyUrl: 'https://p.co/x' }; await settle(); expect(w.find('.wp-gc-qrbig img').exists()).toBe(false); expect(w.find('.wp-gc-vurl').text()).toBe('p.co/x')
  })
})
