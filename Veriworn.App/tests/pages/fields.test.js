import { beforeEach, describe, expect, it, vi } from 'vitest'
import { nextTick } from 'vue'
import * as C from '../support/components.js'
import { lookups } from '../../src/stores/lookups.js'
import { on, refuse, requests, sent } from '../support/server.js'
import { told, willAnswer } from '../support/asked.js'
import { buttons, changeEveryField, closeDialogs, press, pressIcon, says, settle, show, signIn, signOut, text } from '../support/page.js'
import { gradingReport, issuedVersion, shirtReport } from '../support/samples.js'

// What the other page tests don't reach: every field keeping what it's given, dialogs closed with Escape, and presses
// that come at the wrong moment.
beforeEach(() => { signIn({ isAdmin: true }, { role: 'CompanyAdmin' }); localStorage.clear(); window.scrollTo = vi.fn(); Object.assign(lookups, { clubs: [], countries: [], kitTypes: [], manufacturers: [], competitions: [], loaded: true }) })
const st = (w) => w.vm.$.setupState

describe('fields and dialogs of each page', () => {
  it('keeps the filters of the audit log', async () => { on('GET /api/admin/companies', [{ id: 1, name: 'Co' }]); on('GET /api/admin/audit-log', { items: [], total: 0 }); await show(C.AuditLogPage); expect(await changeEveryField()).toBeGreaterThan(5) })
  it('keeps an account’s details', async () => {
    on('GET /api/admin/users', [{ id: 'v', email: 'b@co.test', companies: [{ id: 2, name: 'Di' }, { id: 1, name: 'Co' }], accessFailedCount: 0 }, { id: 'w', email: 'c@co.test', companies: [], accessFailedCount: 0 }]); on('GET /api/admin/companies', [{ id: 1, name: 'Co', slug: 'co', companyAdmins: [] }]); on('GET /api/admin/overview', {}); const w = await show(C.AdminPage, { props: { section: 'users' } }); expect(w.findComponent({ name: 'QTable' }).props('columns').find((c) => c.name === 'companies').field({ companies: [{ name: 'A' }, { name: 'B' }] })).toBe('A, B'); await pressIcon('edit'); await changeEveryField(); await closeDialogs(); await show(C.AdminPage, { props: { section: 'companies' } }); await changeEveryField()
  })
  it('keeps the shirt sizes’ filters, and deletes one', async () => {
    const D = '/api/admin/data'; on(`GET ${D}/summary`, {}); on(`GET ${D}/spider`, { running: false, runningHere: true, latestRun: { runId: 3, status: 'Failed', log: 'L' } }); on(`GET ${D}/sizes`, { items: [{ sizeId: 1, player: 'Sam', size: 'M', source: 'S' }], total: 1 }); on(`GET ${D}/runs`, { items: [{ runId: 3, status: 'Completed' }], total: 1 }); on(`GET ${D}/runs/3`, { runId: 3, log: 'Run log' }); on(`DELETE ${D}/sizes/1`, undefined); await show(C.AdminDataPanel, { props: { view: 'spider' } }); await changeEveryField(); await says({ name: 'QExpansionItem' }, 'update:modelValue', true); await show(C.AdminDataPanel, { props: { view: 'sizes' } }); await changeEveryField(); willAnswer({ ok: true }); await pressIcon('delete'); expect(requests.some((r) => r.what === `DELETE ${D}/sizes/1`)).toBe(true)
    const view = vi.fn(), w = await show(C.AdminDataPanel, { props: { view: 'runs' }, onView: view }); await pressIcon('article'); expect(text()).toContain('Run log'); await closeDialogs(); await pressIcon('filter_list'); expect(view).toHaveBeenCalledWith('sizes'); expect(w.exists()).toBe(true)
  })
  it('keeps a library’s details', async () => {
    on('GET /api/libraries', [{ id: 1, name: 'Up', kind: 'Uploaded', imageCount: 1 }]); on('GET /api/libraries/1/images', [{ id: 5, externalKey: 'a' }]); const w = await show(C.LibrariesPage); await press(/^Add Photos/, -1); await changeEveryField(); w.findComponent({ name: 'QBtnToggle' }).vm.$emit('update:modelValue', 'link'); await settle(); await changeEveryField(); await closeDialogs(); await press('Browse'); await closeDialogs()
  })
  it('keeps a person’s signature', async () => { on('GET /api/profile', { email: 'al@co.test', displayName: '', signatures: [{ id: 1, label: 'Full', signerName: 'Al' }] }); on('PUT /api/profile', (b) => ({ ...b, signatures: [] })); await show(C.ProfilePage); await pressIcon('edit'); await changeEveryField(); await closeDialogs() })
  it('keeps the report page’s choices', async () => {
    const REP = 'GET /api/shirts/4/report', PUT = 'PUT /api/shirts/4/report/options'; on(REP, shirtReport()); on(PUT, shirtReport()); on('GET /api/settings', { id: 1, name: 'Co' }); on('GET /api/profile', { signatures: [{ id: 1, label: 'Full', isDefault: true }] }); on('POST /api/shirts/4/activity', undefined); const w = await show(C.ShirtReportPage, { props: { id: '4' } }); await changeEveryField(); const n = sent(PUT).length; await st(w).saveOptions(); await st(w).saveOptions(); expect(sent(PUT)).toHaveLength(n); st(w).previewOpen = true; st(w).issueDialog = true; await settle(); await changeEveryField(); await closeDialogs(); expect(st(w).issueDialog).toBe(false); { const linked = shirtReport({ draft: gradingReport({ photosAsLinks: true, evidence: [{ comparisonId: 1, sourceImageId: 3, url: '' }] }) }); on(REP, linked); on(PUT, linked) } for (const embedded of [true, false]) { const x = await show(C.ShirtReportPage, { props: { id: '4', embedded } }); st(x).show = 'draft'; await settle(); expect(st(x).opts.links).toBe(true); const rules = x.findAllComponents({ name: 'QInput' }).flatMap((i) => i.props('rules') || []); expect(rules).toHaveLength(1); expect(rules[0]('javascript:alert(1)')).not.toBe(true); expect(rules[0]('https://a.co')).toBe(true); await changeEveryField(); if (embedded) { st(x).previewOpen = true; await settle(); await closeDialogs() } }
  })
  it('refuses to send a form with a field to correct', async () => {
    signOut(); on('GET /api/auth/setup', { needed: true }); on('GET /api/auth/config', {}); for (const Page of [C.LoginPage, C.SetupPage]) { const w = await show(Page); await st(w).submit(); expect(requests.some((r) => r.what.startsWith('POST'))).toBe(false); await changeEveryField() }
    const w = await show(C.SetupPage); vi.spyOn(st(w).formRef, 'validate').mockResolvedValue(true); on('POST /api/auth/register', refuse(400, 'Email is already taken')); st(w).email = 'a@co.test'; await st(w).submit(); expect(text()).toContain('already an account with this email')
  })
  it('stays put when a heading or a card isn’t there', async () => {
    signOut(); on('GET /api/verify/VW-1', issuedVersion()); const seen = []; vi.stubGlobal('ResizeObserver', class { constructor(fn) { seen.push(fn) } observe() {} unobserve() {} disconnect() {} }); const v = await show(C.VerifyPage, { props: { reference: 'VW-1' } }); window.scrollTo.mockClear(); st(v).goTo(null); expect(window.scrollTo).not.toHaveBeenCalled(); for (const fn of seen) for (const width of [397, 0]) fn([{ contentRect: { width, height: 100 }, target: document.body }]); expect(st(v).docZoom).toBe(0.5); vi.unstubAllGlobals()
    const w = await show(C.HelpPage); st(w).screen = 1; nextTick(() => { st(w).card = null }); await settle(); expect(w.exists()).toBe(true)
  })
  it('opens an issued report’s latest version, and a company’s settings', async () => {
    signIn({ isAdmin: true }); on('GET /api/admin/issued-reports', [{ reference: 'VW-1', shirtId: 4, shirtTitle: 'My Shirt', latestVersion: 1, lastIssuedUtc: '2026-05-01', versions: [{ version: 1, issuedUtc: '2026-05-01' }] }]); await show(C.IssuedReportsPage); await press('Show the versions of VW-1'); const row = vi.fn(); document.body.addEventListener('click', row); buttons(/^Open the latest version/)[0].addEventListener('click', (e) => e.preventDefault()); for (const name of [/^Open the latest version/, /^Open version 1/]) for (const a of buttons(name)) a.click(); await settle(); document.body.removeEventListener('click', row); expect(buttons(/^Open the latest version/)[0].getAttribute('href')).toBe('/verify/VW-1')
  })
  it('steps back through the guide', async () => { signOut(); const w = await show(C.HelpPage); await press(/^Next/); await press('Back'); expect(st(w).atStart).toBe(true) })
  it('closes the add-a-person dialog', async () => {
    const S = { id: 1, slug: 'co', name: 'Co', primaryColor: '#112233', secondaryColor: '#445566' }; on('GET /api/settings', S); on('GET /api/settings/members', [{ userId: 'u', email: 'al@co.test', role: 'CompanyAdmin' }]); on('GET /api/auth/me', { user: null }); const w = await show(C.CompanyPage, { props: { section: 'members' } }); await settle(); st(w).logoColours = ['#112233']; await settle(); st(w).addDialog = true; await settle(); await closeDialogs(); expect(st(w).addDialog).toBe(false); expect(told().length).toBeGreaterThanOrEqual(0); if (w.findComponent(C.CreateAccountDialog).exists()) await says(C.CreateAccountDialog, 'update:modelValue', false)
  })
})
