<template>
  <!--
    The signature add-on (grading spec section 1): its own result, decided by a named signature authenticator. It is
    shown next to the grade and never changes it.
  -->
  <div class="wp-sig">
    <div class="wp-sig-grid">
      <div>
        <div class="wp-sig-q wp-required-label">Is the shirt signed?</div>
        <ChoiceTiles :model-value="modelValue.signed" compact :cols="2" :options="SIGNED" @update:model-value="set({ signed: $event })" />
      </div>
      <div v-if="modelValue.signed && !only">
        <div class="wp-sig-q">Signature authentication</div>
        <ChoiceTiles :model-value="modelValue.signatureAddOn" compact :cols="2" :options="ADDON" @update:model-value="set({ signatureAddOn: $event })" />
      </div>
    </div>
    <template v-if="modelValue.signed && (modelValue.signatureAddOn || only)">
      <div class="wp-sig-q">The signature authenticator's result</div>
      <ChoiceTiles :model-value="modelValue.signatureResult" clearable :options="RESULT_TILES" @update:model-value="set({ signatureResult: $event })" />
      <q-input dense outlined class="q-mt-sm" :model-value="modelValue.signatureAuthenticator" maxlength="200"
               label="Signature authenticator (full name and role)" hint="The named person who made the final decision. The AI can help compare, but never decides."
               @update:model-value="set({ signatureAuthenticator: $event })" />
      <div v-if="modelValue.signatureResult === 'NotAuthentic'" class="wp-sig-warn">
        <q-icon name="block" /> A shirt with a Not authentic signature can never be listed or described as signed.
      </div>
    </template>
    <div v-else-if="modelValue.signed === false && only" class="wp-sig-warn">
      <q-icon name="block" /> Signature only needs a signed shirt.
    </div>
    <div v-else-if="modelValue.signed" class="wp-sig-note">The report will say: “This shirt carries a signature, which was not authenticated.”</div>
  </div>
</template>

<script>
export const SIGNATURE_RESULTS = [
  { value: 'AuthenticPhotoMatched', label: 'Authentic (photo-matched)', rule: 'A photo or video of the player signing this shirt, with the signature lining up' },
  { value: 'Authentic', label: 'Authentic', rule: 'Checked against verified examples from the same period, with no concerns' },
  { value: 'Inconclusive', label: 'Inconclusive', rule: 'Not enough evidence either way' },
  { value: 'NotAuthentic', label: 'Not authentic', rule: 'Doesn’t match verified examples' },
]

/** The signature result as the report will show it, or '' for an unsigned shirt. */
export function signatureLabelOf(a) {
  if (!a?.signed) return ''
  if (!a.signatureAddOn && a.service !== 'SignatureOnly') return 'Not checked'
  return SIGNATURE_RESULTS.find((r) => r.value === a.signatureResult)?.label || 'result to record'
}
</script>

<script setup>
import ChoiceTiles from './ChoiceTiles.vue'

// only: the signature-only service, where the signature is the thing checked (no add-on question).
const props = defineProps({ modelValue: { type: Object, required: true }, only: { type: Boolean, default: false } })
const emit = defineEmits(['update:modelValue'])
const SIGNED = [
  { value: false, label: 'Not signed', icon: 'do_not_disturb_on', tone: 'gold' },
  { value: true, label: 'Signed', icon: 'draw', tone: 'gold' },
]
const ADDON = [
  { value: false, label: 'Not bought', icon: 'remove_circle_outline', tone: 'neutral' },
  { value: true, label: 'Bought', icon: 'shopping_bag', tone: 'gold' },
]
const ICONS = { AuthenticPhotoMatched: ['photo_camera', 'pass'], Authentic: ['verified', 'pass'], Inconclusive: ['help', 'neutral'], NotAuthentic: ['block', 'fail'] }
const RESULT_TILES = SIGNATURE_RESULTS.map((r) => ({ value: r.value, label: r.label, hint: r.rule, icon: ICONS[r.value][0], tone: ICONS[r.value][1] }))
const set = (patch) => emit('update:modelValue', { ...props.modelValue, ...patch })
</script>

<style scoped>
/* One question per line: Is the shirt signed? above Signature authentication. */
.wp-sig-grid { display: grid; grid-template-columns: minmax(0, 1fr); gap: 14px; }
.wp-sig-q { font-size: 13px; font-weight: 600; margin: 12px 0 6px; }
.wp-sig-grid .wp-sig-q { margin-top: 0; }
.wp-sig-warn { margin-top: 10px; padding: 8px 12px; border-radius: 10px; font-size: 13px; background: rgba(179,38,30,.07); color: #9A2A22; }
.wp-sig-note { margin-top: 10px; font-size: 12px; color: var(--wp-muted, #5E6B64); font-style: italic; }
</style>
