// The candidate match: the closest game by matching attributes (closestMatch.js), shared by the results page and the
// setup footer, so a change made anywhere (a detail unticked, a photo rejected, a game excluded) is told once.
import { reactive } from 'vue'
import { Notify } from 'quasar'
import { rankGames } from './closestMatch.js'

/** The candidate among a run's checked photos, leaving out games excluded from the report. Null when none matches. */
export function candidateOf(comparisons, excluded = []) {
  return rankGames(comparisons).find((g) => g.attributesMatched > 0 && !excluded.includes(g.game)) || null
}

// The candidate last seen for each run (run id -> game, or null for none).
const seen = reactive({})

/**
 * Records the candidate for a run, and tells the user when it has changed since it was last seen in this session.
 * The first sighting of a run (opening the page) only records it.
 */
export function noteCandidate(runId, game) {
  if (!runId) return
  const now = game ?? null
  const had = Object.prototype.hasOwnProperty.call(seen, runId)
  const before = seen[runId]
  seen[runId] = now
  if (!had || before === now) return
  Notify.create({
    icon: now ? 'emoji_events' : 'help_outline',
    color: now ? 'primary' : 'grey-8',
    message: now ? `Candidate match changed to ${now}` : 'No candidate match now',
    caption: before ? `It was ${before}.` : 'A game now matches your shirt\'s details.',
    timeout: 6000,
    progress: true,
    actions: [{ icon: 'close', color: 'white', round: true, dense: true }],
  })
}
