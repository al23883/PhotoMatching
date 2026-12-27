// What the page told the person (notices) and asked them (questions), and how the test has them answer.
export const notices = []
export const questions = []
let next = []

/** The person's answers to the next questions, in order: { ok: value } or 'cancel'. Without one, the question stays open. */
export const willAnswer = (...answers) => { next.push(...answers) }
/** The words of every message shown so far. */
export const told = () => notices.map((n) => n.message)
export const resetAsked = () => { notices.length = 0; questions.length = 0; next = [] }

export const fakeNotice = (n) => { notices.push(typeof n === 'string' ? { message: n } : n); return () => {} }
export const fakeDialog = (options) => {
  questions.push(options)
  const answer = next.shift()
  const chain = {
    onOk: (fn) => { if (answer && answer !== 'cancel') Promise.resolve().then(() => fn(answer.ok)); return chain },
    onCancel: (fn) => { if (answer === 'cancel') Promise.resolve().then(fn); return chain },
    onDismiss: (fn) => { if (answer) Promise.resolve().then(fn); return chain },
    update: () => chain, hide: () => chain,
  }
  return chain
}
