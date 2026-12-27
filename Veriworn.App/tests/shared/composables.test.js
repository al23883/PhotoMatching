import { beforeEach, describe, expect, it, vi } from 'vitest'
import { h, ref } from 'vue'
import { matchesSearch, useListFilters } from '../../src/composables/listFilters.js'
import { okToLeave, useUnsavedChanges } from '../../src/composables/unsavedChanges.js'
import { maxLength, minNumber, pattern, required, scrollToFirstError, useValidation } from '../../src/composables/validation.js'
import { companySlug } from '../../src/stores/companyAddress.js'
import { auditArea } from '../../src/constants/auditAreas.js'
import { missingCustomer } from '../../src/constants/customerDetails.js'
import { dataKindBySlug, dataPath } from '../../src/constants/dataKinds.js'
import * as guide from '../../src/constants/gradingGuide.js'
import * as options from '../../src/constants/gradingOptions.js'
import { missingDetails } from '../../src/constants/shirtDetails.js'
import { progressOf, progressOptions, progressOrder, shirtPath } from '../../src/constants/shirtProgress.js'
import { sizeViewFor } from '../../src/constants/sizeViews.js'
import { sectionHelp, stepHelp } from '../../src/constants/stepHelp.js'
import { GUIDE_FOR_STEP, GUIDE_SCREENS } from '../../src/constants/userGuide.js'
import { questions, willAnswer } from '../support/asked.js'
import { show, signIn, signOut } from '../support/page.js'

beforeEach(() => signIn())

describe('a list’s filters', () => {
  it('are kept for each company', () => {
    const a = useListFilters('shirts'); expect(a.filtering.value).toBe(false); a.filters.search = ' x '; expect(a.filtering.value).toBe(true); expect(useListFilters('shirts').filters.search).toBe(' x ')
    companySlug.value = 'two'; expect(useListFilters('shirts').filters.search).toBe(''); a.clear(); a.filters.status = 'Done'; expect(a.filtering.value).toBe(true); a.clear(); expect(a.filtering.value).toBe(false)
  })
  it('find every word, whatever the accents', () => { expect(matchesSearch('odegaard ARS', ['Ödegaard', null, 'Arsenal'])).toBe(true); expect(matchesSearch('x', ['a'])).toBe(false); expect(matchesSearch(null, [])).toBe(true) })
})

describe('leaving with something unsaved', () => {
  const page = async (what, save) => { const unsaved = ref(what); const w = await show({ setup() { useUnsavedChanges(unsaved, save); return () => h('p') } }); return { unsaved, w, go: async (to = '/elsewhere') => { await w.router.push(to); return w.router.currentRoute.value.fullPath } } }
  const closing = () => { const e = new Event('beforeunload', { cancelable: true }); window.dispatchEvent(e); return e.defaultPrevented }
  it('asks first, and stays or goes', async () => {
    const { go, w } = await page('your changes'); expect(closing()).toBe(true); willAnswer('cancel', { ok: 1 }); expect(await go()).toBe('/co/here'); expect(questions[0].message).toBe('You’ll lose your changes.'); expect(await go('/co/here?tab=2')).toBe('/co/here?tab=2'); expect(questions).toHaveLength(1); expect(await go('/co/other')).toBe('/co/other'); expect(closing()).toBe(false); expect(await go()).toBe('/elsewhere'); expect(questions).toHaveLength(2); w.site.unmount(); expect(await okToLeave()).toBe(true)
  })
  it('saves by itself where it can', async () => { const p = await page('x', async () => { p.unsaved.value = '' }); expect(await okToLeave()).toBe(true); expect(questions).toHaveLength(0); p.unsaved.value = ''; expect(await p.go()).toBe('/elsewhere'); const q = await page('x', async () => { throw new Error() }); willAnswer('cancel'); expect(await okToLeave()).toBe(false); signOut(); expect(await q.go()).toBe('/elsewhere') })
})

describe('checking a form', () => {
  it('shows an error once a field was touched or the form checked', () => {
    const f = { a: '', b: 'toolong' }, v = useValidation(() => f, { a: [required('A')], b: [maxLength(3, 'B'), pattern(/x/, 'no')] }); expect(v.error('a')).toBe(false); expect(v.message('a')).toBe(''); expect(v.valid.value).toBe(false); v.touch('a'); expect(v.message('a')).toBe('A is required'); expect(v.error('b')).toBe(false); expect(v.validate()).toBe(false); expect(v.message('b')).toBe('B can be at most 3 characters'); v.reset(); expect(v.error('a')).toBe(false); expect(useValidation(() => ({ a: 1 }), () => ({ a: [required('A')] })).validate()).toBe(true)
  })
  it('has rules that let an empty optional field be', () => { expect([required('A', 'm')([]), pattern(/x/, 'p')(''), pattern(/x/, 'p')('y'), minNumber(2, 'n')(''), minNumber(2, 'n')('1'), minNumber(2, 'n')('z'), minNumber(2, 'n')(3), maxLength(1, 'A')('')]).toEqual(['m', true, 'p', true, 'n', 'n', true, true]) })
  it('scrolls to the first', async () => { const to = vi.spyOn(Element.prototype, 'scrollIntoView'); await scrollToFirstError(); expect(to).not.toHaveBeenCalled(); document.body.innerHTML = '<div class="wp-invalid"></div>'; await scrollToFirstError(); expect(to).toHaveBeenCalledOnce() })
})

describe('the app’s lists', () => {
  it('find their entries, with something to show for unknown ones', () => {
    expect(auditArea('zz')).toEqual({ value: 'zz', label: 'zz', icon: 'history' }); expect(auditArea(auditArea('Shirts').value).icon).toBeTruthy(); expect(missingCustomer(null).length).toBeGreaterThan(0); expect(missingDetails(undefined).length).toBeGreaterThan(0); expect(dataKindBySlug('kit-types').value).toBe('KitType'); expect(dataPath('KitType')).toBe('/admin/data/kit-types'); expect(dataPath('zz')).toMatch(/^\/admin\/data\//)
    for (const o of progressOptions) { expect(progressOf({ progress: o.value }).label).toBe(o.label); expect(progressOrder(o.value)).toBeGreaterThanOrEqual(0) } expect(progressOf({}).label).toBeTruthy(); expect(shirtPath({ id: 4 })).toBe('/co/shirts/4/setup/details'); expect(shirtPath({ id: 4, nextStep: 'Photos' })).toBe('/co/shirts/4/setup/photos'); expect(sizeViewFor('zz')).toBeTruthy(); expect(sizeViewFor('runs')).toBeTruthy()
    expect(Object.keys(stepHelp).length * Object.keys(sectionHelp).length).toBeGreaterThan(0); for (const key of Object.values(GUIDE_FOR_STEP)) expect(GUIDE_SCREENS.some((s) => s.key === key)).toBe(true)
  })
  it('describe the grades', () => {
    for (const g of ['10★', '10', '9', '8', 'AUTHENTIC', 'zz', null]) for (const fn of Object.values(guide).filter((x) => typeof x === 'function')) expect(() => fn(g)).not.toThrow()
    for (const fn of Object.values(options).filter((x) => typeof x === 'function')) for (const v of ['M', 'zz', '', null, undefined]) expect(() => fn(v)).not.toThrow(); expect(options.sizeOptions('ODD')).toContain('ODD')
  })
})
