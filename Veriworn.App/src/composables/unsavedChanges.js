import { onBeforeUnmount, onMounted, toValue } from 'vue'
import { onBeforeRouteLeave, onBeforeRouteUpdate } from 'vue-router'
import { Dialog } from 'quasar'
import { auth } from '../stores/auth.js'

// The open page's check, if it has one: resolves to true when it's fine to leave.
let check = null

/** For actions that leave the page some other way, such as signing out. */
export const okToLeave = () => (check ? check() : Promise.resolve(true))

/**
 * Asks before the page is left while something on it isn't saved. unsaved: a ref or function giving what would be lost
 * ("your changes to the templates"), or '' when there's nothing. save: for pages that save as you go, saves what is still
 * waiting to be; it runs first, so the question is only asked when that didn't work.
 */
export function useUnsavedChanges(unsaved, save) {
  // Having said yes covers a page that then sends you on to another.
  let agreed = 0
  // Signed out: there is nothing left to save to.
  const atRisk = () => (auth.user && Date.now() - agreed > 2000 ? toValue(unsaved) : '')

  async function mayLeave() {
    if (save && atRisk()) try { await save() } catch { /* still unsaved: ask below */ }
    const what = atRisk()
    if (!what) return true
    return new Promise((resolve) => {
      Dialog.create({
        title: 'Leave Without Saving?', message: `You’ll lose ${what}.`,
        ok: { label: 'Leave', icon: 'logout', color: 'negative', unelevated: true },
        cancel: { label: 'Stay', icon: 'close', flat: true, color: 'grey-8' },
      }).onOk(() => { agreed = Date.now(); resolve(true) }).onCancel(() => resolve(false))
    })
  }
  // Closing or reloading the tab: the browser asks in its own words.
  const beforeUnload = (e) => { if (atRisk()) { e.preventDefault(); e.returnValue = '' } }

  onBeforeRouteLeave(mayLeave)
  onBeforeRouteUpdate((to, from) => to.path === from.path || mayLeave())
  onMounted(() => { check = mayLeave; window.addEventListener('beforeunload', beforeUnload) })
  onBeforeUnmount(() => { if (check === mayLeave) check = null; window.removeEventListener('beforeunload', beforeUnload) })
}
