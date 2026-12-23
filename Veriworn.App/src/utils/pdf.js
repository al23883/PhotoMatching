// Makes the report builder's documents as PDF files in the browser: the report (portrait A4) and the
// certificate of authenticity (landscape A4). Pages are pictures of the laid-out documents (html2canvas), placed
// with jsPDF. The report is only ever cut between .pdf-block elements, so no photo or paragraph is split.
import { jsPDF } from 'jspdf'
import html2canvas from 'html2canvas'

const SCALE = 2 // render at twice screen resolution so text and photos stay sharp in print
const A4 = { w: 210, h: 297 } // mm
const MARGIN = 14 // mm, top and bottom of report pages (the sheet already has its side margins)

// Wait until every image inside an element has loaded, so nothing is captured half-drawn.
export async function imagesReady(el) {
  const imgs = [...el.querySelectorAll('img')]
  await Promise.all(imgs.map((img) => (img.complete && img.naturalWidth ? Promise.resolve()
    : new Promise((res) => { img.addEventListener('load', res, { once: true }); img.addEventListener('error', res, { once: true }) }))))
  // Browsers leave decoding unfinished while the page is hidden (someone switching tabs), so it is only waited for briefly:
  // the images have loaded by now either way.
  await Promise.race([Promise.all(imgs.map((img) => img.decode?.().catch(() => {}))), new Promise((res) => setTimeout(res, 2000))])
  if (document.fonts?.ready) await document.fonts.ready
}

/**
 * As imagesReady, for an issued report or certificate that has only just been put on the page: first waits (3 seconds at
 * most) for its QR code, and for the signature to be redrawn in the certificate's ink.
 */
export async function documentReady(el) {
  const drawing = '.wp-ar-qr-blank, .wp-gc-qrsmall span, .wp-gc-qrbig span, .wp-gc-sigimg:not([src^="data:"])'
  for (let i = 0; i < 60 && el.querySelector(drawing); i++) await new Promise((r) => setTimeout(r, 50))
  await imagesReady(el)
}

// The documents are laid out in a stage at the top-left of the page, hidden under a 'Generating…' overlay (capturing
// elements placed off-screen can come out blank). The overlay is outside the captured element, so it never shows.
const capture = (el, background) => html2canvas(el, {
  scale: SCALE, useCORS: true, backgroundColor: background, logging: false,
  scrollX: 0, scrollY: -window.scrollY, windowWidth: Math.max(document.documentElement.clientWidth, 1300),
  // A page's on-screen drop shadow is drawn by html2canvas as a grey wash over the whole page, so it's taken off the copy.
  onclone: (_doc, copy) => { copy.style.boxShadow = 'none' },
})

/** The report: cover (if any) as a full page, then the report body cut into A4 pages at block boundaries. */
export async function reportPdf({ cover, sheet, footer }) {
  const pdf = new jsPDF({ unit: 'mm', format: 'a4', orientation: 'portrait', compress: true })
  let first = true

  if (cover) {
    const c = await capture(cover, null)
    pdf.addImage(c.toDataURL('image/jpeg', 0.92), 'JPEG', 0, 0, A4.w, A4.h)
    first = false
  }

  const canvas = await capture(sheet, '#ffffff')
  const pxPerMm = canvas.width / A4.w
  const pageH = Math.floor((A4.h - 2 * MARGIN) * pxPerMm)
  // Where each block starts, in canvas pixels: the only places a page may break.
  const ratio = canvas.width / sheet.offsetWidth
  const top0 = sheet.getBoundingClientRect().top
  const breaks = [...sheet.querySelectorAll('.pdf-block')]
    .map((el) => Math.round((el.getBoundingClientRect().top - top0) * ratio)).filter((y) => y > 0).sort((a, b) => a - b)

  const pages = []
  for (let y = 0; y < canvas.height;) {
    const limit = y + pageH
    let end = canvas.height
    if (limit < canvas.height) {
      const fits = breaks.filter((b) => b > y + 40 && b <= limit)
      end = fits.length ? fits[fits.length - 1] : limit // a single block taller than a page is cut where it must be
    }
    pages.push([y, end])
    y = end
  }

  pages.forEach(([y0, y1], i) => {
    if (!first) pdf.addPage('a4', 'portrait')
    first = false
    const slice = document.createElement('canvas')
    slice.width = canvas.width
    slice.height = y1 - y0
    const ctx = slice.getContext('2d')
    ctx.fillStyle = '#ffffff'
    ctx.fillRect(0, 0, slice.width, slice.height)
    ctx.drawImage(canvas, 0, y0, canvas.width, y1 - y0, 0, 0, canvas.width, y1 - y0)
    pdf.addImage(slice.toDataURL('image/jpeg', 0.9), 'JPEG', 0, MARGIN, A4.w, (y1 - y0) / pxPerMm)
    // Footer: reference and page number.
    pdf.setFontSize(8)
    pdf.setTextColor(120)
    pdf.text(footer || '', MARGIN, A4.h - 7)
    pdf.text(`Page ${i + 1} of ${pages.length}`, A4.w - MARGIN, A4.h - 7, { align: 'right' })
  })
  return pdf
}

