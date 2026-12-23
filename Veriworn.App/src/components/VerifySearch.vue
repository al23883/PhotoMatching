<template>
  <!-- Looking up a report by its reference. On its own page (full): what it's for and where the reference is printed.
       Under a report that was found: just the box, to check another. -->
  <section v-if="full" class="wp-vs">
    <div class="wp-vs-panel">
      <div class="wp-vs-left">
        <BrandLogo v-if="!auth.user" :height="34" tone="onDark" class="wp-vs-logo" />
        <h1>Is it genuine?</h1>
        <p>Enter the reference on a report, certificate or hologram label to see the shirt, its grade and the evidence behind it.</p>
        <form class="wp-vs-form" @submit.prevent="go">
          <input v-model="entered" type="text" maxlength="40" placeholder="Such as TM-000123" aria-label="Report reference" autocomplete="off" autocapitalize="characters" spellcheck="false" autofocus />
          <q-btn type="submit" color="primary" unelevated no-caps icon="search" label="Verify" :disable="!entered.trim()" />
        </form>
        <div v-if="problem" class="wp-vs-problem" role="alert"><q-icon :name="problem.icon" size="22px" /><span>{{ problem.text }}</span></div>
      </div>
      <!-- A made-up certificate, with its reference ringed -->
      <div class="wp-vs-art" aria-hidden="true">
        <div class="wp-vs-cert">
          <span class="wp-vs-kicker">Certificate of authenticity</span>
          <b>10★</b>
          <i /><i class="is-short" />
          <span class="wp-vs-ref">TM-000123</span>
        </div>
      </div>
    </div>
    <h2>Where to find the reference</h2>
    <div class="wp-vs-places">
      <div v-for="p in PLACES" :key="p.name" class="wp-vs-place">
        <span class="wp-vs-icon"><q-icon :name="p.icon" size="24px" /></span>
        <div><b>{{ p.name }}</b><p>{{ p.text }}</p></div>
      </div>
    </div>
    <router-link to="/grading-guide" class="wp-vs-guide"><q-icon name="workspace_premium" size="26px" /><span><b>How grading works</b>What each grade means, from Authentic up to 10★</span><q-icon name="arrow_forward" size="22px" /></router-link>
  </section>

  <section v-else class="wp-vs-again">
    <div><h2>Check another report</h2><p>Enter the reference on the report, certificate or hologram label.</p></div>
    <form class="wp-vs-form" @submit.prevent="go">
      <input v-model="entered" type="text" maxlength="40" placeholder="Such as TM-000123" aria-label="Report reference" autocomplete="off" autocapitalize="characters" spellcheck="false" />
      <q-btn type="submit" color="primary" unelevated no-caps icon="search" label="Verify" :disable="!entered.trim()" />
    </form>
  </section>
</template>

<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import BrandLogo from './BrandLogo.vue'
import { auth } from '../stores/auth.js'

// reference: the one already typed. problem: why nothing is shown for it ({ icon, text }).
const props = defineProps({ full: Boolean, reference: { type: String, default: '' }, problem: { type: Object, default: null } })
const emit = defineEmits(['again'])
const router = useRouter()
const entered = ref(props.reference)

const PLACES = [
  { icon: 'workspace_premium', name: 'Certificate', text: 'At the bottom right of the front, beside the QR code.' },
  { icon: 'description', name: 'Report', text: 'At the top right of every page.' },
  { icon: 'sell', name: 'Hologram label', text: 'On the label fixed to the shirt.' },
]

function go() {
  const r = entered.value.trim().toUpperCase()
  if (!r) return
  if (r === props.reference.toUpperCase()) emit('again')
  else router.push(`/verify/${encodeURIComponent(r)}`)
}
</script>

<style scoped>
.wp-vs h1, .wp-vs h2, .wp-vs-again h2 { margin: 0; font-family: var(--wp-display); line-height: 1.2; }
.wp-vs-panel { display: grid; grid-template-columns: 1fr 300px; overflow: hidden; border-radius: 20px; color: #fff;
  background: radial-gradient(110% 130% at 90% 0%, rgba(46, 160, 95, .38), transparent 60%), repeating-linear-gradient(90deg, rgba(255, 255, 255, .025) 0 80px, transparent 80px 160px), #0E2A24;
  box-shadow: 0 2px 4px rgba(0, 0, 0, .1), 0 20px 48px rgba(14, 42, 36, .25); }
