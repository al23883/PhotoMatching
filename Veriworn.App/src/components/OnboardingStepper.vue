<template>
  <!--
    The step bar across the top of the new-shirt flow. Each step shows its number (or a tick once done), its label,
    and a connector to the next. Steps that aren't unlocked yet can't be clicked.
  -->
  <nav class="wp-stepper" aria-label="Setup steps">
    <template v-for="(s, i) in steps" :key="s.key">
      <button type="button" class="wp-stepper-step"
        :class="{ 'is-active': s.key === modelValue, 'is-done': s.done && !s.attention, 'is-attention': s.attention && !s.locked, 'is-busy': s.busy, 'is-locked': s.locked }"
        :disabled="s.locked" :aria-current="s.key === modelValue ? 'step' : undefined"
        @click="$emit('update:modelValue', s.key)">
        <span class="wp-stepper-dot">
          <q-spinner v-if="s.busy" size="16px" />
          <q-icon v-else-if="s.done && !s.attention && s.key !== modelValue" name="check" size="16px" />
          <q-icon v-else-if="s.locked" name="lock" size="14px" />
          <span v-else>{{ i + 1 }}</span>
        </span>
        <span class="wp-stepper-text">
          <span class="wp-stepper-num">Step {{ i + 1 }}</span>
          <span class="wp-stepper-label">{{ s.label }}</span>
          <span v-if="s.hint" class="wp-stepper-hint">
            <q-icon v-if="s.attention && !s.locked" name="error_outline" size="13px" />{{ s.hint }}
          </span>
        </span>
        <q-tooltip v-if="s.locked && s.lockedHint">{{ s.lockedHint }}</q-tooltip>
        <q-tooltip v-else-if="s.detail" max-width="260px">{{ s.detail }}</q-tooltip>
        <q-tooltip v-else-if="s.key !== modelValue">Go to {{ s.label }}<template v-if="s.hint"> ({{ s.hint }})</template></q-tooltip>
      </button>
      <span v-if="i < steps.length - 1" class="wp-stepper-bar" :class="{ 'is-done': s.done }" />
    </template>
  </nav>
</template>

<script setup>
// steps: [{ key, label, done, attention, busy, hint, detail, locked, lockedHint }]
// done = has what it needs (tick); attention = something still needed (amber); busy = working on it (spinner);
// hint = a short live status under the step's name (the step is narrow: a few words); detail = the full story, as a tooltip.
defineProps({ steps: { type: Array, required: true }, modelValue: { type: String, required: true } })
defineEmits(['update:modelValue'])
</script>

<style scoped>
.wp-stepper {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 18px 22px;
  background: var(--wp-surface);
  border: 1px solid var(--wp-line-strong);
  border-radius: 14px;
  box-shadow: 0 4px 16px rgba(0, 0, 0, 0.05);
  overflow-x: auto;
  scrollbar-width: thin;
}
.wp-stepper-step {
  all: unset;
  display: flex;
  align-items: center;
  gap: 12px;
  flex: 1 1 0;
  min-width: 0;
  padding: 6px 10px 6px 6px;
  border-radius: 999px;
  cursor: pointer;
  transition: background 0.15s var(--wp-ease), transform 0.15s var(--wp-ease);
}
.wp-stepper-step:hover:not(:disabled):not(.is-active) { background: var(--wp-tint); transform: translateY(-1px); }
.wp-stepper-step:hover:not(:disabled):not(.is-active) .wp-stepper-label { text-decoration: underline; text-underline-offset: 3px; }
.wp-stepper-step:focus-visible { outline: 2px solid var(--q-primary); outline-offset: 2px; }
.wp-stepper-step.is-active { background: color-mix(in srgb, var(--wp-stp-fill, var(--wp-lime)) 10%, transparent); cursor: default; }
.wp-stepper-step.is-locked { cursor: not-allowed; opacity: 0.5; }
.wp-stepper-dot {
  display: grid;
  place-items: center;
  width: 38px;
  height: 38px;
  border-radius: 50%;
  font-weight: 700;
  font-size: 15px;
  color: var(--wp-muted);
  border: 2.5px solid var(--wp-line-strong);
  background: var(--wp-surface);
  transition: all 0.2s var(--wp-ease);
}
.wp-stepper-step.is-done .wp-stepper-dot {
  background: var(--wp-stp-fill, var(--wp-fill));
  border-color: var(--wp-stp-fill, var(--wp-fill));
  color: var(--wp-stp-ink, var(--wp-ink));
}
.wp-stepper-step.is-active .wp-stepper-dot {
  background: var(--wp-stp-fill, var(--wp-fill));
  border-color: var(--wp-stp-fill, var(--wp-fill));
  color: var(--wp-stp-ink, var(--wp-ink));
  box-shadow: 0 0 0 5px color-mix(in srgb, var(--wp-stp-fill, var(--wp-lime)) 18%, transparent);
}
.wp-stepper-dot { flex: none; }
.wp-stepper-text { display: flex; flex-direction: column; line-height: 1.15; min-width: 0; }
.wp-stepper-num {
  font-size: 11px;
  font-weight: 600;
  letter-spacing: 0.1em;
  text-transform: uppercase;
  color: var(--wp-muted);
}
.wp-stepper-label {
  font-size: 15px;
  font-weight: 600;
  color: var(--wp-text);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}
.wp-stepper-step.is-active .wp-stepper-num,
.wp-stepper-step.is-active .wp-stepper-label { color: var(--wp-stp-line, var(--wp-accent-text)); }
.wp-stepper-bar {
  flex: 0 0 18px;
  height: 4px;
  border-radius: 4px;
  background: var(--wp-line-strong);
}
.wp-stepper-bar.is-done { background: var(--wp-stp-fill, var(--wp-fill)); }

.wp-stepper-hint {
  display: flex; align-items: center; gap: 3px;
  font-size: 12px; font-weight: 500; color: var(--wp-muted);
  max-width: 100%; margin-top: 2px;
}
.wp-stepper-step.is-attention .wp-stepper-hint { color: var(--wp-warn-strong); }
.wp-stepper-step.is-attention:not(.is-active) .wp-stepper-dot { border-color: var(--wp-warn); color: var(--wp-warn-strong); background: var(--wp-warn-bg); }
.wp-stepper-step.is-busy:not(.is-active) .wp-stepper-dot { border-color: var(--wp-stp-line, var(--q-primary)); color: var(--wp-stp-line, var(--q-primary)); }

/* Small laptops and tablets: the names in full, without the notes and the lines between steps (the note is in the tooltip, and
   the number's colour still says what needs doing). */
@media (max-width: 1200px) {
  .wp-stepper { gap: 4px; padding: 14px 16px; }
  .wp-stepper-step { gap: 7px; padding-right: 4px; }
  .wp-stepper-dot { width: 34px; height: 34px; }
  .wp-stepper-label { font-size: 13px; }
  .wp-stepper-bar, .wp-stepper-hint { display: none; }
}
/* Narrow screens: numbers only, with the active step's label kept. */
@media (max-width: 900px) {
  .wp-stepper { padding: 14px 16px; }
  .wp-stepper-step:not(.is-active) .wp-stepper-text { display: none; }
  .wp-stepper-step { padding-right: 6px; flex: 0 0 auto; }
  .wp-stepper-step.is-active { flex: 1 0 auto; }
  .wp-stepper-hint { white-space: nowrap; }
  .wp-stepper-bar { flex: 1 1 12px; }
}
</style>
