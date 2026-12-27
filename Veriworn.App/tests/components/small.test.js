import { beforeEach, describe, expect, it, vi } from 'vitest'
import { h, nextTick, reactive } from 'vue'
import { QInput, QColor, QExpansionItem, QImg } from 'quasar'
import * as C from '../support/components.js'
import { auth } from '../../src/stores/auth.js'
import { connection } from '../../src/stores/connection.js'
import { lookups } from '../../src/stores/lookups.js'
import { requests, on, refuse, sent } from '../support/server.js'
import { told } from '../support/asked.js'
import { buttons, press, pressIcon, says, settle, show, signIn, text, tick, type } from '../support/page.js'

beforeEach(() => { signIn(); Object.assign(connection, { lost: false, failures: 0, failure: null, stuck: 0, attempt: 0, loading: 0 }) })
const emitted = (w, e = 'update:modelValue') => w.emitted(e)?.at(-1)?.[0]

describe('page furniture', () => {
  it('shows the trail, with the last step not a link', async () => {
    const w = await show(C.Breadcrumbs, { props: { items: [{ label: 'Shirts', to: '/co/shirts' }, { label: 'This', to: '/x' }] } })
    expect(w.findAll('a').map((a) => a.attributes('href'))).toEqual(['/', '/co/shirts', '/co/shirts'])
    auth.user = null; await nextTick(); expect(text()).not.toContain('Co Shirts')
  })
  it('heads a page and names the tab', async () => {
    const w = await show(C.PageHeader, { props: { title: 'T', icon: 'star', subtitle: 'Sub', back: '/back', issued: { issuedHeadline: '10★ Iconic', issuedReference: 'R1' } }, slots: { default: () => 'Actions' } })
    expect(text()).toContain('Sub'); expect(text()).toContain('IconicR1'); expect(text()).toContain('Actions'); expect(document.title).toContain('T ·'); expect(w.find('.wp-gbadge.is-top').exists()).toBe(true)
    const p = await show(C.PageHeader, { props: { title: 'T', icon: 'star', tabTitle: 'Tab', image: '/i.png' } }); expect(document.title).toContain('Tab'); expect(p.find('img').exists()).toBe(true)
  })
  it('fills an empty list', async () => {
    const w = await show(C.EmptyState, { props: { icon: 'x', title: 'None', text: 'Add one' }, slots: { default: () => 'Go' } }); expect(w.text()).toContain('NoneAdd oneGo')
    expect((await show(C.EmptyState, { props: { icon: 'x', title: 'None' } })).find('.wp-empty-text').exists()).toBe(false)
  })
  it('says when the connection is lost', async () => {
    const w = await show(C.ConnectionBar); expect(w.find('.wp-key-bar').exists()).toBe(false)
    connection.lost = true; on('GET /api/auth/me', {}); await settle(); await press('Try Again'); expect(connection.lost).toBe(false)
  })
  it('draws the small ones', async () => {
    expect((await show(C.CopyrightLine)).text()).toContain('ALMC')
    expect((await show(C.HeaderArt)).exists()).toBe(true)
    expect((await show(C.RichText, { props: { text: '<i>a</i> **b**' } })).html()).toMatch(/&lt;i&gt;a&lt;\/i&gt;\s*<b>b<\/b>/); expect((await show(C.RichText)).text()).toBe('')
    lookups.clubColors = { FC: ['#111111', '#222222'] }; expect((await show(C.ClubSwatch, { props: { club: 'FC' } })).attributes('title')).toBe('FC'); expect((await show(C.ClubSwatch, { props: { club: null } })).attributes('title')).toBe('')
    for (const [open, label] of [[undefined, 'Details'], [true, 'Hide Details'], [false, 'Details']]) expect((await show(C.DetailsButton, { props: { open } })).text()).toContain(label)
    expect((await show(C.GradeBadge, { props: { headline: 'Quick' } })).find('span').exists()).toBe(false)
    for (const B of [C.BrandLogo, C.BrandMark]) { expect((await show(B, { props: { tone: 'white', height: 10 } })).find('svg').exists()).toBe(true); await show(B) }
    expect((await show(C.GradingGuide)).findAll('.wp-gcard').length).toBeGreaterThan(4)
    expect((await show(C.AuthShowcase)).findAll('.wp-showcase-steps li')).toHaveLength(4)
  })
})

