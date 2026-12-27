// Stands in for the PDF maker (src/utils/pdf.js), whose own tests are in shared/pdf.test.js. Used with vi.mock.
export const saved = []      // the names of the files downloaded
export const pdfWill = { fail: false }
const make = async (pages) => { if (pdfWill.fail) throw new Error('No room'); return { pages, save: (name) => saved.push(name) } }
export const imagesReady = async () => {}
export const documentReady = async () => {}
export const pagesPdf = make
export const certificatePagesPdf = make
export const certificatePdf = make
export const fileName = (name) => String(name)
export const resetPdf = () => { saved.length = 0; pdfWill.fail = false }
