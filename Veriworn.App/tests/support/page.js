import { flushPromises, mount } from '@vue/test-utils'
import { h, render } from 'vue'
import { createMemoryHistory, createRouter, RouterView } from 'vue-router'
import { QCheckbox, QInput, QLayout, QPageContainer, QSelect, QToggle, QTooltip } from 'quasar'
import Breadcrumbs from '../../src/components/Breadcrumbs.vue'
import EmptyState from '../../src/components/EmptyState.vue'
import PageHeader from '../../src/components/PageHeader.vue'
import PageSkeleton from '../../src/components/PageSkeleton.vue'
import { auth } from '../../src/stores/auth.js'
import { companySlug } from '../../src/stores/companyAddress.js'

export const COMPANY = { id: 1, slug: 'co', name: 'Co Shirts', role: 'User' }
/** Signs someone in, with the company open. */
export function signIn(more = {}, company = {}) {
  auth.user = { id: 'u', email: 'al@co.test', displayName: 'Al Bee', isAdmin: false, companies: [{ ...COMPANY, ...company }], ...more }
  auth.ready = true
  companySlug.value = 'co'
}
export const signOut = () => { auth.user = null; companySlug.value = '' }

const components = { Breadcrumbs, PageHeader, EmptyState, PageSkeleton }
let shown = null
/** Takes the page away, as going somewhere else does. */
export function leave() { if (!shown) return; const w = shown; try { hints() } finally { shown = null; w.unmount() } }
/** What every tooltip on the page says when pointed at, and every dropdown when nothing matches. An empty one is a mistake. */
export function hints(page = shown) {
  if (!page) return []
  const said = page.findAllComponents(QTooltip).map((tip) => [tip, tip.vm.$slots.default])
    .concat(page.findAllComponents(QSelect).filter((s) => s.vm.$slots['no-option']).map((s) => [s, s.vm.$slots['no-option']]))
  return said.map(([tip, words]) => {
    const el = document.createElement('div')
    const vnode = h({ render: () => words({}) })
    vnode.appContext = page.vm.$.appContext
    render(vnode, el)
    const says = el.textContent.replace(/\s+/g, ' ').trim()
    render(null, el)
    if (!says) throw new Error(`An empty tooltip in ${tip.vm.$parent.$el?.outerHTML?.slice(0, 200)}`)
    return says
  })
}
/** Closes every open dialog the way Escape does. */
export async function closeDialogs() { for (const d of shown.findAllComponents({ name: 'QDialog' })) if (d.props('modelValue')) { d.vm.$emit('update:modelValue', false); await settle(); if (d.props('modelValue')) throw new Error('A dialog stayed open') } }
const FIELDS = ['QInput', 'QSelect', 'QToggle', 'QCheckbox', 'QBtnToggle', 'QOptionGroup', 'ChoiceTiles', 'TextList', 'InspectionList', 'SignatureAnswers']
/** Changes every field on the page and puts it back, checking that each keeps what it's given. */
export async function changeEveryField(only = () => true) {
  const all = FIELDS.flatMap((name) => shown.findAllComponents({ name }).concat(shown.findAllComponents({ __name: name }))).filter((f, i, list) => list.indexOf(f) === i && 'modelValue' in f.props() && only(f))
  for (const f of all) {
    if (f.vm.$.isUnmounted) continue
    const was = f.props('modelValue'), other = typeof was === 'boolean' ? !was : f.props('type') === 'date' ? '2026-02-03' : typeof was === 'string' && f.vm.$options.name === 'QInput' ? `${was}1` : was
    f.vm.$emit('update:modelValue', other); if (['QInput', 'QSelect'].includes(f.vm.$options.name)) f.vm.$emit('blur', { target: f.element }); await settle()
    if (!f.vm.$.isUnmounted && typeof was === 'boolean' && f.props('modelValue') !== other) throw new Error(`${f.props('label')} didn't change`)
    if (other !== was && !f.vm.$.isUnmounted) { f.vm.$emit('update:modelValue', was); await settle() }
  }
  return all.length
}
/** Waits until a closed dialog has really gone. */
export const closed = async () => { await new Promise((done) => setTimeout(done, 350)); await settle() }

