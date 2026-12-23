import { reactive } from 'vue'
import { PRODUCT } from '../constants/product.js'

// Whether the server can be reached, and whether a page is stuck because what it asked for didn't come.
//   lost      the last request got no answer: the header says so until one does
//   loading   GET requests still going; failures counts those that failed, and failure is the last ({ status, message })
//   stuck     pages showing "couldn't load" (see PageSkeleton)
//   attempt   goes up to open the current page afresh
export const connection = reactive({ lost: false, checking: false, loading: 0, failures: 0, failure: null, stuck: 0, attempt: 0 })

export const UNREACHABLE = `We can’t reach ${PRODUCT.name}. Check your internet connection.`
// The web server's own answers while the app behind it is down or being updated.
const NO_APP = [502, 503, 504]
const CHECK_EVERY = 5000
let timer = null

/** fetch, noting whether the server answered. Throws a readable error when it didn't. */
export async function reach(url, opts) {
  let res = null
  try { res = await fetch(url, opts) } catch (e) { if (e.name === 'AbortError') throw e }
  if (!res || NO_APP.includes(res.status)) {
    lost()
    throw Object.assign(new Error(UNREACHABLE), { unreachable: true })
  }
  found()
  return res
}

function lost() {
  connection.lost = true
  clearTimeout(timer)
  timer = setTimeout(checkConnection, CHECK_EVERY)
}

function found() {
  if (!connection.lost) return
  connection.lost = false
  clearTimeout(timer)
  // A page that never loaded has nothing typed into it to lose, so it can simply start again.
  if (connection.stuck) openAgain()
}

/** Asks the server if it's there; runs by itself while the connection is lost. */
export async function checkConnection() {
  connection.checking = true
  try { await reach('/api/auth/me') } catch { /* still lost: it checks again shortly */ } finally { connection.checking = false }
}

export function openAgain() { connection.attempt++ }

window.addEventListener('online', () => { if (connection.lost) checkConnection() })
