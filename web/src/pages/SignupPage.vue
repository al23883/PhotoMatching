<template>
  <div class="wp-auth">
    <AuthShowcase />
    <div class="wp-auth-side">
    <q-card class="wp-auth-card">
      <div class="wp-auth-brand">
        <WornprintMark :size="42" tone="onLight" />
        <div class="wp-auth-word">{{ PRODUCT_WORD }}</div>
      </div>
      <div class="wp-auth-title"><q-icon name="person_add" class="wp-title-icon" />Create Your Account</div>
      <div class="wp-auth-sub">It takes a minute. Your shirts and reports are private to your company.</div>

      <q-form ref="formRef" class="wp-auth-form" greedy no-error-focus @submit.prevent="submit">
        <q-input class="wp-field" outlined v-model="displayName" label="Your Name" autocomplete="name" autofocus
          hint="Shown on reports you sign" lazy-rules="ondemand" :rules="[(v) => !!String(v).trim() || 'Tell us your name, it goes on the reports you sign']">
          <template #prepend><q-icon name="person" /></template>
        </q-input>

        <q-input class="wp-field" outlined v-model="companyName" label="Company Name (Optional)" autocomplete="organization"
          hint="Your business. You can join other companies later, or invite people to this one">
          <template #prepend><q-icon name="business" /></template>
        </q-input>

        <q-input ref="emailRef" class="wp-field" outlined v-model="email" type="email" label="Email" autocomplete="email"
          lazy-rules :rules="[(v) => !!String(v).trim() || 'Enter your email, you’ll use it to sign in', (v) => isEmail(v) || 'That doesn’t look like an email address. Check for typos']"
          :error="emailError !== ''" :error-message="emailError" @update:model-value="emailError = ''; error = ''">
          <template #prepend><q-icon name="mail" /></template>
        </q-input>

        <q-input ref="passwordRef" class="wp-field" outlined v-model="password" :type="showPassword ? 'text' : 'password'" label="Password"
          autocomplete="new-password" lazy-rules :rules="[(v) => passwordRules.every((r) => r.test(v)) || 'Your password needs everything ticked below']"
          @update:model-value="error = ''" @keydown="checkCaps" @keyup="checkCaps">
          <template #prepend><q-icon name="lock" /></template>
          <template #append>
            <q-btn flat round dense :icon="showPassword ? 'visibility_off' : 'visibility'" tabindex="-1" @click="showPassword = !showPassword">
              <q-tooltip>{{ showPassword ? 'Hide password' : 'Show password' }}</q-tooltip>
            </q-btn>
          </template>
        </q-input>
        <!-- What the password needs, ticked off as you type -->
        <div class="wp-pw-rules" aria-live="polite">
          <span v-for="r in passwordRules" :key="r.key" :class="{ ok: r.test(password) }">
            <q-icon :name="r.test(password) ? 'check_circle' : 'radio_button_unchecked'" size="15px" />{{ r.label }}
          </span>
        </div>
        <div v-if="capsLock" class="wp-auth-hint"><q-icon name="keyboard_capslock" />Caps Lock is on</div>

        <div v-if="error" class="wp-auth-alert" role="alert">
          <q-icon name="error_outline" size="20px" />
          <div>{{ error }}</div>
        </div>

        <q-btn class="full-width q-mt-sm wp-auth-btn" color="primary" unelevated type="submit" :loading="busy" icon="person_add" label="Create Account">
          <template #loading><q-spinner size="18px" class="q-mr-sm" />Creating Your Account…</template>
        </q-btn>
      </q-form>
      <div class="wp-auth-foot">Already have an account? <router-link :to="{ path: '/login' }">Sign in</router-link></div>
    </q-card>
    </div>
  </div>
</template>

<script setup>
import { PRODUCT, PRODUCT_WORD } from '../product.js'
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { register, passwordRules, isEmail } from '../auth.js'
import WornprintMark from '../components/WornprintMark.vue'
import AuthShowcase from '../components/AuthShowcase.vue'

const router = useRouter()
const displayName = ref('')
const companyName = ref('')
const email = ref('')
const password = ref('')
const showPassword = ref(false)
const capsLock = ref(false)
const error = ref('')
const emailError = ref('')
const busy = ref(false)
const formRef = ref(null)
const emailRef = ref(null)
const passwordRef = ref(null)

const checkCaps = (e) => { if (e.getModifierState) capsLock.value = e.getModifierState('CapsLock') }

async function submit() {
  error.value = ''
  emailError.value = ''
  if (!(await formRef.value.validate())) return
  busy.value = true
  try {
    await register(email.value, password.value, displayName.value, companyName.value)
    router.push('/')
  } catch (e) {
    // Problems with one field are shown on that field; anything else above the button.
    if (e.field === 'email') { emailError.value = e.message; emailRef.value?.focus() }
    else if (e.field === 'password') { error.value = e.message; passwordRef.value?.focus() }
    else error.value = e.message
  } finally {
    busy.value = false
  }
}
</script>
