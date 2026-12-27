// A pretend API. Tests say what each address answers; anything not said is a 404, and is listed in `unexpected`.
const answers = new Map()
export const requests = []
export const unexpected = []

// The page's own kind of Blob, which its FileReader can read.
const forPage = (res) => Object.assign(res, { blob: async () => new window.Blob([await res.arrayBuffer()], { type: res.headers.get('content-type') || '' }) })
const reply = (a) => {
  if (a instanceof Response) return forPage(a.clone())
  if (a instanceof Error) throw a
  return new Response(a === undefined ? null : JSON.stringify(a), { status: a === undefined ? 204 : 200, headers: { 'content-type': 'application/json' } })
}

/** on('GET /api/shirts', [...]) or on('PUT /api/x', (body, url) => ...). An answer is JSON, a Response, or an Error for no connection. */
export function on(what, answer) { answers.set(what, answer) }
/** The server refusing, as the API does it. */
export const refuse = (status, message = 'No.') => new Response(message === null ? null : JSON.stringify(message), { status })
/** What was sent to an address, oldest first. */
export const sent = (what) => requests.filter((r) => r.what === what).map((r) => r.body)

export function resetServer() {
  answers.clear(); requests.length = 0; unexpected.length = 0
  globalThis.fetch = async (address, opts = {}) => {
    if (String(address).startsWith('data:')) return forPage(new Response('x', { headers: { 'content-type': 'image/png' } }))
    const url = String(address).replace('http://localhost', '').replace(/^\/api\/c\/[^/]*\//, '/api/') // the company is in requests' `address`
    const body = typeof opts.body === 'string' ? JSON.parse(opts.body) : opts.body
    const what = `${opts.method || 'GET'} ${url.split('?')[0]}`
    requests.push({ what, url, body, address: String(address) })
    const key = answers.has(`${opts.method || 'GET'} ${url}`) ? `${opts.method || 'GET'} ${url}` : what
    if (!answers.has(key)) { unexpected.push(what); return refuse(404, 'Not found') }
    const a = answers.get(key)
    return reply(typeof a === 'function' ? await a(body, url) : a)
  }
}
