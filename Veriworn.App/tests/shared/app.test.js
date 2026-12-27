import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { mount } from '@vue/test-utils'
import { createMemoryHistory, createRouter } from 'vue-router'
import { Screen } from 'quasar'
import App from '../../src/App.vue'
import { auth } from '../../src/stores/auth.js'
import { companySlug } from '../../src/stores/companyAddress.js'
import { useUnsavedChanges } from '../../src/composables/unsavedChanges.js'
import { questions, willAnswer } from '../support/asked.js'
import { on, refuse, requests } from '../support/server.js'
import { hints, press, settle, signIn, signOut, text } from '../support/page.js'

let app
const open = async (path, meta = {}, page = { render: () => 'Page' }) => {
  app?.unmount(); const router = createRouter({ history: createMemoryHistory(), routes: [{ path: '/:all(.*)*', meta, component: page }] }); await router.push(path); app = mount(App, { attachTo: document.body, global: { plugins: [router] } }); await settle(); return { w: app, router }
}
beforeEach(() => signIn())
afterEach(() => { app?.unmount(); app = null })

describe('the site’s frame', () => {
  it('shows a company its own name, menu and missing key', async () => {
    on('GET /api/status', { apiKeyConfigured: false, canManageCompany: true }); await open('/co/shirts'); for (const t of ['Co Shirts', 'Photo Libraries', 'Connect API Key', 'AB']) expect(text()).toContain(t); expect(text()).not.toContain('Companies')
    on('GET /api/status', { apiKeyConfigured: false }); auth.user.companies[0].hasLogo = true; await open('/co/shirts'); expect(text()).toContain('paused until a company admin'); expect(document.querySelector('.wp-company-logo img')).toBeTruthy(); on('GET /api/status', refuse(500)); auth.user = { ...auth.user, displayName: '', email: 'zed@co.test' }; await settle(); expect(text()).toContain('ZE'); expect(text()).not.toContain('paused')
  })
  it('offers Admin only to admins', async () => {
    companySlug.value = ''; await open('/'); expect(text()).toContain('Companies'); expect(text()).not.toContain('Admin'); auth.user.isAdmin = true; auth.user.displayName = 'Cher'; await settle(); expect(text()).toContain('Admin'); expect(text()).toContain('CH'); expect(requests).toHaveLength(0); await press('Account menu for Cher'); expect(text()).toContain('Administration'); expect(text()).toContain('al@co.test')
  })
  it('signs out', async () => { on('GET /api/status', { apiKeyConfigured: true }); on('POST /api/auth/logout', undefined); const { router } = await open('/co/shirts'); await press('Account menu for Al Bee'); await press('Sign Out'); await vi.waitFor(() => expect(router.currentRoute.value.path).toBe('/login')); expect(auth.user).toBeNull(); expect(text()).not.toContain('Photo Libraries') })
  it('stays signed in when the person would lose work', async () => {
    on('GET /api/status', { apiKeyConfigured: true }); await open('/co/shirts/4/setup/details', {}, { setup() { useUnsavedChanges(() => 'your answers'); return () => 'Page' } }); expect(document.querySelector('.wp-site-foot')).toBeNull()
    willAnswer('cancel'); await press('Account menu for Al Bee'); await press('Sign Out'); expect(questions[0].message).toContain('your answers'); expect(auth.user).not.toBeNull(); expect(requests.some((r) => r.what.includes('logout'))).toBe(false)
  })
  it('greets guests on open pages', async () => { signOut(); await open('/help', { guestHeader: true }); expect(text()).toContain('Sign In'); await open('/login'); expect(document.querySelector('.wp-header')).toBeNull(); auth.user = { email: '', companies: [] }; Screen.gt.sm = true; await settle(); expect(text()).toContain('?'); Screen.gt.sm = false; await settle(); expect(hints(app)).toContain('Help Guide'); Screen.gt.sm = true; })
})

it('the app starts', async () => { signOut(); auth.ready = false; on('GET /api/auth/me', refuse(401)); on('GET /api/auth/setup-needed', { needed: false }); document.body.innerHTML = '<div id="app"></div>'; await import('../../src/main.js'); await vi.waitFor(() => expect(document.querySelector('#app').innerHTML).not.toBe('')) }, 60000)
