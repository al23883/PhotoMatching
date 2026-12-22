// The Administration side menu: every admin page, grouped by what it's for. "count" names a figure from the counts the
// layout loads (see AdminLayout.vue) and is shown beside the item.
export const adminNav = [
  { items: [
    { to: '/admin/overview', label: 'Overview', icon: 'insights' },
  ] },
  { label: 'Accounts', items: [
    { to: '/admin/users', label: 'Users', icon: 'group', count: 'users' },
    { to: '/admin/companies', label: 'Companies', icon: 'business', count: 'companies' },
  ] },
  { label: 'Reports', items: [
    { to: '/admin/issued-reports', label: 'Issued Reports', icon: 'verified', count: 'issuedReports' },
  ] },
  { label: 'Activity', items: [
    { to: '/admin/audit-log', label: 'Audit Log', icon: 'manage_history' },
  ] },
  { label: 'Reference Data', items: [
    { to: '/admin/data/kit-types', label: 'Kit Types', icon: 'checkroom', count: 'KitType' },
    { to: '/admin/data/manufacturers', label: 'Manufacturers', icon: 'factory', count: 'Manufacturer' },
    { to: '/admin/data/clubs-countries', label: 'Clubs & Countries', icon: 'shield', count: 'ClubCountry' },
    { to: '/admin/data/competitions', label: 'Competitions', icon: 'emoji_events', count: 'Competition' },
    { to: '/admin/data/players', label: 'Players', icon: 'person', count: 'players' },
  ] },
  { label: 'Shirt Sizes', items: [
    { to: '/admin/shirt-sizes/spider', label: 'Spider', icon: 'travel_explore' },
    { to: '/admin/shirt-sizes/records', label: 'Size Records', icon: 'straighten', count: 'records' },
    { to: '/admin/shirt-sizes/sources', label: 'Sources', icon: 'source', count: 'sources' },
    { to: '/admin/shirt-sizes/runs', label: 'Runs', icon: 'history', count: 'runs' },
    { to: '/admin/shirt-sizes/pages', label: 'Page Queue', icon: 'checklist', count: 'pages' },
  ] },
]
