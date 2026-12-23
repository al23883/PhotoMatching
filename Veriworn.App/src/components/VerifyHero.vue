<template>
  <!-- The top of the verify page once a report is found: that it's genuine, whose shirt it is and its grade, in the colours
       of the company that issued it. "Genuine" is about the report: the grade says what was found about the shirt. -->
  <section class="wp-vhero" :style="documentColours(v)">
    <header class="wp-vhero-top">
      <img v-if="v.companyHasLogo" class="wp-vhero-logo" :src="`${base}/logo`" :alt="v.companyName" />
      <span v-else class="wp-vhero-company">{{ v.companyName }}</span>
      <span class="wp-vhero-seal"><q-icon name="verified" size="20px" />Verified genuine</span>
    </header>

    <div class="wp-vhero-main" :class="{ 'has-photo': photo }">
      <img v-if="photo" class="wp-vhero-photo" :src="photoSrc" alt="The shirt" @error="gone = true" />
      <div class="wp-vhero-who">
        <h1>{{ name }}</h1>
        <p v-if="detail">{{ detail }}</p>
      </div>
      <div class="wp-vhero-grade">
        <div v-if="v.report.grade" class="wp-vhero-badge" :class="{ 'is-word': v.report.grade.length > 3 }">{{ v.report.grade }}</div>
        <div>
          <div class="wp-vhero-gname">{{ v.report.gradeName || v.report.headline }}</div>
          <div v-if="v.report.gradeSummary" class="wp-vhero-gsum">{{ v.report.gradeSummary }}</div>
          <router-link v-if="v.report.grade" to="/grading-guide" class="wp-vhero-link">What the grades mean</router-link>
        </div>
      </div>
    </div>

    <dl class="wp-vhero-facts">
      <div v-for="f in facts" :key="f.label"><dt>{{ f.label }}</dt><dd>{{ f.value }}</dd></div>
    </dl>
    <p class="wp-vhero-note">
      {{ v.reference }} is a genuine report{{ certificate ? ' and certificate' : '' }} issued by {{ v.companyName }}.
      <template v-if="v.issue > 1">This is the latest version, v.{{ v.issue }}, and replaces the earlier ones.</template>
      Check that the shirt and its label match what you see here.
    </p>
  </section>
</template>

<script setup>
import { ref, computed } from 'vue'
import { documentColours, versionPhotoSrc, versionSigner } from '../utils/issuedVersion.js'

// v: the issued version (ApiVerifyResponse). base: the address its photos and logo are under. certificate: whether it has one.
const props = defineProps({ v: { type: Object, required: true }, base: { type: String, required: true }, certificate: Boolean })

const field = (label) => {
  const value = props.v.report.summary?.find((f) => f.label === label)?.value
  return value && value !== '–' && value !== 'None' ? value : ''
}
const player = computed(() => field('Player'))
const name = computed(() => player.value || field('Club') || props.v.reference)
const detail = computed(() => [player.value && field('Club'), field('Season and kit') || field('Season')].filter(Boolean).join(' · '))
const gone = ref(false) // the photo has been deleted since
const photo = computed(() => !!props.v.report.shirtImageId && !gone.value)
const photoSrc = computed(() => versionPhotoSrc(props.base)(0, 'hero'))
const facts = computed(() => [
  { label: 'Reference', value: props.v.reference },
  { label: 'Issued', value: new Date(props.v.issuedUtc).toLocaleDateString('en-GB', { day: 'numeric', month: 'long', year: 'numeric' }) },
  { label: 'Version', value: `v.${props.v.issue}` },
  { label: 'Signed by', value: versionSigner(props.v).name },
].filter((f) => f.value))
</script>

<style scoped>
.wp-vhero { position: relative; overflow: hidden; padding: 28px 32px; border-radius: 20px; color: var(--band-text);
  /* Plain on the left: a logo's own background would show as a box against the stripes */
  background: linear-gradient(90deg, var(--band) 0 min(260px, 42%), transparent 85%), radial-gradient(120% 140% at 85% 0%, color-mix(in srgb, var(--on-band) 22%, transparent), transparent 60%),
    repeating-linear-gradient(90deg, color-mix(in srgb, var(--band-text) 3%, transparent) 0 80px, transparent 80px 160px), var(--band);
  box-shadow: 0 2px 4px rgba(0, 0, 0, .1), 0 20px 48px rgba(0, 0, 0, .22); }