describe('waiting for a page', () => {
  it.each([['detail', {}], ['cards', { bare: true }], ['table', { rows: 3 }]])('outlines a %s', async (variant, more) => { expect((await show(C.PageSkeleton, { props: { variant, ...more } })).findAll('.q-skeleton').length).toBeGreaterThan(2) })
  const fail = async (status) => { connection.failure = { status }; connection.failures++; await nextTick(); await vi.advanceTimersByTimeAsync(200) }
  it('says when it isn’t coming, and opens the page again', async () => {
    vi.useFakeTimers(); const w = await show(C.PageSkeleton)
    connection.loading = 1; await fail(500); expect(connection.stuck).toBe(0)
    connection.loading = 0; await fail(404); expect(text()).toContain('may have been deleted'); expect(connection.stuck).toBe(1)
    connection.failure = null; await nextTick(); expect(text()).toContain('Something went wrong'); await press('Try Again'); expect(connection.attempt).toBe(1)
    connection.lost = true; await nextTick(); expect(text()).toContain('open the page as soon as'); on('GET /api/auth/me', {}); await press('Try Again'); expect(connection.lost).toBe(false)
    w.site.unmount(); expect(connection.stuck).toBe(0)
  })
  it('loads just a panel again', async () => {
    vi.useFakeTimers(); const retry = vi.fn().mockRejectedValue(new Error()); await show(C.PageSkeleton, { props: { retry } }); expect(text()).toContain('Loading…')
    await fail(500); expect(text()).toContain('This Couldn’t Load'); expect(connection.stuck).toBe(0); await press('Try Again'); expect(retry).toHaveBeenCalledTimes(1)
    await fail(500); connection.lost = true; await nextTick(); expect(text()).toContain('open this as soon as'); connection.lost = false; await settle(); expect(retry).toHaveBeenCalledTimes(2)
  })
})

describe('small controls', () => {
  it('picks a photo’s view', async () => {
    const w = await show(C.PhotoViewSelect, { props: { modelValue: 'Left' } }); expect(w.text()).toContain('Left Side')
    w.findComponent({ name: 'QSelect' }).vm.$emit('update:modelValue', undefined); expect(emitted(w)).toBeNull()
    expect((await show(C.PhotoViewSelect)).text()).toContain('Set View')
  })
  it('picks a style and a colour', async () => {
    let w = await show(C.StyleChoice, { props: { modelValue: 'a', label: 'L', options: [{ value: 'a', label: 'A' }, { value: 'b', label: 'B' }] } }); await press('B'); expect(emitted(w)).toBe('b')
    w = await show(C.StyleColour, { props: { modelValue: '', label: 'L' } }); await press('Secondary'); expect(emitted(w)).toBe('secondary')
    w = await show(C.StyleColour, { props: { modelValue: '#abcdef', label: 'L' } }); await press('#ABCDEF'); await says(QColor, 'update:modelValue', '#123456'); expect(emitted(w)).toBe('#123456')
    expect((await show(C.StyleColour, { props: { modelValue: '', label: 'L', disable: true } })).findAll('button:disabled')).toHaveLength(3)
  })
  it('edits a list of lines', async () => {
    const w = await show(C.TextList, { props: { modelValue: ['a', 'b'], label: 'L', hint: 'H' } })
    await w.findAll('input')[1].setValue('c'); expect(emitted(w)).toEqual(['a', 'c']); await press('Remove'); expect(emitted(w)).toEqual(['b']); await press('Add'); expect(emitted(w)).toEqual(['a', 'b', ''])
    expect((await show(C.TextList)).find('.wp-tl-hint').exists()).toBe(false)
  })
  it('filters a list', async () => {
    const f = reactive({ search: '', status: null })
    const w = await show(C.ListFilters, { props: { modelValue: f, placeholder: 'Find', statuses: [{ value: 'a', label: 'A' }], shown: 1, total: 2 } }); await type('Find', 'x'); w.findComponent({ name: 'QSelect' }).vm.$emit('update:modelValue', 'a')
    expect(f).toEqual({ search: 'x', status: 'a' }); expect(text()).toContain('1 of 2'); await show(C.ListFilters, { props: { modelValue: f, placeholder: 'Find', shown: 2, total: 2 } })
  })
  it('opens points that have more to say', async () => {
    const w = await show(C.PointList, { props: { items: [{ point: 'a', detail: 'more' }, { point: 'b' }], dense: true } }); const [a, b] = w.findAll('.wp-point')
    await a.trigger('click'); expect(w.find('li').classes()).toContain('is-open'); await a.trigger('keydown.enter'); expect(w.find('li').classes()).not.toContain('is-open'); await a.trigger('keydown.space'); await b.trigger('click'); expect(w.findAll('.is-open')).toHaveLength(1)
  })
  it('picks answers as tiles', async () => {
    const options = [{ value: 'a', label: 'A', icon: 'x', hint: 'why' }, { value: 'b', label: 'B', icon: 'x', tone: 'fail' }]
    const w = async (props) => { const x = await show(C.ChoiceTiles, { props: { options, ...props } }); return async (n) => { await x.findAll('button')[n].trigger('click'); const v = emitted(x); x.site.unmount(); return v } }
    expect(await (await w({ modelValue: 'a', clearable: true }))(0)).toBeNull(); expect(await (await w({ modelValue: 'a' }))(0)).toBe('a')
    expect(await (await w({ multiple: true }))(1)).toEqual(['b']); expect(await (await w({ multiple: true, modelValue: ['a', 'b'], blocks: true }))(0)).toEqual(['b'])
  })
  it('says what the AI should look for', async () => {
    const w = await show(C.AiLookFor, { props: { analysed: true, compact: true, error: true, errorMessage: 'Fill it' } }); await type('What should the AI look for?', 'mud'); await says(QInput, 'blur')
    expect([emitted(w), w.emitted('blur').length > 0]).toEqual(['mud', true]); expect(text()).toContain('needs analysing again'); await show(C.AiLookFor)
  })
})

