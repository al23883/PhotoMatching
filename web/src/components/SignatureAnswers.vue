<template>
  <!--
    The signature add-on (grading spec section 1): its own result, decided by a named signature authenticator. It is
    shown next to the grade and never changes it.
  -->
  <div>
    <div class="text-overline text-grey-6">Signature (its own result; never changes the grade)</div>
    <q-toggle :model-value="modelValue.signed" label="The shirt is signed" @update:model-value="set({ signed: $event })" />
    <template v-if="modelValue.signed">
      <q-toggle :model-value="modelValue.signatureAddOn" label="The customer bought signature authentication"
                @update:model-value="set({ signatureAddOn: $event })" />
      <template v-if="modelValue.signatureAddOn">
        <q-select dense outlined class="q-mt-sm" :model-value="modelValue.signatureResult" :options="RESULTS" emit-value map-options
                  label="Signature authenticator's result" @update:model-value="set({ signatureResult: $event })">
          <template #option="s">
            <q-item v-bind="s.itemProps"><q-item-section>
              <q-item-label>{{ s.opt.label }}</q-item-label><q-item-label caption>{{ s.opt.rule }}</q-item-label>
            </q-item-section></q-item>
          </template>
        </q-select>
        <q-input dense outlined class="q-mt-sm" :model-value="modelValue.signatureAuthenticator" maxlength="200"
                 label="Signature authenticator (full name and role)" hint="The named person who made the final decision. The AI can help compare, but never decides."
                 @update:model-value="set({ signatureAuthenticator: $event })" />
        <div v-if="modelValue.signatureResult === 'NotAuthentic'" class="text-caption text-negative q-mt-xs">
          <q-icon name="block" /> A shirt with a Not authentic signature can never be listed or described as signed.
        </div>
      </template>
      <div v-else class="text-caption text-grey-6">The report will say: “This shirt carries a signature, which was not authenticated.”</div>
    </template>
  </div>
</template>

<script>
export const SIGNATURE_RESULTS = [
  { value: 'AuthenticPhotoMatched', label: 'Authentic – photo-matched', rule: 'A photo or video of the player signing this shirt, with the signature lining up' },
  { value: 'Authentic', label: 'Authentic', rule: 'Checked against verified examples from the same period, with no concerns' },
  { value: 'Inconclusive', label: 'Inconclusive', rule: 'Not enough evidence either way' },
  { value: 'NotAuthentic', label: 'Not authentic', rule: 'Doesn’t match verified examples' },
]

/** The signature result as the report will show it, or '' for an unsigned shirt. */
export function signatureLabelOf(a) {
  if (!a?.signed) return ''
  if (!a.signatureAddOn) return 'Not checked'
  return SIGNATURE_RESULTS.find((r) => r.value === a.signatureResult)?.label || 'result to record'
}
</script>

<script setup>
const props = defineProps({ modelValue: { type: Object, required: true } })
const emit = defineEmits(['update:modelValue'])
const RESULTS = SIGNATURE_RESULTS
const set = (patch) => emit('update:modelValue', { ...props.modelValue, ...patch })
</script>
