<template>
  <!--
    A one-page certificate of authenticity, issued from the report builder.
    It is a fixed landscape A4 card (297 x 210): on screen it is sized to fit the window, and everything inside is
    measured in container units (cqw) so it scales with the card and can never spill onto a second page.
    Printed, it gets its own landscape A4 sheet with no margins.
  -->
  <div class="wp-cert-wrap" :class="{ 'wp-cert-wrap--paper': paper }" :style="certStyle">
    <div ref="card" class="wp-cert">
      <div class="wp-cert-frame" :class="`wp-cert-frame--${t.border}`">
        <div class="wp-cert-head" :class="{ 'wp-cert-head--issuer': showIssuer && t.showProductBrand }">
          <span v-if="showIssuer && t.showProductBrand" />
          <span v-if="t.showProductBrand" class="wp-cert-head-brand">
            <BrandLogo :tone="paperTone" class="wp-cert-logo" />
          </span>
          <!-- Who issued it: the company's logo (no name at the top) -->
          <span v-if="showIssuer" class="wp-cert-issuer" :class="{ 'wp-cert-issuer--centre': !t.showProductBrand }">
            <img :src="br.logo" alt="" class="wp-cert-issuer-logo" />
          </span>
        </div>
        <div class="wp-cert-title">{{ fillT(t.title) }}</div>
        <div v-if="t.kicker" class="wp-cert-kicker">{{ fillT(t.kicker) }}</div>

        <div class="wp-cert-body">
          <!-- A circle can't show a rectangular photo uncropped, so the photo sits whole inside a round frame.
               Sized with max-width/max-height (not object-fit, which the PDF renderer ignores) so it never stretches. -->
          <span v-if="imageId && t.showPhoto && t.photoShape === 'circle'" class="wp-cert-photo-circle">
            <img :src="apiUrl(`/api/shirt-images/${imageId}/file`)" alt="" />
          </span>
          <img v-else-if="imageId && t.showPhoto" :src="apiUrl(`/api/shirt-images/${imageId}/file`)" class="wp-cert-photo" :class="`wp-cert-photo--${t.photoShape}`" />
          <div class="wp-cert-text">
            <div class="wp-cert-shirt">{{ title }}</div>
            <div class="wp-cert-sub">{{ subtitle }}</div>
            <template v-if="cert.game?.trim()">
              <div class="wp-cert-label">{{ t.commentsLabel }}</div>
              <div class="wp-cert-game pre-wrap">{{ cert.game.trim() }}</div>
            </template>
            <div class="wp-cert-statement">{{ fillT(cert.statement) }}</div>
          </div>
        </div>

        <div class="wp-cert-foot">
          <div class="wp-cert-facts">
            <div><span class="wp-cert-label">{{ t.numberLabel }}</span><span class="wp-cert-mono">{{ cert.number }}</span></div>
            <div><span class="wp-cert-label">{{ t.issuedLabel }}</span><span>{{ issued }}</span></div>
            <div><span class="wp-cert-label">{{ t.reportLabel }}</span><span class="wp-cert-mono">{{ reportRef }}{{ version ? ` · Version ${version}` : '' }}</span></div>
          </div>
          <div v-if="t.showSeal" class="wp-cert-seal">
            <img v-if="!t.showProductBrand && br.logo" :src="br.logo" alt="" class="wp-cert-seal-logo" />
            <BrandMark v-else :tone="sealTone" class="wp-cert-seal-mark" />
            <div class="wp-cert-seal-text pre-wrap">{{ t.sealText }}</div>
          </div>
          <div v-else />
          <div class="wp-cert-sign">
            <img v-if="signature?.include && signature.image" :src="signature.image" class="wp-cert-sign-img" />
            <div v-else class="wp-cert-sign-img" />
            <div class="wp-cert-sign-line">
              <b>{{ signature?.include && signature.name ? signature.name : t.signatureLabel }}</b>
              <span v-if="signature?.include && signature.role"> · {{ signature.role }}</span>
            </div>
          </div>
        </div>

        <div class="wp-cert-small">
          <span v-if="t.smallPrint">{{ fillT(t.smallPrint) }}</span>
          <span v-if="t.showContact && contact" class="wp-cert-contact">{{ contact }}</span>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { apiUrl } from '../stores/companyAddress.js'
import { ref, computed } from 'vue'
import BrandLogo from './BrandLogo.vue'
import BrandMark from './BrandMark.vue'
import { normalizeBranding, certificateStyle, contactLines, fill, brandTone } from '../utils/branding.js'

