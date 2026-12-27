import { afterEach, describe, expect, it } from 'vitest'
import * as b from '../../src/utils/branding.js'
import { appStyle, stylePage, styleColour, styleOptions } from '../../src/utils/appStyle.js'
import { appColours, applyAppColours, companyBand, companyInitials } from '../../src/utils/appTheme.js'
import { on, refuse } from '../support/server.js'

describe('templates', () => {
  it('lays saved values over the defaults, dropping what it does not know', () => {
    const t = b.reportTemplate({ kicker: 'Mine', showLogo: 'yes', refPrefix: null, unknown: 1, headings: { shirt: 'S', photos: 5 } })
    expect(t).toMatchObject({ kicker: 'Mine', showLogo: true, refPrefix: 'TM-' })
    expect(t.headings).toMatchObject({ shirt: 'S', photos: 'Photo Evidence, By Game' })
    expect(t.unknown).toBeUndefined()
    expect(b.certificateTemplate('x')).toEqual(b.certificateDefaults())
  })
  it('keeps only what was changed', () => {
    const d = b.reportDefaults()
    expect(b.changedOnly(d, b.reportDefaults())).toEqual({})
    expect(b.changedOnly(d, { ...d, kicker: 'x', headings: { ...d.headings, shirt: 'S' } })).toEqual({ kicker: 'x', headings: { shirt: 'S' } })
    expect(b.changedOnly({ a: { x: 1 } }, {})).toEqual({})
  })
  it('fills in the words it knows', () => {
    expect(b.fill('{a} {b} {c}', { a: 1, b: null })).toBe('1 {b} {c}')
    expect(b.fill(null)).toBe('')
  })
  it('marks bold text, and leaves out a contact there is none of', () => {
    expect(b.richText('Hi **{company}**!', { company: '<b>Co</b>' })).toEqual([{ t: 'Hi ', b: false }, { t: '<b>Co</b>', b: true }, { t: '!', b: false }])
    expect(b.richText('Message us on {contact}.')).toEqual([{ t: 'Message us.', b: false }])
    expect(b.richText('On {contact}', { contact: 'c', phone: '07', contactLabel: 'WhatsApp' }).at(-1)).toEqual({ t: '07', b: true })
    expect(b.richText('On {contact}', { contact: 'c', phone: '07' }).at(-1)).toEqual({ t: '07', b: true })
    expect(b.richText('On {contact}', { contact: 'e@x' }).at(-1)).toEqual({ t: 'e@x', b: true })
    expect(b.richText('On **{contact}**', { contact: 'e@x' }).at(-1).b).toBe(true)
    expect(b.richText(null)).toEqual([])
  })
})

describe('contact', () => {
  it('prefers the phone, then email, then website', () => {
    expect(b.contactOf({ phone: ' 07 ', report: { contactLabel: 'WhatsApp' } })).toBe('WhatsApp 07')
    expect(b.contactOf({ phone: '07' })).toBe('07')
    expect(b.contactOf({ email: 'e@x' })).toBe('e@x')
    expect(b.contactOf({ website: 'https://x.co/' })).toBe('x.co')
    expect(b.contactOf(null)).toBe('')
  })
  it('lists the lines there are', () => {
    expect(b.contactLines(null)).toEqual([])
    expect(b.contactLines({ address: 'a\r\n\n b ', email: 'e' })).toEqual(['a', 'b', 'e'])
    expect(b.contactLines({})).toEqual([])
  })
  it('gives a brand’s words', () => {
    expect(b.brandContext(null)).toEqual({ company: '', shortName: '', website: '', phone: '', contactLabel: '', contact: '' })
    expect(b.brandContext({ name: ' Co ', phone: '07', report: { shortName: 'C', contactLabel: 'Call' } })).toMatchObject({ company: 'Co', shortName: 'C', contact: 'Call 07' })
  })
})