/** The certificate: one landscape A4 page, edge to edge. */
export async function certificatePdf(el, background = '#FBF8EF') {
  const pdf = new jsPDF({ unit: 'mm', format: 'a4', orientation: 'landscape', compress: true })
  const c = await capture(el, background || '#FBF8EF')
  pdf.addImage(c.toDataURL('image/jpeg', 0.95), 'JPEG', 0, 0, A4.h, A4.w)
  return pdf
}

// A safe file name from a title.
export const fileName = (s) => String(s || 'document').replace(/[\\/:*?"<>|]+/g, '').replace(/\s+/g, ' ').trim().slice(0, 120)

/**
 * Fixed pages (each element is one A4 portrait page, laid out at 794 x 1123 px), with a footer on each. A footer of
 * null adds nothing: the pages print their own footer and page numbers.
 */
export async function pagesPdf(pages, footer = '') {
  const pdf = new jsPDF({ unit: 'mm', format: 'a4', orientation: 'portrait', compress: true })
  for (const [i, el] of pages.entries()) {
    if (i) pdf.addPage('a4', 'portrait')
    const c = await capture(el, '#ffffff')
    pdf.addImage(c.toDataURL('image/jpeg', 0.92), 'JPEG', 0, 0, A4.w, A4.h)
    // The page is a picture, so web links on it are laid over it as clickable areas.
    const mm = A4.w / el.offsetWidth, box = el.getBoundingClientRect()
    for (const a of el.querySelectorAll('a[href^="http"]')) {
      const r = a.getBoundingClientRect()
      pdf.link((r.left - box.left) * mm, (r.top - box.top) * mm, r.width * mm, r.height * mm, { url: a.href })
    }
    if (footer === null) continue
    pdf.setFontSize(8)
    pdf.setTextColor(120)
    if (footer) pdf.text(footer, MARGIN, A4.h - 6)
    pdf.text(`Page ${i + 1} of ${pages.length}`, A4.w - MARGIN, A4.h - 6, { align: 'right' })
  }
  return pdf
}

/** A certificate of more than one side (front and back): each element one landscape A4 page, edge to edge. */
export async function certificatePagesPdf(pages, background = '#FBF8EF') {
  const pdf = new jsPDF({ unit: 'mm', format: 'a4', orientation: 'landscape', compress: true })
  for (const [i, el] of pages.entries()) {
    if (i) pdf.addPage('a4', 'landscape')
    const c = await capture(el, background || '#FBF8EF')
    pdf.addImage(c.toDataURL('image/jpeg', 0.95), 'JPEG', 0, 0, A4.h, A4.w)
    const mm = A4.h / el.offsetWidth, box = el.getBoundingClientRect()
    for (const a of el.querySelectorAll('a[href^="http"]')) {
      const r = a.getBoundingClientRect()
      pdf.link((r.left - box.left) * mm, (r.top - box.top) * mm, r.width * mm, r.height * mm, { url: a.href })
    }
  }
  return pdf
}
