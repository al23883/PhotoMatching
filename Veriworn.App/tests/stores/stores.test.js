import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { nextTick } from 'vue'
import * as a from '../../src/stores/auth.js'
import { candidateOf, noteCandidate } from '../../src/stores/candidate.js'
import { apiUrl, companyLogoUrl, companyPath, companySlug } from '../../src/stores/companyAddress.js'
import { checkConnection, connection, openAgain, reach } from '../../src/stores/connection.js'
import { notifyDataChanged, onDataChanged } from '../../src/stores/dataChanged.js'
import { clubOrCountryOptions, colorFor, loadLookups, lookups } from '../../src/stores/lookups.js'
import { api, setUnauthorizedHandler } from '../../src/services/api.js'
import * as activity from '../../src/services/activity.js'
import { notices, told } from '../support/asked.js'
import { on, refuse, requests, sent } from '../support/server.js'

const { auth } = a
const offline = () => new TypeError('Failed to fetch')
beforeEach(() => { auth.user = null; companySlug.value = ''; Object.assign(connection, { lost: false, stuck: 0, attempt: 0 }) })
afterEach(() => setUnauthorizedHandler(null))

describe('signing in', () => {
  const ME = 'GET /api/auth/me', LOGIN = 'POST /api/auth/login', REG = 'POST /api/auth/register'
  it('finds out who is signed in', async () => {
    on(ME, { id: 1 }); expect(await a.loadMe()).toEqual({ id: 1 }); expect(auth.ready).toBe(true)
    on(ME, refuse(401)); expect(await a.loadMe()).toBeNull()
    on(ME, offline()); expect(await a.loadMe()).toBeNull()
  })
  it('signs in with a trimmed email', async () => {
    on(LOGIN, { id: 1 }); await a.login(' a@b.c ', 'pw')
    expect(sent(LOGIN)).toEqual([{ email: 'a@b.c', password: 'pw', rememberMe: true }])
  })
  it.each([[refuse(401), 'credentials', 'don’t match'], [refuse(400), 'credentials', 'don’t match'], [refuse(429), 'busy', 'Too many'], [refuse(503), 'server', 'our side'], [offline(), 'offline', 'couldn’t reach']])('explains a failure (%#)', async (answer, kind, words) => {
    on(LOGIN, answer)
    await expect(a.login('a@b.c', 'x')).rejects.toMatchObject({ kind, message: expect.stringContaining(words) })
    expect(auth.user).toBeNull()
  })
  it('creates the first account, with its errors in plain words', async () => {
    on(REG, { id: 1 }); await a.register('a@b.c ', 'pw', ' Al '); expect(sent(REG)[0]).toEqual({ email: 'a@b.c', password: 'pw', displayName: 'Al', companyName: '' })
    const fails = (answer) => { on(REG, answer); return a.register('a', 'b', 'c').catch((e) => e) }
    expect(await fails(refuse(400, 'Email a is already taken.'))).toMatchObject({ kind: 'exists', field: 'email' })
    expect(await fails(refuse(400, 'Email is invalid'))).toMatchObject({ kind: 'invalid', field: 'email' })
    expect(await fails(refuse(400, { detail: 'Passwords must…' }))).toMatchObject({ field: 'password' })
    expect(await fails(refuse(400, { title: 'Closed' }))).toMatchObject({ field: null, message: 'Closed' })
    expect((await fails(refuse(400, {}))).message).toBe('{}')
    expect((await fails(new Response('plain', { status: 400 }))).message).toBe('plain')
    expect((await fails(new Response('', { status: 400 }))).message).toContain('couldn’t create')
    expect((await fails(refuse(500))).kind).toBe('server')
  })
  it('knows a new installation', async () => {
    on('GET /api/auth/setup', { needsSetup: true }); expect(await a.needsSetup()).toBe(true)
    on('GET /api/auth/setup', refuse(500)); expect(await a.needsSetup()).toBe(false)
    on('GET /api/auth/setup', offline()); expect(await a.needsSetup()).toBe(false)
  })
  it('checks passwords and emails', () => {
    expect(a.passwordRules.map((r) => r.test('abc'))).toEqual([false, true, false])
    expect([a.isEmail(' a@b.c '), a.isEmail('a@b'), a.isEmail(null)]).toEqual([true, false, false])
  })
  it('signs out even when the server can’t be told', async () => {
    auth.user = { id: 1 }; on('POST /api/auth/logout', refuse(500)); await a.logout(); expect(auth.user).toBeNull()
  })
  it('re-reads the user, keeping what it knew when it can’t', async () => {
    auth.user = { id: 1 }
    on(ME, refuse(500)); expect(await a.refreshMe()).toEqual({ id: 1 })
    on(ME, offline()); expect(await a.refreshMe()).toEqual({ id: 1 })
    on(ME, { id: 2 }); expect(await a.refreshMe()).toEqual({ id: 2 })
  })
  it('knows the open company and what the person may do in it', () => {
    expect([a.currentCompany(), a.canManageCompany(), a.myRoleLabel('User')]).toEqual([null, false, 'User'])
    auth.user = { companies: [{ slug: 'co', role: 'User' }, { slug: 'two', role: 'CompanyAdmin' }] }; companySlug.value = 'co'
    expect([a.currentCompany().slug, a.canManageCompany(), a.canManageCompany(auth.user.companies[1]), a.myRoleLabel('CompanyAdmin')]).toEqual(['co', false, true, 'Company Admin'])
    auth.user.isAdmin = true
    expect([a.canManageCompany(), a.myRoleLabel('User'), a.myRoleLabel('odd')]).toEqual([true, 'Admin', 'Admin'])
  })
})

