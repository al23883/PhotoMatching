import { beforeEach, describe, expect, it, vi } from 'vitest'
import { h, reactive } from 'vue'
import { QBtnToggle, QTable, QToggle } from 'quasar'
import * as C from '../support/components.js'
import { auth } from '../../src/stores/auth.js'
import { notifyDataChanged } from '../../src/stores/dataChanged.js'
import { appStyle } from '../../src/utils/appStyle.js'
import { requests, on, refuse, sent } from '../support/server.js'
import { questions, told, willAnswer } from '../support/asked.js'
import { buttons, closed, pick, press, pressIcon, says, settle, show, signIn, signOut, text, tick, type } from '../support/page.js'

beforeEach(() => signIn())
const emitted = (w, e = 'update:modelValue') => w.emitted(e)?.at(-1)?.[0]
const box = (w = 200, hgt = 100) => vi.spyOn(Element.prototype, 'getBoundingClientRect').mockReturnValue({ left: 0, top: 0, width: w, height: hgt, right: w, bottom: hgt })
const drop = (el, files) => el.dispatchEvent(Object.assign(new Event('drop', { cancelable: true, bubbles: true }), { dataTransfer: files && { files } }))
const choose = async (input, files) => { Object.defineProperty(input, 'files', { value: files, configurable: true }); Object.defineProperty(input, 'value', { set() {}, configurable: true }); input.dispatchEvent(new Event('change')); await settle() }

describe('the photo viewer', () => {
  const photos = [{ src: '/a', title: 'A', subtitle: 'S' }, { src: '/b', title: 'B', boxes: [] }]
  it('steps through a set and closes', async () => {
    const w = await show(C.PhotoViewer, { props: { photos, index: 0 } }), last = () => emitted(w, 'update:index')
    await pressIcon('chevron_left'); expect(last()).toBe(1); await pressIcon('chevron_right'); expect(last()).toBe(1); await says(C.BoxOverlay, 'load')
    const card = document.querySelector('.q-dialog'); for (const key of ['ArrowLeft', 'ArrowRight', 'x']) card.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true })); expect(w.emitted('update:index')).toHaveLength(4)
    await pressIcon('close'); expect(last()).toBeNull(); w.findComponent({ name: 'QDialog' }).vm.$emit('update:modelValue', false); w.findComponent({ name: 'QDialog' }).vm.$emit('update:modelValue', true); expect(w.emitted('update:index')).toHaveLength(6)
  })
  it('is closed without one', async () => { await show(C.PhotoViewer); expect(document.querySelector('.wp-viewer')).toBeNull(); await show(C.PhotoViewer, { props: { photos: photos.slice(0, 1), index: 0 } }); expect(text()).not.toContain('1 / 1') })
})

describe('signing', () => {
  const at = (w, what, x = 5) => w.find('canvas').element.dispatchEvent(Object.assign(new Event(what), { clientX: x, clientY: 5, pointerId: 1 }))
  it('draws, saves and clears', async () => {
    box(); const w = await show(C.SignaturePad); at(w, 'pointermove'); at(w, 'pointerup'); expect(emitted(w)).toBeUndefined(); at(w, 'pointerdown'); at(w, 'pointermove', 9); at(w, 'pointerup'); expect(emitted(w)).toMatch(/^data:image\/png/)
    const s = await show(C.SignaturePad, { props: { modelValue: 'data:x' } }); await press('Clear'); expect(emitted(s)).toBe('')
  })
  it('redraws a saved one, also when the pad was hidden at first', async () => {
    const images = []; vi.stubGlobal('Image', class { width = 400; height = 50; constructor() { images.push(this) } }); let resized; vi.stubGlobal('ResizeObserver', class { constructor(fn) { this.fn = fn } observe(el) { if (el.tagName === 'CANVAS') resized = this.fn } unobserve() {} disconnect() {} })
    const hidden = box(0, 0); const p = reactive({ modelValue: '' }); const w = await show({ render: () => h(C.SignaturePad, p) }); expect(images).toHaveLength(0); at(w, 'pointerdown' === '' ? '' : 'pointermove'); hidden.mockReturnValue({ left: 0, top: 0, width: 200, height: 100 }); at(w, 'pointerdown'); at(w, 'pointerup')
    p.modelValue = 'data:a'; await settle(); expect(images).toHaveLength(1); images[0].onload(); resized(); expect(images).toHaveLength(2); p.modelValue = 'data:b'; await settle(); expect(images).toHaveLength(2)
  })
})

