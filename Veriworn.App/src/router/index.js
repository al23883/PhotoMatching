import { createRouter, createWebHistory } from 'vue-router'
import { choosePageTransition, whenPageLeft } from '../composables/pageTransition.js'
import { setUnauthorizedHandler } from '../services/api.js'
import { auth } from '../stores/auth.js'
import { checkConnection, connection } from '../stores/connection.js'
import { companySlug } from '../stores/companyAddress.js'
import { setTabTitle } from '../utils/lib.js'
import { authGuard } from './authGuard.js'
import { recordPageView } from './pageViews.js'
import { routes } from './routes.js'

export const router = createRouter({
  history: createWebHistory(),
  routes,
  scrollBehavior: () => whenPageLeft().then(() => ({ top: 0 })),
})

router.beforeEach(authGuard)
router.beforeResolve((to, from) => choosePageTransition(to, from))
// The new page is created after this, so everything it asks for is the company's in its address.
router.afterEach((to) => { companySlug.value = to.params.company || '' })
// Name the tab straight away; pages with their own header refine it once their data loads.
router.afterEach((to) => setTabTitle(to.meta.title))
router.afterEach(recordPageView)
// A page's own code couldn't be fetched. Either there is no connection, or the site has been updated since this tab was
// opened and the old files are gone: then load the page afresh (once, so a real fault can't go round in circles).
router.onError(async (e, to) => {
  if (!/dynamically imported module|importing a module script|preload CSS/i.test(e.message)) return
  await checkConnection()
  const key = 'wp-reloaded-for'
  if (connection.lost || sessionStorage.getItem(key) === to.fullPath) return
  sessionStorage.setItem(key, to.fullPath)
  window.location.assign(to.fullPath)
})
router.afterEach((to, from, failure) => { if (!failure) sessionStorage.removeItem('wp-reloaded-for') })
setUnauthorizedHandler(() => { auth.user = null; if (router.currentRoute.value.path !== '/login') router.push('/login') })