describe('the company in the address', () => {
  it('goes into every company API address, and no other', () => {
    companySlug.value = 'co'
    expect([apiUrl('/api/runs/8'), apiUrl('/api/settings?x'), apiUrl('/api/shirts'), apiUrl('/api/auth/me'), apiUrl('/api/shirtsx'), apiUrl('/api/runs', 'two')])
      .toEqual(['/api/c/co/runs/8', '/api/c/co/settings?x', '/api/c/co/shirts', '/api/auth/me', '/api/shirtsx', '/api/c/two/runs'])
    expect([companyPath(), companyPath('/x', 'two'), companyLogoUrl({ slug: 'a', logoVersion: 2 }), companyLogoUrl({ slug: 'a' })]).toEqual(['/co', '/two/x', '/api/c/a/settings/logo?v=2', '/api/c/a/settings/logo?v='])
  })
})

describe('the connection', () => {
  it('says when the server is gone, keeps checking, and opens a stuck page again', async () => {
    vi.useFakeTimers()
    const ME = 'GET /api/auth/me'
    on(ME, new Response(null, { status: 503 })); connection.stuck = 1
    await expect(reach('/api/auth/me')).rejects.toMatchObject({ unreachable: true })
    expect(connection.lost).toBe(true)
    await vi.advanceTimersByTimeAsync(5000); expect(requests).toHaveLength(2)
    on(ME, {}); await vi.advanceTimersByTimeAsync(5000)
    expect([connection.lost, connection.attempt]).toEqual([false, 1])
    window.dispatchEvent(new Event('online')); expect(requests).toHaveLength(3)
    connection.lost = true; connection.stuck = 0; window.dispatchEvent(new Event('online')); await vi.advanceTimersByTimeAsync(0)
    expect([connection.lost, connection.attempt]).toEqual([false, 1])
    openAgain(); expect(connection.attempt).toBe(2)
  })
  it('passes on a request that was stopped on purpose', async () => {
    on('GET /x', Object.assign(new Error('stop'), { name: 'AbortError' }))
    await expect(reach('/x')).rejects.toThrow('stop'); expect(connection.lost).toBe(false)
    await checkConnection(); expect(connection.checking).toBe(false)
  })
})

