// Works out the name printed on the back of a shirt (the nameset) from a player's full name.
// Namesets are always in capitals (SMITH), as they are printed; the examples below show only which words are used.
//   John Smith               -> Smith
//   Trent Alexander-Arnold   -> Alexander-Arnold   (hyphenated double-barrelled names stay whole, however the hyphen
//                               was typed: "Alexander - Arnold" and "Alexander–Arnold" too)
//   Virgil van Dijk          -> van Dijk           (surname particles stay with the surname)
//   Kevin De Bruyne          -> De Bruyne
//   Emile Smith Rowe         -> Smith Rowe, with "Rowe" offered too (three names are taken as a spaced
//                               double-barrel; it can't be told apart from a middle name, so both are suggested)
//   Neymar Jr                -> Neymar Jr          (suffixes stay with the name before them)
//   Richarlison              -> Richarlison        (one name is the nameset)

// Words that belong to the surname that follows them (van Dijk, De Bruyne, dos Santos, Mac Allister, ...).
const PARTICLES = new Set(['van', 'von', 'der', 'den', 'de', 'del', 'della', 'dei', 'di', 'da', 'das', 'do', 'dos', 'du',
  'des', 'le', 'la', 'les', 'lo', 'ten', 'ter', 'te', 'het', 'al', 'el', 'bin', 'ben', 'ibn', 'abu', 'st', 'st.', 'saint',
  'mac', 'mc', "o'", 'y', 'e', 'af', 'av', 'zu', 'vom', 'op'])
// Words that follow a name rather than start one.
const SUFFIXES = new Set(['jr', 'jr.', 'junior', 'júnior', 'jnr', 'sr', 'sr.', 'snr', 'senior', 'ii', 'iii', 'iv', 'neto', 'filho'])

// Any dash between two names, with or without spaces round it, is the hyphen of a double-barrelled name.
const words = (name) => String(name || '').trim().replace(/\s*[-‐‑‒–—]\s*/g, '-').replace(/^-+|-+$/g, '').split(/\s+/).filter(Boolean)

/** A nameset in capitals. Blank values are left as they are. */
export const capitalNameset = (name) => name?.toUpperCase() ?? name

/** Nameset suggestions for a full name in capitals, best first (empty for a blank name). */
export const namesetSuggestions = (fullName) => [...new Set(surnames(fullName).map(capitalNameset))]

function surnames(fullName) {
  const w = words(fullName)
  if (!w.length) return []
  if (w.length === 1) return [w[0]]

  // A suffix at the end goes with the word before it.
  let end = w.length
  const suffix = SUFFIXES.has(w[end - 1].toLowerCase()) ? w[--end] : null
  if (end === 1) return [w.join(' ')] // "Neymar Jr"

  // The surname: the last word, plus any particles right before it (but never the first name).
  let start = end - 1
  while (start > 1 && PARTICLES.has(w[start - 1].toLowerCase())) start--
  const out = [[...w.slice(start, end), suffix].filter(Boolean).join(' ')]

  // Three or more words with no particle: the middle word may be half of a spaced double-barrel (Smith Rowe). With
  // exactly three (first name and two more) the double-barrel comes first; with more, a middle name is likelier.
  if (start === end - 1 && end >= 3 && !PARTICLES.has(w[end - 2].toLowerCase())) {
    const both = [w[end - 2], w[end - 1], suffix].filter(Boolean).join(' ')
    if (end === 3) out.unshift(both)
    else out.push(both)
  }

  return out
}
