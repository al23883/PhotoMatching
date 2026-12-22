import { reactive } from 'vue'
import { api } from '../services/api.js'
import { alphabetical } from '../utils/lib.js'

// Admin-managed dropdown values, loaded from the API once the user is signed in. Clubs and countries (national
// teams) come from one list on the server ("ClubCountry"); they are split here for the club / country picker.
export const lookups = reactive({ kitTypes: [], manufacturers: [], clubs: [], countries: [], competitions: [], clubColors: {}, loaded: false })

export async function loadLookups(force = false) {
  if (lookups.loaded && !force) return
  const d = await api.get('/api/lookups')
  lookups.kitTypes = alphabetical(d.kitTypes)
  lookups.manufacturers = alphabetical(d.manufacturers)
  lookups.competitions = alphabetical(d.competitions || [])
  lookups.clubs = alphabetical(d.clubCountries.filter((c) => !c.isCountry).map((c) => c.value))
  lookups.countries = alphabetical(d.clubCountries.filter((c) => c.isCountry).map((c) => c.value))
  lookups.clubColors = Object.fromEntries(d.clubCountries.map((c) => [c.value, [c.color1, c.color2]]))
  lookups.loaded = true
}

/** The clubs, or the countries, offered in the shirt form. */
export const clubOrCountryOptions = (isCountry) => (isCountry ? lookups.countries : lookups.clubs)

const FALLBACK = ['#8A929B', '#D7DCE1']
export const colorFor = (club) => {
  const c = lookups.clubColors[club]
  return c && c[0] ? [c[0], c[1] || c[0]] : FALLBACK
}
