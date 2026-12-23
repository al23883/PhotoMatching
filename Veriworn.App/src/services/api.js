import { Notify } from 'quasar'
import { notifyDataChanged } from '../stores/dataChanged.js'
import { apiUrl } from '../stores/companyAddress.js'
import { connection, reach } from '../stores/connection.js'

// The one place the app talks to the API: every request goes through `api`. Paths are written without the company
// ('/api/shirts'); the one in the page's address is added here (see apiUrl).

// Called when the API returns 401 mid-session (e.g. the cookie expired), set by the router.
let onUnauthorized = null
export const setUnauthorizedHandler = (fn) => { onUnauthorized = fn }

// quiet: for things the person didn't ask for themselves, so a failure isn't shown to them (nor ends their session).
async function request(method, url, body, isForm = false, quiet = false) {
  if (method !== 'GET') return send(method, url, body, isForm, quiet)
  // Counted, so a page still waiting for its data can tell that it isn't coming (see PageSkeleton).
  connection.loading++
  try { return await send(method, url) } catch (e) {
    connection.failure = { status: e.status, message: e.message }
    connection.failures++
    throw e
  } finally { connection.loading-- }
}

async function send(method, url, body, isForm = false, quiet = false) {
  const opts = { method, headers: {} }
  if (body !== undefined) {
    if (isForm) opts.body = body
    else {
      opts.headers['Content-Type'] = 'application/json'
      opts.body = JSON.stringify(body)
    }
  }
  let res
  try { res = await reach(apiUrl(url), opts) } catch (e) {
    // The header already says the server can't be reached; add that what was just done didn't happen.
    if (e.unreachable && method !== 'GET' && !quiet) Notify.create({ type: 'negative', message: 'That didn’t go through. Please try again once the connection is back.', timeout: 6000 })
    throw e
  }
  if (quiet && !res.ok) throw new Error(`${res.status} ${res.statusText}`)
  if (res.status === 401 && onUnauthorized && !url.startsWith('/api/auth/')) {
    onUnauthorized()
    throw new Error('Not signed in')
  }
  if (!res.ok) {
    let msg = `${res.status} ${res.statusText}`
    try {
      const text = await res.text()
      try {
        const j = JSON.parse(text)
        msg = typeof j === 'string' ? j : j.detail || j.title || text
      } catch { if (text) msg = text }
    } catch { /* ignore */ }
    // Nothing readable came with it: say so in words rather than "500 Internal Server Error".
    if (res.status >= 500 && msg.startsWith(String(res.status))) msg = 'Something went wrong on our side. Please try again in a moment.'
    Notify.create({ type: 'negative', message: msg, timeout: 6000 })
    throw Object.assign(new Error(msg), { status: res.status })
  }
  if (method !== 'GET') notifyDataChanged(url)
  if (res.status === 204) return null
  const type = res.headers.get('content-type') || ''
  return type.includes('json') ? res.json() : res.text()
}

export const api = {
  get: (u) => request('GET', u),
  post: (u, b) => request('POST', u, b),
  quietPost: (u, b) => request('POST', u, b, false, true),
  put: (u, b) => request('PUT', u, b),
  del: (u) => request('DELETE', u),
  upload: (u, form) => request('POST', u, form, true),
  putForm: (u, form) => request('PUT', u, form, true),
}
