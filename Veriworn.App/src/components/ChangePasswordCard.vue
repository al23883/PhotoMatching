<template>
  <!-- My Profile: changes the signed-in person's own password. -->
  <q-card>
    <q-card-section>
      <div class="wp-psec-title"><q-icon name="password" />Change Password</div>
      <q-form ref="formRef" class="column" style="gap: 10px" greedy @submit.prevent="save">
        <input type="text" autocomplete="username" :value="auth.user?.email" hidden readonly />
        <q-input ref="currentRef" v-model="current" class="wp-field" outlined :type="inputType" label="Current Password" autocomplete="current-password"
          lazy-rules="ondemand" hide-bottom-space :rules="[(v) => !!v || 'Enter your current password']" />
        <q-input v-model="next" class="wp-field" outlined :type="inputType" label="New Password" autocomplete="new-password" lazy-rules="ondemand" hide-bottom-space
          :rules="[(v) => passwordRules.every((r) => r.test(v)) || 'Your password needs everything ticked below', (v) => v !== current || 'Choose a password you’re not already using']" />
        <div class="wp-pw-rules" aria-live="polite">
          <span v-for="r in passwordRules" :key="r.key" :class="{ ok: r.test(next) }">
            <q-icon :name="r.test(next) ? 'check_circle' : 'radio_button_unchecked'" size="15px" />{{ r.label }}
          </span>
        </div>
        <q-input v-model="again" class="wp-field" outlined :type="inputType" label="New Password Again" autocomplete="new-password" lazy-rules="ondemand" hide-bottom-space
          :rules="[(v) => v === next || 'The new passwords don’t match']" />
        <q-checkbox v-model="show" dense color="primary" label="Show Passwords" />
        <div class="text-caption text-grey-6">You’ll stay signed in here. Other devices are signed out within half an hour.</div>
        <div class="row justify-end q-mt-sm">
          <q-btn color="primary" unelevated icon="password" label="Change Password" type="submit" :loading="saving" :disable="!current || !next || !again" />
        </div>
      </q-form>
    </q-card-section>
  </q-card>
</template>

<script setup>
import { computed, nextTick, ref } from 'vue'
import { useQuasar } from 'quasar'
import { api } from '../services/api.js'
import { auth, passwordRules } from '../stores/auth.js'

const $q = useQuasar()
const current = ref('')
const next = ref('')
const again = ref('')
const show = ref(false)
const saving = ref(false)
const formRef = ref(null)
const currentRef = ref(null)
const inputType = computed(() => (show.value ? 'text' : 'password'))

async function save() {
  saving.value = true
  try {
    await api.post('/api/auth/password', { currentPassword: current.value, newPassword: next.value })
    current.value = next.value = again.value = ''
    show.value = false
    await nextTick()
    formRef.value?.resetValidation()
    $q.notify({ type: 'positive', icon: 'check', message: 'Your password is changed' })
  } catch { currentRef.value?.focus() /* api() already shows the error */ } finally { saving.value = false }
}
</script>

<style scoped>
.wp-psec-title { display: flex; align-items: center; gap: 8px; font-family: var(--wp-display); font-weight: 700; font-size: 22px; margin-bottom: 12px; }
.wp-psec-title .q-icon { color: var(--q-primary); font-size: 22px; }
</style>
