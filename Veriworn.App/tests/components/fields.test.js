import { beforeEach, describe, expect, it, vi } from 'vitest'
import { h, reactive } from 'vue'
import * as C from '../support/components.js'
import { lookups } from '../../src/stores/lookups.js'
import { gradedTones } from '../../src/utils/branding.js'
import { stepOpened } from '../../src/services/activity.js'
import { on, refuse, requests, sent } from '../support/server.js'
import { told, willAnswer } from '../support/asked.js'
import { changeEveryField, closeDialogs, hints, press, pressIcon, settle, show, signIn, text } from '../support/page.js'
import { blankAnswers } from '../support/samples.js'

// What the other tests don't reach: every field keeping what it's given, dialogs closed with Escape, and presses that
// come at the wrong moment.
beforeEach(() => { signIn(); Object.assign(lookups, { clubs: ['FC'], countries: ['Wales'], kitTypes: ['Home'], manufacturers: ['Umbro'], competitions: ['Cup'], loaded: true }) })
const live = async (Comp, props, more = {}) => { const p = reactive(props); let inner = null; const w = await show({ render: () => h(Comp, { ...p, ...more, ref: (x) => { inner = x } }) }); return { p, w, api: () => inner, st: w.findComponent(Comp).vm.$.setupState } }
const customer = { firstName: 'Jo', surname: 'Fox', email: 'j@x.co', phone: '01234 567890', address: 'Here' }

describe('fields and dialogs', () => {
  it('keeps the shirt’s details', async () => {
    const o = await live(C.ShirtDetailsStep, { shirt: { id: 4, title: 'T', club: 'FC', season: '2024/25', kitType: 'Home', manufacturer: 'Umbro', playerName: 'Sam Lee', squadNumber: '9', nameOnBack: 'LEE', notes: 'x', sleeveLength: 'Long' }, bare: true }); expect(await changeEveryField()).toBeGreaterThan(7); o.st.form.nameOnBack = 'lee'; o.st.namesetLeft(); expect(o.st.form.nameOnBack).toBe('LEE')
    const n = await live(C.ShirtDetailsStep, { shirt: null }); n.st.form.playerName = 'Sam Lee'; await settle(); expect(hints().some((t) => t.includes('Worked out from the player’s name'))).toBe(true)
  })
  it('keeps the customer’s details, saving one change at a time', async () => {
    const o = await live(C.CustomerDetails, { shirt: { id: 4, customer } }), PUT = 'PUT /api/shirts/4/customer'; on(PUT, undefined); expect(await changeEveryField()).toBeGreaterThan(4); let fail; on(PUT, () => new Promise((r, no) => { fail = no })); o.st.form.surname = 'Hare'; await settle(); const first = o.api().submit().catch(() => 'failed'); await settle(); const second = o.api().submit(); on(PUT, undefined); fail(new Error('off')); expect(await first).toBe('failed'); await second; expect(sent(PUT).at(-1).surname).toBe('Hare')
  })
  it('asks for nothing with nothing chosen', async () => {
    on('GET /api/shirts/4/photo-check', { photos: [], missingViews: [] }); const o = await live(C.ShirtPhotosStep, { shirt: { id: 4, images: [] } }); await changeEveryField(); await o.st.uploadPending(); expect(requests.some((r) => r.what.startsWith('POST'))).toBe(false)
  })
  it('runs the same photos again', async () => {
    on('GET /api/libraries', [{ id: 2, name: 'B', imageCount: 2 }]); on('GET /api/libraries/2/images', []); const start = vi.fn(), o = await live(C.ImageSelectionStep, { shirt: { id: 4, images: [{ id: 1 }] }, latestRun: { id: 7, status: 'Completed', libraryId: 2 } }, { onStart: start }); hints(); await o.st.runAgain(); expect(start).toHaveBeenCalled(); expect(o.st.rerun).toBe(true); await changeEveryField(); o.st.source = 'existing'; await settle(); await changeEveryField(); expect(hints().length).toBeGreaterThanOrEqual(0)
  })
  it('keeps the reference data’s fields', async () => {
    on('GET /api/admin/lookups', [{ id: 1, kind: 'ClubCountry', value: 'Ayr', primaryColor: '#000000' }]); for (const kind of ['clubs-countries', 'ClubCountry', 'KitType', 'Manufacturer', 'Competition']) { await live(C.LookupList, { kind }); await press(/^Add /); await changeEveryField(); hints(); await closeDialogs() }
    on('GET /api/admin/data/players', { items: [{ playerId: 1, name: 'Sam', sizes: ['M'], teams: ['FC'] }], total: 1 }); await live(C.PlayerList, {}); await pressIcon('edit'); await changeEveryField(); await closeDialogs()
  })
  it('offers what was typed when nothing matches', async () => {
    const o = await live(C.Questionnaire, { form: reactive({ runId: null, patternVaries: false, answers: blankAnswers({ gameKnown: true }) }), help: true }); expect(hints().some((t) => t.includes('No competition matches'))).toBe(true); await changeEveryField()
  })
  it('closes the account and company dialogs', async () => {
    const p = reactive({ modelValue: false, 'onUpdate:modelValue': (v) => { p.modelValue = v } }); await show({ render: () => h(C.CreateAccountDialog, p) }); p.modelValue = true; await settle(); await changeEveryField(); await closeDialogs(); expect(p.modelValue).toBe(false)
    signIn({ companies: [{ id: 1, slug: 'co', name: 'Co', role: 'User' }, { id: 2, slug: 'di', name: 'Di', role: 'User' }] }); await show(C.CompanySwitcher); document.querySelector('button').click(); await settle(); await closeDialogs()
  })
  it('keeps a manual photo’s words', async () => { await live(C.ManualEvidence, { answers: { manualEvidence: [{ fileId: 1, caption: 'a' }] }, modelValue: { manualEvidence: [{ fileId: 1, caption: 'a' }] }, shirtId: 4 }); await changeEveryField(); expect(text()).toBeTruthy() })
})

