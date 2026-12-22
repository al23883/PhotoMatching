<template>
  <!-- The AI log: every request sent to Claude and its response, for a shirt, a run or one photo of a run. -->
  <q-dialog :model-value="!!filter" @update:model-value="(v) => { if (!v) $emit('close') }">
    <q-card v-if="filter" class="wp-ailog">
      <q-card-section class="row items-center no-wrap q-py-sm">
        <q-icon name="smart_toy" size="22px" color="primary" class="q-mr-sm" />
        <div class="col">
          <div class="text-subtitle1 text-weight-medium">AI Log<span v-if="title"> · {{ title }}</span></div>
          <div class="text-caption text-grey-7" v-if="list">
            {{ list.total }} request{{ list.total === 1 ? '' : 's' }} · {{ fmtTokens(list.inputTokens) }} in / {{ fmtTokens(list.outputTokens) }} out ·
            {{ fmtCost(list.costUsd) }}<span v-if="list.errors" class="text-negative"> · {{ list.errors }} failed</span>
            <span v-if="list.total > list.items.length"> · showing the newest {{ list.items.length }}</span>
          </div>
        </div>
        <q-select v-model="stage" :options="stageOptions" dense outlined emit-value map-options clearable label="Stage"
          class="q-mr-md" style="min-width: 150px" />
        <q-btn flat round dense icon="refresh" @click="load"><q-tooltip>Refresh</q-tooltip></q-btn>
        <q-btn flat round dense icon="close" @click="$emit('close')" />
      </q-card-section>
      <q-separator />

      <div class="wp-ailog-body">
        <!-- The requests, newest first -->
        <div class="wp-ailog-list">
          <q-inner-loading :showing="loading" />
          <div v-if="list && !list.items.length" class="q-pa-lg text-center text-grey-7">
            No AI requests logged here yet. Requests are logged from the moment the AI log was added.
          </div>
          <div v-for="row in list?.items || []" :key="row.id" class="wp-ailog-row" :class="{ 'is-on': selected?.summary.id === row.id }"
            @click="open(row)">
            <div class="row items-center no-wrap">
              <span class="wp-ailog-stage" :class="`wp-ailog-stage--${row.stage}`">{{ row.stage }}</span>
              <span v-if="row.turn > 0 || callTurns[row.callId] > 1" class="wp-ailog-turn">turn {{ row.turn + 1 }}</span>
              <span v-if="row.kind === 'batch'" class="wp-ailog-turn">batch</span>
              <q-icon v-if="row.error" name="error" color="negative" size="16px" class="q-ml-xs"><q-tooltip max-width="320px">{{ row.error }}</q-tooltip></q-icon>
              <q-space />
              <span class="text-caption text-grey-7">{{ fmtCost(row.costUsd) }}</span>
            </div>
            <div class="text-caption text-grey-7 row no-wrap">
              <span class="ellipsis">{{ fmtTime(row.startedUtc) }} · {{ fmtMs(row.durationMs) }} · {{ shortModel(row.model) }}</span>
            </div>
            <div class="wp-ailog-trace">
              <span v-for="t in traceChips(row)" :key="t">{{ t }}</span>
            </div>
          </div>
        </div>

        <!-- The selected request and response -->
        <div class="wp-ailog-detail">
          <q-inner-loading :showing="loadingDetail" />
          <div v-if="!selected" class="q-pa-xl text-center text-grey-7">Pick a request on the left to see what was sent and what came back.</div>
          <template v-else>
            <div class="wp-ailog-facts">
              <div><b>{{ selected.summary.stage }}</b> on {{ selected.summary.model }} · {{ fmtTime(selected.summary.startedUtc) }} · {{ fmtMs(selected.summary.durationMs) }}</div>
              <div class="text-caption text-grey-8">
                In {{ fmtTokens(selected.summary.inputTokens) }} (cache read {{ fmtTokens(selected.summary.cacheReadTokens) }}, write {{ fmtTokens(selected.summary.cacheWriteTokens) }})
                · out {{ fmtTokens(selected.summary.outputTokens) }} · {{ fmtCost(selected.summary.costUsd) }}
                <span v-if="selected.summary.stopReason"> · stop: {{ selected.summary.stopReason }}</span>
              </div>
              <div class="text-caption text-grey-8">
                <span v-for="t in traceChips(selected.summary)" :key="t" class="q-mr-sm">{{ t }}</span>
                <router-link v-if="selected.summary.runId && !filter.runId" :to="companyPath(`/results/${selected.summary.runId}`)" @click="$emit('close')">open results</router-link>
              </div>
              <div class="text-caption text-grey-6 wp-mono">
                call {{ selected.summary.callId }}<span v-if="selected.messageId"> · {{ selected.messageId }}</span><span v-if="selected.batchId"> · {{ selected.batchId }} / {{ selected.itemId }}</span>
              </div>
              <q-banner v-if="selected.summary.error" dense class="bg-red-1 text-negative q-mt-sm" rounded>{{ selected.summary.error }}</q-banner>
            </div>

            <q-tabs v-model="tab" dense align="left" no-caps active-color="primary" indicator-color="primary" class="q-px-md">
              <q-tab name="conversation" label="Conversation" />
              <q-tab name="request" label="Request JSON" />
              <q-tab name="response" label="Response JSON" />
            </q-tabs>
            <q-separator />

            <div class="wp-ailog-pane">
              <template v-if="tab === 'conversation'">
                <div v-if="request?.system" class="wp-ailog-msg wp-ailog-msg--system">
                  <div class="wp-ailog-role">System prompt</div>
                  <AiLogBlocks :blocks="asBlocks(request.system)" />
                </div>
                <div v-for="(m, i) in request?.messages || []" :key="i" class="wp-ailog-msg" :class="`wp-ailog-msg--${m.role}`">
                  <div class="wp-ailog-role">{{ m.role === 'user' ? 'Sent' : 'AI (earlier turn)' }}</div>
                  <AiLogBlocks :blocks="asBlocks(m.content)" />
                </div>
                <div class="wp-ailog-msg wp-ailog-msg--response">
                  <div class="wp-ailog-role">Response</div>
                  <AiLogBlocks v-if="response?.content" :blocks="response.content" />
                  <div v-else class="text-grey-7 text-italic">No response{{ selected.summary.error ? ': the request failed.' : '.' }}</div>
                </div>
              </template>
              <template v-else>
                <div class="row q-mb-sm">
                  <q-space />
                  <q-btn flat dense no-caps size="sm" icon="content_copy" label="Copy" @click="copy(tab === 'request' ? selected.requestJson : selected.responseJson)" />
                </div>
                <pre class="wp-ailog-json">{{ pretty(tab === 'request' ? selected.requestJson : selected.responseJson) }}</pre>
              </template>
            </div>
          </template>
        </div>
      </div>
    </q-card>
  </q-dialog>
