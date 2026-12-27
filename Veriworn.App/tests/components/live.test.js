import { beforeEach, expect, it, vi } from 'vitest'
import { reactive } from 'vue'
import * as C from '../support/components.js'
import { on, refuse, requests } from '../support/server.js'
import { buttons, settle, show, signIn, text } from '../support/page.js'

const box = [10, 10, 90, 90]
const f = (id, answer) => ({ shirtFeatureId: id, area: 'RipsPullsAndHoles', category: 'Crease', answer, certainty: 'High', result: 'Consistent', matchBox: box, refBox: box, refImageId: 3, featureDescription: `d${id}`, observation: 'seen' })
const photo = (id, event, findings) => ({ id, verdict: 'Match', score: 1, image: { id: id + 100, event, externalKey: `${id}.jpg` }, sighting: {}, findings })
const order = (w) => w.findAll('.wp-cm-game').map((g) => `${g.find('.wp-cm-rank').text()} ${g.find('.wp-cm-name').text().split(' ')[0].replace(/emoji.*/, '')}`)
beforeEach(() => signIn({}, { role: 'CompanyAdmin' }))

it('ranks the games so far, holding their places while one is open', async () => {
  const props = reactive({ live: true, comparisons: reactive([photo(1, 'A', [f(1, 'Match')])]), referenceImages: [{ id: 3, view: 'Front' }] }), w = await show(C.ClosestMatch, { props })
  for (const t of ['Closest Match So Far', '1 photo compared', 'Closest so far']) expect(text()).toContain(t)
  expect(text()).not.toContain('Candidate match')
  await w.find('.wp-cm-head').trigger('click')
  Object.assign(props, { comparisons: reactive([photo(1, 'A', [f(1, 'Match')]), photo(2, 'B', [f(1, 'Match'), f(2, 'Match')]), photo(3, 'C', [])]) }); await settle()
  expect(order(w)).toEqual(['2 A', '1 B', '3 C'])
  await w.find('.wp-cm-head').trigger('click'); await settle(); expect(order(w)).toEqual(['1 B', '2 A', '3 C'])
  await w.find('.wp-cm-head').trigger('click'); Object.assign(props, { live: false }); await settle()
  expect(text()).toContain('Candidate match'); expect(w.find('.wp-pd-ans').exists()).toBe(true)
})

it('shows a photo’s details without letting them be answered yet', async () => {
  const props = reactive({ live: true, comparisons: reactive([photo(1, 'A', [f(1, 'NoMatch')])]), referenceImages: [{ id: 3, view: 'Front' }] }), w = await show(C.ClosestMatch, { props })
  expect(text()).not.toContain('Closest so far')
  await w.find('.wp-cm-head').trigger('click'); expect(w.find('.wp-pd-card').exists()).toBe(true); expect(w.find('.wp-pd-ans').exists()).toBe(false)
  await w.find('.wp-cm-photo').trigger('click'); await settle(); const cmp = w.findComponent(C.MatchCompare)
  expect(text()).toContain('once the analysis finishes'); for (const b of ['Edit Text', 'Rewrite With AI', 'Redraw Circle', 'No match']) expect(buttons(b)).toHaveLength(0)
  expect(cmp.findAllComponents(C.BoxOverlay).every((b) => !b.props('movable'))).toBe(true)
  Object.assign(props, { live: false }); await settle(); expect(buttons('Edit Text')).toHaveLength(1)
})

it('opens a compared photo from the candidates, and carries on after a missed update', async () => {
  vi.useFakeTimers()
  const R = 'GET /api/runs/7', done = photo(1, 'A', [f(1, 'Match')]), cand = (id, comparisonId) => ({ sightingId: id, comparisonId, compared: !!comparisonId, image: { id, event: 'A' } })
  const run = { id: 7, status: 'Comparing', shirt: { id: 4, title: 'S' }, library: {}, comparedCount: 1, candidateCount: 2, comparisons: [], candidates: [cand(1), cand(2)], referenceImages: [{ id: 3, view: 'Front' }] }
  on(R, run); const w = await show(C.RunPage, { props: { id: '7' } }); await settle(); expect(w.findComponent(C.ClosestMatch).exists()).toBe(false)
  on(R, refuse(500)); await vi.advanceTimersByTimeAsync(3000); await settle(); expect(text()).toContain('Comparing')
  on(R, { ...run, comparisons: [done], candidates: [cand(1, 1), cand(2)] }); await vi.advanceTimersByTimeAsync(3000); await settle(); expect(text()).toContain('Closest Match So Far')
  await w.find('.wp-cand-img').trigger('click'); await settle(); const cmp = w.findAllComponents(C.MatchCompare).at(-1); expect(cmp.props('comparison').id).toBe(1); expect(cmp.props('readonly')).toBe(true)
  const st = w.vm.$.setupState, n = requests.length, both = [st.refresh(), st.refresh()]; await Promise.all(both); expect(requests.length).toBe(n + 1)
  vi.useRealTimers()
})
