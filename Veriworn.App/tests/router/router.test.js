import { beforeEach, describe, expect, it, vi } from 'vitest'
import { authGuard } from '../../src/router/authGuard.js'
import { recordPageView } from '../../src/router/pageViews.js'
import { routes } from '../../src/router/routes.js'
import { router } from '../../src/router/index.js'
import { auth } from '../../src/stores/auth.js'
import { companySlug } from '../../src/stores/companyAddress.js'
import { connection } from '../../src/stores/connection.js'
import { lookups } from '../../src/stores/lookups.js'
import { api } from '../../src/services/api.js'
import * as pt from '../../src/composables/pageTransition.js'
import { told } from '../support/asked.js'
import { on, refuse, requests, sent } from '../support/server.js'

const co = { id: 1, slug: 'co' }, two = { id: 2, slug: 'two' }
const go = (path) => authGuard(router.resolve(path))
beforeEach(() => { auth.ready = true; auth.user = { companies: [co] }; lookups.loaded = true })

describe('who may open a page', () => {
  it('sends anyone not signed in to sign in, remembering the page', async () => {
    auth.ready = false; on('GET /api/auth/me', refuse(401))
    expect(await go('/co/shirts?a=1')).toEqual({ path: '/login', query: { redirect: '/co/shirts?a=1' } })
    for (const page of ['/admin/users', '/profile', '/']) expect(await go(page)).toMatchObject({ path: '/login' })
    for (const page of ['/verify/R', '/help', '/grading-guide']) expect(await go(page)).toBe(true)
  })
  it('keeps everyone but admins out of administration', async () => {
    for (const page of ['/admin/overview', '/admin/users', '/admin/audit-log', '/admin/data/kit-types', '/admin/issued-reports/R/1', '/admin/shirt-sizes/runs']) {
      auth.user.isAdmin = false; expect(await go(page)).toBe('/')
      auth.user.isAdmin = true; expect(await go(page)).toBe(true)
    }
  })
  it('keeps people out of companies that aren’t theirs', async () => {
    expect(await go('/co/shirts')).toBe(true)
    for (const page of ['/two/shirts', '/two/results/5', '/two/settings']) expect(await go(page)).toBe('/')
    expect(told()[0]).toContain('don’t have access')
  })
  it('looks again before refusing an admin a new company', async () => {
    auth.user.isAdmin = true; on('GET /api/auth/me', { isAdmin: true, companies: [co, two] })
    expect(await go('/two/shirts')).toBe(true); expect(await go('/three/shirts')).toBe('/')
  })
  it('shows sign-in or set-up only when they are needed', async () => {
    expect(await go('/login')).toBe('/')
    auth.user = null; on('GET /api/auth/setup', { needsSetup: true }); expect([await go('/login'), await go('/setup')]).toEqual(['/setup', true])
    on('GET /api/auth/setup', { needsSetup: false }); expect([await go('/login'), await go('/setup')]).toEqual([true, '/login'])
  })
  it('gives old addresses their company when it can only mean one', async () => {
    expect(await go('/runs/8?x=1')).toEqual({ path: '/co/results/8', query: { x: '1' } })
    expect(await go('/shirts')).toEqual({ path: '/co/shirts', query: {} })
    expect([await go('/company/1'), await go('/company/9')]).toEqual([{ path: '/co/settings', query: {} }, '/'])
    auth.user.companies = [co, two]; expect(await go('/shirts')).toBe('/')
  })
  it('opens the page even when the lists fail to load', async () => {
    lookups.loaded = false; on('GET /api/lookups', refuse(500)); expect(await go('/profile')).toBe(true)
    await vi.waitFor(() => expect(told()).toHaveLength(1))
  })
})