</template>

<script setup>
import { companyPath } from '../stores/companyAddress.js'
import { ref, computed, watch } from 'vue'
import { copyToClipboard, Notify } from 'quasar'
import { api } from '../services/api.js'
import { alphabetical } from '../utils/lib.js'
import AiLogBlocks from './AiLogBlocks.vue'

// filter: { shirtId?, runId?, sourceImageId?, sightingId?, comparisonId? } (null = closed); title: what it's for.
const props = defineProps({ filter: { type: Object, default: null }, title: { type: String, default: '' } })
defineEmits(['close'])

const STAGES = ['fingerprint', 'scan', 'prescreen', 'compare', 'locate', 'finecheck', 'rewrite', 'report']
const stageOptions = alphabetical(STAGES.map((s) => ({ label: s, value: s })))

const list = ref(null)
const loading = ref(false)
const stage = ref(null)
const selected = ref(null)
const loadingDetail = ref(false)
const tab = ref('conversation')

async function load() {
  if (!props.filter) return
  loading.value = true
  try {
    const q = new URLSearchParams()
    for (const [k, v] of Object.entries(props.filter)) if (v != null) q.set(k, v)
    if (stage.value) q.set('stage', stage.value)
    list.value = await api.get(`/api/ai-logs?${q}`)
  } finally { loading.value = false }
}

watch(() => props.filter, (f) => { selected.value = null; stage.value = null; list.value = null; if (f) load() }, { immediate: true })
watch(stage, load)

async function open(row) {
  loadingDetail.value = true
  try { selected.value = await api.get(`/api/ai-logs/${row.id}`) } finally { loadingDetail.value = false }
}

// How many turns each call has in the list, so a one-turn call doesn't say "turn 1".
const callTurns = computed(() => {
  const n = {}
  for (const r of list.value?.items || []) n[r.callId] = (n[r.callId] || 0) + 1
  return n
})

