import { reactive, ref, computed, nextTick } from 'vue'

// Form validation for the shirt set-up steps.
//
// A field shows its error (dark red border and message) once it has been touched (changed or left) or once the whole
// form has been checked with validate(), e.g. when Next is pressed. Required fields carry the wp-required class, which
// puts an asterisk after their label (see app.sass).
//
//   const v = useValidation(() => form.value, { club: [required('Club')], squadNumber: [maxLength(10, 'No.')] })
//   <q-input :error="v.error('club')" :error-message="v.message('club')" @blur="v.touch('club')" ... />
//   if (!v.validate()) return
export function useValidation(values, rules) {
  const touched = reactive({})
  const checked = ref(false)

  // The first failing rule's message for every field that fails, whether shown yet or not.
  const failures = computed(() => {
    const vals = values()
    const out = {}
    for (const [field, fieldRules] of Object.entries(typeof rules === 'function' ? rules() : rules)) {
      for (const rule of fieldRules) {
        const result = rule(vals[field], vals)
        if (result !== true) { out[field] = result; break }
      }
    }
    return out
  })
  const shown = (field) => (checked.value || touched[field] ? failures.value[field] : undefined)

  return {
    error: (field) => !!shown(field),
    message: (field) => shown(field) || '',
    touch: (field) => { touched[field] = true },
    /** Shows every field's error and returns whether the form is valid. */
    validate: () => { checked.value = true; return Object.keys(failures.value).length === 0 },
    valid: computed(() => Object.keys(failures.value).length === 0),
    /** Hides the errors again, e.g. after the form is loaded with saved values. */
    reset: () => { checked.value = false; for (const k of Object.keys(touched)) delete touched[k] },
  }
}

const isBlank = (v) => (Array.isArray(v) ? v.length === 0 : String(v ?? '').trim() === '')

export const required = (label, message) => (v) => !isBlank(v) || message || `${label} is required`
export const maxLength = (n, label) => (v) => isBlank(v) || String(v).trim().length <= n || `${label} can be at most ${n} characters`
export const pattern = (re, message) => (v) => isBlank(v) || re.test(String(v).trim()) || message
export const minNumber = (min, message) => (v) => isBlank(v) || (Number.isFinite(Number(v)) && Number(v) >= min) || message

// Scrolls the first highlighted field (or photo area) into view, once the errors have been drawn.
export async function scrollToFirstError() {
  await nextTick()
  document.querySelector('.q-field--error, .wp-invalid, .wp-qn-q.is-error')?.scrollIntoView({ behavior: 'smooth', block: 'center' })
}
