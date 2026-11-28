// Feature circles for the report: several matching details often sit on the same spot (the pattern beside a
// sponsor letter, a crease through the same letter), and each one drawn separately gives a stack of rings.
// Circles whose centres fall inside one another's box are merged into one ring carrying all their numbers.

const centre = (b) => [b[0] + b[2] / 2, b[1] + b[3] / 2]
const holds = (b, [x, y]) => x >= b[0] && x <= b[0] + b[2] && y >= b[1] && y <= b[1] + b[3]

/** boxes: BoxOverlay boxes ({ key, label, box, tooltip, ... }). Returns at most one circle per spot. */
export function mergeCircles(boxes) {
  const groups = []
  for (const b of boxes) {
    const g = groups.find((grp) => grp.some((o) => holds(o.box, centre(b.box)) || holds(b.box, centre(o.box))))
    if (g) g.push(b)
    else groups.push([b])
  }
  return groups.map((g) => {
    if (g.length === 1) return g[0]
    // The ring is drawn round the largest of the boxes, so it takes in the others' centres.
    const main = g.reduce((a, b) => (b.box[2] * b.box[3] > a.box[2] * a.box[3] ? b : a))
    return {
      ...main,
      key: g.map((b) => b.key).join('+'),
      label: g.map((b) => b.label).filter(Boolean).join(' '),
      tooltip: g.map((b) => b.tooltip).filter(Boolean).join('\n'),
    }
  })
}