/** Puts a component on a page of a small site where every address exists. The router is the wrapper's `router`. */
export async function show(component, { props = {}, path = '/co/here', slots, attrs, ...on } = {}) {
  leave()
  let inner = null
  const Page = { render: () => h(component, { ...props, ...attrs, ...on, ref: (x) => { inner = x } }, slots) }
  const router = createRouter({ history: createMemoryHistory(), routes: [{ path: '/elsewhere', component: { render: () => 'Elsewhere' } }, { path: '/:all(.*)*', component: Page }] })
  await router.push(path)
  const site = { render: () => h(QLayout, null, () => h(QPageContainer, null, () => h(RouterView))) }
  shown = mount(site, { attachTo: document.body, global: { plugins: [router], components } })
  await settle()
  return Object.assign(shown.findComponent(component), { router, site: shown, api: () => inner })
}

/** Lets everything under way finish: answers from the server, drawing, dialogs opening. */
export async function settle() { for (let i = 0; i < 4; i++) await flushPromises() }
/** All the words on the page, dialogs included. */
export const text = () => document.body.textContent.replace(/\s+/g, ' ')

const nameOf = (el) => (el.getAttribute('aria-label') || '').trim()
// A button's own words, without the names of its icons.
const wordsOf = (el) => { const c = el.cloneNode(true); c.querySelectorAll('.q-icon').forEach((i) => i.remove()); return c.textContent.replace(/\s+/g, ' ').trim() }
const CLICKABLE = 'button, a, [role=button], [role=tab], [role=option], [role=checkbox], [role=switch], [role=radio], .q-item, .cursor-pointer, label'
/** Every button or link called this. */
export function buttons(name) {
  const same = (s) => (name instanceof RegExp ? name.test(s) : s === name)
  return [...document.body.querySelectorAll(CLICKABLE)].filter((el) => same(nameOf(el)) || same(wordsOf(el)))
}
/** Presses a button by its name (the nth of that name; -1 the last). */
export async function press(name, n = 0) {
  const el = buttons(name).at(n)
  if (!el) throw new Error(`No button called ${name}. There are: ${[...document.body.querySelectorAll(CLICKABLE)].map((b) => nameOf(b) || wordsOf(b)).filter(Boolean).join(' | ')}`)
  hints(); el.click()
  await settle()
}
export async function pressIcon(icon, n = 0) {
  const el = [...document.body.querySelectorAll('.q-icon')].filter((i) => i.textContent.trim() === icon).at(n)
  if (!el) throw new Error(`No ${icon} icon`)
  ;(el.closest('button, a, [role=button], .q-item') || el).click()
  await settle()
}

const field = (type, name, n) => {
  const all = shown.findAllComponents(type).filter((c) => { const p = { ...c.props(), ...c.vm.$attrs }; return [p.label, p['aria-label'], p.ariaLabel, p.placeholder].includes(name) })
  if (!all.at(n)) throw new Error(`No field called ${name}. There are: ${shown.findAllComponents(type).map((c) => c.props('label') || c.vm.$attrs['aria-label'] || c.vm.$attrs.placeholder).join(' | ')}`)
  return all.at(n)
}
/** Types into a field, by its label or placeholder. */
export async function type(name, value, n = 0) {
  const f = field(QInput, name, n), el = f.find('input, textarea')
  await el.trigger('focus'); await el.setValue(value); await el.trigger('blur'); await settle()
  return f
}
/** Picks from a dropdown, by its label. */
export async function pick(name, value, n = 0) { const f = field(QSelect, name, n); f.vm.$emit('update:modelValue', value); await settle(); return f }
export async function tick(name, value, n = 0) { let f; try { f = field(QCheckbox, name, n) } catch { f = field(QToggle, name, n) } f.vm.$emit('update:modelValue', value); await settle() }
/** Something a component inside the page says. */
export async function says(component, event, ...args) {
  const c = (shown.findAllComponents(component)).at(0)
  if (!c?.exists()) throw new Error(`No ${component.__name} on the page`)
  c.vm.$emit(event, ...args); await settle(); return c
}