describe('the AI log’s blocks', () => {
  it('shows each kind', async () => {
    const long = 'x'.repeat(1300)
    const w = await show(C.AiLogBlocks, { props: { blocks: [
      { type: 'text', text: long }, { type: 'text' }, { type: 'image', source: { data: '[image: Photo 1]' } }, { type: 'image' }, { type: 'thinking', thinking: 'hmm' }, { type: 'thinking' }, { type: 'redacted_thinking' },
      { type: 'tool_use', name: 'zoom', input: { image: 'A', box: [1, 2], view: 'Front', reason: 'why' } }, { type: 'tool_use', name: 'z', input: { box: [1] } }, { type: 'tool_use', name: 'z', input: { image: 'B' } }, { type: 'tool_use', name: 'z' }, { type: 'tool_use', name: 'z', input: { q: 1 } },
      { type: 'tool_result', content: 'said' }, { type: 'tool_result', is_error: true, content: [{ type: 'text', text: 'bad' }] }, { type: 'tool_result' }, { type: 'odd', a: 1 }] } })
    await press('Show all'); expect(text()).toContain('Show less'); await press('Show less'); await press('Thinking'); expect(text()).toContain('hmm'); await press('Thinking', 1); expect(text()).toContain('not returned')
    for (const t of ['Photo 1', 'A [1, 2] Front · why', '{"q":1}', 'said', 'Zoom refused', '"odd"', 'redacted']) expect(text()).toContain(t); w.site.unmount(); await show(C.AiLogBlocks)
  })
})

describe('evidence for a grade set by hand', () => {
  const UP = 'POST /api/shirts/4/documents/report-photos'
  it('adds photos, by choosing or dropping', async () => {
    const answers = reactive({ manualEvidence: [] }); const w = await show(C.ManualEvidence, { props: { answers, shirtId: 4 } }); on(UP, [{ id: 7 }, { id: 8 }]); const f = new File(['x'], 'a.jpg')
    const input = w.find('input[type=file]').element; const clicked = vi.spyOn(input, 'click').mockImplementation(() => {}); await w.find('.wp-me-drop').trigger('click'); expect(clicked).toHaveBeenCalled(); await choose(input, [f, f]); await choose(input, null)
    expect(answers.manualEvidence).toEqual([{ fileId: 7, url: null, caption: '' }, { fileId: 8, url: null, caption: '' }]); expect(sent(UP)[0].getAll('files')).toHaveLength(2)
    const d = w.find('.wp-me-drop'); await d.trigger('dragover'); expect(d.classes()).toContain('is-over'); await d.trigger('dragleave'); on(UP, [{ id: 9 }]); drop(d.element, [f]); drop(d.element, [f]); drop(d.element); await settle(); expect(answers.manualEvidence).toHaveLength(3)
    await press('Move later'); expect(answers.manualEvidence.map((e) => e.fileId)).toEqual([8, 7, 9]); await press('Move earlier', 2); expect(answers.manualEvidence.map((e) => e.fileId)).toEqual([8, 9, 7]); await press('Remove this photo'); expect(answers.manualEvidence).toHaveLength(2); await w.find('.wp-me-caption textarea').trigger('keydown.enter')
    drop(d.element, Array(29).fill(f)); await settle(); expect(told().at(-1)).toContain('room for 28')
  })
  it('adds only web addresses', async () => {
    const answers = reactive({ manualEvidence: [] }); const w = await show(C.ManualEvidence, { props: { answers, shirtId: 4 } }), L = 'Link to add'
    const add = async (v) => { await type(L, v); await w.find('input[aria-label="Link to add"]').trigger('keydown.enter') ; await settle() }
    await add(' '); for (const bad of ['javascript://x.y/%0aalert(1)', 'nodots', 'ftp://a.b', 'http://', `https://a.b/${'x'.repeat(1000)}`]) { await add(bad); expect(text()).toContain('Enter a web address') } expect(answers.manualEvidence).toHaveLength(0)
    await add('a.com/x'); await add('https://a.com/x'); expect(text()).toContain('already added'); await add('http://b.com'); expect(answers.manualEvidence.map((e) => e.url)).toEqual(['https://a.com/x', 'http://b.com'])
    await press('Move down'); await press('Move up', 1); await press('Move up', 1); expect(answers.manualEvidence[0].url).toBe('http://b.com'); await type('What it shows', 'cap'); expect(answers.manualEvidence[0].caption).toBe('cap'); await w.find('.wp-me-link textarea').trigger('keydown.enter'); await press('Remove this link'); expect(answers.manualEvidence).toHaveLength(1)
    answers.manualEvidence.push(...Array.from({ length: 29 }, (_, i) => ({ url: `https://c.d/${i}`, caption: '' }))); await settle(); expect(text()).toContain('the most a report can hold')
  })
})