describe('library photos', () => {
  const images = () => reactive([{ id: 1, view: 'Front', eventName: 'A v B' }, { id: 2, externalKey: 'k' }])
  it('saves each view, or puts it back', async () => {
    const list = images(), open = vi.fn(); const w = await show(C.LibraryPhotoGrid, { props: { images: list }, onOpen: open }); expect(text()).toContain('1 of 2 set')
    on('PUT /api/source-images/2/view', undefined); await says(C.PhotoViewSelect, 'update:modelValue', 'Back'); expect(list[0].view).toBe('Front')
    on('PUT /api/source-images/1/view', undefined); await says(C.PhotoViewSelect, 'update:modelValue', 'Back'); expect([list[0].view, sent('PUT /api/source-images/1/view').at(-1)]).toEqual(['Back', { view: 'Back' }])
    w.findComponent(QImg).vm.$emit('click'); await w.findComponent(QImg).trigger('click'); expect(open).toHaveBeenCalledWith(0)
  })
  it('lists the chosen set’s photos, ignoring a slow answer for another', async () => {
    let slow; on('GET /api/libraries/1/images', () => new Promise((r) => { slow = r })); on('GET /api/libraries/2/images', images())
    const p = reactive({ libraryId: 1 }); const Host = { render: () => h(C.LibraryPhotoViews, p) }; const w = await show(Host)
    p.libraryId = 2; await settle(); slow([{ id: 9, eventName: 'Late' }]); await settle(); expect(text()).toContain('A v B'); expect(text()).not.toContain('Late')
    w.findComponent(C.LibraryPhotoGrid).vm.$emit('open', 1); await settle(); expect(w.findComponent(C.PhotoViewer).props('index')).toBe(1)
    w.findComponent(C.PhotoViewer).vm.$emit('update:index', null); w.findComponent(QExpansionItem).vm.$emit('update:modelValue', false); await settle(); p.libraryId = null; await settle(); expect(w.findComponent(C.LibraryPhotoGrid).exists()).toBe(false)
  })
})

describe('switching company', () => {
  it('is offered only to people with more than one', async () => {
    const w = await show(C.CompanySwitcher); expect(buttons('Switch company')).toHaveLength(0)
    auth.user.companies.push({ id: 2, slug: 'two', name: 'Two Ltd', role: 'CompanyAdmin', hasLogo: true }); await settle(); await press('Switch company')
    expect(text()).toContain('Two LtdCompany Admin'); expect([...document.querySelectorAll('.wp-switcher-item')].map((a) => a.getAttribute('href'))).toEqual(['/co/shirts', '/two/shirts']); auth.user = null; await settle(); expect(w.text()).toBe('')
  })
})

