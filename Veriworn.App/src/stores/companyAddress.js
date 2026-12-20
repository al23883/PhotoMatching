import { ref } from 'vue'

// The company in the page's address (/iconic-football-shirts/results/82) decides what is shown and which company the API
// is asked about. The address is the only place it is kept, so two browser tabs can have two companies open.

/** The company the address names, e.g. "iconic-football-shirts"; '' on pages outside a company. Set by the router. */
export const companySlug = ref('')

/** The address of a page inside the open company: companyPath('/results/82') is "/iconic-football-shirts/results/82". */
export const companyPath = (path = '', slug = companySlug.value) => `/${slug}${path}`

// The parts of the API that belong to a company. The server checks the company in the address on every request.
const COMPANY_API = /^\/api\/(shirts|shirt-images|source-images|libraries|runs|comparisons|crop|features|files|ai-logs|accuracy|status|settings)(?=[/?]|$)/

/**
 * The full address for an API path, with the company where it needs one: apiUrl('/api/runs/82') is
 * "/api/c/iconic-football-shirts/runs/82". `api` does this itself; use it for image sources, downloads and fetch.
 */
export const apiUrl = (path, slug = companySlug.value) => path.replace(COMPANY_API, `/api/c/${slug}/$1`)

/** A company's logo. c: any company from the API ({ slug, logoVersion }). */
export const companyLogoUrl = (c) => apiUrl(`/api/settings/logo?v=${c.logoVersion || ''}`, c.slug)
