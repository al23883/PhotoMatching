/**
 * Where to go after signing in: a page of this site, or the dashboard. The address comes from the link that was opened,
 * so anything that isn't plainly one of our own pages ("https://…", "//…", "/\…", or a space or tab a browser would drop) is ignored.
 */
export const safeRedirect = (to) => (typeof to === 'string' && /^\/(?![\s/\\])/.test(to) ? to : '/')