describe('changing a password', () => {
  const P = 'POST /api/auth/password'
  it('checks it, then changes it', async () => {
    await show(C.ChangePasswordCard); on(P, undefined)
    await type('Current Password', 'Old12345'); await type('New Password', 'weak'); await type('New Password Again', 'other'); await tick('Show Passwords', true)
    await document.querySelector('form').dispatchEvent(new Event('submit')); await settle(); expect(sent(P)).toHaveLength(0); expect(text()).toContain('everything ticked'); expect(text()).toContain('don’t match')
    await type('New Password', 'Old12345'); await type('New Password Again', 'Old12345'); document.querySelector('form').dispatchEvent(new Event('submit')); await settle(); expect(text()).toContain('not already using')
    await type('New Password', 'New12345'); await type('New Password Again', 'New12345'); document.querySelector('form').dispatchEvent(new Event('submit')); await settle()
    expect(sent(P)).toEqual([{ currentPassword: 'Old12345', newPassword: 'New12345' }]); expect(told()).toContain('Your password is changed')
    on(P, refuse(400, 'Wrong')); await type('Current Password', 'x'); await type('New Password', 'New12345'); await type('New Password Again', 'New12345'); document.querySelector('form').dispatchEvent(new Event('submit')); await settle(); await vi.waitFor(() => expect(told().at(-1)).toBe('Wrong'))
  })
})

describe('results', () => {
  it('follows an analysis until it finishes', async () => {
    vi.useFakeTimers(); const R = 'GET /api/runs/4', done = vi.fn(); on(R, refuse(500)); await show(C.GameAnalysis, { props: { runId: 4 }, onFinished: done }); expect(text()).toContain('Loading the analysis')
    const next = async (a) => { on(R, a); await vi.advanceTimersByTimeAsync(4000); return text() }
    expect(await next({ status: 'Scanning' })).toContain('Looking through')
    const candidates = [{ image: { event: 'B' }, compared: true }, { image: { event: 'B' } }, { ruledOut: true }]
    const t = await next({ status: 'Comparing', candidates }); expect(t).toContain('1 of 2 games finished'); expect(t).toContain('1 of 2 photos checked')
    expect(await next({ status: 'Comparing', candidates: [{ image: { event: 'B' } }] })).toContain('0 of 1 game finished'); expect(await next({ status: 'Reporting', candidates })).toContain('Every game is done')
    await next({ status: 'Completed' }); expect(done).toHaveBeenCalledOnce(); const n = requests.length; await vi.advanceTimersByTimeAsync(9000); expect(requests).toHaveLength(n)
  })
  it('stops asking once it has gone', async () => {
    vi.useFakeTimers(); let answer; on('GET /api/runs/4', () => new Promise((r) => { answer = r })); const w = await show(C.GameAnalysis, { props: { runId: 4 } }); w.site.unmount(); answer({ status: 'Scanning' }); await vi.advanceTimersByTimeAsync(9000); expect(requests).toHaveLength(1)
  })
  it('meters a game', async () => {
    const w = await show(C.GameMeter, { props: { game: { game: 'A', level: 'Full', explanation: 'Three photos match', photosCombined: 5, distinctiveAgreements: 4, nonMudAgreements: 2, confirmed: true } } }); expect(text()).toContain('+2'); expect(w.find('.wp-gm--pass').exists()).toBe(true)
    await show(C.GameMeter, { props: { game: { game: 'A' } } }); expect(text()).toContain('don\'t name this game')
  })
  it('lays out the grading evidence', async () => {
    const w = await show(C.GradingEvidence, { props: { photos: 3, sleeve: 'Short', game: { photosCombined: 3, contradictingComparisonIds: [1], otherShirtComparisonIds: [2], marksLineUp: true } } }); expect(w.findAll('.is-bad')).toHaveLength(1); expect(text()).toContain('Photos of a different shirt')
    await show(C.GradingEvidence); expect(text()).toContain('Not known')
  })
})

