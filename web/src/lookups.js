import { reactive } from 'vue'
import { api } from './lib.js'

// Admin-managed dropdown values, loaded from the API once the user is signed in.
export const lookups = reactive({ kitTypes: [], manufacturers: [], clubs: [], clubColors: {}, loaded: false })

export async function loadLookups(force = false) {
  if (lookups.loaded && !force) return
  const d = await api.get('/api/lookups')
  lookups.kitTypes = d.kitTypes
  lookups.manufacturers = d.manufacturers
  lookups.clubs = d.clubs.map((c) => c.value)
  lookups.clubColors = Object.fromEntries(d.clubs.map((c) => [c.value, [c.color1, c.color2]]))
  lookups.loaded = true
}

const FALLBACK = ['#8A929B', '#D7DCE1']
export const colorFor = (club) => {
  const c = lookups.clubColors[club]
  return c && c[0] ? [c[0], c[1] || c[0]] : FALLBACK
}
