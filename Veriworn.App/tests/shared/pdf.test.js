import { beforeEach, describe, expect, it, vi } from 'vitest'
import html2canvas from 'html2canvas'
import { connection } from '../../src/stores/connection.js'
import { on } from '../support/server.js'
import { notices, told } from '../support/asked.js'

const made = vi.hoisted(() => ({ calls: [], broken: false }))
vi.mock('jspdf', () => ({ jsPDF: class { constructor() { for (const k of ['addImage', 'addPage', 'setFontSize', 'setTextColor', 'text', 'link']) this[k] = (...a) => made.calls.push([k, ...a]) } } }))
vi.mock('html2canvas', () => ({ default: vi.fn() }))
const pdf = await import('../../src/utils/pdf.js')
const { loadPdf, pdfFailed } = await import('../../src/utils/loadPdf.js')
const did = (what) => made.calls.filter((c) => c[0] === what)
const el = (html = '') => { const d = document.createElement('div'); d.innerHTML = html; Object.defineProperty(d, 'offsetWidth', { value: 210 }); return d }
const picture = (width, height) => html2canvas.mockImplementation(async (e, o) => { const copy = document.createElement('div'); o.onclone(document, copy); expect(copy.style.boxShadow).toBe('none'); return Object.assign(document.createElement('canvas'), { width, height }) })
beforeEach(() => { made.calls.length = 0; picture(420, 600) })

describe('making PDFs', () => {
  it('waits for the pictures, and for what is still being drawn', async () => {
    const e = el('<img><img>'), [a, b] = e.querySelectorAll('img'); Object.defineProperties(a, { complete: { value: true }, naturalWidth: { value: 5 } }); a.decode = async () => { throw new Error() }; let ready = false; const p = pdf.imagesReady(e).then(() => { ready = true }); await new Promise((r) => setTimeout(r)); expect(ready).toBe(false); Object.defineProperty(document, 'fonts', { value: { ready: Promise.resolve() }, configurable: true }); b.dispatchEvent(new Event('error')); await p; delete document.fonts
    const d = el('<span class="wp-ar-qr-blank"></span>'); const q = pdf.documentReady(d); d.innerHTML = ''; await q
  })
  it('cuts a report between its blocks', async () => {
    picture(420, 1200); const sheet = el('<p class="pdf-block"></p><p class="pdf-block"></p><p class="pdf-block"></p>'); sheet.getBoundingClientRect = () => ({ top: 0 }); [...sheet.children].forEach((c, i) => { c.getBoundingClientRect = () => ({ top: [0, 200, 250][i] }) })
    await pdf.reportPdf({ cover: el(), sheet, footer: 'F' }); expect(did('addImage')).toHaveLength(4); expect(did('addPage')).toHaveLength(3); expect(did('text').map((t) => t[1])).toEqual(['F', 'Page 1 of 3', 'F', 'Page 2 of 3', 'F', 'Page 3 of 3']); made.calls.length = 0; picture(420, 300); await pdf.reportPdf({ sheet }); expect(did('addPage')).toHaveLength(0); expect(did('text')[0][1]).toBe('')
  })
  it('keeps web links on fixed pages', async () => {
    const page = () => el('<a href="https://a.co/">x</a><a href="/local">y</a>'); await pdf.pagesPdf([page(), page()], 'F'); expect(did('link').map((l) => l[5].url)).toEqual(['https://a.co/', 'https://a.co/']); expect(did('text')).toHaveLength(4); made.calls.length = 0; await pdf.pagesPdf([page()]); expect(did('text')).toHaveLength(1); made.calls.length = 0; await pdf.pagesPdf([page()], null); expect(did('text')).toHaveLength(0)
    made.calls.length = 0; await pdf.certificatePagesPdf([page(), page()]); expect(did('addPage')).toEqual([['addPage', 'a4', 'landscape']]); await pdf.certificatePagesPdf([page()], ''); await pdf.certificatePdf(el()); await pdf.certificatePdf(el(), ''); expect(html2canvas.mock.lastCall[1].backgroundColor).toBe('#FBF8EF')
  })
  it('names files safely', () => { expect(pdf.fileName('a/b: "c"  d')).toBe('ab c d'); expect(pdf.fileName()).toBe('document') })
})

describe('fetching the PDF maker', () => {
  it('says when the app was updated, or the connection lost', async () => {
    expect((await loadPdf()).fileName).toBe(pdf.fileName); vi.resetModules(); vi.doMock('../../src/utils/pdf.js', () => { throw new Error('gone') }); const again = await import('../../src/utils/loadPdf.js'); const { connection: c } = await import('../../src/stores/connection.js')
    on('GET /api/health', {}); await expect(again.loadPdf()).rejects.toMatchObject({ outOfDate: true }); globalThis.fetch = async () => { throw new Error() }; await expect(again.loadPdf()).rejects.toThrow('reach'); expect(c.lost).toBe(true); expect(connection.lost).toBe(false)
    pdfFailed(new Error('why'), 'No PDF'); expect(told()).toEqual(['No PDF: why']); pdfFailed({ outOfDate: true }, 'x'); expect(told()[1]).toContain('updated since'); const reload = vi.fn(); vi.stubGlobal('window', { location: { reload } }); notices[1].actions[0].handler(); vi.unstubAllGlobals(); expect(reload).toHaveBeenCalled()
  })
})