describe('answers', () => {
  it('records the signature', async () => {
    const at = async (modelValue, only) => show(C.SignatureAnswers, { props: { modelValue, only } })
    let w = await at({ signed: null }); await press('Signed'); expect(emitted(w)).toEqual({ signed: true })
    w = await at({ signed: true }); expect(text()).toContain('was not authenticated'); await press('Bought'); expect(emitted(w).signatureAddOn).toBe(true); w.site.unmount()
    w = await at({ signed: true, signatureAddOn: true, signatureResult: 'NotAuthentic' }); expect(text()).toContain('can never be listed'); await says(C.ChoiceTiles, 'x'); await w.findAll('.wp-tile').at(-1).trigger('click'); expect(emitted(w).signatureResult).toBeNull()
    await type('Signature authenticator (full name and role)', 'Al'); expect(emitted(w).signatureAuthenticator).toBe('Al'); w.site.unmount(); await at({ signed: false }, true); expect(text()).toContain('needs a signed shirt')
    const { signatureLabelOf: label } = C.SignatureModule
    expect([label(null), label({ signed: true }), label({ signed: true, signatureAddOn: true }), label({ signed: true, service: 'SignatureOnly', signatureResult: 'Authentic' })]).toEqual(['', 'Not checked', 'result to record', 'Authentic'])
  })
  it('lists the physical inspection', async () => {
    const rows = [{ check: 'Documents', found: '', ok: true }, { check: 'Mine', ok: false }]; const w = await show(C.InspectionList, { props: { modelValue: rows, presets: ['Documents', 'Placement'] } })
    await w.find('.wp-insp-check input').setValue('X'); expect(emitted(w)[0].check).toBe('X'); await w.find('.wp-insp-found textarea').setValue('F'); expect(emitted(w)[0].found).toBe('F')
    const t = w.findComponent({ name: 'QBtnToggle' }); t.vm.$emit('update:modelValue', false); expect(emitted(w)[0]).toMatchObject({ ok: false, result: 'Concern' }); t.vm.$emit('update:modelValue', true); expect(emitted(w)[0].result).toBe('Correct')
    await press('Remove this check'); expect(emitted(w)).toEqual([rows[1]]); await press('Placement'); expect(emitted(w)[2]).toEqual({ check: 'Placement', result: 'Correct', found: '', ok: true }); await press('Other check'); expect(emitted(w)[2].check).toBe(''); expect(buttons('Documents')).toHaveLength(0)
    await show(C.InspectionList, { props: { modelValue: null } }); expect(text()).toContain('Choose a check')
  })
  it('sets a grade by hand', async () => {
    const answers = reactive({ manualGrade: null, manualReason: '', manualEvidence: [] }); const w = await show(C.ManualGrade, { props: { answers, shirtId: 4 } })
    expect(w.vm.$.exposed.validate()).toBe(false); await settle(); expect(text()).toContain('Choose a grade'); await press('9'); await type('What is the grade based on?', 'Labels'); expect([answers.manualGrade, w.vm.$.exposed.validate()]).toEqual(['Matched', true])
    await press('Fail'); expect(answers).toMatchObject({ manualFailed: true, manualGrade: null }); expect(text()).toContain('Why did it fail?')
  })
})

describe('the audit log entry', () => {
  const base = { id: 3, action: 'Did it', succeeded: true, createdUtc: '2026-01-01', area: 'Shirts' }
  it('shows everything, with the request behind it', async () => {
    on('GET /api/admin/audit-log/3', { developerInformation: '{"a":1}' }); const w = await show(C.AuditDetailsDialog, { props: { entry: { ...base, count: 2, lastUtc: '2026-01-02', companyName: 'Co', userName: 'Al', userEmail: 'a@b', ipAddress: '1.1.1.1', subject: 'S', shirtId: 5, outcome: 'O' } } })
    expect(text()).toContain('2 times'); expect(document.querySelector('pre').textContent).toBe('{\n  "a": 1\n}')
    document.execCommand = () => true; await press('Copy'); expect(told().at(-1)).toBe('Copied'); document.execCommand = () => false; await press('Copy'); expect(told().at(-1)).toContain('Couldn’t copy'); await press('Close'); await vi.waitFor(() => expect(w.emitted('close')).toBeTruthy())
  })
  it('manages without', async () => {
    const see = async (a) => { on('GET /api/admin/audit-log/3', a); const w = await show(C.AuditDetailsDialog, { props: { entry: { ...base, succeeded: false } } }); const t = text(); w.site.unmount(); return t }
    expect(await see({})).toContain('Nothing was recorded'); expect(await see({ developerInformation: 'plain' })).toContain('plain'); expect(await see(refuse(500))).toContain('couldn’t be loaded'); await show(C.AuditDetailsDialog); expect(requests).toHaveLength(3)
  })
})

