import { ref } from 'vue'

// How one page gives way to the next (the transitions themselves are in app.sass, under Motion):
//   wp-page-forward  going deeper, e.g. the shirts list to a shirt: the new page comes in from the right
//   wp-page-back     coming back out: it comes in from the left
//   wp-page          between pages on the same level, e.g. Shirts to Results: it rises gently into place
export const pageTransition = ref('wp-page')

// Pages the menus lead to are all on the top level, however long their address.
const depth = (path) => (/^\/(admin|company|profile)\b/.test(path) ? 0 : Math.max(path.split('/').filter(Boolean).length, 1))

export function choosePageTransition(to, from) {
  // The very first page has nothing to come from.
  const by = from.matched.length ? depth(to.path) - depth(from.path) : 0
  pageTransition.value = by > 0 ? 'wp-page-forward' : by < 0 ? 'wp-page-back' : 'wp-page'
}

/** A page's identity: while it stays the same the page is kept, and only what changed inside it moves. */
export function pageKey(path) {
  // Administration keeps its side menu, and a shirt's setup its heading and step bar, as you move around inside them.
  if (/^\/admin(\/|$)/.test(path)) return '/admin'
  return path.replace(/^(\/shirts\/\d+\/setup)\/.*$/, '$1')
}

// The scroll to the top waits for the old page to go, so it doesn't jump while it can still be seen.
let leaving = false
let waiting = []
export function pageLeaving() { leaving = true }
export function pageLeft() { leaving = false; waiting.forEach((done) => done()); waiting = [] }
export const whenPageLeft = () => (leaving ? new Promise((done) => waiting.push(done)) : Promise.resolve())
