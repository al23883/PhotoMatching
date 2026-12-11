<template>
  <!-- The content blocks of one AI message (text, images, thinking, zoom calls and their close-ups), made readable. -->
  <div class="wp-aiblocks">
    <template v-for="(b, i) in blocks" :key="i">
      <div v-if="b.type === 'text'" class="wp-aiblock-text" :class="{ 'is-clipped': long(b.text) && !open.has(i) }">
        {{ b.text }}
        <a v-if="long(b.text)" href="#" class="wp-aiblock-more" @click.prevent="toggle(i)">{{ open.has(i) ? 'Show less' : 'Show all' }}</a>
      </div>
      <div v-else-if="b.type === 'image'" class="wp-aiblock-image">
        <q-icon name="image" size="16px" class="q-mr-xs" />{{ imageNote(b) }}
      </div>
      <div v-else-if="b.type === 'thinking'" class="wp-aiblock-thinking">
        <a href="#" @click.prevent="toggle(i)"><q-icon :name="open.has(i) ? 'expand_less' : 'expand_more'" />Thinking</a>
        <div v-if="open.has(i)" class="wp-aiblock-text">{{ b.thinking || '(summarised thinking not returned)' }}</div>
      </div>
      <div v-else-if="b.type === 'redacted_thinking'" class="wp-aiblock-thinking text-grey-7">Thinking (redacted)</div>
      <div v-else-if="b.type === 'tool_use'" class="wp-aiblock-tool">
        <q-icon name="zoom_in" size="16px" class="q-mr-xs" /><b>{{ b.name }}</b>
        <span class="wp-aiblock-args">{{ toolArgs(b.input) }}</span>
      </div>
      <div v-else-if="b.type === 'tool_result'" class="wp-aiblock-result" :class="{ 'is-error': b.is_error }">
        <div class="wp-aiblock-label">{{ b.is_error ? 'Zoom refused' : 'Close-up returned' }}</div>
        <AiLogBlocks :blocks="typeof b.content === 'string' ? [{ type: 'text', text: b.content }] : (b.content || [])" />
      </div>
      <pre v-else class="wp-aiblock-other">{{ JSON.stringify(b, null, 2) }}</pre>
    </template>
  </div>
</template>

<script setup>
import { ref } from 'vue'

defineProps({ blocks: { type: Array, default: () => [] } })

const open = ref(new Set())
const toggle = (i) => { const s = new Set(open.value); s.has(i) ? s.delete(i) : s.add(i); open.value = s }
const long = (t) => (t || '').length > 1200
const imageNote = (b) => (b.source?.data || '[image]').replace(/^\[image: /, '').replace(/\]$/, '')
const toolArgs = (input) => {
  if (!input) return ''
  const { image, box, view, reason } = input
  if (image || box) return `${image || ''} [${(box || []).join(', ')}]${view ? ' ' + view : ''}${reason ? ' · ' + reason : ''}`
  return JSON.stringify(input)
}
</script>

<style lang="sass">
.wp-aiblocks > * + *
  margin-top: 6px
.wp-aiblock-text
  white-space: pre-wrap
  word-break: break-word
  font-size: 13px
  line-height: 1.45
  position: relative
  &.is-clipped
    max-height: 9.5em
    overflow: hidden
    .wp-aiblock-more
      position: absolute
      right: 0
      bottom: 0
      background: var(--wp-surface)
      padding-left: 8px
.wp-aiblock-more
  font-size: 12px
.wp-aiblock-image
  font-size: 12px
  color: var(--wp-muted)
  font-family: 'JetBrains Mono', monospace
  word-break: break-all
.wp-aiblock-thinking
  font-size: 12px
  a
    color: var(--wp-muted)
    text-decoration: none
  .wp-aiblock-text
    color: var(--wp-muted)
    margin-top: 4px
.wp-aiblock-tool
  font-size: 13px
.wp-aiblock-args
  margin-left: 6px
  color: var(--wp-muted)
  font-family: 'JetBrains Mono', monospace
  font-size: 12px
.wp-aiblock-result
  border-left: 3px solid var(--wp-line-strong)
  padding-left: 10px
  &.is-error
    border-left-color: var(--wp-red)
.wp-aiblock-label
  font-size: 11px
  color: var(--wp-muted)
  text-transform: uppercase
  letter-spacing: 0.1em
.wp-aiblock-other
  font-size: 11px
  margin: 0
  white-space: pre-wrap
</style>
