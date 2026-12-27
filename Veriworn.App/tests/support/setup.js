import { afterEach, beforeEach, vi } from 'vitest'
import { config } from '@vue/test-utils'
import { createApp } from 'vue'
import { Dialog, Notify, Quasar } from 'quasar'
import { leave } from './page.js'
import { fakeDialog, fakeNotice, resetAsked } from './asked.js'
import { resetServer } from './server.js'

// What a browser has and jsdom doesn't.
class Observer { observe() {} unobserve() {} disconnect() {} takeRecords() { return [] } }
globalThis.ResizeObserver = Observer
globalThis.IntersectionObserver = Observer
Element.prototype.scrollIntoView = () => {}
Element.prototype.scrollTo = () => {}
Element.prototype.animate = () => ({ finished: Promise.resolve(), cancel() {}, play() {}, pause() {} })
// Drawing goes nowhere, but can be done: any method works, any property can be set.
const pen = () => new Proxy({}, { get: (t, k) => (k in t ? t[k] : () => ({ width: 10, data: [] })), set: (t, k, v) => { t[k] = v; return true } })
HTMLCanvasElement.prototype.getContext = function getContext() { return (this.pen ??= pen()) }
HTMLCanvasElement.prototype.toDataURL = (type = 'image/png') => `data:${type};base64,eA==`
HTMLCanvasElement.prototype.toBlob = (done, type = 'image/png') => done(new Blob(['x'], { type }))
Element.prototype.setPointerCapture = () => {}
Element.prototype.releasePointerCapture = () => {}
Element.prototype.hasPointerCapture = () => false
window.scrollTo = () => {}
window.matchMedia ??= (media) => ({ matches: false, media, addEventListener() {}, removeEventListener() {}, addListener() {}, removeListener() {} })
URL.createObjectURL = () => 'blob:test'
URL.revokeObjectURL = () => {}

// Messages and questions are noted instead of shown (see asked.js).
const plugin = [Quasar, { plugins: { Dialog, Notify } }]
createApp({}).use(...plugin)
// Quasar puts its own back each time an app starts, so these are set after it.
const noted = () => { Notify.create = fakeNotice; Dialog.create = fakeDialog }
noted()
config.global.plugins = [plugin, { install: (app) => { noted(); Object.assign(app.config.globalProperties.$q, { notify: fakeNotice, dialog: fakeDialog }) } }]

beforeEach(() => { resetServer(); resetAsked(); localStorage.clear(); sessionStorage.clear() })
afterEach(() => { leave(); vi.useRealTimers(); document.body.innerHTML = '' })
