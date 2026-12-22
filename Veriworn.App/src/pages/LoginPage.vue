<template>
  <div class="wp-auth">
    <AuthShowcase />
    <div class="wp-auth-side">
    <q-card class="wp-auth-card">
      <div class="wp-auth-brand">
        <BrandLogo tone="onLight" :height="36" />
        <span class="wp-beta">BETA</span>
      </div>
      <div class="wp-auth-title"><q-icon name="login" class="wp-title-icon" />{{ remembered ? 'Welcome Back' : 'Sign In' }}</div>
      <div class="wp-auth-sub">{{ remembered ? 'Good to see you again. Enter your password to pick up where you left off.' : 'Sign in to see your shirts and reports.' }}</div>

      <q-form ref="formRef" class="wp-auth-form" greedy no-error-focus @submit.prevent="submit">
        <q-input ref="emailRef" class="wp-field" outlined v-model="email" type="email" label="Email" autocomplete="username"
          :autofocus="!remembered" lazy-rules :rules="[(v) => !!String(v).trim() || 'Enter your email', (v) => isEmail(v) || 'That doesn’t look like an email address. Check for typos']"
          @update:model-value="error = null">
          <template #prepend><q-icon name="mail" /></template>
        </q-input>

        <q-input ref="passwordRef" class="wp-field" outlined v-model="password" :type="showPassword ? 'text' : 'password'" label="Password"
          autocomplete="current-password" :autofocus="!!remembered" lazy-rules :rules="[(v) => !!v || 'Enter your password']"
          @update:model-value="error = null" @keydown="checkCaps" @keyup="checkCaps">
          <template #prepend><q-icon name="lock" /></template>
          <template #append>
            <q-btn flat round dense :icon="showPassword ? 'visibility_off' : 'visibility'" tabindex="-1" @click="showPassword = !showPassword">
              <q-tooltip>{{ showPassword ? 'Hide password' : 'Show password' }}</q-tooltip>
            </q-btn>
          </template>
        </q-input>
        <div v-if="capsLock" class="wp-auth-hint"><q-icon name="keyboard_capslock" />Caps Lock is on</div>

        <div class="wp-auth-row">
          <q-checkbox v-model="rememberMe" dense color="primary" label="Remember Me">
            <q-tooltip max-width="240px">Stay signed in on this computer for 14 days, and fill in your email next time. Leave it unticked on a shared computer.</q-tooltip>
          </q-checkbox>
          <span class="text-caption text-grey-6 cursor-pointer" @click="forgotOpen = !forgotOpen">Forgotten your password?</span>
        </div>
        <div v-if="forgotOpen" class="text-caption text-grey-5 q-mb-xs">
          Ask your {{ PRODUCT.name }} administrator to set a new one for you.
        </div>

        <div v-if="error" class="wp-auth-alert" role="alert">
          <q-icon name="error_outline" size="20px" />
          <div>{{ error }}</div>
        </div>

        <q-btn class="full-width q-mt-sm wp-auth-btn" color="primary" unelevated type="submit" :loading="busy" icon="login" label="Sign In">
          <template #loading><q-spinner size="18px" class="q-mr-sm" />Signing In…</template>
        </q-btn>
      </q-form>
      <!-- Open without signing in, so new people can see how it works first -->
      <div class="wp-auth-guide">
        <div><b>New here, or need a hand?</b><div>See every step, with pictures. No sign-in needed.</div></div>
        <q-btn outline no-caps color="primary" icon="menu_book" label="Help Guide" to="/help" />
      </div>
    </q-card>
    </div>
  </div>
</template>

<script setup>
import { PRODUCT } from '../constants/product.js'
import { ref } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { login, isEmail } from '../stores/auth.js'
import BrandLogo from '../components/BrandLogo.vue'
import AuthShowcase from '../components/AuthShowcase.vue'

const router = useRouter()
const route = useRoute()
// "Remember me" keeps the sign-in after the browser closes and fills in the email next time.
const REMEMBER_KEY = 'wp_remember_email'
const remembered = localStorage.getItem(REMEMBER_KEY)
const email = ref(remembered || '')
const password = ref('')
// Ticked by default; stays unticked if you unticked it last time.
const rememberMe = ref(localStorage.getItem('wp_remember_me') !== '0')
const showPassword = ref(false)
const capsLock = ref(false)
const forgotOpen = ref(false)
const error = ref(null)
const busy = ref(false)
const formRef = ref(null)
const passwordRef = ref(null)

const checkCaps = (e) => { if (e.getModifierState) capsLock.value = e.getModifierState('CapsLock') }

async function submit() {
  error.value = null
  if (!(await formRef.value.validate())) return
  busy.value = true
  try {
    await login(email.value, password.value, rememberMe.value)
    if (rememberMe.value) localStorage.setItem(REMEMBER_KEY, email.value.trim())
    else localStorage.removeItem(REMEMBER_KEY)
    localStorage.setItem('wp_remember_me', rememberMe.value ? '1' : '0')
    router.push(route.query.redirect || '/')
  } catch (e) {
    error.value = e.message
    // Wrong details: clear the password and put the cursor back there, ready for another go.
    if (e.kind === 'credentials') { password.value = ''; passwordRef.value?.resetValidation(); passwordRef.value?.focus() }
  } finally {
    busy.value = false
  }
}
</script>

<style scoped>
.wp-auth-guide { display: flex; align-items: center; justify-content: space-between; flex-wrap: wrap; gap: 12px; margin-top: 22px; padding: 14px 16px;
  border: 1px solid var(--wp-line); border-radius: 12px; background: var(--wp-tint); font-size: 14px; line-height: 1.45; }
.wp-auth-guide > div { flex: 1 1 200px; }
</style>
