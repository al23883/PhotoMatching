<template>
  <!--
    The physical inspection, as rows for the report's Physical Inspection table: the check, its result (Correct by
    default) and what was found. The usual checks can be added with one click; any other check can be typed in.
  -->
  <div class="wp-insp">
    <div v-for="(row, i) in rows" :key="i" class="wp-insp-row" :class="{ 'is-bad': row.ok === false }">
      <q-input dense outlined class="wp-insp-check" :model-value="row.check" maxlength="80" placeholder="Check"
               @update:model-value="patch(i, { check: $event })" />
      <q-btn-toggle no-caps unelevated class="wp-insp-ok" :model-value="row.ok !== false"
                    :options="OK_OPTIONS" @update:model-value="patch(i, { ok: $event, result: $event ? 'Correct' : 'Concern' })" />
      <q-input dense outlined autogrow class="wp-insp-found" :model-value="row.found" maxlength="1000" placeholder="What we found"
               @update:model-value="patch(i, { found: $event })" />
      <q-btn flat round dense size="sm" icon="close" aria-label="Remove this check" @click="remove(i)" />
    </div>
    <div class="wp-insp-add">
      <q-btn v-for="c in unused" :key="c" outline dense no-caps size="sm" icon="add" :label="c" class="wp-insp-addbtn" @click="add(c)" />
      <q-btn outline dense no-caps size="sm" icon="add" label="Other check" class="wp-insp-addbtn" @click="add('')" />
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue'

// modelValue: [{ check, result, found, ok }]; presets: the usual checks offered as quick-add buttons.
const props = defineProps({
  modelValue: { type: Array, default: () => [] },
  presets: { type: Array, default: () => [] },
})
const emit = defineEmits(['update:modelValue'])
const OK_OPTIONS = [
  { label: 'Correct', value: true, icon: 'check', textColor: 'positive', toggleColor: 'positive', toggleTextColor: 'white' },
  { label: 'Concern', value: false, icon: 'close', textColor: 'negative', toggleColor: 'negative', toggleTextColor: 'white' },
]
const rows = computed(() => props.modelValue || [])
const unused = computed(() => props.presets.filter((p) => !rows.value.some((r) => (r.check || '').toLowerCase() === p.toLowerCase())))
const set = (list) => emit('update:modelValue', list)
const patch = (i, p) => set(rows.value.map((r, j) => (j === i ? { ...r, ...p } : r)))
const add = (check) => set([...rows.value, { check, result: 'Correct', found: '', ok: true }])
const remove = (i) => set(rows.value.filter((_, j) => j !== i))
</script>

<style scoped>
.wp-insp-row { display: grid; grid-template-columns: minmax(140px, 1fr) auto minmax(180px, 2fr) auto; gap: 8px; align-items: start; margin-bottom: 8px; }
.wp-insp-row.is-bad .wp-insp-check :deep(.q-field__control) { box-shadow: inset 3px 0 0 #B3261E; }
/* Same look as the Yes / No toggles in the questionnaire */
.wp-insp-ok { flex: none; border: 1px solid #D6DAD7; border-radius: 9px; overflow: hidden; background: var(--wp-surface); }
.wp-insp-ok :deep(.q-btn) { padding: 6px 14px; min-height: 36px; font-size: 14px; font-weight: 600; }
.wp-insp-ok :deep(.q-btn + .q-btn) { border-left: 1px solid #D6DAD7; }
.wp-insp-ok :deep(.q-icon) { font-size: 18px; }
/* Every quick-add button the same size, "Other check" included */
.wp-insp-add { display: grid; grid-template-columns: repeat(auto-fill, minmax(170px, 1fr)); gap: 6px; margin-top: 4px; }
.wp-insp-addbtn { min-height: 32px; }
.wp-insp-addbtn :deep(.q-btn__content) { justify-content: flex-start; flex-wrap: nowrap; white-space: nowrap; }
@media (max-width: 700px) { .wp-insp-row { grid-template-columns: 1fr auto; } .wp-insp-found { grid-column: 1 / -1; } }
</style>