const parse = (s) => { try { return s ? JSON.parse(s) : null } catch { return null } }
const request = computed(() => parse(selected.value?.requestJson))
const response = computed(() => parse(selected.value?.responseJson))
const pretty = (s) => { const j = parse(s); return j ? JSON.stringify(j, null, 2) : (s || '(none)') }
const asBlocks = (c) => typeof c === 'string' ? [{ type: 'text', text: c }] : (c || [])

function copy(text) {
  copyToClipboard(pretty(text)).then(() => Notify.create({ message: 'Copied', timeout: 1200 }))
}

const traceChips = (r) => [
  r.runId && !props.filter?.runId ? `Run #${r.runId}` : null,
  r.sourceImageId && !props.filter?.sourceImageId ? `Photo #${r.sourceImageId}` : null,
  r.sightingId ? `Sighting #${r.sightingId}` : null,
  r.comparisonId ? `Comparison #${r.comparisonId}` : null,
].filter(Boolean)

const fmtTokens = (n) => n >= 1_000_000 ? `${(n / 1_000_000).toFixed(2)}M` : n >= 1000 ? `${(n / 1000).toFixed(1)}k` : `${n || 0}`
const fmtCost = (c) => `$${(c || 0).toFixed(c >= 1 ? 2 : 4)}`
const fmtMs = (ms) => ms >= 60_000 ? `${(ms / 60_000).toFixed(1)} min` : `${(ms / 1000).toFixed(1)} s`
const fmtTime = (d) => new Date(d).toLocaleString('en-GB', { dateStyle: 'short', timeStyle: 'medium' })
const shortModel = (m) => (m || '').replace(/^claude-/, '')
</script>

<style lang="sass">
.wp-ailog
  width: min(1400px, 97vw)
  max-width: 97vw !important
  height: 90vh
  display: flex
  flex-direction: column
.wp-ailog-body
  flex: 1
  display: flex
  min-height: 0
.wp-ailog-list
  position: relative
  width: 340px
  flex-shrink: 0
  overflow-y: auto
  border-right: 1px solid var(--wp-line)
.wp-ailog-row
  padding: 8px 12px
  border-bottom: 1px solid var(--wp-line)
  cursor: pointer
  &:hover
    background: var(--wp-surface-2)
  &.is-on
    background: var(--wp-tint)
    box-shadow: inset 3px 0 0 var(--wp-lime)
.wp-ailog-stage
  font-size: 11px
  font-weight: 700
  letter-spacing: 0.06em
  text-transform: uppercase
  padding: 1px 7px
  border-radius: 4px
  color: #FFFFFF
  background: var(--wp-chip-neutral)
.wp-ailog-stage--compare, .wp-ailog-stage--finecheck
  background: var(--wp-chip)
.wp-ailog-stage--report, .wp-ailog-stage--fingerprint
  background: #0E2A24
.wp-ailog-turn
  font-size: 11px
  color: var(--wp-muted)
  margin-left: 6px
.wp-ailog-trace
  font-size: 11px
  color: var(--wp-muted)
  span + span::before
    content: ' · '
.wp-ailog-detail
  position: relative
  flex: 1
  min-width: 0
  display: flex
  flex-direction: column
.wp-ailog-facts
  padding: 10px 16px
.wp-ailog-pane
  flex: 1
  overflow: auto
  padding: 12px 16px
.wp-ailog-msg
  border: 1px solid var(--wp-line)
  border-radius: 8px
  padding: 10px 12px
  margin-bottom: 10px
  background: var(--wp-surface)
.wp-ailog-msg--system
  background: var(--wp-surface-2)
.wp-ailog-msg--assistant, .wp-ailog-msg--response
  border-color: var(--wp-lime-soft)
  background: rgba(var(--wp-lime-rgb), 0.04)
.wp-ailog-role
  font-size: 11px
  font-weight: 700
  letter-spacing: 0.14em
  text-transform: uppercase
  color: var(--wp-muted)
  margin-bottom: 6px
.wp-ailog-json
  font-family: 'JetBrains Mono', monospace
  font-size: 12px
  white-space: pre-wrap
  word-break: break-word
  margin: 0
.wp-mono
  font-family: 'JetBrains Mono', monospace
</style>