describe('the verify page’s heading', () => {
  const v = (report, more = {}) => ({ reference: 'R', issue: 1, issuedUtc: '2026-05-17', companyName: 'Co', report, ...more }), sum = (o) => Object.entries(o).map(([label, value]) => ({ label, value }))
  it('names the shirt', async () => {
    const w = await show(C.VerifyHero, { props: { base: '/b', certificate: true, v: v({ grade: '10★', gradeName: 'Iconic', gradeSummary: 'g', shirtImageId: 1, summary: sum({ Player: 'Sam', Club: 'FC', 'Season and kit': 'S' }) }, { issue: 2, companyHasLogo: true, history: [{ issue: 2, signerName: 'Al' }] }) } })
    for (const t of ['Sam', 'FC · S', '17 May 2026', 'v.2', 'Al', 'report and certificate', 'latest version']) expect(text()).toContain(t); await w.find('.wp-vhero-photo').trigger('error'); expect(w.find('.wp-vhero-photo').exists()).toBe(false)
  })
  it('manages with little', async () => {
    await show(C.VerifyHero, { props: { base: '/b', v: v({ headline: 'Opinion', summary: sum({ Player: '–', Club: 'FC', Season: 'S' }) }) } }); expect(text()).toContain('FC'); expect(text()).toContain('Opinion'); const w = await show(C.VerifyHero, { props: { base: '/b', v: v({}) } }); expect(w.find('h1').text()).toBe('R')
  })
  it('looks up a reference', async () => {
    signOut(); const w = await show(C.VerifySearch, { props: { full: true, reference: 'R1', problem: { icon: 'x', text: 'No such' } } }); expect(text()).toContain('No such'); const form = w.find('form')
    await form.trigger('submit'); expect(w.emitted('again')).toHaveLength(1); await w.find('input').setValue('  '); await form.trigger('submit'); await w.find('input').setValue(' r/2 '); await form.trigger('submit'); await settle(); expect(w.router.currentRoute.value.fullPath).toBe('/verify/R%2F2')
    signIn(); const s = await show(C.VerifySearch); await s.find('input').setValue('r3'); await s.find('form').trigger('submit'); await settle(); expect(s.router.currentRoute.value.path).toBe('/verify/R3')
  })
})

