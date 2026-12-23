<template>
  <!-- Shown the moment a report is issued: the finished certificate, and what to do with it. -->
  <q-dialog v-model="open" aria-labelledby="wp-isd-title">
    <q-card class="wp-isd">
      <div class="wp-isd-head">
        <span class="wp-isd-tick"><q-icon name="verified" size="38px" /></span>
        <div class="col">
          <div id="wp-isd-title" class="wp-isd-title">{{ certificate ? 'Report and certificate issued' : 'Report issued' }}</div>
          <div>{{ report.shirtTitle }} · {{ report.reference }} · v.{{ report.issue }}</div>
        </div>
        <GradeBadge :headline="report.issued.headline" large />
      </div>
      <!-- The front of the certificate; the back is cut off below it -->
      <div v-if="certificate" class="wp-isd-cert"><CertificatePreview :branding="branding" :data="certificate" /></div>
      <div class="wp-isd-actions">
        <q-btn v-if="certificate" color="primary" unelevated no-caps icon="workspace_premium" label="Certificate PDF" :loading="busy" @click="$emit('downloadCertificate')" />
        <q-btn color="primary" unelevated no-caps icon="description" label="Report PDF" :disable="busy" @click="$emit('downloadReport')" />
        <q-btn outline color="primary" no-caps :icon="copied ? 'check' : 'content_copy'" :label="copied ? 'Link Copied' : 'Copy Link'" @click="copy" />
        <q-btn outline color="primary" no-caps icon="open_in_new" label="Customer’s Page" :href="link" target="_blank" />
        <q-space />
        <q-btn v-close-popup flat no-caps color="primary" label="Done" />
      </div>
    </q-card>
  </q-dialog>
</template>

<script setup>
import { ref, computed } from 'vue'
import { copyToClipboard, useQuasar } from 'quasar'
import CertificatePreview from '../CertificatePreview.vue'
import GradeBadge from '../GradeBadge.vue'
import { verifyLink } from '../../utils/issuedVersion.js'

// report: the shirt's report from the API, just issued. certificate: its certificate's facts, or null. busy: a PDF is being made.
const open = defineModel({ type: Boolean, required: true })
const props = defineProps({ report: { type: Object, required: true }, certificate: { type: Object, default: null }, branding: { type: Object, default: null }, busy: Boolean })
defineEmits(['downloadCertificate', 'downloadReport'])
const $q = useQuasar()
const link = computed(() => verifyLink(props.report))
const copied = ref(false)
async function copy() {
  try { await copyToClipboard(link.value); copied.value = true; setTimeout(() => { copied.value = false }, 2500) }
  catch { $q.notify({ type: 'negative', message: 'Couldn’t copy the link. Open the customer’s page and copy its address instead.' }) }
}
</script>

<style scoped>
.wp-isd { width: 820px; max-width: 94vw !important; }
.wp-isd-head { display: flex; align-items: center; gap: 16px; padding: 22px 24px; background: var(--wp-stage, var(--wp-header)); color: var(--wp-header-text); font-size: 14.5px; }
.wp-isd-title { font-family: var(--wp-display); font-size: 23px; font-weight: 800; line-height: 1.2; }
.wp-isd-tick { flex: none; width: 60px; height: 60px; display: grid; place-items: center; border-radius: 50%; background: #1E7B46; color: #fff; box-shadow: 0 0 0 6px rgba(46, 160, 95, .3); animation: wp-isd-pop .5s .1s cubic-bezier(.3, 1.6, .5, 1) backwards; }
@keyframes wp-isd-pop { from { transform: scale(.4); } }
.wp-isd-cert { margin: 22px 24px 4px; aspect-ratio: 1123 / 794; overflow: hidden; border-radius: 6px; box-shadow: 0 10px 30px rgba(0, 0, 0, .22); }
.wp-isd-actions { display: flex; flex-wrap: wrap; gap: 10px; padding: 18px 24px 22px; }
@media (max-width: 599px) { .wp-isd-head { padding: 16px; gap: 12px; } .wp-isd-tick { display: none; } .wp-isd-title { font-size: 19px; } .wp-isd-cert { margin: 16px 16px 0; } .wp-isd-actions { padding: 16px; } .wp-isd-actions .q-btn { flex: 1 1 45%; padding: 4px 8px; font-size: 13px; } .wp-isd-actions :deep(.q-btn__content) { flex-wrap: nowrap; } }
@media (prefers-reduced-motion: reduce) { .wp-isd-tick { animation: none; } }
</style>
