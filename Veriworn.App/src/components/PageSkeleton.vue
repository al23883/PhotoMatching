<template>
  <!-- Its data couldn't be loaded: why, and a way to try again -->
  <div v-if="stuck" :class="{ page: !bare }" role="alert">
    <EmptyState :icon="connection.lost ? 'cloud_off' : 'error_outline'" :title="retry ? 'This Couldn’t Load' : 'This Page Couldn’t Load'" :text="why">
      <q-btn color="primary" unelevated icon="refresh" label="Try Again" :loading="connection.checking" @click="tryAgain" />
    </EmptyState>
  </div>
  <!-- One panel of a page: just a line, as the rest of the page is there already -->
  <div v-else-if="retry" class="text-grey-6" aria-busy="true"><q-spinner-dots color="primary" /> Loading…</div>
  <!-- A grey outline of the page while its data loads: "detail" (side panel + main card), "table" (rows only) or "cards". -->
  <div v-else :class="{ page: !bare }" aria-busy="true" aria-label="Loading">
    <template v-if="!bare">
      <q-skeleton type="text" width="180px" class="q-mb-md" />
      <div class="row items-center q-mb-lg no-wrap">
        <q-skeleton type="QAvatar" size="44px" class="q-mr-md" style="border-radius: 10px" />
        <div class="col">
          <q-skeleton type="text" width="40%" height="34px" />
          <q-skeleton type="text" width="60%" height="18px" />
        </div>
        <q-skeleton type="QBtn" width="140px" class="gt-xs" />
      </div>
    </template>

    <div v-if="variant === 'detail'" class="row q-col-gutter-md">
      <div class="col-12 col-md-4">
        <q-card class="q-pa-md">
          <q-skeleton type="text" width="50%" height="24px" class="q-mb-md" />
          <q-skeleton v-for="n in 6" :key="n" type="rect" height="40px" class="q-mb-sm" style="border-radius: 10px" />
        </q-card>
      </div>
      <div class="col-12 col-md-8">
        <q-card class="q-pa-md q-mb-md">
          <q-skeleton type="text" width="35%" height="24px" class="q-mb-md" />
          <div class="row q-col-gutter-sm">
            <div v-for="n in 4" :key="n" class="col-6 col-sm-3"><q-skeleton type="rect" height="120px" style="border-radius: 10px" /></div>
          </div>
        </q-card>
        <q-card class="q-pa-md">
          <q-skeleton type="text" width="30%" height="24px" class="q-mb-sm" />
          <q-skeleton v-for="n in 4" :key="n" type="text" :width="`${90 - n * 8}%`" />
        </q-card>
      </div>
    </div>

    <div v-else-if="variant === 'cards'" class="wp-skeleton-cards">
      <q-card v-for="n in 4" :key="n">
        <q-skeleton type="rect" height="170px" square />
        <div class="q-pa-md"><q-skeleton type="text" width="60%" height="28px" /><q-skeleton type="text" width="40%" /></div>
      </q-card>
    </div>

    <q-card v-else class="wp-skeleton-table">
      <div v-for="n in rows" :key="n" class="row items-center no-wrap q-px-md q-py-sm wp-skeleton-row">
        <q-skeleton type="rect" size="40px" class="q-mr-md" style="border-radius: 8px" />
        <q-skeleton type="text" class="col q-mr-lg" :width="`${70 - (n % 3) * 12}%`" />
        <q-skeleton type="QBadge" width="80px" class="q-mr-lg gt-xs" />
        <q-skeleton type="text" width="60px" />
      </div>
    </q-card>
  </div>
</template>

<script setup>
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { connection, checkConnection, openAgain, UNREACHABLE } from '../stores/connection.js'

const props = defineProps({
  variant: { type: String, default: 'detail' },
  rows: { type: Number, default: 6 },
  // Just the body (the page already shows its own header).
  bare: Boolean,
  // For one panel of a page: loads it again, leaving the rest of the page (and anything typed there) as it is.
  retry: Function,
})

// Something failed since this appeared, nothing is still on its way, and the page is still waiting: it isn't coming.
let failuresBefore = connection.failures
const stuck = ref(false)
let timer = null
watch(() => [connection.failures, connection.loading], () => {
  clearTimeout(timer)
  if (stuck.value || connection.loading || connection.failures === failuresBefore) return
  timer = setTimeout(() => { stuck.value = true; if (!props.retry) connection.stuck++ }, 200)
})
onBeforeUnmount(() => { clearTimeout(timer); if (stuck.value && !props.retry) connection.stuck-- })

const why = computed(() => {
  if (connection.lost) return `${UNREACHABLE} We’ll keep trying, and open ${props.retry ? 'this' : 'the page'} as soon as it’s back.`
  if (connection.failure?.status === 404) return 'It may have been deleted, or you may not have access to it.'
  return 'Something went wrong while loading it. Please try again.'
})
// Coming back online opens a stuck page (or panel) again by itself.
function tryAgain() {
  if (connection.lost) return checkConnection()
  if (props.retry) loadPanel(); else openAgain()
}
function loadPanel() {
  failuresBefore = connection.failures
  stuck.value = false
  Promise.resolve(props.retry()).catch(() => {}) // it shows as stuck again
}
watch(() => connection.lost, (lost) => { if (!lost && stuck.value && props.retry) loadPanel() })
</script>

<style scoped>
.wp-skeleton-cards { display: grid; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); gap: 20px; }
</style>