describe('what contradicts the shirt', () => {
  const G = 'GET /api/shirts/4/grading', bad = (id, more = {}) => ({ id, image: { event: 'A v B', externalKey: 'x/y.jpg' }, scoringExplanation: 'Not used: the sleeve length differs', ...more })
  const see = async (g, comparisons = []) => { on(G, g); return show(C.InconsistencyBanner, { props: { shirtId: 4, comparisons } }) }
  it('lists the photos that don’t fit', async () => {
    await see({ result: { passed: null, reviewReasons: ['2 contradicting photos'] }, answers: { washed: false } }, [bad(1), bad(2, { image: { fileName: 'z.jpg' } }), bad(3, { image: null }), { id: 5, findings: [] },
      { id: 6, image: { event: 'C' }, review: 'Confirmed', findings: [] }, { id: 7, image: { event: 'C' }, findings: [{ answer: 'NoMatch', area: 'FabricPattern', shirtFeatureId: 1 }] }])
    for (const t of ['Some photos contradict', 'A v B: 1 photo don', 'y.jpg', 'z.jpg', 'Photo 3', 'Review on the Grading step']) expect(text()).toContain(t); expect(text()).not.toContain('C: 1')
  })
  it('gives the reason it failed', async () => {
    let w = await see({ result: { passed: false, steps: ['Failed: not genuine', 'other'], reviewReasons: ['Pre-check answered No: x', 'y'] }, answers: { inconsistencies: ['mine'] } }); for (const t of ['This shirt failed', 'Failed: not genuine', 'Pre-check answered No: x', 'mine', 'Review the answers']) expect(text()).toContain(t); w.site.unmount()
    w = await see({ result: { passed: false, steps: ['Signature bad'] }, answers: { service: 'SignatureOnly' } }); expect(text()).toContain('The signature failed'); w.site.unmount(); w = await see({ result: { passed: false } }); expect(text()).not.toContain('failed'); w.site.unmount(); w = await see({ result: { passed: false, steps: ['Failed: x'] } }); expect(text()).toContain('Failed: x'); w.site.unmount()
    await see({ result: { passed: false, steps: ['Failed: match photos contradict'] } }, [bad(1), bad(2)]); expect(text()).toContain('2 photos don'); on(G, refuse(500)); vi.useFakeTimers(); notifyDataChanged(); await vi.advanceTimersByTimeAsync(400); await settle(); expect(text()).not.toContain('failed')
    const n = requests.length; await show(C.InconsistencyBanner); expect(requests).toHaveLength(n)
  })
})

describe('a shirt’s documents', () => {
  const D = '/api/shirts/4/documents', doc = (id, contentType, length, more = {}) => ({ id, url: `/f/${id}`, fileName: `n${id}`, contentType, length, createdUtc: '2026-01-01', ...more })
  it('lists, adds, describes and deletes', async () => {
    on(`GET ${D}`, [doc(1, 'application/pdf', 10, { description: 'Letter', uploadedBy: 'Al' }), doc(2, 'image/png', 2048), doc(3, 'application/msword', 3e6), doc(4, 'text/plain', 1)]); const w = await show(C.ShirtDocuments, { props: { shirtId: 4 } })
    for (const t of ['10 B', '2 KB', '2.9 MB', 'Letter', 'Al', 'picture_as_pdf', 'article']) expect(text()).toContain(t); expect(emitted(w, 'count')).toBe(4); const input = w.find('input[type=file]').element; vi.spyOn(input, 'click').mockImplementation(() => {}); await press('Add Documents')
    on(`POST ${D}`, [doc(5, 'text/plain', 1)]); await choose(input, null); const f = new File(['x'], 'a.pdf'); await choose(input, [f]); await choose(input, [f, f]); expect(told()).toEqual(['Added a.pdf', 'Added 2 documents'])
    on(`PUT ${D}/5`, undefined); on(`DELETE ${D}/5`, undefined); on(`GET ${D}`, []); willAnswer({ ok: 'Bill' }); await pressIcon('edit_note'); expect(sent(`PUT ${D}/5`)).toEqual([{ description: 'Bill' }]); expect(text()).toContain('No documents yet'); on(`POST ${D}`, [doc(5, 'text/plain', 1, { description: 'd' })]); await choose(input, [f]); willAnswer('cancel', { ok: 1 }); await pressIcon('delete'); expect(sent(`DELETE ${D}/5`)).toHaveLength(0); await pressIcon('delete'); expect(sent(`DELETE ${D}/5`)).toHaveLength(1); expect(questions[0].prompt.model).toBe('')
  })
  it('follows the shirt', async () => { on(`GET ${D}`, []); on('GET /api/shirts/5/documents', [doc(9, 'text/plain', 1)]); const p = reactive({ shirtId: 4, bare: true }); await show({ render: () => h(C.ShirtDocuments, p) }); p.shirtId = 5; await settle(); expect(text()).toContain('n9') })
})

