<template>
  <!--
    Answers as tiles: an icon over a short label, the chosen one filled in its tone. Single choice by default
    (click the chosen one again to clear it when clearable); "multiple" for pick-any lists like provenance documents.
  -->
  <div class="wp-tiles" :class="{ 'is-blocks': blocks }" :style="{ '--cols': cols }" role="group">
    <button v-for="o in options" :key="String(o.value)" type="button" class="wp-tile"
            :class="[`wp-tile--${o.tone || 'brand'}`, { 'is-on': isOn(o.value), 'is-compact': compact, 'is-block': blocks }]"
            :aria-pressed="isOn(o.value)" @click="pick(o.value)">
      <q-icon :name="o.icon" class="wp-tile-icon" />
      <span class="wp-tile-label">{{ o.label }}</span>
      <span v-if="o.hint && !compact && !blocks" class="wp-tile-hint">{{ o.hint }}</span>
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
  blocks: Boolean, // the same size and look as the Physical Inspection add buttons (InspectionList.vue)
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
.wp-tiles { display: grid; gap: 12px; grid-template-columns: repeat(var(--cols, 0), minmax(0, 1fr)); }
.wp-tiles[style*="--cols: 0"] { grid-template-columns: repeat(auto-fit, minmax(118px, 1fr)); }
/* Narrower screens: at most 2 tiles a row, then 1, so labels never squash. */
@media (max-width: 1100px) { .wp-tiles:not(.is-blocks):not([style*="--cols: 0"]) { grid-template-columns: repeat(min(var(--cols), 2), minmax(0, 1fr)); } }
@media (max-width: 600px) { .wp-tiles:not(.is-blocks):not([style*="--cols: 0"]) { grid-template-columns: minmax(0, 1fr); } }
.wp-tile { --tone: var(--wp-lime, #0F7A52); --on: var(--wp-ink, #fff); position: relative; display: flex; flex-direction: column; align-items: center; justify-content: center;
  gap: 4px; padding: 12px 8px 10px; min-height: 88px; border-radius: 10px; border: 1px solid var(--wp-line-strong, rgba(0,0,0,.2));
  background: var(--wp-surface, #fff); color: var(--wp-text, #121614); font: inherit; cursor: pointer; text-align: center;
  transition: border-color .15s var(--wp-ease), background .15s var(--wp-ease), transform .15s var(--wp-ease), box-shadow .15s var(--wp-ease); }
.wp-tile:hover { border-color: var(--tone); transform: translateY(-1px); box-shadow: 0 4px 12px rgba(10, 20, 16, .08); }
.wp-tile:focus-visible { outline: 2px solid var(--tone); outline-offset: 2px; }
.wp-tile.is-compact { min-height: 48px; flex-direction: row; justify-content: flex-start; padding: 9px 12px; gap: 8px; text-align: left; }
.wp-tile-icon { font-size: 26px; color: var(--tone); transition: color .15s; }
.wp-tile.is-compact .wp-tile-icon { font-size: 20px; }
.wp-tile-label { font-weight: 600; font-size: 13px; line-height: 1.25; }
.wp-tile.is-compact .wp-tile-label { font-size: 13.5px; }
.wp-tile-hint { font-size: 11px; color: var(--wp-muted, #5E6B64); line-height: 1.25; }
.wp-tile-tick { position: absolute; top: 6px; right: 6px; font-size: 16px; color: var(--on); }
.wp-tile.is-compact .wp-tile-tick { position: static; margin-left: auto; }
/* Chosen: always the selection blue, whatever the tile's own tone */
.wp-tile.is-on { --tone: var(--wp-selected); --on: #fff; background: var(--tone); border-color: var(--tone); color: var(--on); box-shadow: 0 6px 16px color-mix(in srgb, var(--tone) 35%, transparent); }
.wp-tile.is-on .wp-tile-icon, .wp-tile.is-on .wp-tile-hint { color: var(--on); }
.wp-tiles.is-blocks { grid-template-columns: repeat(auto-fill, minmax(min(240px, 100%), 1fr)); }
.wp-tile.is-block { flex-direction: row; justify-content: flex-start; gap: 12px; min-height: 64px; padding: 10px 14px 10px 10px; text-align: left;
  border: 1.5px solid color-mix(in srgb, var(--tone) 45%, transparent); border-radius: 12px; background: color-mix(in srgb, var(--tone) 9%, var(--wp-surface)); }
.wp-tile.is-block .wp-tile-icon { flex: none; display: grid; place-items: center; width: 42px; height: 42px; border-radius: 10px; font-size: 22px;
  background: var(--tone); color: var(--on); }
.wp-tile.is-block .wp-tile-label { flex: 1; min-width: 0; font-size: 15px; }
.wp-tile.is-block .wp-tile-tick { position: static; flex: none; font-size: 22px; }
.wp-tile.is-block.is-on { background: var(--tone); border-color: var(--tone); }
.wp-tile--pass { --on: #fff; --tone: #0F7A52; }
.wp-tile--fail { --on: #fff; --tone: #B3261E; }
.wp-tile--warn { --on: #fff; --tone: #B7791F; }
.wp-tile--neutral { --on: #fff; --tone: #5E6B64; }
.wp-tile--gold { --tone: var(--q-primary, #A9842F); }
</style>