describe('api', () => {
  it('sends JSON and forms, and reads what comes back', async () => {
    on('GET /x', { a: 1 }); on('POST /x', undefined); on('PUT /x', new Response('text', { headers: { 'content-type': 'text/plain' } })); on('DELETE /x', new Response('bare'))
    expect(await api.get('/x')).toEqual({ a: 1 }); expect(await api.post('/x', { b: 2 })).toBeNull()
    expect(await api.put('/x')).toBe('text'); expect(await api.del('/x')).toBe('bare')
    const form = new FormData(); await api.upload('/x', form); await api.putForm('/x', form)
    expect(sent('POST /x')).toEqual([{ b: 2 }, form]); expect(connection.loading).toBe(0)
  })
  it('manages an answer with no type', async () => {
    globalThis.fetch = async () => ({ ok: true, status: 200, headers: new Headers(), text: async () => 'x' }); expect(await api.get('/x')).toBe('x')
    globalThis.fetch = async () => ({ ok: false, status: 400, statusText: 'Bad', text: async () => { throw new Error() } }); await expect(api.get('/x')).rejects.toThrow('400 Bad')
  })
  it('explains refusals', async () => {
    const said = async (r) => { on('GET /x', r); await api.get('/x').catch(() => {}); return told().at(-1) }
    expect(await said(refuse(400, 'Words'))).toBe('Words')
    expect(await said(refuse(400, { detail: 'D' }))).toBe('D'); expect(await said(refuse(400, { title: 'T' }))).toBe('T'); expect(await said(refuse(400, {}))).toBe('{}')
    expect(await said(new Response('raw', { status: 400 }))).toBe('raw')
    expect(await said(new Response('', { status: 404, statusText: 'Gone' }))).toBe('404 Gone')
    expect(await said(new Response('', { status: 500 }))).toContain('our side')
    expect(connection.failure).toMatchObject({ status: 500 })
  })
  it('says a change didn’t go through, but not for reading or quiet things', async () => {
    on('GET /x', offline()); on('POST /x', offline())
    await expect(api.get('/x')).rejects.toThrow(); await expect(api.quietPost('/x')).rejects.toThrow(); expect(notices).toHaveLength(0)
    await expect(api.post('/x')).rejects.toThrow(); expect(told()[0]).toContain('didn’t go through')
    on('POST /x', refuse(400)); await expect(api.quietPost('/x')).rejects.toThrow('400'); expect(notices).toHaveLength(1)
  })
  it('sends the person to sign in when their session has ended', async () => {
    const out = vi.fn(); setUnauthorizedHandler(out)
    on('GET /x', refuse(401)); await expect(api.get('/x')).rejects.toThrow('Not signed in'); expect(out).toHaveBeenCalledOnce()
    on('POST /api/auth/x', refuse(401)); await expect(api.post('/api/auth/x')).rejects.toThrow('No.'); expect(out).toHaveBeenCalledOnce()
  })
})

describe('activity', () => {
  it('tells the log quietly', async () => {
    on('POST /api/shirts/4/activity', undefined); on('POST /api/page-views', refuse(500))
    await activity.stepOpened(4, 'photos'); await activity.reportDownloaded(4); await activity.certificateDownloaded(4); await activity.pageViewed('/a', 'A')
    expect(sent('POST /api/shirts/4/activity')).toEqual([{ activity: 'StepOpened', step: 'Photos' }, { activity: 'ReportDownloaded' }, { activity: 'CertificateDownloaded' }])
    expect(notices).toHaveLength(0)
  })
})

