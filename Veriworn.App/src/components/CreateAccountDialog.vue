<template>
  <!-- Admin > Users: creates someone's account, then shows the sign-in details to pass on to them. -->
  <q-dialog v-model="open" :persistent="!!created || saving">
    <q-card class="wp-form-card" style="width: 480px; max-width: 94vw">
      <div class="wp-form-head">
        <div>
          <div class="wp-form-title">{{ created ? 'Account Created' : 'Create Account' }}</div>
          <div class="wp-form-sub">{{ created ? 'Send them these details. The password isn’t shown again.' : `They’ll be able to sign in to ${PRODUCT.name} straight away.` }}</div>
        </div>
        <q-btn flat round dense icon="close" class="wp-form-close" :disable="saving" v-close-popup />
      </div>

      <template v-if="created">
        <q-card-section class="wp-form-body">
          <dl class="wp-account-details">
            <dt>Sign In At</dt><dd>{{ signInAddress }}</dd>
            <dt>Email</dt><dd>{{ created.email }}</dd>
            <dt>Password</dt><dd class="wp-account-password">{{ created.password }}</dd>
          </dl>
          <div class="text-caption text-grey-7 q-mt-md">Ask them to change it in My Profile. If they lose it, you can set a new one from Users.</div>
        </q-card-section>
        <div class="wp-form-actions">
          <q-btn flat icon="close" label="Close" v-close-popup />
          <q-btn color="primary" unelevated icon="content_copy" label="Copy Details" @click="copyDetails" />
        </div>
      </template>

      <q-form v-else greedy @submit.prevent="save">
        <q-card-section class="wp-form-body column" style="gap: 12px">
          <q-input v-model="form.displayName" class="wp-field" outlined label="Name" autofocus hint="Shown on reports they sign"
            :rules="[(v) => !!v.trim() || 'Enter their name']" />
          <q-input v-model="form.email" class="wp-field" outlined type="email" label="Email" autocomplete="off" hide-bottom-space
            :rules="[(v) => isEmail(v) || 'Enter a valid email']" />
          <div>
            <q-input v-model="form.password" class="wp-field" outlined label="Password" autocomplete="off" hide-bottom-space
              :rules="[(v) => passwordRules.every((r) => r.test(v)) || 'The password needs everything ticked below']">
              <template #append>
                <q-btn flat round dense icon="autorenew" @click="form.password = newPassword()"><q-tooltip>Make another password</q-tooltip></q-btn>
              </template>
            </q-input>
            <div class="wp-pw-rules q-mt-sm">
              <span v-for="r in passwordRules" :key="r.key" :class="{ ok: r.test(form.password) }">
                <q-icon :name="r.test(form.password) ? 'check_circle' : 'radio_button_unchecked'" size="15px" />{{ r.label }}
              </span>
            </div>
          </div>
          <q-btn-toggle v-model="form.joining" spread unelevated no-caps toggle-color="primary" color="grey-3" text-color="grey-7"
            :options="[{ label: 'Join A Company', value: true }, { label: 'Start A New Company', value: false }]" />
          <template v-if="form.joining">
            <q-select v-model="form.companyId" class="wp-field" outlined emit-value map-options label="Company" hide-bottom-space
              :options="alphabetical(companies.map((c) => ({ label: c.name, value: c.id })))" :rules="[(v) => !!v || 'Choose their company']" />
            <q-select v-model="form.companyRole" class="wp-field" outlined emit-value map-options label="Role In The Company" :options="roles" />
          </template>
          <q-input v-else v-model="form.newCompanyName" class="wp-field" outlined label="New Company Name" hint="They’ll be its Company Admin"
            :rules="[(v) => !!v.trim() || 'Name the company']" />
          <q-toggle v-model="form.isAdmin" color="primary" :label="`${PRODUCT.name} Administrator`" />
          <div v-if="form.isAdmin" class="text-caption text-negative">Administrators have full access to every company and manage every account.</div>
        </q-card-section>
        <div class="wp-form-actions">
          <q-btn flat icon="close" label="Cancel" :disable="saving" v-close-popup />
          <q-btn type="submit" color="primary" unelevated icon="person_add" label="Create Account" :loading="saving" />
        </div>
      </q-form>
    </q-card>
  </q-dialog>
</template>

<script setup>
import { ref, watch } from 'vue'
import { copyToClipboard, useQuasar } from 'quasar'
import { PRODUCT } from '../constants/product.js'
import { companyRoles } from '../constants/companyRoles.js'
import { alphabetical } from '../utils/lib.js'
import { api } from '../services/api.js'
import { isEmail, passwordRules } from '../stores/auth.js'

const open = defineModel({ type: Boolean, default: false })
const props = defineProps({ companies: { type: Array, default: () => [] } })
const emit = defineEmits(['created'])

const $q = useQuasar()
const roles = companyRoles.map((r) => ({ label: `${r.label}: ${r.can}`, value: r.value }))
const signInAddress = `${window.location.origin}/login`
const form = ref({})
const created = ref(null)
const saving = ref(false)

// A random password with no characters that are easily mixed up (0/o, 1/l), in groups so it can be read out.
function newPassword() {
  const letters = 'abcdefghijkmnpqrstuvwxyz'
  const digits = '23456789'
  // Values past the last whole multiple are skipped, so every character is equally likely.
  const pick = (from) => {
    const limit = 256 - (256 % from.length)
    for (;;) {
      const [n] = crypto.getRandomValues(new Uint8Array(1))
      if (n < limit) return from[n % from.length]
    }
  }
  const group = () => Array.from({ length: 4 }, () => pick(letters)).join('') + pick(digits)
  return [group(), group(), group()].join('-')
}

watch(open, (isOpen) => {
  if (!isOpen) { created.value = null; form.value.password = ''; return }
  form.value = { displayName: '', email: '', password: newPassword(), joining: props.companies.length > 0, companyId: null,
    companyRole: 'User', newCompanyName: '', isAdmin: false }
})

async function save() {
  saving.value = true
  try {
    const f = form.value
    const email = f.email.trim()
    await api.post('/api/admin/users', { email, password: f.password, displayName: f.displayName.trim(), isAdmin: f.isAdmin,
      companyId: f.joining ? f.companyId : null, companyRole: f.companyRole, newCompanyName: f.joining ? '' : f.newCompanyName.trim() })
    created.value = { email, password: f.password }
    emit('created')
  } catch { /* api() already shows the error */ } finally { saving.value = false }
}

async function copyDetails() {
  const text = `Your ${PRODUCT.name} account\nSign in at: ${signInAddress}\nEmail: ${created.value.email}\nPassword: ${created.value.password}`
  try {
    await copyToClipboard(text)
    $q.notify({ type: 'positive', message: 'Sign-in details copied' })
  } catch {
    $q.notify({ type: 'negative', message: 'Couldn’t copy. Select the details and copy them yourself.' })
  }
}
</script>

<style scoped>
.wp-account-details { display: grid; grid-template-columns: auto 1fr; gap: 10px 18px; margin: 0; padding: 16px; border: 1px solid var(--wp-line); border-radius: 10px; }
.wp-account-details dt { color: var(--wp-muted, #6b7280); }
.wp-account-details dd { margin: 0; font-weight: 600; overflow-wrap: anywhere; user-select: all; }
.wp-account-password { font-family: 'JetBrains Mono', ui-monospace, monospace; }
</style>