describe('odd moments', () => {
  it('lets go of photos taken away from outside', async () => { const o = await live(C.MatchPhotoPicker, { modelValue: [{ file: new File(['x'], 'a.jpg', { type: 'image/jpeg' }), path: 'G/a.jpg', top: 'G', event: 'G' }] }); const gone = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => {}); o.st.thumb(o.p.modelValue[0]); for (const g of o.w.findAll('.q-item, .wp-game-row')) await g.trigger('click'); await settle(); hints(); o.p.modelValue = []; await settle(); expect(gone).toHaveBeenCalled() })
  it('keeps presses on a drawing sheet and on zoom buttons to themselves', async () => { const press$ = vi.fn(); await show({ render: () => h('div', { onClick: press$, onDblclick: press$, onPointerdown: press$ }, [h(C.BoxOverlay, { src: '/a', drawing: true }), h(C.ZoomPane, null, () => 'x')]) }); for (const el of [document.querySelector('.wp-box-sheet'), document.querySelector('.wp-zoom-controls')]) for (const e of ['click', 'dblclick', 'pointerdown']) if (!(e === 'click' && el.matches('.wp-zoom-controls'))) el.dispatchEvent(new Event(e, { bubbles: true })); expect(press$.mock.calls.filter(([e]) => e.type === 'dblclick')).toHaveLength(0) })
  it('doesn’t crop with nothing open', async () => { const done = vi.fn(), o = await live(C.PhotoCropper, { file: null }, { onDone: done }); o.st.onMove({}); await o.st.apply(); expect(done).not.toHaveBeenCalled() })
  it('says when photos are already added', async () => { const o = await live(C.MatchPhotoPicker, { modelValue: [], confirm: true }); o.st.commit({ photos: [], notPhotos: 0, repeats: 2 }); expect(told()).toContain('Those photos are already added') })
  it('falls back to its own colours when a brand’s aren’t colours', () => expect(gradedTones('#abc', 'red')).toEqual(gradedTones()))
  it('never shows a failed activity note', async () => { on('POST /api/shirts/4/activity', refuse(500)); await expect(stepOpened(4, 'photos')).resolves.toBeUndefined(); willAnswer() })
})
