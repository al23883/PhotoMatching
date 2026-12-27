import LoginPage from '../pages/LoginPage.vue'
import CompaniesPage from '../pages/CompaniesPage.vue'

// A company page's own parameters; the company itself is read from the address (stores/companyAddress.js).
const ownParams = ({ params: { company, ...own } }) => own

// Pages are loaded when first opened, so the first visit downloads only the shell, sign-in and the dashboard.
// The first part of an address is either one of the site's own words below or a company's name. A new site word must also
// be added to CompanySlug.Reserved in the API, so no company can take it.
export const routes = [
  { path: '/login', component: LoginPage, meta: { public: true, title: 'Sign In' } },
  { path: '/verify/:reference?', component: () => import('../pages/VerifyPage.vue'), props: true, meta: { public: true, title: 'Verify A Report' } },
  { path: '/grading-guide', component: () => import('../pages/GradingGuidePage.vue'), meta: { public: true, title: 'How Grading Works' } },
  // The step-by-step guide with screenshots; ?step= opens it at a screen (constants/userGuide.js).
  // Open to everyone, signed in or not: it holds only help text and pictures of a made-up company.
  { path: '/help', component: () => import('../pages/HelpPage.vue'), meta: { public: true, guestHeader: true, title: 'Help Guide' } },
  // Only on a new installation with no accounts: creates the first one, the admin. Other accounts are created in Admin > Users.
  { path: '/setup', component: () => import('../pages/SetupPage.vue'), meta: { public: true, title: 'Set Up' } },
  { path: '/signup', redirect: '/login' },
  // The dashboard: every company the user has access to.
  { path: '/', component: CompaniesPage, meta: { title: 'Your Companies' } },
  { path: '/profile', component: () => import('../pages/ProfilePage.vue'), meta: { title: 'My Profile' } },
  // Administration: one area with a side menu (AdminLayout). Every admin page is a child, so the top bar's Admin tab
  // stays highlighted on all of them.
  { path: '/admin', component: () => import('../layouts/AdminLayout.vue'), meta: { admin: true, title: 'Administration' }, children: [
    { path: '', redirect: '/admin/overview' },
    { path: ':section(overview|users|companies)', component: () => import('../pages/AdminPage.vue'), props: true },
    { path: 'issued-reports', component: () => import('../pages/IssuedReportsPage.vue') },
    { path: 'issued-reports/:reference/:version(\\d+)', component: () => import('../pages/ReportVersionPage.vue'), props: true },
    { path: 'audit-log', component: () => import('../pages/AuditLogPage.vue') },
    { path: 'data', redirect: '/admin/data/kit-types' },
    { path: 'data/:kind', component: () => import('../pages/DataManagementPage.vue'), props: true },
    { path: 'shirt-sizes', redirect: '/admin/shirt-sizes/spider' },
    { path: 'shirt-sizes/:view', component: () => import('../pages/ShirtSizesPage.vue'), props: true },
  ] },
  // Addresses used briefly before Administration had its side menu.
  { path: '/data/:kind?', redirect: (to) => `/admin/data/${to.params.kind || ''}` },
  { path: '/shirt-sizes/:view?', redirect: (to) => `/admin/shirt-sizes/${to.params.view === 'sizes' ? 'records' : to.params.view || ''}` },
  // Old addresses (bookmarks, links in emails) from before the company was part of them: the guard adds it.
  { path: '/:area(shirts|results|runs|libraries|accuracy)', component: CompaniesPage, meta: { noCompany: true } },
  { path: '/:area(shirts|results|runs|libraries|accuracy)/:rest(.*)*', component: CompaniesPage, meta: { noCompany: true } },
  { path: '/company/:id', component: CompaniesPage, meta: { noCompany: true } },

  // ---- Inside a company: /iconic-football-shirts/... ----
  { path: '/:company([a-z0-9-]+)', meta: { company: true }, children: [
    { path: '', redirect: (to) => `/${to.params.company}/shirts` },
    { path: 'shirts', component: () => import('../pages/ShirtsPage.vue'), meta: { title: 'Shirts' } },
    { path: 'shirts/new', component: () => import('../pages/ShirtOnboardingPage.vue'), meta: { title: 'New Shirt' } },
    { path: 'shirts/:id/setup/:step?', component: () => import('../pages/ShirtOnboardingPage.vue'), props: ownParams, meta: { title: 'Shirt Setup' } },
    { path: 'shirts/:id/report', component: () => import('../pages/ShirtReportPage.vue'), props: ownParams, meta: { title: 'Authentication Report' } },
    // Opening a shirt goes straight into its setup flow; the old shirt page stays reachable at /overview.
    { path: 'shirts/:id', redirect: (to) => `/${to.params.company}/shirts/${to.params.id}/setup` },
    { path: 'shirts/:id/overview', component: () => import('../pages/ShirtPage.vue'), props: ownParams, meta: { title: 'Shirt' } },
    { path: 'libraries', component: () => import('../pages/LibrariesPage.vue'), meta: { title: 'Photo Libraries' } },
    { path: 'results', component: () => import('../pages/RunsPage.vue'), meta: { title: 'Results' } },
    { path: 'accuracy', component: () => import('../pages/AccuracyPage.vue'), meta: { title: 'Accuracy' } },
    { path: 'results/:id', component: () => import('../pages/RunPage.vue'), props: ownParams, meta: { title: 'Results' } },
    { path: 'results/:id/builder', component: () => import('../pages/ReportBuilderPage.vue'), props: ownParams, meta: { title: 'Report Builder' } },
    { path: 'results/:id/certificate', component: () => import('../pages/CertificatePage.vue'), props: ownParams, meta: { title: 'Certificate' } },
    { path: 'settings', component: () => import('../pages/CompanyPage.vue'), meta: { title: 'Company Settings' } },
  ] },
  { path: '/:rest(.*)*', redirect: '/' },
]
