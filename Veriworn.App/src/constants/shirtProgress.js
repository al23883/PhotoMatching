import { alphabetical } from '../utils/lib.js'
import { companyPath } from '../stores/companyAddress.js'

// How far a shirt has got, as the server works it out (ShirtProgressRules), in the order a shirt goes through them.
const PROGRESS = [
  { value: 'NeedsDetails', label: 'Needs details', color: 'grey-7' },
  { value: 'NeedsAnswers', label: 'Needs answers', color: 'grey-7' },
  { value: 'NeedsPhotos', label: 'Needs photos', color: 'grey-7' },
  { value: 'ReadyToSearch', label: 'Ready to search', color: 'primary' },
  { value: 'Searching', label: 'Searching…', color: 'info' },
  { value: 'SearchFailed', label: 'Search failed', color: 'negative' },
  { value: 'NeedsGrading', label: 'Needs grading', color: 'deep-orange-9' },
  { value: 'DidNotPass', label: 'Did not pass', color: 'negative' },
  { value: 'ReadyToIssue', label: 'Ready to issue', color: 'primary' },
  { value: 'Issued', label: 'Issued', color: 'positive' },
]
const UNKNOWN = { label: '—', color: 'grey-7' }

export const progressOf = (shirt) => PROGRESS.find((p) => p.value === shirt.progress) || UNKNOWN
export const progressOrder = (value) => PROGRESS.findIndex((p) => p.value === value)
export const progressOptions = alphabetical(PROGRESS.map(({ value, label }) => ({ value, label })))

/** Where a shirt opens from a list: the setup step it has got to. */
export const shirtPath = (shirt) => companyPath(`/shirts/${shirt.id}/setup/${(shirt.nextStep || 'Details').toLowerCase()}`)
