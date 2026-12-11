<template>
  <!--
    Answers as tiles: an icon over a short label, the chosen one filled in its tone. Single choice by default
    (click the chosen one again to clear it when clearable); "multiple" for pick-any lists like provenance documents.
  -->
  <div class="wp-tiles" :style="{ '--cols': cols }" role="group">
    <button v-for="o in options" :key="String(o.value)" type="button" class="wp-tile"
            :class="[`wp-tile--${o.tone || 'brand'}`, { 'is-on': isOn(o.value), 'is-compact': compact }]"
            :aria-pressed="isOn(o.value)" @click="pick(o.value)">
      <q-icon :name="o.icon" class="wp-tile-icon" />
      <span class="wp-tile-label">{{ o.label }}</span>
      <span v-if="o.hint && !compact" class="wp-tile-hint">{{ o.hint }}</span>
      <q-icon v-if="isOn(o.value)" name="check_circle" class="wp-tile-tick" />
    </button>
  </div>
</template>

<script setup>
// options: [{ value, label, icon, tone?: 'brand' | 'pass' | 'fail' | 'warn' | 'neutral', hint? }]
const props = defineProps({
  modelValue: { type: [String, Boolean, Array, Number], default: null },
  options: { type: Array, required: true },
  multiple: Boolean,
  clearable: Boolean,
  compact: Boolean,
  cols: { type: Number, default: 0 }, // 0 = as many as fit
})
const emit = defineEmits(['update:modelValue'])

const isOn = (v) => (props.multiple ? (props.modelValue || []).includes(v) : props.modelValue === v)
function pick(v) {
  if (props.multiple) {
    const list = props.modelValue || []
    emit('update:modelValue', list.includes(v) ? list.filter((x) => x !== v) : [...list, v])
  } else emit('update:modelValue', props.clearable && props.modelValue === v ? null : v)
}
</script>

<style scoped>
.wp-tiles { display: grid; gap: 8px; grid-template-columns: repeat(var(--cols, 0), minmax(0, 1fr)); }
.wp-tiles[style*="--cols: 0"] { grid-template-columns: repeat(auto-fit, minmax(118px, 1fr)); }
/* Narrower screens: at most 2 tiles a row, then 1, so labels never squash. */
@media (max-width: 1100px) { .wp-tiles:not([style*="--cols: 0"]) { grid-template-columns: repeat(min(var(--cols), 2), minmax(0, 1fr)); } }
@media (max-width: 600px) { .wp-tiles:not([style*="--cols: 0"]) { grid-template-columns: minmax(0, 1fr); } }
.wp-tile { --tone: var(--wp-lime, #0F7A52); position: relative; display: flex; flex-direction: column; align-items: center; justify-content: center;
  gap: 4px; padding: 12px 8px 10px; min-height: 78px; border-radius: 12px; border: 1.5px solid var(--wp-line, rgba(0,0,0,.08));
  background: var(--wp-surface, #fff); color: var(--wp-text, #121614); font: inherit; cursor: pointer; text-align: center;
  transition: border-color .15s var(--wp-ease), background .15s var(--wp-ease), transform .15s var(--wp-ease), box-shadow .15s var(--wp-ease); }
.wp-tile:hover { border-color: var(--tone); transform: translateY(-1px); box-shadow: 0 4px 12px rgba(10, 20, 16, .08); }
.wp-tile:focus-visible { outline: 2px solid var(--tone); outline-offset: 2px; }
.wp-tile.is-compact { min-height: 0; flex-direction: row; justify-content: flex-start; padding: 9px 12px; gap: 8px; text-align: left; }
.wp-tile-icon { font-size: 26px; color: var(--tone); transition: color .15s; }
.wp-tile.is-compact .wp-tile-icon { font-size: 20px; }
.wp-tile-label { font-weight: 600; font-size: 13px; line-height: 1.25; }
.wp-tile.is-compact .wp-tile-label { font-size: 13.5px; }
.wp-tile-hint { font-size: 11px; color: var(--wp-muted, #5E6B64); line-height: 1.25; }
.wp-tile-tick { position: absolute; top: 6px; right: 6px; font-size: 16px; color: #fff; }
.wp-tile.is-compact .wp-tile-tick { position: static; margin-left: auto; }
.wp-tile.is-on { background: var(--tone); border-color: var(--tone); color: #fff; box-shadow: 0 6px 16px color-mix(in srgb, var(--tone) 35%, transparent); }
.wp-tile.is-on .wp-tile-icon, .wp-tile.is-on .wp-tile-hint { color: #fff; }
.wp-tile--pass { --tone: #0F7A52; }
.wp-tile--fail { --tone: #B3261E; }
.wp-tile--warn { --tone: #B7791F; }
.wp-tile--neutral { --tone: #5E6B64; }
.wp-tile--gold { --tone: var(--q-primary, #A9842F); }
</style>
