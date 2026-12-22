import { Notify } from 'quasar'
import { auth, loadMe, needsSetup, refreshMe } from '../stores/auth.js'
import { loadLookups } from '../stores/lookups.js'

// Auth guard: load the user once, gate private, admin and company pages. This only decides which page to show: the server
// checks the company in the address on every request, whatever the page does.
export async function authGuard(to) {
  if (!auth.ready) await loadMe()
  if (to.path === '/login' || to.path === '/setup') {
    if (auth.user) return '/'
    const start = await needsSetup() ? '/setup' : '/login'
    return to.path === start ? true : start
  }
  if (to.meta.public) return true
  if (!auth.user) return { path: '/login', query: { redirect: to.fullPath } }
  if (to.meta.admin && !auth.user.isAdmin) return '/'
  if (to.meta.noCompany) return withCompany(to)
  if (to.meta.company && !await canOpen(to)) {
    Notify.create({ type: 'warning', message: 'That company doesn’t exist, or you don’t have access to it.', timeout: 5000 })
    return '/'
  }
  loadLookups().catch(() => {})
  return true
}

const isMine = (to) => !!auth.user?.companies.some((c) => c.slug === to.params.company)
// Site admins can open every company, including one added since they signed in: look again before refusing.
const canOpen = async (to) => isMine(to) || (auth.user.isAdmin && (await refreshMe(), isMine(to)))

// An old address without a company: carry on if it can only mean one, otherwise choose on the dashboard.
function withCompany(to) {
  const { companies } = auth.user
  if (to.params.id) {
    const c = companies.find((x) => String(x.id) === to.params.id)
    return c ? { path: `/${c.slug}/settings`, query: to.query } : '/'
  }
  if (companies.length !== 1) return '/'
  const area = to.params.area === 'runs' ? 'results' : to.params.area
  return { path: `/${[companies[0].slug, area, ...[to.params.rest || []].flat()].filter(Boolean).join('/')}`, query: to.query }
}
