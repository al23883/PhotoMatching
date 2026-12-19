import { createApp } from 'vue'
import { createRouter, createWebHistory } from 'vue-router'
import { Quasar, Dialog, Notify } from 'quasar'
import '@fontsource/space-grotesk/500.css'
import '@fontsource/space-grotesk/600.css'
import '@fontsource/space-grotesk/700.css'
import '@fontsource-variable/inter'
import '@fontsource-variable/figtree'
import '@fontsource/barlow-condensed/600.css'
import '@fontsource/barlow-condensed/700.css'
import '@fontsource/barlow-condensed/800.css'
import '@fontsource/jetbrains-mono/400.css'
import '@fontsource/graduate/400.css'
import '@fontsource/barlow/400.css'
import '@fontsource/barlow/400-italic.css'
import '@fontsource/barlow/500.css'
import '@fontsource/barlow/600.css'
import '@fontsource/barlow/700.css'
import '@quasar/extras/material-icons/material-icons.css'
import 'quasar/src/css/index.sass'
import './app.sass'
import App from './App.vue'
import ShirtsPage from './pages/ShirtsPage.vue'
import LoginPage from './pages/LoginPage.vue'
import Breadcrumbs from './components/Breadcrumbs.vue'
import { auth, loadMe, needsSetup } from './auth.js'
import { loadLookups } from './lookups.js'
import { setUnauthorizedHandler, setTabTitle } from './lib.js'
import PageHeader from './components/PageHeader.vue'
import EmptyState from './components/EmptyState.vue'
import PageSkeleton from './components/PageSkeleton.vue'
import { choosePageTransition, whenPageLeft } from './pageTransition.js'

// Pages are loaded when first opened, so the first visit downloads only the shell, sign-in and the shirt list.
const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/login', component: LoginPage, meta: { public: true, title: 'Sign In' } },
    { path: '/verify/:reference?', component: () => import('./pages/VerifyPage.vue'), props: true, meta: { public: true, title: 'Verify A Report' } },
    { path: '/grading-guide', component: () => import('./pages/GradingGuidePage.vue'), meta: { public: true, title: 'How Grading Works' } },
    // Only on a new installation with no accounts: creates the first one, the admin. Other accounts are created in Admin > Users.
    { path: '/setup', component: () => import('./pages/SetupPage.vue'), meta: { public: true, title: 'Set Up' } },
    { path: '/signup', redirect: '/login' },
    // Administration: one area with a side menu (AdminLayout). Every admin page is a child, so the top bar's Admin tab
    // stays highlighted on all of them.
    { path: '/admin', component: () => import('./pages/AdminLayout.vue'), meta: { admin: true, title: 'Administration' }, children: [
      { path: '', redirect: '/admin/overview' },
      { path: ':section(overview|users|companies)', component: () => import('./pages/AdminPage.vue'), props: true },
      { path: 'data', redirect: '/admin/data/kit-types' },
      { path: 'data/:kind', component: () => import('./pages/DataManagementPage.vue'), props: true },
      { path: 'shirt-sizes', redirect: '/admin/shirt-sizes/spider' },
      { path: 'shirt-sizes/:view', component: () => import('./pages/ShirtSizesPage.vue'), props: true },
    ] },
    // Addresses used briefly before Administration had its side menu.
    { path: '/data/:kind?', redirect: (to) => `/admin/data/${to.params.kind || ''}` },
    { path: '/shirt-sizes/:view?', redirect: (to) => `/admin/shirt-sizes/${to.params.view === 'sizes' ? 'records' : to.params.view || ''}` },
    { path: '/', component: ShirtsPage, meta: { title: 'Shirts' } },
    { path: '/shirts/new', component: () => import('./pages/ShirtOnboardingPage.vue'), meta: { title: 'New Shirt' } },
    { path: '/shirts/:id/setup/:step?', component: () => import('./pages/ShirtOnboardingPage.vue'), props: true, meta: { title: 'Shirt Setup' } },
    { path: '/shirts/:id/report', component: () => import('./pages/ShirtReportPage.vue'), props: true, meta: { title: 'Authentication Report' } },
    // Opening a shirt goes straight into its setup flow; the old shirt page stays reachable at /overview.
    { path: '/shirts/:id', redirect: (to) => `/shirts/${to.params.id}/setup` },
    { path: '/shirts/:id/overview', component: () => import('./pages/ShirtPage.vue'), props: true, meta: { title: 'Shirt' } },
    { path: '/libraries', component: () => import('./pages/LibrariesPage.vue'), meta: { title: 'Photo Libraries' } },
    { path: '/results', component: () => import('./pages/RunsPage.vue'), meta: { title: 'Results' } },
    { path: '/accuracy', component: () => import('./pages/AccuracyPage.vue'), meta: { title: 'Accuracy' } },
    { path: '/results/:id', component: () => import('./pages/RunPage.vue'), props: true, meta: { title: 'Results' } },
    { path: '/results/:id/builder', component: () => import('./pages/ReportBuilderPage.vue'), props: true, meta: { title: 'Report Builder' } },
    { path: '/results/:id/certificate', component: () => import('./pages/CertificatePage.vue'), props: true, meta: { title: 'Certificate' } },
    // Old addresses (bookmarks, links in emails) from before runs were called Results.
    { path: '/runs', redirect: '/results' },
    { path: '/runs/:rest(.*)', redirect: (to) => `/results/${to.params.rest}` },
    { path: '/profile', component: () => import('./pages/ProfilePage.vue'), meta: { title: 'My Profile' } },
    { path: '/company/:id', component: () => import('./pages/CompanyPage.vue'), props: true, meta: { title: 'Company Settings' } },
  ],
  scrollBehavior: () => whenPageLeft().then(() => ({ top: 0 })),
})

// Auth guard: load the user once, gate private and admin routes.
router.beforeEach(async (to) => {
  if (!auth.ready) await loadMe()
  if (to.path === '/login' || to.path === '/setup') {
    if (auth.user) return '/'
    const start = await needsSetup() ? '/setup' : '/login'
    return to.path === start ? true : start
  }
  if (to.meta.public) return true
  if (!auth.user) return { path: '/login', query: { redirect: to.fullPath } }
  if (to.meta.admin && !auth.user.isAdmin) return '/'
  loadLookups().catch(() => {})
  return true
})
router.beforeResolve((to, from) => choosePageTransition(to, from))
// Name the tab straight away; pages with their own header refine it once their data loads.
router.afterEach((to) => setTabTitle(to.meta.title))
setUnauthorizedHandler(() => { auth.user = null; if (router.currentRoute.value.path !== '/login') router.push('/login') })

createApp(App)
  .component('Breadcrumbs', Breadcrumbs)
  .component('PageHeader', PageHeader)
  .component('EmptyState', EmptyState)
  .component('PageSkeleton', PageSkeleton)
  .use(router)
  .use(Quasar, { plugins: { Dialog, Notify }, config: { dark: false } })
  .mount('#app')