.wp-vs-left { padding: 40px 0 40px 40px; min-width: 0; }
.wp-vs-logo { margin-bottom: 28px; }
.wp-vs h1 { font-size: clamp(32px, 6vw, 46px); font-weight: 800; letter-spacing: -.02em; }
.wp-vs-left p { margin: 10px 0 22px; max-width: 440px; font-size: 16px; line-height: 1.5; color: rgba(255, 255, 255, .82); }
.wp-vs-form { display: flex; gap: 8px; }
.wp-vs-form input { flex: 1; min-width: 0; height: 50px; padding: 0 16px; border: 1px solid var(--wp-line-strong); border-radius: 12px; background: #fff; color: #0F1C16; font: 600 16px/1 inherit; font-family: inherit; }
.wp-vs-form input::placeholder { color: #6B7770; font-weight: 400; }
.wp-vs-form input:focus-visible { outline: 3px solid rgba(46, 160, 95, .6); outline-offset: 1px; }
.wp-vs-form :deep(.q-btn) { flex: none; height: 50px; padding: 0 20px; border-radius: 12px; }
.wp-vs-panel .wp-vs-form :deep(.q-btn) { background: #2A9D5F !important; }
.wp-vs-problem { display: flex; gap: 10px; margin-top: 14px; padding: 12px 14px; border-radius: 12px; background: #FDECEA; color: #8C1D18; font-size: 14.5px; line-height: 1.45; }
.wp-vs-problem .q-icon { flex: none; }
.wp-vs-art { display: grid; place-items: center; }
.wp-vs-cert { position: relative; width: 224px; height: 160px; padding: 20px; display: flex; flex-direction: column; align-items: flex-start; background: #0E0E0E; color: #F2C27C; transform: rotate(-5deg);
  outline: 1px solid #F2C27C; outline-offset: -8px; box-shadow: 0 18px 40px rgba(0, 0, 0, .45); }
.wp-vs-kicker { font-size: 9.5px; font-weight: 600; }
.wp-vs-cert b { margin: 8px 0; font-family: Graduate, Georgia, serif; font-weight: 400; font-size: 34px; line-height: 1; }
.wp-vs-cert i { width: 84px; height: 3px; margin-top: 6px; border-radius: 2px; background: currentColor; opacity: .4; }
.wp-vs-cert i.is-short { width: 56px; }
.wp-vs-ref { position: absolute; right: 16px; bottom: 18px; padding: 4px 9px; border-radius: 99px; background: #F2C27C; color: #1b1204; font-size: 12.5px; font-weight: 700; box-shadow: 0 0 0 5px rgba(242, 194, 124, .28); }
.wp-vs h2 { margin: 36px 0 14px; font-size: 20px; font-weight: 700; }
.wp-vs-places { display: grid; grid-template-columns: repeat(auto-fit, minmax(230px, 1fr)); gap: 14px; }
.wp-vs-place, .wp-vs-guide, .wp-vs-again { border: 1px solid var(--wp-line); border-radius: 16px; background: var(--wp-surface); box-shadow: 0 1px 2px rgba(0, 0, 0, .05), 0 8px 24px rgba(14, 42, 36, .07); }
.wp-vs-place { display: flex; gap: 14px; padding: 18px; }
.wp-vs-icon { flex: none; width: 46px; height: 46px; display: grid; place-items: center; border-radius: 12px; background: var(--wp-tint); color: var(--wp-accent-text); }
.wp-vs-place b { font-size: 15.5px; }
.wp-vs-place p, .wp-vs-again p { margin: 2px 0 0; font-size: 14px; line-height: 1.45; color: var(--wp-muted); }
.wp-vs-guide { display: flex; align-items: center; gap: 16px; margin-top: 14px; padding: 18px; color: var(--wp-text); text-decoration: none; transition: transform .2s; }
.wp-vs-guide:hover { transform: translateY(-2px); }
.wp-vs-guide > .q-icon { color: var(--wp-accent-text); }
.wp-vs-guide span { flex: 1; font-size: 14px; color: var(--wp-muted); }
.wp-vs-guide b { display: block; font-size: 15.5px; color: var(--wp-text); }
.wp-vs-again { display: grid; grid-template-columns: 1fr 1.2fr; align-items: center; gap: 16px 24px; margin-top: 24px; padding: 20px 24px; }
.wp-vs-again h2 { font-size: 18px; font-weight: 700; }
@media (max-width: 719px) {
  .wp-vs-panel { grid-template-columns: 1fr; }
  .wp-vs-left { padding: 28px 20px 8px; }
  .wp-vs-art { padding: 20px 0 32px; }
  .wp-vs-again { grid-template-columns: 1fr; padding: 18px; }
}
@media (max-width: 420px) { .wp-vs-form :deep(.q-btn) { padding: 0 14px; } }
@media (prefers-reduced-motion: reduce) { .wp-vs-guide { transition: none; } }
</style>
