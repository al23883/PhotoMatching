<template>
  <!-- One report item in the builder: include it or not, rename it, rewrite it, or put the original wording back. -->
  <div class="wp-bitem" :class="{ 'wp-bitem--off': !item.include }">
    <div class="wp-bitem-row">
      <q-checkbox v-model="item.include" dense color="primary" class="q-mr-sm">
        <q-tooltip>{{ item.include ? 'In the report' : 'Left out of the report' }}</q-tooltip>
      </q-checkbox>
      <img v-if="imageId" :src="apiUrl(`/api/source-images/${imageId}/file`)" class="wp-bitem-thumb" @click.stop="emit('view')" />
      <div class="wp-bitem-main" @click="editing = !editing">
        <div class="wp-bitem-title">
          <slot name="badge" />
          {{ item.title || (hasTitle ? 'Untitled' : '') }}<span v-if="!hasTitle">{{ item.text }}</span>
          <q-badge v-if="changed" outline color="primary" label="Edited" class="q-ml-xs" />
        </div>
        <div v-if="hasTitle && item.text && !editing" class="wp-bitem-text ellipsis-2-lines">{{ item.text }}</div>
      </div>
      <q-btn flat dense round size="sm" :icon="editing ? 'expand_less' : 'edit'" color="grey-8" @click="editing = !editing">
        <q-tooltip>{{ editing ? 'Done' : (hasTitle ? 'Rename or rewrite' : 'Rewrite') }}</q-tooltip>
      </q-btn>
    </div>
    <!-- Always shown while the item is in the report (e.g. picking the circles on a photo). -->
    <div v-if="item.include && $slots.below" class="wp-bitem-below"><slot name="below" /></div>
    <div v-if="editing" class="wp-bitem-edit">
      <q-input v-if="hasTitle" v-model="item.title" class="wp-field" outlined dense :label="titleLabel" />
      <q-input v-model="item.text" class="wp-field" outlined dense autogrow type="textarea" :label="textLabel" />
      <slot name="extra" />
      <div class="row items-center">
        <q-btn v-if="changed" flat dense no-caps size="sm" icon="restore" label="Restore Original Wording" color="grey-8" @click="restore" />
        <q-space />
        <q-btn flat dense no-caps size="sm" icon="check" label="Done" color="primary" @click="editing = false" />
      </div>
    </div>
  </div>
</template>

<script setup>
import { apiUrl } from '../stores/companyAddress.js'
import { ref, computed } from 'vue'

// item: { include, title?, text, original: { title?, text } }. Edited in place (the builder autosaves).
const props = defineProps({
  item: { type: Object, required: true },
  imageId: { type: Number, default: null },
  hasTitle: { type: Boolean, default: true },
  titleLabel: { type: String, default: 'Title' },
  textLabel: { type: String, default: 'Text' },
})
const emit = defineEmits(['view']) // the thumbnail was clicked
const editing = ref(false)
const changed = computed(() => props.item.original &&
  ((props.hasTitle && props.item.title !== props.item.original.title) || props.item.text !== props.item.original.text))
function restore() {
  if (props.hasTitle) props.item.title = props.item.original.title
  props.item.text = props.item.original.text
}
</script>

<style scoped>
.wp-bitem { border: 1px solid var(--wp-line); border-radius: 12px; padding: 8px 10px; background: var(--wp-surface); transition: opacity 0.15s; }
.wp-bitem + .wp-bitem { margin-top: 8px; }
.wp-bitem--off { opacity: 0.55; background: var(--wp-surface-2); }
.wp-bitem-row { display: flex; align-items: flex-start; gap: 8px; }
.wp-bitem-thumb { width: 56px; height: 56px; object-fit: cover; border-radius: 8px; flex: none; cursor: zoom-in; }
.wp-bitem-thumb:hover { box-shadow: 0 0 0 2px var(--q-primary); }
.wp-bitem-below { padding: 10px 0 2px 34px; }
.wp-bitem-main { flex: 1; min-width: 0; cursor: pointer; padding-top: 2px; }
.wp-bitem-title { font-weight: 600; line-height: 1.35; }
.wp-bitem-title span { font-weight: 400; }
.wp-bitem-text { font-size: 13px; color: var(--wp-muted); margin-top: 2px; line-height: 1.45; }
.wp-bitem-edit { display: flex; flex-direction: column; gap: 10px; padding: 10px 0 2px 34px; }
</style>