describe('where the hologram goes', () => {
  const H = 'PUT /api/shirts/5/report/hologram'
  it('saves as it is typed, and says when it couldn’t', async () => {
    vi.useFakeTimers(); on(H, { r: 1 }); const p = reactive({ shirtId: 5, location: 'label' }); let api; const Host = { render: () => h(C.HologramLocation, { ...p, ref: (x) => { api = x } }) }; const w = await show(Host), holo = w.findComponent(C.HologramLocation)
    expect(await api.save()).toBe(true); await w.find('input').setValue('hem '); await vi.advanceTimersByTimeAsync(600); expect(sent(H)).toEqual([{ location: 'hem' }]); expect(holo.emitted('saved')).toEqual([[{ r: 1 }]])
    p.location = 'cuff'; await settle(); expect(w.find('input').element.value).toBe('cuff'); await w.find('input').setValue('new'); p.location = null; await settle(); expect(w.find('input').element.value).toBe('new')
    on(H, refuse(400, 'Bad')); const both = [api.save(), api.save()]; expect(await Promise.all(both)).toEqual([false, false]); await settle(); expect(text()).toContain('Not saved: Bad')
    on(H, {}); w.site.unmount(); await settle(); expect(sent(H).at(-1)).toEqual({ location: 'new' })
  })
  it('asks for one when there is none', async () => { const w = await show(C.HologramLocation, { props: { shirtId: 5, location: null } }); expect(text()).toContain('Required'); await w.find('input').trigger('keyup.enter'); expect(requests).toHaveLength(0) })
})

describe('a builder item', () => {
  it('is left out, reworded and put back', async () => {
    const item = reactive({ include: true, title: 'T', text: 'x', original: { title: 'T', text: 'x' } }), view = vi.fn(); const w = await show(C.BuilderItem, { props: { item, imageId: 3 }, onView: view, slots: { below: () => 'Below', extra: () => 'Extra' } })
    expect(text()).toContain('Below'); await w.find('img').trigger('click'); expect(view).toHaveBeenCalled(); await w.find('.wp-bitem-main').trigger('click'); await type('Title', 'New'); await type('Text', 'y'); expect(text()).toContain('Edited')
    await press('Restore Original Wording'); expect(item).toMatchObject({ title: 'T', text: 'x' }); await press('Done'); expect(w.find('.wp-bitem-edit').exists()).toBe(false); await pressIcon('edit'); expect(w.find('.wp-bitem-edit').exists()).toBe(true); w.findComponent({ name: 'QCheckbox' }).vm.$emit('update:modelValue', false); await settle(); expect(w.find('.wp-bitem--off').exists()).toBe(true)
  })
  it('can be text alone', async () => { const item = reactive({ include: false, title: '', text: 'a', original: { text: 'b' } }); const w = await show(C.BuilderItem, { props: { item, hasTitle: false } }); await pressIcon('edit'); await press('Restore Original Wording'); expect(item.text).toBe('b'); w.site.unmount(); await show(C.BuilderItem, { props: { item: { include: true, title: '', text: '' } } }); expect(text()).toContain('Untitled') })
})

describe('verify page parts', () => {
  const v = { report: { grade: '9' }, issue: 6, history: [6, 5, 4, 3, 2, 1].map((issue) => ({ issue, headline: issue === 5 ? 'Opinion' : issue === 4 ? '10★ Iconic' : '9 Matched', issuedUtc: '2026-01-01', signerName: issue > 3 ? 'Al' : '', signerRole: issue > 4 ? 'Boss' : '' })) }
  it('lists versions, the earlier ones on request', async () => { const w = await show(C.VerifyHistory, { props: { v } }); expect(w.findAll('li')).toHaveLength(3); await press('Show 3 Earlier Versions'); expect(w.findAll('li')).toHaveLength(6); await press('Show Fewer'); expect(w.findAll('li')).toHaveLength(3); expect((await show(C.VerifyHistory, { props: { v: { ...v, history: v.history.slice(0, 4) } } })).findAll('li')).toHaveLength(4) })
  it('offers its documents', async () => { const w = await show(C.VerifyDownloads, { props: { v, certificate: true } }); await press('Download the certificate as a PDF'); await press('Go to the report on this page'); expect([emitted(w, 'download'), emitted(w, 'view')]).toEqual(['certificate', 'report']); w.site.unmount(); await show(C.VerifyDownloads, { props: { v: { report: {} } } }); expect(buttons('Download the certificate as a PDF')).toHaveLength(0) })
})