describe('data changed', () => {
  it('tells listeners once per burst, only of what feeds a grade', async () => {
    vi.useFakeTimers(); const heard = vi.fn(), stop = onDataChanged(heard)
    notifyDataChanged('/api/profile'); notifyDataChanged('/api/runs/1'); notifyDataChanged('/api/shirts/1/grading')
    await vi.advanceTimersByTimeAsync(400); expect(heard.mock.calls).toEqual([[{ url: '/api/shirts/1/grading' }]])
    notifyDataChanged(); await vi.advanceTimersByTimeAsync(400); expect(heard).toHaveBeenLastCalledWith({ url: '' })
    window.dispatchEvent(new Event('wp-data-changed')); await vi.advanceTimersByTimeAsync(400); expect(heard).toHaveBeenLastCalledWith({})
    stop(); notifyDataChanged(); await vi.advanceTimersByTimeAsync(400); expect(heard).toHaveBeenCalledTimes(3)
  })
  it('hears other tabs, and works without them', async () => {
    const heard = vi.fn(), stop = onDataChanged(heard, 0), other = new BroadcastChannel('wp-data-changed')
    other.postMessage({ url: '/api/runs/1' }); await vi.waitFor(() => expect(heard).toHaveBeenCalledWith({ url: '/api/runs/1', remote: true })); other.close(); stop()
    vi.stubGlobal('BroadcastChannel', undefined); vi.resetModules()
    const alone = await import('../../src/stores/dataChanged.js'), h2 = vi.fn(), s2 = alone.onDataChanged(h2, 0)
    alone.notifyDataChanged('/api/runs/2'); await vi.waitFor(() => expect(h2).toHaveBeenCalled()); s2()
  })
})

describe('lookups', () => {
  it('loads once, unless asked again', async () => {
    const d = { kitTypes: ['Home', 'Away'], manufacturers: ['b', 'a'], clubCountries: [{ value: 'FC', color1: '#1', color2: '#2' }, { value: 'One', color1: '#1' }, { value: 'England', isCountry: true }] }
    on('GET /api/lookups', d); await loadLookups(); await loadLookups(); expect(requests).toHaveLength(1)
    expect(lookups).toMatchObject({ kitTypes: ['Away', 'Home'], competitions: [], clubs: ['FC', 'One'], countries: ['England'] })
    expect([clubOrCountryOptions(true), clubOrCountryOptions(false)]).toEqual([['England'], ['FC', 'One']])
    expect([colorFor('FC'), colorFor('One'), colorFor('England'), colorFor('?')]).toEqual([['#1', '#2'], ['#1', '#1'], ['#8A929B', '#D7DCE1'], ['#8A929B', '#D7DCE1']])
    await loadLookups(true); expect(requests).toHaveLength(2)
  })
})

describe('the candidate match', () => {
  it('is the closest game not left out, and its changes are told', () => {
    const p = (id, event) => ({ id, image: { event }, findings: [] })
    expect(candidateOf([p(1, 'A'), p(2, 'B')]).game).toBe('A'); expect(candidateOf([p(1, 'A')], ['A'])).toBeNull()
    noteCandidate(null, 'A'); noteCandidate(1, undefined); noteCandidate(1, null); expect(notices).toHaveLength(0)
    noteCandidate(1, 'A'); noteCandidate(1, 'B'); noteCandidate(1, null)
    expect(notices.map((n) => [n.message, n.caption])).toEqual([['Candidate match changed to A', 'A game now matches your shirt\'s details.'], ['Candidate match changed to B', 'It was A.'], ['No candidate match now', 'It was B.']])
  })
})

describe('ring style', () => {
  const load = async (saved) => { vi.resetModules(); if (saved !== undefined) localStorage.setItem('wp-compare-rings', saved); return import('../../src/stores/ringStyle.js') }
  it('keeps what was chosen, when it makes sense', async () => {
    const r = await load(); expect({ ...r.ringStyle }).toEqual({ width: 2, size: 80 })
    r.ringStyle.width = 3; await nextTick(); expect(JSON.parse(localStorage.getItem('wp-compare-rings'))).toEqual({ width: 3, size: 80 })
    expect((await load()).ringStyle.width).toBe(3); expect({ ...(await load('{"width":99,"size":50}')).ringStyle }).toEqual({ width: 2, size: 50 })
    const bad = await load('{'); expect(bad.ringStyle.size).toBe(80); bad.ringStyle.size = 40; bad.resetRingStyle(); expect(bad.ringStyle.size).toBe(80)
  })
})
