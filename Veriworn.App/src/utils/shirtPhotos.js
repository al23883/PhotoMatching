// Warnings about a shirt's own photos. The AI reads the shirt's details, and where each one is, from its photos, so
// removing or adding photos leaves that reading out of date until the shirt is analysed again.
import { api } from '../services/api.js'
import { dialogButtons } from './lib.js'

/** What removing a photo loses, for the Remove Photo dialog. '' when the shirt hasn't been analysed, so nothing is lost. */
export function removalWarning(shirt, imageId) {
  if (shirt?.fingerprintStatus !== 'Ready') return ''
  const n = (shirt.features || []).filter((f) => f.refImageId === imageId && f.refBox).length
  const lost = n
    ? `${n} detail${n === 1 ? ' is' : 's are'} marked on this photo. Removing it deletes ${n === 1 ? 'its circle' : 'their circles'} on your shirt, in past results too, and adding the photo again doesn’t bring ${n === 1 ? 'it' : 'them'} back.`
    : 'No details are marked on this photo, so no circles are lost.'
  return `${lost} The shirt will need analysing again to match its remaining photos, which uses AI and costs money.`
}

/**
 * Before a paid run: when the shirt's photos, or what the AI should look for, have changed since it was last analysed,
 * asks whether to analyse it again first. Resolves to { reanalyse } to go ahead, or null when cancelled. Asks nothing
 * when neither has changed.
 * A shirt that doesn't say what the AI should look for can't be run at all: it says so and resolves to null.
 * fromScratch: the shirt is always analysed again, so there is nothing to ask.
 */
export async function checkPhotosBeforeRun($q, shirtId, fromScratch = false) {
  const shirt = await api.get(`/api/shirts/${shirtId}`)
  if (!String(shirt.notes ?? '').trim()) {
    $q.dialog({
      title: 'Tell The AI What To Look For',
      message: 'Fill in What Should The AI Look For? in the shirt’s details first. Every check is based on it, so nothing has been started and nothing has been charged.',
      ok: { label: 'OK', color: 'primary', unelevated: true, noCaps: true },
    })
    return null
  }
  if (fromScratch) return { reanalyse: true }
  if (!shirt.photosChanged && !shirt.notesChanged) return { reanalyse: false }
  return new Promise((resolve) => {
    $q.dialog({
      title: shirt.notesChanged ? 'What To Look For Has Changed' : 'The Shirt’s Photos Have Changed',
      message: shirt.notesChanged
        ? 'This shirt was last analysed before you wrote what the AI should look for. The details it checks still come from that analysis, so it can’t concentrate on what you asked for until the shirt is analysed again.'
        : 'Photos were added or removed after this shirt was last analysed. The AI’s details still come from the old photos, so some may be missing their circles or not fit the new ones.',
      options: { type: 'radio', model: 'reanalyse', items: [
        { label: 'Analyse the shirt again, then run (recommended, adds to the cost)', value: 'reanalyse' },
        { label: 'Run with the details it already has', value: 'keep' },
      ] },
      persistent: true,
      ...dialogButtons('Run', 'search', 'primary'),
    }).onOk((choice) => resolve({ reanalyse: choice === 'reanalyse' })).onCancel(() => resolve(null))
  })
}
