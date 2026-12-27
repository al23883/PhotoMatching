import { roleLabel } from '../constants/companyRoles.js'
import { PRODUCT } from '../constants/product.js'
import { reactive } from 'vue'
import { api } from '../services/api.js'
import { companySlug } from './companyAddress.js'
import { reach } from './connection.js'

// Current signed-in user: { id, email, displayName, isAdmin, companies: [{ id, slug, name, role, ... }] } or null.
export const auth = reactive({ user: null, ready: false })

export async function loadMe() {
  // Raw fetch so a 401 (not signed in) doesn't pop an error toast on startup.
  try {
    const res = await fetch('/api/auth/me')
    auth.user = res.ok ? await res.json() : null
  } catch {
    auth.user = null
  }
  auth.ready = true
  return auth.user
}

// An error with a friendly message, and a `kind` the sign-in pages can react to.
class AuthError extends Error {
  constructor(kind, message) { super(message); this.kind = kind }
}
const OFFLINE = `We couldn’t reach ${PRODUCT.name}. Check your internet connection and try again.`
const SERVER = 'Something went wrong on our side. Please try again in a moment.'

// The server sends its messages as JSON text, in quotes.
async function errorText(res) {
  const text = await res.text()
  try { const j = JSON.parse(text); return typeof j === 'string' ? j : j.detail || j.title || text } catch { return text }
}

async function post(url, body) {
  let res
  try {
    res = await fetch(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) })
  } catch {
    throw new AuthError('offline', OFFLINE)
  }
  if (res.status >= 500) throw new AuthError('server', SERVER)
  if (res.status === 429) throw new AuthError('busy', 'Too many attempts. Wait a minute, then try again.')
  if (!res.ok) throw new AuthError(res.status === 401 ? 'credentials' : 'invalid', await errorText(res))
  return res.json()
}

export async function login(email, password, rememberMe = true) {
  try {
    auth.user = await post('/api/auth/login', { email: email.trim(), password, rememberMe })
  } catch (e) {
    if (e.kind === 'credentials' || e.kind === 'invalid')
      throw new AuthError('credentials', 'That email and password don’t match an account. Check for typos (passwords are case-sensitive), or ask your administrator if you need an account.')
    throw e
  }
  return auth.user
}

// Turns the server's account-creation errors into plain English.
function friendlyRegisterError(text) {
  if (/already taken/i.test(text)) return { field: 'email', message: 'There’s already an account with this email.' }
  if (/email.*invalid/i.test(text)) return { field: 'email', message: 'That doesn’t look like a valid email address.' }
  if (/password/i.test(text)) return { field: 'password', message: 'That password isn’t strong enough. Use at least 8 characters, with a lowercase letter and a number.' }
  return { field: null, message: text || 'We couldn’t create your account. Please check your details and try again.' }
}

/** True on a new installation with no accounts yet: the first one is created at /setup. */
export async function needsSetup() {
  try {
    const res = await fetch('/api/auth/setup')
    return res.ok && (await res.json()).needsSetup === true
  } catch { return false }
}

/** Creates the first account (the admin). The server refuses once any account exists. */
export async function register(email, password, displayName, companyName = '') {
  try {
    auth.user = await post('/api/auth/register', { email: email.trim(), password, displayName: displayName.trim(), companyName: companyName.trim() })
  } catch (e) {
    if (e.kind !== 'invalid') throw e
    const f = friendlyRegisterError(e.message)
    const err = new AuthError(f.field === 'email' && /already/.test(f.message) ? 'exists' : 'invalid', f.message)
    err.field = f.field
    throw err
  }
  return auth.user
}

// Live checks for a new account's password, matching the server's rules (8+ characters, a lowercase letter, a number).
export const passwordRules = [
  { key: 'length', label: '8+ characters', test: (p) => p.length >= 8 },
  { key: 'lower', label: 'A lowercase letter', test: (p) => /[a-z]/.test(p) },
  { key: 'digit', label: 'A number', test: (p) => /\d/.test(p) },
]
export const isEmail = (v) => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(String(v || '').trim())

export async function logout() {
  try { await api.post('/api/auth/logout') } catch { /* ignore */ }
  auth.user = null
}

// ---- Companies ----
/** The open company, named by the page's address ({ id, slug, name, role, hasLogo, logoVersion, primaryColor, secondaryColor }), or null. */
export const currentCompany = () => auth.user?.companies?.find((c) => c.slug === companySlug.value) || null
/** True when the user can change a company's settings and members (its Company Admins, and site admins). */
export const canManageCompany = (c = currentCompany()) => !!c && (c.role === 'CompanyAdmin' || !!auth.user?.isAdmin)
/** What to call the user's own role in a company: a site admin is an Admin in all of them. */
export const myRoleLabel = (role) => (auth.user?.isAdmin ? 'Admin' : roleLabel(role))

/** Re-reads the user (and their companies) from the server, e.g. after a company is renamed or its logo changes. */
export async function refreshMe() {
  try {
    const res = await reach('/api/auth/me')
    if (res.ok) auth.user = await res.json()
  } catch { /* no connection: the header says so, and what we knew still stands */ }
  return auth.user
}
