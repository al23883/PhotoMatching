import { adminNav } from '../constants/adminNav.js'
import { pageViewed } from '../services/activity.js'
import { auth } from '../stores/auth.js'

const adminPages = adminNav.flatMap((g) => g.items)

/** What a page is called in the audit log. Administration's pages share one title, so theirs come from its side menu. */
function pageName(to) {
  const item = to.meta.admin && adminPages.find((i) => to.path === i.to || to.path.startsWith(`${i.to}/`))
  return item ? `${to.meta.title} · ${item.label}` : to.meta.title
}

// A shirt's setup is one page: its steps are recorded as they are opened (stepOpened).
const addressOf = (to) => to.path.replace(/^(\/[^/]+\/shirts\/\d+\/setup)\/.*$/, '$1')

let last = null
/** Records each page a signed-in person opens. Changing a tab or filter within a page isn't another page. */
export function recordPageView(to, from, failure) {
  if (failure) return
  const path = addressOf(to)
  if (!auth.user) { last = null; return }
  if (path === last) return
  last = path
  pageViewed(path, pageName(to))
}
