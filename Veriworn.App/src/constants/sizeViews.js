// The Shirt Sizes pages of Administration: the spider, and the lists of what it collected. "name" is the page address
// (/admin/shirt-sizes/<name>); "list" is the list it shows in AdminDataPanel, where that differs from the name.
// Players are under Reference Data, not here.
export const sizeViews = [
  { name: 'spider', label: 'Spider', icon: 'travel_explore',
    sub: 'Reads the football shirts on mws.com for player shirt sizes. Start, resume or stop it here.' },
  { name: 'records', list: 'sizes', label: 'Size Records', icon: 'straighten',
    sub: 'Every player shirt size the spider found. Search, filter and export as CSV.' },
  { name: 'sources', label: 'Sources', icon: 'source', sub: 'The sites the size records came from.' },
  { name: 'runs', label: 'Runs', icon: 'history', sub: 'Each time the spider ran, with what it added and its log.' },
  { name: 'pages', label: 'Page Queue', icon: 'checklist', sub: 'The spider’s queue of pages: what it has read and what is still to go.' },
]

/** The page address name for one of AdminDataPanel's lists ('sizes' is shown at /records). */
export const sizeViewFor = (list) => (sizeViews.find((v) => (v.list || v.name) === list) || sizeViews[0]).name