describe('the app’s style', () => {
  const S = 'PUT /api/settings/app-style'
  it('is tried on the page, then saved or put back', async () => {
    on(S, { id: 1 }); on('GET /api/auth/me', auth.user); const company = { id: 1, primaryColor: '#112233', appStyle: null }, p = reactive({ company, canManage: true, modelValue: appStyle(), 'onUpdate:modelValue': (v) => { p.modelValue = v } }); const saved = vi.fn(); const w = await show({ render: () => h(C.AppStyleSettings, { ...p, onSaved: saved }) })
    const page = document.documentElement.dataset; await press('Pill'); expect(page.btnShape).toBe('pill'); await press('Undo Changes'); expect(page.btnShape).toBe('standard'); await press('Square'); await press('Boxes'); await press('CAPITALS', 1); w.findAllComponents(QToggle).forEach((t) => t.vm.$emit('update:modelValue', false)); for (const c of w.findAllComponents(C.StyleColour)) c.vm.$emit('update:modelValue', 'secondary')
    await settle(); await press('Photos', 0).catch(() => {}); w.findComponent(C.OnboardingStepper).vm.$emit('update:modelValue', 'details'); w.findComponent({ name: 'QTabs' }).vm.$emit('update:modelValue', 'results'); await press('Save Style'); expect(sent(S)[0].appStyle).toMatchObject({ buttons: { shape: 'square', color: 'secondary' }, stepper: { layout: 'boxes', numbers: false }, menu: { icons: false, text: 'capitals' } }); expect(saved).toHaveBeenCalledWith({ id: 1 })
    p.company = { ...company, appStyle: { buttons: { shape: 'pill' } } }; await press('Standard Look'); await press('Save Style'); expect(sent(S)[1]).toEqual({ appStyle: null }); w.site.unmount(); expect(page.btnShape).toBe('standard')
  })
  it('can’t be changed by a member', async () => { const w = await show(C.AppStyleSettings, { props: { company: {}, modelValue: appStyle() } }); expect(buttons('Save Style')).toHaveLength(0); expect(w.findAll('.wp-choice-opt').every((b) => b.element.disabled)).toBe(true) })
})

describe('creating an account', () => {
  const U = 'POST /api/admin/users', send = async () => { document.querySelector('form').dispatchEvent(new Event('submit')); await vi.waitFor(settle) }
  const open = async (companies) => { const p = reactive({ modelValue: false, companies, 'onUpdate:modelValue': (v) => { p.modelValue = v } }), made = vi.fn(); await show({ render: () => h(C.CreateAccountDialog, { ...p, onCreated: made }) }); p.modelValue = true; await settle(); return { p, made } }
  it('joins a company, with a password made for them', async () => {
    const real = crypto.getRandomValues.bind(crypto); let first = true; vi.spyOn(crypto, 'getRandomValues').mockImplementation((a) => { if (first) { first = false; a[0] = 255; return a } return real(a) })
    const { p, made } = await open([{ id: 2, name: 'Two' }]); await send(); expect(text()).toContain('Enter their name'); expect(text()).toContain('Choose their company'); await pressIcon('autorenew'); await type('Name', ' Al '); await type('Email', 'a@b.c '); await pick('Company', 2); await pick('Role In The Company', 'CompanyAdmin'); await tick('veriworn Administrator', true); expect(text()).toContain('full access to every company')
    on(U, refuse(400, 'Taken')); await send(); await vi.waitFor(() => expect(told()).toEqual(['Taken'])); expect(made).not.toHaveBeenCalled(); on(U, undefined); await send(); await vi.waitFor(() => expect(made).toHaveBeenCalled()); const s = sent(U).at(-1); expect(s).toMatchObject({ email: 'a@b.c', displayName: 'Al', isAdmin: true, companyId: 2, companyRole: 'CompanyAdmin', newCompanyName: '' }); expect(s.password).toMatch(/^([a-km-z]{4}[2-9]-?){3}$/); await settle()
    expect(text()).toContain(s.password); document.execCommand = () => true; await press('Copy Details'); expect(told().at(-1)).toContain('copied'); document.execCommand = () => false; await press('Copy Details'); expect(told().at(-1)).toContain('Couldn’t copy'); p.modelValue = false; await settle()
  })
  it('or starts a new one', async () => {
    await open([]); on(U, undefined); await type('Name', 'Al'); await type('Email', 'a@b.c'); await type('Password', 'weak'); await send(); expect(text()).toContain('everything ticked'); expect(text()).toContain('Name the company'); await type('Password', 'Strong123'); await type('New Company Name', ' New '); await send(); await vi.waitFor(() => expect(sent(U)).toHaveLength(1)); expect(sent(U)[0]).toMatchObject({ companyId: null, newCompanyName: 'New', password: 'Strong123' })
  })
  it('switches between the two', async () => { await open([{ id: 2, name: 'Two' }]); await says(QBtnToggle, 'update:modelValue', false); expect(text()).toContain('New Company Name') })
})

