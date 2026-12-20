<template>
  <div class="page">
    <Breadcrumbs :items="[{ label: 'Accuracy' }]" />
    <PageHeader eyebrow="Quality" icon="fact_check" title="Accuracy"
      subtitle="How the app's verdicts compare with the photos you and your team have confirmed or rejected. The more photos you review, the more this tells you." />

    <PageSkeleton v-if="!data" variant="table" bare />
    <EmptyState v-else-if="!data.reviewed" icon="fact_check" title="Nothing Reviewed Yet"
      text="Open a report and mark photos as Confirmed or Rejected. Each decision is a known answer the app's verdicts can be measured against." />

    <template v-else>
      <!-- The headline numbers -->
      <div class="row q-col-gutter-md q-mb-md">
        <div class="col-6 col-md-3"><q-card class="wp-acc-stat"><div class="wp-acc-num">{{ data.reviewed }}</div><div class="wp-acc-label">photos reviewed</div></q-card></div>
        <div class="col-6 col-md-3"><q-card class="wp-acc-stat"><div class="wp-acc-num">{{ pct(data.asReported.agreed) }}</div><div class="wp-acc-label">verdicts agreed with you</div></q-card></div>
        <div class="col-6 col-md-3"><q-card class="wp-acc-stat"><div class="wp-acc-num" :class="{ 'text-negative': data.asReported.falseMatches }">{{ data.asReported.falseMatches }}</div><div class="wp-acc-label">false matches (rejected photos it called a match)</div></q-card></div>
        <div class="col-6 col-md-3"><q-card class="wp-acc-stat"><div class="wp-acc-num">{{ data.asReported.missedMatches }}</div><div class="wp-acc-label">missed matches (confirmed photos it ruled out)</div></q-card></div>
      </div>

      <!-- Then and now: verdicts as reported, and re-scored with today's rules (free: from the stored findings) -->
      <q-card class="q-mb-md">
        <q-card-section>
          <div class="text-subtitle1 text-weight-medium row items-center"><span class="wp-sec-icon wp-sec-icon--sm q-mr-sm"><q-icon name="balance" /></span>As Reported, And With Today's Scoring Rules</div>
          <div class="text-caption text-grey-6 q-mb-sm">
            {{ data.confirmed }} confirmed and {{ data.rejected }} rejected photos. "Today's rules" re-scores each photo from the details found at the time,
            so it shows whether changes to the scoring made verdicts better or worse. It doesn't re-check the photos.
          </div>
          <q-markup-table flat bordered dense class="wp-acc-table">
            <thead><tr><th class="text-left">Outcome</th><th class="text-right">As reported</th><th class="text-right">With today's rules</th></tr></thead>
            <tbody>
              <tr v-for="r in rows" :key="r.key">
                <td class="text-left"><div class="text-weight-medium">{{ r.label }}</div><div class="text-caption text-grey-6">{{ r.help }}</div></td>
                <td class="text-right">{{ data.asReported[r.key] }}</td>
                <td class="text-right">
                  {{ data.withTodaysRules[r.key] }}
                  <q-icon v-if="change(r) !== 0" :name="change(r) > 0 === r.good ? 'trending_up' : 'trending_down'"
                          :color="change(r) > 0 === r.good ? 'positive' : 'negative'" class="q-ml-xs" />
                </td>
              </tr>
            </tbody>
          </q-markup-table>
        </q-card-section>
      </q-card>

      <!-- The photos it got wrong, to look at -->
      <q-card>
        <q-card-section>
          <div class="text-subtitle1 text-weight-medium row items-center"><span class="wp-sec-icon wp-sec-icon--sm q-mr-sm"><q-icon name="thumbs_up_down" /></span>Where It Disagreed With You</div>
          <div v-if="!data.disagreements.length" class="text-grey-6 q-mt-sm">None: every reviewed photo agreed, or was left inconclusive.</div>
          <q-list v-else separator class="q-mt-sm">
            <q-item v-for="d in data.disagreements" :key="d.comparisonId" clickable :to="companyPath(`/results/${d.runId}`)">
              <q-item-section avatar>
                <q-avatar rounded size="48px"><img :src="apiUrl(`/api/source-images/${d.imageId}/file`)" /></q-avatar>
              </q-item-section>
              <q-item-section>
                <q-item-label class="text-weight-medium">{{ d.shirt }} · {{ d.event }}</q-item-label>
                <q-item-label caption>
                  You {{ d.review === 'Confirmed' ? 'confirmed' : 'rejected' }} it<span v-if="d.reviewedBy"> ({{ d.reviewedBy }})</span>.
                  The app said <b>{{ verdictLabel(d.verdict) }}</b><span v-if="d.todaysVerdict !== d.verdict">; with today's rules, <b>{{ verdictLabel(d.todaysVerdict) }}</b></span>.
                </q-item-label>
              </q-item-section>
              <q-item-section side>
                <q-badge :color="d.todaysOutcome === 'Agreed' ? 'positive' : d.todaysOutcome === 'Cautious' ? 'grey-7' : 'negative'"
                         :label="outcomeLabel(d.todaysOutcome)" />
              </q-item-section>
            </q-item>
          </q-list>
        </q-card-section>
      </q-card>
    </template>
  </div>
</template>

<script setup>
import { companyPath, apiUrl } from '../stores/companyAddress.js'
import { ref, onMounted } from 'vue'
import { api } from '../services/api.js'
import { verdictLabel } from '../utils/lib.js'

const data = ref(null)
const rows = [
  { key: 'agreed', label: 'Agreed', help: 'A match you confirmed, or a non-match you rejected', good: true },
  { key: 'cautious', label: 'Inconclusive', help: 'It couldn’t decide, but you could', good: false },
  { key: 'missedMatches', label: 'Missed matches', help: 'You confirmed it; the app said not a match', good: false },
  { key: 'falseMatches', label: 'False matches', help: 'You rejected it; the app called it a match', good: false },
]
const change = (r) => data.value.withTodaysRules[r.key] - data.value.asReported[r.key]
const pct = (n) => `${Math.round((100 * n) / Math.max(1, data.value.reviewed))}%`
const outcomeLabel = (o) => ({ Agreed: 'Now agrees', Cautious: 'Now inconclusive', MissedMatch: 'Missed match', FalseMatch: 'False match' }[o] || o)

onMounted(async () => { data.value = await api.get('/api/accuracy') })
</script>

<style scoped>
.wp-acc-stat { padding: 14px 16px; height: 100%; }
.wp-acc-num { font-size: 28px; font-weight: 700; line-height: 1.1; }
.wp-acc-label { font-size: 12px; color: var(--wp-muted); margin-top: 2px; }
.wp-acc-table td, .wp-acc-table th { white-space: normal; }
</style>
