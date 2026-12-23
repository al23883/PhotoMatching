<template>
  <!-- bare: inside the questionnaire's Customer Details section, which gives it its heading and frame -->
  <q-card :flat="bare" :class="bare ? 'wp-cd-bare' : 'wp-ob-card wp-ob-card--framed'">
    <q-card-section v-if="!bare" class="wp-ob-head">
      <span class="wp-sec-icon q-mr-md"><q-icon name="contact_mail" /></span>
      <div>
        <div class="wp-ob-title">Customer Details</div>
        <div class="wp-ob-sub">Who the shirt is being checked for, and how to reach them.</div>
      </div>
    </q-card-section>
    <q-card-section :class="{ 'wp-cd-body': bare }">
      <div class="row q-col-gutter-md">
        <q-input v-for="f in CUSTOMER_FIELDS" :key="f.key" class="col-12 wp-field wp-required" :class="{ 'col-sm-6': !f.area }" outlined hide-bottom-space
          v-model="form[f.key]" :label="f.label" :maxlength="f.max" :type="f.type" :autogrow="f.area" autocomplete="off"
          :error="v.error(f.key)" :error-message="v.message(f.key)" @blur="v.touch(f.key)">
          <template #prepend><q-icon :name="f.icon" size="20px" /></template>
        </q-input>
      </div>
    </q-card-section>
  </q-card>
</template>

<script setup>
import { ref, watch, onBeforeUnmount } from 'vue'
import { useQuasar } from 'quasar'
import { api } from '../../services/api.js'
import { useValidation, required, pattern } from '../../composables/validation.js'
import { CUSTOMER_FIELDS, missingCustomer } from '../../constants/customerDetails.js'

// shirt: null while a new shirt is being filled in: nothing is saved until it's created (see submit).
const props = defineProps({ shirt: { type: Object, default: null }, bare: Boolean })
const emit = defineEmits(['status'])
const $q = useQuasar()

const fromShirt = (s) => Object.fromEntries(CUSTOMER_FIELDS.map((f) => [f.key, s?.customer?.[f.key] ?? '']))
const form = ref(fromShirt(props.shirt))
const savedJson = ref(JSON.stringify(form.value))
const isDirty = () => JSON.stringify(form.value) !== savedJson.value

const v = useValidation(() => form.value, {
  firstName: [required('First name')],
  surname: [required('Surname')],
  address: [required('Address')],
  email: [required('Email address'), pattern(/^[^\s@]+@[^\s@]+\.[^\s@]+$/, 'Enter a valid email address')],
  phone: [required('Phone number'), pattern(/^\+?[\d\s().-]{6,}$/, 'Enter a valid phone number')],
})

// The shirt was loaded again: take what's saved, but never over something being typed.
watch(() => props.shirt, (s) => {
  if (isDirty()) return
  form.value = fromShirt(s)
  savedJson.value = JSON.stringify(form.value)
})

// Saves itself a moment after each change, one save at a time.
let timer = null
let inFlight = null
// id: the shirt to save to, for one that has just been created.
async function submit(id = props.shirt?.id) {
  clearTimeout(timer)
  if (inFlight) await inFlight.catch(() => {})
  if (!id || !isDirty() || !v.valid.value) return
  const sent = JSON.stringify(form.value)
  inFlight = api.put(`/api/shirts/${id}/customer`, JSON.parse(sent))
  try { await inFlight; savedJson.value = sent } finally { inFlight = null }
}
async function autosave() {
  try { await submit() } catch (e) { $q.notify({ type: 'negative', message: `Couldn't save the customer details: ${e.message}` }) }
}
watch(form, () => { clearTimeout(timer); if (props.shirt && isDirty() && v.valid.value) timer = setTimeout(autosave, 1000) }, { deep: true })
onBeforeUnmount(() => { clearTimeout(timer); if (isDirty()) autosave() })

watch([form, savedJson], () => emit('status', {
  missing: missingCustomer(form.value), invalid: !v.valid.value, dirty: isDirty(),
}), { deep: true, immediate: true })
// validate: shows every field's error (Next calls it) and returns whether the details can be saved.
defineExpose({ submit, validate: v.validate })
</script>

<style scoped>
.wp-cd-bare { background: transparent; border: 0; border-radius: 0; box-shadow: none; }
.wp-cd-body { padding: 20px; }
</style>
