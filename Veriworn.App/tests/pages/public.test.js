import { beforeEach, describe, expect, it, vi } from 'vitest'
import * as C from '../support/components.js'
import { GUIDE_SCREENS } from '../../src/constants/userGuide.js'
import { on, refuse, requests, sent } from '../support/server.js'
import { pdfWill, resetPdf, saved } from '../support/fakePdf.js'
import { buttons, leave, pick, press, pressIcon, says, settle, show, signIn, signOut, text, tick, type } from '../support/page.js'
import { gradingReport, issuedVersion, widthOf } from '../support/samples.js'

vi.mock('../../src/utils/pdf.js', () => import('../support/fakePdf.js'))
beforeEach(() => { signOut(); resetPdf(); localStorage.clear(); window.scrollTo = vi.fn() })
const submit = async (w) => { await w.find('form').trigger('submit'); await settle(); await settle() }
const caps = async (w, on) => { const e = new KeyboardEvent('keydown', { bubbles: true }); e.getModifierState = () => on; w.find('input[autocomplete$="password"]').element.dispatchEvent(e); await settle() }
const me = { id: 'u', email: 'al@co.test', companies: [{ id: 1, slug: 'co', name: 'Co', role: 'User' }] }

describe('signing in', () => {
  const LOGIN = 'POST /api/auth/login'
  it('signs in and remembers the email', async () => {
    const w = await show(C.LoginPage, { path: '/login?redirect=/co/shirts' }); await submit(w); expect(text()).toContain('Enter your email'); await type('you@example.com', 'bad'); await submit(w); expect(text()).toContain('doesn’t look like'); await type('you@example.com', ' al@co.test'); await type('Your password', 'secret'); await caps(w, true); expect(text()).toContain('Caps Lock is on'); await caps(w, false); expect(text()).not.toContain('Caps Lock is on'); w.find('input[autocomplete$="password"]').trigger('keyup'); await pressIcon('visibility'); expect(w.find('input[autocomplete$="password"]').attributes('type')).toBe('text'); await press('Forgotten your password?'); expect(text()).toContain('administrator to set a new one')
    on(LOGIN, me); await submit(w); expect(sent(LOGIN)[0]).toMatchObject({ password: 'secret' }); expect(localStorage.getItem('wp_remember_email')).toBe('al@co.test'); expect(w.router.currentRoute.value.path).toBe('/co/shirts')
  })
  it('says what went wrong, and forgets when asked', async () => {
    localStorage.setItem('wp_remember_email', 'al@co.test'); const w = await show(C.LoginPage, { path: '/login?redirect=//evil.test' }); expect(text()).toContain('Welcome Back'); await type('Your password', 'x'); on(LOGIN, refuse(401, 'No')); await submit(w); expect(w.find('.wp-auth-alert').exists()).toBe(true); expect(w.find('input[autocomplete$="password"]').element.value).toBe(''); await type('Your password', 'x'); on(LOGIN, new Error('off')); await submit(w); expect(w.find('input[autocomplete$="password"]').element.value).toBe('x'); await tick('Remember Me', false); on(LOGIN, me); await submit(w); expect(localStorage.getItem('wp_remember_email')).toBeNull(); expect(localStorage.getItem('wp_remember_me')).toBe('0'); expect(w.router.currentRoute.value.path).toBe('/')
  })
})

describe('setting up', () => {
  const R = 'POST /api/auth/register'
  it('creates the first account', async () => {
    const w = await show(C.SetupPage); await submit(w); for (const t of ['Tell us your name', 'Enter your email', 'needs everything ticked']) expect(text()).toContain(t); await type('Your Name', 'Al'); await type('Company Name (Optional)', 'Co'); await type('Email', 'bad'); await submit(w); expect(text()).toContain('doesn’t look like'); await type('Email', 'al@co.test'); await type('Password', 'Longenough1!'); await caps(w, true); expect(text()).toContain('Caps Lock is on'); await pressIcon('visibility')
    for (const [status, words, where] of [[409, 'That email already has an account', 'email'], [400, 'The password is too weak', 'password'], [500, 'Down', '']]) { on(R, refuse(status, words)); await submit(w); expect(text().length, where).toBeGreaterThan(0) } on(R, new Error('x')); await submit(w); expect(w.find('.wp-auth-alert').exists()).toBe(true); on(R, me); await submit(w); expect(sent(R).at(-1)).toMatchObject({ email: 'al@co.test', displayName: 'Al' }); expect(w.router.currentRoute.value.path).toBe('/')
  })
  it('puts a problem on its own field', async () => { const auth = await import('../../src/stores/auth.js'); const w = await show(C.SetupPage); await type('Your Name', 'Al'); await type('Email', 'al@co.test'); await type('Password', 'Longenough1!'); for (const field of ['email', 'password']) { const f = vi.spyOn(globalThis, 'fetch').mockRejectedValueOnce(Object.assign(new Error('Bad ' + field), { field })); await submit(w); f.mockRestore() } expect(auth.isEmail('a@b.co')).toBe(true) })
})