const props = defineProps({
  cert: { type: Object, required: true }, // { number, issuedOn, game, statement }
  title: String,
  subtitle: String,
  signature: Object,
  imageId: Number,
  reportRef: String,
  version: Number, // which version of the issued report it goes with (none for a draft)
  paper: Boolean, // exactly A4 landscape (1123 x 794 px at 96 dpi), for making the PDF
  branding: Object, // the company brand copied into the report (see branding.js)
  shirtTitle: String, // for {shirt} in the wording (defaults to the title)
})
const card = ref(null)
defineExpose({ card })
const br = computed(() => normalizeBranding(props.branding))
const t = computed(() => br.value.certificate)
const certStyle = computed(() => certificateStyle(br.value))
const sealTone = computed(() => brandTone(certStyle.value['--q-primary']))
const paperTone = computed(() => brandTone(certStyle.value['--cert-paper']))
const showLogo = computed(() => !!(t.value.showLogo && br.value.logo))
const showIssuer = computed(() => showLogo.value)
const contact = computed(() => [br.value.legalName && br.value.legalName !== br.value.name ? br.value.legalName : '',
  ...contactLines(br.value), br.value.registrationNumber].filter(Boolean).join('  ·  '))
const fillT = (s) => fill(s, { company: br.value.name, shirt: props.shirtTitle || props.title, reportRef: props.reportRef,
  certificateNumber: props.cert.number, date: issued.value })
const issued = computed(() => props.cert.issuedOn
  ? new Date(props.cert.issuedOn).toLocaleDateString('en-GB', { dateStyle: 'long' }) : '')
</script>