describe('a report’s brand', () => {
  const company = { id: 1, slug: 'co', name: 'Co', hasLogo: true, logoVersion: 4, primaryColor: '#112233' }
  it('brings old ones up to date', () => {
    expect(b.normalizeBranding(null)).toEqual(b.blankBranding())
    const old = b.normalizeBranding({ logo: 'L', organisation: 'Old Co', onReport: false, onCertificate: true, junk: 1 })
    expect(old).toMatchObject({ logo: 'L', name: 'Old Co', report: { showLogo: false }, certificate: { showLogo: true } })
    expect(old.junk).toBeUndefined()
    expect(b.normalizeBranding({ name: 'N', organisation: 'O', report: {}, certificate: {}, onReport: false, onCertificate: false })).toMatchObject({ name: 'N', report: { showLogo: true } })
  })
  it('stamps a company’s branding', () => {
    expect(b.brandStamp(null)).toBe('')
    expect(b.brandStamp(company)).not.toBe(b.brandStamp({ ...company, hasLogo: false }))
  })
  it('copies the company in, with its logo', async () => {
    on('GET /api/settings', company); on('GET /api/settings/logo', new Response('x', { headers: { 'content-type': 'image/png' } }))
    const br = await b.brandFromCompany(await b.loadCompany())
    expect(br).toMatchObject({ companyId: 1, name: 'Co', primary: '#112233', logoVersion: 4 })
    expect(br.logo).toMatch(/^data:/)
    expect(await b.brandFromCompany(null)).toEqual(b.blankBranding())
    expect((await b.brandFromCompany({ ...company, name: null, logoVersion: null })).logoVersion).toBeNull()
    on('GET /api/settings/logo', refuse(500))
    expect((await b.brandFromCompany(company)).logo).toBe('')
    expect((await b.brandFromCompany({ ...company, hasLogo: false })).logo).toBe('')
  })
  it('keeps the logo the company’s own, unless one was picked', async () => {
    on('GET /api/settings/logo', new Response('x', { headers: { 'content-type': 'image/png' } }))
    const sync = async (br, c) => { await b.syncCompanyLogo(br, c); return br }
    expect(await sync({ customLogo: true, logo: 'mine' }, company)).toEqual({ customLogo: true, logo: 'mine' })
    expect(await sync(null, company)).toBeNull()
    expect(await sync({ logo: 'l' }, { hasLogo: false })).toEqual({ logo: '', logoVersion: null })
    expect((await sync({ logo: 'l', logoVersion: 4 }, company)).logo).toBe('l')
    expect((await sync({ logo: 'l', logoVersion: 3 }, company)).logo).toMatch(/^data:/)
    expect(await sync({ logo: '', logoVersion: 1 }, { ...company, logoVersion: undefined })).toMatchObject({ logoVersion: null })
    on('GET /api/settings/logo', refuse(500))
    expect((await sync({ logo: 'l', logoVersion: 3 }, company)).logo).toBe('l')
  })
  it('reads the brand sent with an issued report, whatever state its templates are in', () => {
    expect(b.reportBranding(null)).toBeNull()
    expect(b.reportBranding({ companyName: 'Co', companyReportTemplate: '{"kicker":"K"}', companyCertificateTemplate: '{"title":"T"}' })).toMatchObject({ name: 'Co', report: { kicker: 'K' }, certificate: { title: 'T' } })
    expect(b.reportBranding({ companyReportTemplate: '{', companyCertificateTemplate: '{' }).report).toEqual(b.reportDefaults())
  })
})

describe('colours', () => {
  it('measures and fixes contrast', () => {
    expect(b.contrast('#000000', '#FFFFFF')).toBe(21)
    expect(b.contrast('none', '#000000')).toBe(1)
    expect(b.ensureContrast('none', '#FFFFFF', 4)).toBe('none')
    expect(b.ensureContrast('#112233', '#FFFFFF', 4.5)).toBe('#112233')
    for (const [c, bg] of [['#FF8888', '#FFFFFF'], ['#88FF88', '#FFFFFF'], ['#8888FF', '#FFFFFF'], ['#CCCCCC', '#FFFFFF'], ['#330011', '#000000'], ['#FF0088', '#FFFFFF']])
      expect(b.contrast(b.ensureContrast(c, bg, 4.5), bg)).toBeGreaterThanOrEqual(4.5)
    expect([b.ensureContrast('#808080', '#808080', 21), b.ensureContrast('#707070', '#404040', 21)]).toEqual(['#FFFFFF', '#FFFFFF'])
    expect(b.ensureContrast('#808080', '#F0F0F0', 21)).toBe('#000000')
    expect([b.readableOn('#FFFFFF'), b.isLight('#FFFFFF'), b.isColour('x')]).toEqual(['#121614', true, false])
  })
  it('picks the logo that shows', () => {
    expect(['#FFFFFF', '#000000', '#12B76A', '#0B7A46'].map(b.brandTone)).toEqual(['onLight', 'onDark', 'black', 'white'])
  })
  it('styles the cover', () => {
    const cover = (coverStyle, primary, secondary) => b.coverBackground({ primary, secondary, report: { coverStyle } })
    expect([cover('light'), cover('dark'), cover('dark', '#112233')]).toEqual(['#FFFFFF', '#0E2A24', '#0A1410'])
    expect([cover('primary', '#112233'), cover('primary', '', '#445566'), cover('primary')]).toEqual(['#112233', '#445566', '#0E2A24'])
    expect([cover('secondary', '#112233'), cover('secondary', '#FFFF00'), cover('secondary', '', '#445566')]).toEqual(['#112233', '#0A1410', '#445566'])
    expect(b.coverBackground(null)).toBe('#0E2A24')
  })
  it('styles the report and certificate', () => {
    expect(b.reportStyle(null)).toMatchObject({ '--q-primary': '#0E2A24', '--doc-cover-text': '#FFFFFF' })
    expect(b.reportStyle({ report: { coverStyle: 'light', headingFont: 'H', bodyFont: 'B' } })).toMatchObject({ '--wp-display': 'H', fontFamily: 'B', '--doc-cover-text': '#121614' })
    expect(b.reportStyle({ primary: '#112233', report: { coverStyle: 'primary' } })['--doc-cover-accent']).not.toBe('#112233')
    expect(b.reportStyle({ primary: '#112233', report: { coverStyle: 'dark' } })['--doc-cover-bg']).toBe('#0A1410')
    expect(b.reportStyle({ primary: '#FFFF00', secondary: '#112233' })['--doc-cover-accent']).toBe('#FFFF00')
    expect(b.certificateStyle(null)['--cert-paper']).toBe('#FBF8EF')
    expect(b.certificateStyle({ secondary: '#445566', certificate: { paperColor: 'x', inkColor: 'x', headingFont: 'H', bodyFont: 'B' } })).toMatchObject({ '--cert-paper': '#FBF8EF', '--cert-ink': '#15150E', '--cert-secondary': '#445566', '--wp-display': 'H', fontFamily: 'B' })
  })
  it('gives the graded documents their golds', () => {
    expect(b.gradedTones('', '')).toMatchObject({ accent: '#0B7A46' })
    expect(b.gradedTones('#112233', '#F0C46E').gold).toBe('#F0C46E')
  })
})

