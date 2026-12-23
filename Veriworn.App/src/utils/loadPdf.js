import { Notify } from 'quasar'
import { checkConnection, connection, UNREACHABLE } from '../stores/connection.js'

/**
 * The PDF maker (utils/pdf.js). Its libraries are big, so it's only fetched when a PDF is asked for. By then the site may
 * have been updated since the page was opened, and the file this page knows about is gone.
 */
export async function loadPdf() {
  try { return await import('./pdf.js') } catch {
    await checkConnection()
    throw connection.lost ? new Error(UNREACHABLE) : Object.assign(new Error('the app has been updated since this page was opened.'), { outOfDate: true })
  }
}

/** Says a PDF couldn't be made. For a page that's out of date: offers to refresh it, and leaves when to the person. */
export function pdfFailed(e, message) {
  if (!e.outOfDate) return Notify.create({ type: 'negative', message: `${message}: ${e.message}` })
  Notify.create({
    type: 'info', icon: 'system_update_alt', timeout: 0, group: 'out-of-date',
    message: 'The app has been updated since you opened this page', caption: 'Refresh, then download again.',
    actions: [{ label: 'Refresh', color: 'white', noCaps: true, handler: () => window.location.reload() }, { icon: 'close', color: 'white', round: true, 'aria-label': 'Close' }],
  })
}