describe('the player list', () => {
  const P = '/api/admin/data/players', rows = [{ playerId: 1, name: 'Sam', records: 3, sizes: ['M'], teams: ['FC', 'Utd'], createdUtc: '2026-01-01' }, { playerId: 2, name: 'Al', records: 0, sizes: [], teams: [] }]
  it('searches, sorts, adds, renames and deletes', async () => {
    on(`GET ${P}`, { items: rows, total: 2 }); const w = await show(C.PlayerList); expect(text()).toContain('2 players'); expect(text()).toContain('FC, Utd'); w.findComponent(QTable).vm.$emit('request', { pagination: { page: 2, rowsPerPage: 0, sortBy: null, descending: true } }); await settle(); expect(requests.at(-1).url).toContain('page=2&pageSize=100&descending=true'); expect(requests.at(-1).url).not.toContain('sortBy')
    vi.useFakeTimers(); await type('Search players', 'sa'); await vi.advanceTimersByTimeAsync(300); vi.useRealTimers(); await settle(); expect(requests.at(-1).url).toContain('page=1'); expect(requests.at(-1).url).toContain('search=sa')
    on(`POST ${P}`, undefined); on(`PUT ${P}/1`, undefined); on(`DELETE ${P}/2`, undefined); await press('Add Player'); await type('Name', 'New '); await press('Add'); expect(told().at(-1)).toBe('Added New'); await pressIcon('edit'); await type('Name', 'Samuel'); document.querySelector('.wp-form-card input').dispatchEvent(new KeyboardEvent('keyup', { key: 'Enter' })); await settle(); expect(sent(`PUT ${P}/1`)).toEqual([{ name: 'Samuel' }])
    await pressIcon('delete'); expect(told().at(-1)).toContain('can\'t be deleted'); willAnswer({ ok: 1 }); await pressIcon('delete', 1); expect(sent(`DELETE ${P}/2`)).toHaveLength(1); await closed(); on(`PUT ${P}/1`, refuse(400, 'Dup')); await pressIcon('edit'); await press('Save'); expect(told().at(-1)).toBe('Dup')
  })
  it('says when there are none', async () => { on(`GET ${P}`, { items: [], total: 1 }); await show(C.PlayerList); expect(text()).toContain('1 player'); expect(text()).toContain('No players yet') })
})

describe('the setup’s step bar', () => {
  it('shows each step’s state and opens it', async () => {
    const steps = [{ key: 'a', label: 'A', done: true, hint: 'ok' }, { key: 'b', label: 'B', attention: true, hint: 'needs', detail: 'full' }, { key: 'c', label: 'C', busy: true }, { key: 'd', label: 'D', locked: true, lockedHint: 'later' }, { key: 'e', label: 'E' }]
    const w = await show(C.OnboardingStepper, { props: { steps, modelValue: 'e' } }); const all = w.findAll('button'); expect(all.map((b) => ['is-active', 'is-done', 'is-attention', 'is-busy', 'is-locked'].filter((c) => b.classes().includes(c)).join())).toEqual(['is-done', 'is-attention', 'is-busy', 'is-locked', 'is-active']); await all[1].trigger('click'); expect(emitted(w)).toBe('b')
    for (const b of all) await b.trigger('mouseenter')
  })
})
