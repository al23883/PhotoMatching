<template>
  <!--
    The physical inspection, as rows for the report's Physical Inspection table: the check, its result (Correct by
    default) and what was found. The usual checks can be added with one click; any other check can be typed in.
  -->
  <div class="wp-insp">
    <div v-for="(row, i) in rows" :key="i" class="wp-insp-row" :class="{ 'is-bad': row.ok === false }">
      <q-input outlined class="wp-insp-check" :model-value="row.check" maxlength="80" placeholder="Check"
               @update:model-value="patch(i, { check: $event })">
        <template #prepend><q-icon :name="inspectionIcon(row.check)" color="primary" /></template>
      </q-input>
      <q-btn-toggle no-caps unelevated class="wp-insp-ok" :model-value="row.ok !== false"
                    :options="OK_OPTIONS" @update:model-value="patch(i, { ok: $event, result: $event ? 'Correct' : 'Concern' })" />
      <q-btn flat round dense icon="close" color="grey-7" aria-label="Remove this check" @click="remove(i)" />
      <q-input outlined autogrow class="wp-insp-found" :model-value="row.found" maxlength="1000" placeholder="What we found"
               @update:model-value="patch(i, { found: $event })" />
    </div>
    <div class="wp-insp-addhead">{{ rows.length ? 'Add another check' : 'Choose a check to add' }}</div>
    <div class="wp-insp-add">
      <button v-for="c in unused" :key="c" type="button" class="wp-insp-addbtn" @click="add(c)">
        <span class="wp-insp-addicon"><q-icon :name="inspectionIcon(c)" /></span>
        <span class="wp-insp-addlabel">{{ c }}</span>
        <q-icon name="add" class="wp-insp-plus" />
      </button>
      <button type="button" class="wp-insp-addbtn" @click="add('')">
        <span class="wp-insp-addicon"><q-icon name="edit" /></span>
        <span class="wp-insp-addlabel">Other check</span>
        <q-icon name="add" class="wp-insp-plus" />
      </button>
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue'
import { inspectionIcon } from '../constants/gradingOptions.js'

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
/* Each check is its own box: the check and its result on top, what was found full width underneath */
.wp-insp-row { display: grid; grid-template-columns: minmax(0, 1fr) auto auto; gap: 10px; align-items: center; margin-bottom: 12px;
  padding: 16px; border: 1px solid var(--wp-line-strong); border-radius: 12px; background: var(--wp-surface-2); }
.wp-insp-found { grid-column: 1 / -1; }
.wp-insp-found :deep(textarea) { min-height: 120px; font-size: 15px; line-height: 1.5; }
.wp-insp-row.is-bad .wp-insp-check :deep(.q-field__control) { box-shadow: inset 3px 0 0 #B3261E; }
/* Same look as the Yes / No toggles in the questionnaire */
.wp-insp-ok { flex: none; align-self: stretch; border: 1px solid var(--wp-line-strong); border-radius: 10px; overflow: hidden; background: var(--wp-surface); }
.wp-insp-ok :deep(.q-btn) { padding: 6px 18px; min-height: 44px; border-radius: 0; font-size: 14px; font-weight: 600; }
.wp-insp-ok :deep(.q-btn + .q-btn) { border-left: 1px solid var(--wp-line-strong); }
.wp-insp-ok :deep(.q-icon) { font-size: 18px; }
.wp-insp-ok :deep(.q-btn__content) { flex-wrap: nowrap; }
/* The add buttons: a brand-tinted tile with the check's picture, filling with the brand colour under the pointer */
.wp-insp-addhead { margin: 4px 0 10px; font-size: 14px; font-weight: 600; }
.wp-insp-row + .wp-insp-addhead { margin-top: 20px; }
.wp-insp-add { display: grid; grid-template-columns: repeat(auto-fill, minmax(240px, 1fr)); gap: 12px; }
.wp-insp-addbtn { display: flex; align-items: center; gap: 12px; min-height: 64px; padding: 10px 14px 10px 10px; text-align: left; cursor: pointer;
  font: inherit; font-size: 15px; font-weight: 600; color: var(--wp-text); border-radius: 12px;
  border: 1.5px solid color-mix(in srgb, var(--q-primary) 45%, transparent); background: color-mix(in srgb, var(--q-primary) 9%, var(--wp-surface));
  transition: background .15s, border-color .15s, color .15s, box-shadow .15s, transform .15s; }
.wp-insp-addicon { flex: none; display: grid; place-items: center; width: 42px; height: 42px; border-radius: 10px; font-size: 22px;
  background: var(--wp-fill); color: var(--wp-ink); }
.wp-insp-addlabel { flex: 1; min-width: 0; line-height: 1.25; }
.wp-insp-plus { flex: none; font-size: 22px; color: var(--q-primary); }
.wp-insp-addbtn:hover { background: var(--wp-fill); border-color: var(--wp-fill); color: var(--wp-ink); transform: translateY(-1px);
  box-shadow: 0 6px 16px color-mix(in srgb, var(--q-primary) 35%, transparent); }
.wp-insp-addbtn:hover .wp-insp-plus { color: var(--wp-ink); }
.wp-insp-addbtn:focus-visible { outline: 2px solid var(--q-primary); outline-offset: 2px; }
@media (max-width: 700px) { .wp-insp-row { grid-template-columns: 1fr auto; } .wp-insp-check { grid-column: 1 / -1; } .wp-insp-ok { justify-self: start; } }
</style>
