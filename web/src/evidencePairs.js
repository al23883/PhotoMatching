// The report's photo evidence, one comparison per matching feature: each feature gets its own close-up of the shirt
// beside its own close-up of a match photo, so no photo ever carries more than one comparison.

// A box inside a crop (in thousandths of the crop), with some context round it: half its size again, at least 60 each side.
export function closeUp(box) {
  const mx = Math.max(60, box[2] / 2), my = Math.max(60, box[3] / 2)
  const x0 = Math.max(0, Math.floor(box[0] - mx)), y0 = Math.max(0, Math.floor(box[1] - my))
  const x1 = Math.min(1000, Math.ceil(box[0] + box[2] + mx)), y1 = Math.min(1000, Math.ceil(box[1] + box[3] + my))
  return [x0, y0, Math.max(1, x1 - x0), Math.max(1, y1 - y0)]
}

/** A part of a crop (thousandths of the crop) as a box on the whole photo. */
export function onPhoto(part, crop) {
  const c = crop || [0, 0, 1000, 1000]
  const x = Math.round(c[0] + part[0] * c[2] / 1000), y = Math.round(c[1] + part[1] * c[3] / 1000)
  return [x, y, Math.max(1, Math.min(1000 - x, Math.round(part[2] * c[2] / 1000))), Math.max(1, Math.min(1000 - y, Math.round(part[3] * c[3] / 1000)))]
}

/** A box on a crop, in thousandths of a part of that crop. */
export const within = (box, part) => [(box[0] - part[0]) * 1000 / part[2], (box[1] - part[1]) * 1000 / part[3], box[2] * 1000 / part[2], box[3] * 1000 / part[3]]

/**
 * A true circle round a box on a picture of this shape (aspect = width / height), as CSS percentages. A little larger
 * than the box so it goes round the detail, and kept wholly on the picture.
 */
export function ringStyle(box, aspect) {
  const a = aspect || 1
  const d = Math.min(Math.max(Math.max(box[2], box[3] / a) * 1.45, 90), 940, 940 / a) // in thousandths of the width
  const dh = d * a
  const at = (v, size) => Math.min(Math.max(v, size / 2 + 12), 988 - size / 2)
  const cx = at(box[0] + box[2] / 2, d), cy = at(box[1] + box[3] / 2, dh)
  return { left: `${(cx - d / 2) / 10}%`, top: `${(cy - dh / 2) / 10}%`, width: `${d / 10}%`, height: `${dh / 10}%` }
}

/**
 * The comparisons to show: [{ src, e, mark, no }] (src = the photo's place in the evidence; mark null = a photo with no
 * located feature, shown on its own). Every feature once, spread over the photos so each feature gets a different photo
 * where there are enough. A photo left without one shows its best feature again, so no confirmed photo is dropped.
 * keyOf(mark): the same key for the same feature on different photos.
 */
export function evidencePairs(evidence, keyOf) {
  const byFeature = new Map()
  evidence.forEach((e, src) => (e.marks || []).forEach((mark) => {
    const key = `${keyOf(mark)}|${!!mark.matches}`
    if (!byFeature.has(key)) byFeature.set(key, [])
    byFeature.get(key).push({ src, e, mark, key, located: (mark.matchBox ? 2 : 0) + (mark.refBox ? 1 : 0) })
  }))
  const used = evidence.map(() => 0)
  const pairs = []
  const add = (p) => { used[p.src]++; pairs.push(p) }
  // The features found on the fewest photos choose first; each takes the least-used photo it is placed on.
  const best = [...byFeature.values()].map((list) => { const top = Math.max(...list.map((p) => p.located)); return list.filter((p) => p.located === top) })
  for (const list of best.sort((a, b) => a.length - b.length)) add(list.reduce((a, b) => (used[b.src] < used[a.src] ? b : a)))
  const shownTimes = (key) => pairs.filter((p) => p.key === key).length
  evidence.forEach((e, src) => {
    if (used[src]) return
    const own = [...byFeature.values()].flat().filter((p) => p.src === src)
    add(own.length ? own.reduce((a, b) => (b.located > a.located || (b.located === a.located && shownTimes(b.key) < shownTimes(a.key)) ? b : a))
      : { src, e, mark: null, key: null })
  })
  // In photo order, game by game, numbered as they are read (a feature shown again keeps its number).
  const games = [...new Set(evidence.map((e) => e.game))]
  pairs.sort((a, b) => games.indexOf(a.e.game) - games.indexOf(b.e.game) || a.src - b.src)
  const numbers = new Map()
  return pairs.map((p) => {
    if (p.key && !numbers.has(p.key)) numbers.set(p.key, numbers.size + 1)
    return { src: p.src, e: p.e, mark: p.mark, no: p.key ? numbers.get(p.key) : null }
  })
}
