<template>
  <div class="wp-auth">
    <AuthShowcase />
    <div class="wp-auth-side">
    <div class="wp-auth-card">
      <div class="wp-auth-brand">
        <BrandLogo tone="onLight" :height="36" />
      </div>
      <div class="wp-auth-head">
        <div class="wp-auth-emblem" aria-hidden="true"><BrandMark :height="32" tone="onDark" /></div>
        <div class="wp-auth-title">{{ remembered ? 'Welcome Back' : 'Sign In' }}</div>
      </div>
      <div class="wp-auth-sub">{{ remembered ? 'Enter your password to pick up where you left off.' : 'Sign in to see your shirts and reports.' }}</div>

      <q-form ref="formRef" class="wp-auth-form" greedy no-error-focus @submit.prevent="submit">
        <label for="login-email">Email</label>
        <q-input ref="emailRef" for="login-email" class="wp-field" outlined v-model="email" type="email" placeholder="you@example.com" autocomplete="username"
          :autofocus="!remembered" lazy-rules :rules="[(v) => !!String(v).trim() || 'Enter your email', (v) => isEmail(v) || 'That doesn’t look like an email address. Check for typos']"
          @update:model-value="error = null">
          <template #prepend><q-icon name="mail" /></template>
        </q-input>

        <label for="login-password">Password</label>
        <q-input ref="passwordRef" for="login-password" class="wp-field" outlined v-model="password" :type="showPassword ? 'text' : 'password'" placeholder="Your password"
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
          <button type="button" class="wp-auth-link" :aria-expanded="forgotOpen" @click="forgotOpen = !forgotOpen">Forgotten your password?</button>
        </div>
        <div v-if="forgotOpen" class="wp-auth-forgot">
          Ask your {{ PRODUCT.name }} administrator to set a new one for you.
        </div>

        <div v-if="error" class="wp-auth-alert" role="alert">
          <q-icon name="error_outline" size="20px" />
          <div>{{ error }}</div>
        </div>

        <q-btn class="full-width q-mt-sm wp-auth-btn" color="primary" unelevated type="submit" :loading="busy" label="Sign In" icon-right="arrow_forward">
          <template #loading><q-spinner size="18px" class="q-mr-sm" />Signing In…</template>
        </q-btn>
      </q-form>
      <!-- Open without signing in, so new people can see how it works first -->
      <!-- Open without signing in, so new people can see how it works first -->
      <router-link to="/help" class="wp-auth-guide">
        <q-icon name="menu_book" size="22px" />
        <span><b>New here, or need a hand?</b>See every step in the Help Guide</span>
        <q-icon name="chevron_right" size="24px" />
      </router-link>
    </div>
    <div class="wp-auth-foot"><q-icon name="lock" size="15px" />Private to your account<span class="wp-auth-dot" aria-hidden="true">·</span><CopyrightLine /></div>
    </div>
  </div>
</template>

<script setup>
import { PRODUCT } from '../constants/product.js'
import { ref } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { login, isEmail } from '../stores/auth.js'
import { safeRedirect } from '../utils/safeRedirect.js'
import BrandLogo from '../components/BrandLogo.vue'
import CopyrightLine from '../components/CopyrightLine.vue'
import BrandMark from '../components/BrandMark.vue'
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
    router.push(safeRedirect(route.query.redirect))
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
.wp-auth-link { padding: 8px 0; border: 0; background: none; font: inherit; font-size: 14px; color: var(--wp-muted); cursor: pointer; text-underline-offset: 3px; }
.wp-auth-link:hover { color: var(--wp-text); text-decoration: underline; }
.wp-auth-link:focus-visible, .wp-auth-guide:focus-visible { outline: 2px solid var(--wp-lime); outline-offset: 3px; border-radius: 4px; }
.wp-auth-forgot { margin-bottom: 8px; font-size: 14px; line-height: 1.45; color: var(--wp-muted); }
.wp-auth-head { display: flex; align-items: center; gap: 16px; margin-bottom: 14px; }
.wp-auth-emblem { flex: none; display: grid; place-items: center; width: 56px; height: 56px; border-radius: 16px;
  background: linear-gradient(160deg, #1B5A4A, var(--wp-header)); box-shadow: 0 10px 20px -8px rgba(14, 42, 36, 0.6), inset 0 1px 0 rgba(255, 255, 255, 0.18); }
.wp-auth-form label[for] { font-size: 14.5px; font-weight: 600; color: var(--wp-text); }
.wp-auth-guide { display: flex; align-items: center; gap: 14px; margin-top: 24px; padding: 16px 0; border-top: 1px solid var(--wp-line); color: var(--wp-muted);
  font-size: 14px; line-height: 1.4; text-decoration: none; }
.wp-auth-guide > .q-icon:first-child { color: var(--wp-lime); }
.wp-auth-guide > .q-icon:last-child { transition: transform 0.2s var(--wp-ease); }
.wp-auth-guide:hover > .q-icon:last-child { transform: translateX(4px); color: var(--wp-lime); }
.wp-auth-guide span { flex: 1; }
.wp-auth-guide b { display: block; font-weight: 600; color: var(--wp-text); }
/* Tablets and phones have the full logo just above. */
@media (max-width: 1023px) { .wp-auth-emblem { display: none; } }
@media (max-width: 599px) { .wp-auth-dot { display: none; } }
</style>
