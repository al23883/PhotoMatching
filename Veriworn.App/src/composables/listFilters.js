import { computed, reactive } from 'vue'
import { companySlug } from '../stores/companyAddress.js'

// What each list is filtered by, for each company, so it is still there on coming back from a shirt or its results.
const kept = reactive({})

/** A list's { search, status }, whether either is set, and a way to clear them. */
export function useListFilters(list) {
  const key = `${companySlug.value}/${list}`
  kept[key] ??= { search: '', status: null }
  const filters = kept[key]
  return {
    filters,
    filtering: computed(() => !!(filters.search?.trim() || filters.status)),
    clear: () => Object.assign(filters, { search: '', status: null }),
  }
}

/** True when every word of the search is somewhere in the texts, whatever the capitals or accents. */
export function matchesSearch(search, texts) {
  const plain = (s) => String(s).normalize('NFD').replace(/\p{M}/gu, '').toLowerCase()
  const all = plain(texts.filter((t) => t != null).join(' '))
  return plain(search || '').split(/\s+/).filter(Boolean).every((word) => all.includes(word))
}
