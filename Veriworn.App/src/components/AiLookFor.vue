<template>
  <!-- What the AI should look for on this shirt: the one thing that steers every check, so it stands out from the other
       details and has to be filled in. Used by the setup step and the shirt page. -->
  <div class="wp-lf" :class="{ 'wp-lf--error': error, 'wp-lf--compact': compact }">
    <div class="wp-lf-head">
      <span class="wp-lf-icon"><q-icon name="travel_explore" /></span>
      <div class="wp-lf-heading">
        <div class="wp-lf-title wp-required-label">What Should The AI Look For?</div>
        <span class="wp-lf-tag">Most Important Field</span>
      </div>
    </div>
    <p class="wp-lf-text">
      The AI checks these first, in every photo. Describe what makes this shirt different from every other copy, and
      <b>say exactly where it is</b>. A vague answer means weaker matches.
    </p>
    <q-input class="wp-field" outlined :dense="compact" hide-bottom-space :model-value="modelValue" type="textarea" autogrow
      aria-label="What should the AI look for?" :placeholder="EXAMPLE" :input-style="{ minHeight: compact ? '170px' : '112px' }" bg-color="white"
      :error="error" :error-message="errorMessage" @update:model-value="$emit('update:modelValue', $event)" @blur="$emit('blur')" />
    <div class="wp-lf-tips">
      <div><q-icon name="check_circle" class="wp-lf-good" /><span><b>Best:</b> mud and stains, rips and pulls, peeling or cracked print, where a random pattern crosses a letter or badge.</span></div>
      <div><q-icon name="remove_circle_outline" class="wp-lf-weak" /><span><b>Counts for little:</b> how the badge lines up with the sponsor. It’s nearly the same on every shirt.</span></div>
    </div>
    <div v-if="analysed" class="wp-lf-note"><q-icon name="info" /> This shirt has already been analysed. After you change this, it needs analysing again before the AI can use it. You’ll be asked when you next find matches, or use Re-Analyse on the shirt’s page (this uses AI and costs money).</div>
  </div>
</template>

<script setup>
// analysed: the AI has already read the shirt's photos, so a change here needs a new analysis to reach them.
defineProps({ modelValue: { type: String, default: '' }, error: Boolean, errorMessage: { type: String, default: '' }, compact: Boolean, analysed: Boolean })
defineEmits(['update:modelValue', 'blur'])

const EXAMPLE = 'For example: brown mud stain the size of a coin under the last letter of the sponsor. Small pull in the fabric on the left shoulder. The top of the number 7 is peeling. Zig-zag line runs through the middle of the badge.'
</script>

<style scoped>
.wp-lf { border: 2px solid var(--q-primary); border-radius: 14px; padding: 18px; background: color-mix(in srgb, var(--q-primary) 6%, var(--wp-surface)); }
.wp-lf--compact { padding: 14px; }
.wp-lf--error { border-color: var(--wp-error); }
.wp-lf-head { display: flex; align-items: center; gap: 12px; }
.wp-lf-icon { flex: none; display: grid; place-items: center; width: 40px; height: 40px; border-radius: 10px; background: var(--q-primary); color: #fff; font-size: 22px; }
.wp-lf-heading { display: flex; align-items: center; flex-wrap: wrap; gap: 4px 12px; }
.wp-lf-title { font-size: 17px; font-weight: 700; line-height: 1.25; }
.wp-lf-tag { font-size: 11px; font-weight: 700; padding: 3px 10px; border-radius: 999px; background: var(--q-primary); color: #fff; white-space: nowrap; }
.wp-lf-text { margin: 12px 0; line-height: 1.5; }
.wp-lf-tips { display: grid; gap: 6px; margin-top: 12px; font-size: 13px; line-height: 1.45; }
.wp-lf-tips > div { display: flex; gap: 8px; }
.wp-lf-tips .q-icon { flex: none; font-size: 17px; margin-top: 1px; }
.wp-lf-good { color: var(--q-positive); }
.wp-lf-weak { color: var(--wp-muted); }
.wp-lf-note { margin-top: 12px; font-size: 13px; line-height: 1.45; color: var(--wp-warn-text); }
</style>