describe('the app’s look', () => {
  afterEach(() => applyAppColours(null))
  it('puts anything unknown back to standard', () => {
    const s = appStyle({ buttons: { shape: 'pill', fill: 'odd', color: '#ABCDEF' }, stepper: { numbers: false, color: 'secondary' }, menu: { color: 'url(x)' } })
    expect(s).toMatchObject({ buttons: { shape: 'pill', fill: 'solid', color: '#ABCDEF' }, stepper: { numbers: false, hints: true, color: 'secondary' }, menu: { color: '' } })
    expect(styleOptions.buttons.shape[0].value).toBe('standard')
  })
  it('finds the colour a choice stands for', () => {
    const both = { primaryColor: '#111111', secondaryColor: '#222222' }
    expect([styleColour(both, ''), styleColour(both, 'secondary'), styleColour(both, '#ABCDEF')]).toEqual(['#111111', '#222222', '#ABCDEF'])
    expect([styleColour({ primaryColor: '#111111' }, 'secondary'), styleColour({ secondaryColor: '#222222' }, ''), styleColour(null, 'secondary'), styleColour(null, '')]).toEqual(['#111111', '#222222', '#0E2A24', '#0B7A46'])
  })
  it('turns choices into page settings', () => {
    const p = stylePage({ appStyle: { buttons: { color: 'secondary' }, stepper: { color: '#ABCDEF', numbers: false, hints: false }, menu: { active: 'pill', icons: false } } }, '#EEEEEE')
    expect(p.attributes).toMatchObject({ btnColor: 'own', stepNumbers: 'off', stepHints: 'off', menuActive: 'pill', menuIcons: 'off' })
    expect(p.variables).toMatchObject({ '--wp-btn-fill': '#0E2A24', '--wp-stp-fill': '#ABCDEF' })
    expect(stylePage(null).attributes.menuActive).toBe('')
  })
  it('colours the page for a company, and puts it back', () => {
    const css = () => document.getElementById('wp-company-colours')
    expect(appColours({})).toBeNull()
    expect(appColours({ primaryColor: '#112233' })['--q-primary']).toBe('#112233')
    applyAppColours({ primaryColor: '#112233', secondaryColor: '#445566', appStyle: { buttons: { shape: 'pill' } } })
    applyAppColours({ primaryColor: '#112233', secondaryColor: '#445566', appStyle: { buttons: { shape: 'pill' } } })
    expect(document.querySelectorAll('#wp-company-colours')).toHaveLength(1)
    expect(css().textContent).toContain('--q-primary: #112233')
    expect(document.documentElement.dataset.btnShape).toBe('pill')
    applyAppColours(null)
    expect(css()).toBeNull()
    expect(document.documentElement.dataset.btnShape).toBeUndefined()
  })
  it('shows a company without a logo by its initials', () => {
    expect(companyInitials('Iconic Football Shirts')).toBe('IF')
    expect(companyBand({})['--co-band']).toBe('var(--wp-header)')
    expect(companyBand({ primaryColor: '#112233' })['--co-band']).toMatch(/^#/)
  })
})