describe('addresses', () => {
  it('has a page behind each one', async () => {
    const all = (list) => list.flatMap((r) => [r, ...all(r.children || [])])
    for (const r of all(routes)) if (typeof r.component === 'function') expect((await r.component()).default).toBeTruthy()
  }, 60000)
  it('redirects old and short ones', async () => {
    auth.user.isAdmin = true
    const at = async (p) => { await router.push(p); return router.currentRoute.value.path }
    expect(await at('/co')).toBe('/co/shirts'); expect(companySlug.value).toBe('co')
    expect(await at('/co/shirts/5')).toBe('/co/shirts/5/setup'); expect(document.title).toBe('Shirt Setup · veriworn')
    expect(await at('/data/players')).toBe('/admin/data/players'); expect(await at('/data')).toBe('/admin/data/kit-types')
    expect(await at('/shirt-sizes/sizes')).toBe('/admin/shirt-sizes/records'); expect(await at('/shirt-sizes/runs')).toBe('/admin/shirt-sizes/runs')
    expect(await at('/shirt-sizes')).toBe('/admin/shirt-sizes/spider'); expect(await at('/no/such/page/here')).toBe('/')
    const props = routes.find((r) => r.meta?.company).children.find((c) => c.path === 'results/:id').props
    expect(props({ params: { company: 'co', id: '5' } })).toEqual({ id: '5' })
  }, 60000)
  it('goes to sign in when the session ends', async () => {
    on('GET /x', refuse(401)); on('GET /api/auth/setup', {})
    await expect(api.get('/x')).rejects.toThrow(); expect(auth.user).toBeNull()
    await vi.waitFor(() => expect(router.currentRoute.value.path).toBe('/login'))
    await expect(api.get('/x')).rejects.toThrow(); expect(router.currentRoute.value.path).toBe('/login')
  })
})

describe('a page that can’t be fetched', () => {
  it('loads afresh once, but not without a connection or for other faults', async () => {
    const assign = vi.fn(); vi.stubGlobal('location', { assign, origin: 'http://localhost' }); Object.defineProperty(window, 'location', { value: { assign, origin: 'http://localhost' }, configurable: true, writable: true })
    let fault = new Error('Failed to fetch dynamically imported module'); vi.spyOn(console, 'error').mockImplementation(() => {}); vi.spyOn(console, 'warn').mockImplementation(() => {})
    router.addRoute({ path: '/broken/x/y', component: () => Promise.reject(fault), meta: { public: true } })
    on('GET /api/auth/me', {}); auth.user = { companies: [] }; await router.push('/help')
    const open = () => router.push('/broken/x/y').catch(() => {})
    await open(); await vi.waitFor(() => expect(assign).toHaveBeenCalledWith('/broken/x/y'))
    const asked = requests.length; await open(); await vi.waitFor(() => expect(requests.length).toBeGreaterThan(asked)); expect(assign).toHaveBeenCalledOnce()
    fault = new Error('other'); await open(); expect(assign).toHaveBeenCalledOnce()
    await router.push('/grading-guide'); expect(sessionStorage.getItem('wp-reloaded-for')).toBeNull()
    fault = new Error('preload CSS'); connection.lost = false; on('GET /api/auth/me', new TypeError('off')); await open(); await vi.waitFor(() => expect(connection.lost).toBe(true)); expect(assign).toHaveBeenCalledOnce()
    connection.lost = false
  }, 60000)
})

describe('page views', () => {
  const PV = 'POST /api/page-views'
  it('records each page once, by its name', () => {
    on(PV, undefined); const see = (p, failed) => recordPageView(router.resolve(p), null, failed)
    see('/co/shirts/5/setup/details'); see('/co/shirts/5/setup/photos'); see('/admin/data/players'); see('/admin/issued-reports/R/1'); see('/admin'); see('/profile', new Error())
    expect(sent(PV)).toEqual([{ path: '/co/shirts/5/setup', page: 'Shirt Setup' }, { path: '/admin/data/players', page: 'Administration · Players' }, { path: '/admin/issued-reports/R/1', page: 'Administration · Issued Reports' }, { path: '/admin', page: 'Administration' }])
    auth.user = null; see('/help'); expect(sent(PV)).toHaveLength(4)
  })
})

describe('page transitions', () => {
  it('knows forward, back and level', () => {
    const t = (to, from, first) => { pt.choosePageTransition({ path: to }, { path: from, matched: first ? [] : [1] }); return pt.pageTransition.value }
    expect([t('/co/shirts/1', '/co/shirts'), t('/co/shirts', '/co/shirts/1'), t('/admin/data/x', '/profile'), t('/a/b', '/', true)]).toEqual(['wp-page-forward', 'wp-page-back', 'wp-page', 'wp-page'])
    expect([pt.pageKey('/admin/users'), pt.pageKey('/co/shirts/1/setup/photos'), pt.pageKey('/co/shirts')]).toEqual(['/admin', '/co/shirts/1/setup', '/co/shirts'])
  })
  it('waits for the old page to go before scrolling', async () => {
    await pt.whenPageLeft(); pt.pageLeaving(); let done = false; const w = pt.whenPageLeft().then(() => { done = true })
    await Promise.resolve(); expect(done).toBe(false); pt.pageLeft(); await w; expect(done).toBe(true)
  })
})