.wp-vhero-top { display: flex; align-items: center; justify-content: space-between; gap: 16px; }
.wp-vhero-logo { display: block; max-width: 170px; max-height: 52px; object-fit: contain; object-position: left; }
.wp-vhero-company { font-family: var(--wp-display); font-size: 20px; font-weight: 700; }
.wp-vhero-seal { flex: none; display: inline-flex; align-items: center; gap: 6px; padding: 7px 14px 7px 9px; border-radius: 99px; background: #1E7B46; color: #fff; font-size: 14px; font-weight: 700;
  box-shadow: 0 0 0 4px rgba(46, 160, 95, .28); }
.wp-vhero-main { display: grid; grid-template-columns: 1fr; gap: 20px 28px; margin-top: 26px; }
.wp-vhero-main.has-photo { grid-template-columns: 210px 1fr; }
.wp-vhero-photo { grid-row: span 2; width: 100%; height: 256px; object-fit: cover; border-radius: 14px; background: #fff; border: 2px solid var(--on-band); }
.wp-vhero-who { align-self: end; min-width: 0; }
.wp-vhero-who h1 { margin: 0; font-family: var(--wp-display); font-size: clamp(26px, 5vw, 42px); font-weight: 800; line-height: 1.1; letter-spacing: -.01em; overflow-wrap: anywhere; }
.wp-vhero-who p { margin: 8px 0 0; font-size: 16px; opacity: .8; }
.wp-vhero-grade { align-self: start; display: flex; align-items: center; gap: 20px; min-width: 0; }
.wp-vhero-badge { position: relative; overflow: hidden; flex: none; min-width: 108px; height: 108px; padding: 0 14px; display: grid; place-items: center; border-radius: 18px; white-space: nowrap;
  border: 2px solid var(--on-band); background: color-mix(in srgb, #000 30%, var(--band)); background: linear-gradient(150deg, color-mix(in srgb, var(--on-band) 26%, var(--band)), var(--band) 65%);
  color: var(--on-band); font-family: Graduate, Georgia, serif; font-size: 44px; line-height: 1; }
.wp-vhero-badge.is-word { font-size: 20px; }
/* A glint across the badge as the page opens */
.wp-vhero-badge::after { content: ''; position: absolute; inset: -20% auto -20% 0; width: 45%; transform: translateX(-160%) skewX(-18deg);
  background: linear-gradient(90deg, transparent, rgba(255, 255, 255, .4), transparent); animation: wp-vhero-glint 1.1s .5s ease-out; }
@keyframes wp-vhero-glint { to { transform: translateX(330%) skewX(-18deg); } }
.wp-vhero-gname { font-size: 22px; font-weight: 700; line-height: 1.25; }
.wp-vhero-gsum { margin-top: 3px; font-size: 14.5px; opacity: .82; }
.wp-vhero-link { display: inline-block; margin-top: 6px; font-size: 14px; color: var(--on-band); text-decoration: underline; text-underline-offset: 3px; }
.wp-vhero-facts { display: flex; flex-wrap: wrap; gap: 14px 36px; margin: 26px 0 0; padding-top: 18px; border-top: 1px solid color-mix(in srgb, var(--band-text) 18%, transparent); }
.wp-vhero-facts dt { font-size: 12.5px; opacity: .7; }
.wp-vhero-facts dd { margin: 2px 0 0; font-size: 15.5px; font-weight: 600; }
.wp-vhero-note { margin: 16px 0 0; font-size: 13.5px; line-height: 1.5; opacity: .78; }
@media (max-width: 599px) {
  .wp-vhero { padding: 20px 18px; border-radius: 18px; }
  .wp-vhero-logo { max-width: 118px; max-height: 42px; }
  .wp-vhero-seal { padding: 6px 11px 6px 7px; font-size: 13px; }
  .wp-vhero-main, .wp-vhero-main.has-photo { gap: 18px 16px; margin-top: 20px; }
  .wp-vhero-main.has-photo { grid-template-columns: 116px 1fr; }
  .wp-vhero-photo { grid-row: auto; height: 142px; }
  .wp-vhero-who { align-self: center; }
  .wp-vhero-who p { font-size: 14.5px; }
  .wp-vhero-grade { grid-column: 1 / -1; gap: 16px; }
  .wp-vhero-badge { min-width: 88px; height: 88px; font-size: 36px; }
  .wp-vhero-gname { font-size: 19px; }
  .wp-vhero-facts { display: grid; grid-template-columns: 1fr 1fr; gap: 14px 16px; }
  .wp-vhero-facts dd { font-size: 14.5px; overflow-wrap: anywhere; }
}
@media (prefers-reduced-motion: reduce) { .wp-vhero-badge::after { animation: none; content: none; } }
</style>
