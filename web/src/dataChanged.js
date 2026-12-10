// One signal for "something that feeds the grade was saved": a photo decision, a feature answer, the report choices,
// the questionnaire, a new or deleted run. Anything showing a grade listens and reloads, so the grade stays in step
// everywhere, also in other browser tabs of the app.
const EVENT = 'wp-data-changed'
const channel = typeof BroadcastChannel !== 'undefined' ? new BroadcastChannel(EVENT) : null

// Saves that can change a grade. Questionnaire saves are included so other tabs follow; the page that saved them
// already has the new grade from the save's own response.
const FEEDS_GRADE = /^\/api\/(comparisons|runs|shirts\/\d+\/(grading|report|features|images))/

export function notifyDataChanged(url) {
  if (url && !FEEDS_GRADE.test(url)) return
  const detail = { url: url ?? '' }
  window.dispatchEvent(new CustomEvent(EVENT, { detail }))
  channel?.postMessage(detail)
}

// Calls fn (shortly after, once per burst of saves) whenever something that feeds the grade is saved. Returns a stop function.
export function onDataChanged(fn, delay = 400) {
  let timer = null
  const handler = (e) => { clearTimeout(timer); timer = setTimeout(() => fn(e?.detail ?? e?.data ?? {}), delay) }
  const fromChannel = (e) => handler({ detail: { ...e.data, remote: true } })
  window.addEventListener(EVENT, handler)
  channel?.addEventListener('message', fromChannel)
  return () => { clearTimeout(timer); window.removeEventListener(EVENT, handler); channel?.removeEventListener('message', fromChannel) }
}