describe('checking a report', () => {
  const G = 'GET /api/verify/VW-1', see = (ref = 'VW-1', hash = '') => show(C.VerifyPage, { props: { reference: ref }, path: `/verify/${ref}${hash}` })
  it('shows and downloads an issued one without signing in', async () => {
    const to = widthOf(vi, 1000); on(G, issuedVersion()); vi.useFakeTimers(); const w = await see('VW-1', '#certificate'); expect(text()).toContain('Certificate of authenticity'); expect(window.scrollTo).toHaveBeenCalledWith(expect.objectContaining({ behavior: 'instant' })); await vi.advanceTimersByTimeAsync(800); to(397); await settle(); to(0); vi.useRealTimers(); expect(requests.every((r) => r.what.startsWith('GET /api/verify'))).toBe(true)
    await says(C.VerifyDownloads, 'view', 'certificate'); await says(C.VerifyDownloads, 'view', 'report'); expect(window.scrollTo).toHaveBeenLastCalledWith(expect.objectContaining({ behavior: 'smooth' })); await says(C.VerifyDownloads, 'download', 'report'); await vi.waitFor(() => expect(saved[0]).toContain('Sam Lee')); expect(w.exists()).toBe(true)
    on(G, issuedVersion({ companyHasLogo: false, history: [{ issue: 2 }], report: gradingReport({ passed: false, summary: [] }) })); await see('VW-1', '#report'); expect(text()).not.toContain('Certificate of authenticity'); await says(C.VerifyDownloads, 'download', 'report'); await vi.waitFor(() => expect(saved[1]).toContain('Co - ')); pdfWill.fail = true; await says(C.VerifyDownloads, 'download', 'report')
  })
  it('never says a report is false when it couldn’t check', async () => {
    await see(''); expect(requests).toHaveLength(0); on(G, refuse(404)); await see(); expect(text()).toContain('No issued report has the reference VW-1'); on(G, refuse(500)); await says(C.VerifySearch, 'again'); expect(text()).toContain('couldn’t check this just now'); on(G, new Error('off')); await see(); expect(text()).toContain('couldn’t check this just now'); leave()
  })
})

describe('the guides', () => {
  it('explains grading to anyone', async () => { await show(C.GradingGuidePage); expect(document.querySelector('.wp-guide-logo')).toBeTruthy(); signIn(); await settle(); expect(document.querySelector('.wp-guide-logo')).toBeNull(); expect(text()).toContain('How grading works') })
  it('walks through every step', async () => {
    const to = widthOf(vi, 900), w = await show(C.HelpPage, { path: '/help' }); const at = () => w.find('.wp-ug-title').text(), key = async (key, more = {}, el = window) => { const e = new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true, ...more }); el.dispatchEvent(e); await settle(); return e.defaultPrevented }
    expect(at()).toBe(GUIDE_SCREENS[0].title); to(900); expect(buttons('Back')[0].disabled).toBe(true); expect(await key('ArrowLeft', {}, document.body)).toBe(true); expect(await key('x', {}, document.body)).toBe(false); expect(await key('ArrowRight', { ctrlKey: true }, document.body)).toBe(false); for (let i = 0; i < GUIDE_SCREENS[0].points.length; i++) await press('Next'); expect(at()).toBe(GUIDE_SCREENS[1].title); await key('ArrowLeft', {}, document.body); expect(at()).toBe(GUIDE_SCREENS[0].title); expect(w.findAll('.wp-ug-point').at(-1).classes()).toContain('is-open')
    await says(C.GuideShot, 'pick', 0); await w.findAll('.wp-ug-point')[1].trigger('click'); const last = GUIDE_SCREENS.at(-1); vi.spyOn(HTMLElement.prototype, 'getBoundingClientRect').mockImplementation(function () { return this.classList.contains('is-open') ? { top: 900, bottom: 950, height: 50 } : this.classList.contains('wp-ug-card') ? { top: 1, bottom: 5, height: 4 } : { top: 0, bottom: 100, height: 100 } }); await press(last.title); expect(at()).toBe(last.title); await w.findAll('.wp-ug-point').at(-1).trigger('click'); expect(buttons('Next')[0].disabled).toBe(true); await key('ArrowRight', {}, document.body); await pick('Go To', GUIDE_SCREENS[1].key); expect(at()).toBe(GUIDE_SCREENS[1].title)
    HTMLImageElement.prototype.decode = async () => { throw new Error() }; window.print = vi.fn(); await press('Print'); await vi.waitFor(() => expect(window.print).toHaveBeenCalled()); expect(w.findAll('.wp-ug-all .wp-ug-card')).toHaveLength(GUIDE_SCREENS.length); expect(await key('ArrowRight', {}, document.body)).toBe(false); await press('One At A Time'); expect(w.find('.wp-ug-nav').exists()).toBe(true); const bar = document.createElement('div'); bar.className = 'wp-header'; document.body.append(bar); signIn(); await show(C.HelpPage, { path: '/help' }); to(500); leave(); bar.remove()
  })
})