<style scoped>
/* Fit the whole card in the window: as wide as the page allows, but never taller than the screen. */
.wp-cert-wrap { display: flex; justify-content: center; margin-bottom: 16px; }
.wp-cert { container-type: inline-size; width: min(100%, calc((100vh - 120px) * 297 / 210)); aspect-ratio: 297 / 210;
  overflow: hidden; background: var(--cert-paper, #FBF8EF); border-radius: 12px; box-shadow: 0 1px 3px rgba(14, 16, 18, 0.08); padding: 1.6cqw; box-sizing: border-box; }
.wp-cert-frame { height: 100%; box-sizing: border-box; display: flex; flex-direction: column; text-align: center; color: var(--cert-ink, #15150E);
  border: 0.25cqw solid var(--q-primary); outline: 0.1cqw solid var(--q-primary); outline-offset: -1cqw; border-radius: 0.6cqw;
  padding: 2.6cqw 4.2cqw 1.8cqw; background: radial-gradient(60% 40% at 50% 0%, rgba(18, 61, 38, 0.06) 0%, rgba(18, 61, 38, 0) 70%); }
.wp-cert-head { display: flex; align-items: center; justify-content: center; gap: 0.9cqw; }
.wp-cert-logo { width: 15cqw !important; }
.wp-cert-title { font-family: var(--wp-display); font-size: 3.9cqw; line-height: 1.1; margin-top: 1.4cqw; color: var(--q-primary); }
.wp-cert-kicker { font-size: 0.95cqw; font-weight: 700; letter-spacing: 0.22em; text-transform: uppercase; color: var(--cert-muted, #6B6F63); margin-top: 0.6cqw; }

.wp-cert-body { flex: 1; min-height: 0; display: flex; align-items: center; gap: 3.2cqw; margin: 1.8cqw 2cqw 0; text-align: left; }
/* The shirt photo keeps its own proportions: never stretched or cropped, just sized to fit the space. */
.wp-cert-photo { flex: none; box-sizing: border-box; width: auto; height: auto; max-width: 20cqw; max-height: 20cqw; border-radius: 0.2cqw; border: 0.4cqw solid #fff; box-shadow: 0 0 0 0.2cqw var(--q-primary); background: #fff; }
.wp-cert-photo-circle { flex: none; box-sizing: border-box; width: 17cqw; height: 17cqw; border-radius: 50%; overflow: hidden; display: flex; align-items: center; justify-content: center; background: #fff; border: 0.4cqw solid #fff; box-shadow: 0 0 0 0.2cqw var(--q-primary); }
.wp-cert-photo-circle img { display: block; width: auto; height: auto; max-width: 11.5cqw; max-height: 11.5cqw; }
.wp-cert-text { flex: 1; min-width: 0; }
.wp-cert-shirt { font-size: 2.3cqw; font-weight: 700; letter-spacing: -0.02em; line-height: 1.15; }
.wp-cert-sub { font-size: 1.2cqw; color: var(--cert-muted, #6B6F63); margin-top: 0.3cqw; }
.wp-cert-label { display: block; font-size: 0.85cqw; font-weight: 700; letter-spacing: 0.18em; text-transform: uppercase; color: var(--cert-muted, #6B6F63); }
.wp-cert-text .wp-cert-label { margin-top: 1.5cqw; }
/* The game: at most three lines, so it can never push the card over. */
.wp-cert-game { font-size: 1.9cqw; font-weight: 700; color: var(--q-primary); line-height: 1.25; margin-top: 0.3cqw;
  display: -webkit-box; -webkit-line-clamp: 3; -webkit-box-orient: vertical; overflow: hidden; }
.wp-cert-statement { font-family: var(--wp-display); font-size: 1.3cqw; line-height: 1.5; margin-top: 1.2cqw;
  display: -webkit-box; -webkit-line-clamp: 4; -webkit-box-orient: vertical; overflow: hidden; }

.wp-cert-foot { display: grid; grid-template-columns: 1fr auto 1fr; align-items: end; gap: 2cqw; margin-top: 1.6cqw; text-align: left; }
.wp-cert-facts { display: flex; flex-direction: column; gap: 0.5cqw; font-size: 1.1cqw; }
.wp-cert-facts > div { display: flex; flex-direction: column; }
.wp-cert-mono { font-family: 'JetBrains Mono', monospace; font-size: 1.05cqw; }
.wp-cert-seal { width: 9cqw; height: 9cqw; border-radius: 50%; background: var(--q-primary); color: var(--cert-seal-ink, #F3EFE2); display: flex; flex-direction: column;
  align-items: center; justify-content: center; gap: 0.2cqw; box-shadow: 0 0 0 0.4cqw var(--cert-paper, #FBF8EF), 0 0 0 0.6cqw var(--q-primary); }
.wp-cert-seal-mark { width: 2.8cqw !important; }
.wp-cert-seal-text { font-size: 0.8cqw; font-weight: 700; letter-spacing: 0.18em; line-height: 1.2; }
.wp-cert-sign { text-align: right; }
.wp-cert-sign-img { display: block; height: 5.5cqw; width: 100%; object-fit: contain; object-position: right bottom; }
.wp-cert-sign-line { border-top: 0.1cqw solid var(--cert-ink, #15150E); padding-top: 0.4cqw; font-size: 1.1cqw; }
.wp-cert-small { font-size: 0.8cqw; color: var(--cert-muted, #8A8D82); margin-top: 1.2cqw; display: flex; flex-direction: column; gap: 0.3cqw; }
.wp-cert-contact { font-size: 0.75cqw; }

/* Paper: a fixed A4 landscape card for the PDF. */
.wp-cert-wrap--paper { display: block; width: 1123px; margin: 0; }
.wp-cert-wrap--paper .wp-cert { width: 1123px; height: 794px; aspect-ratio: auto; border-radius: 0; box-shadow: none; }

@media print {
  /* Its own landscape A4 sheet, edge to edge. */
  .wp-cert-wrap { page: certificate; margin: 0; display: block; }
  /* A hair under the page height so rounding can never push a blank second page. */
  .wp-cert { width: 297mm; height: 209mm; aspect-ratio: auto; border-radius: 0; box-shadow: none; padding: 5mm; }
}
@page certificate { size: A4 landscape; margin: 0; }
.wp-cert-head-brand { display: flex; align-items: center; justify-content: center; gap: 0.9cqw; }
/* With the issuer's logo: brand in the middle, logo on the right, balanced by an empty left column. */
.wp-cert-head--issuer { display: grid; grid-template-columns: 1fr auto 1fr; align-items: center; }
.wp-cert-issuer { display: flex; align-items: center; justify-content: flex-end; gap: 0.8cqw; min-width: 0; }
.wp-cert-issuer-logo { height: 4.2cqw; max-width: 14cqw; object-fit: contain; }
/* No Veriworn brand: the issuer takes the middle of the header. */
.wp-cert-issuer--centre { justify-content: center; }
/* Border styles */
.wp-cert-frame--single { outline: none; }
.wp-cert-frame--none { border-color: transparent; outline: none; }
/* Photo shapes */
.wp-cert-photo--rounded { border-radius: 1.4cqw; }
.wp-cert-photo--square { border-radius: 0.2cqw; }
.wp-cert-seal-logo { max-width: 6cqw; max-height: 3.4cqw; object-fit: contain; background: #fff; border-radius: 0.4cqw; padding: 0.3cqw; }
</style>
