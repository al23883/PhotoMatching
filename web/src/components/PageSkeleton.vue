<template>
  <!-- A grey outline of the page while its data loads: "detail" (side panel + main card) or "table" (rows only). -->
  <div :class="{ page: !bare }" aria-busy="true" aria-label="Loading">
    <template v-if="!bare">
      <q-skeleton type="text" width="180px" class="q-mb-md" />
      <div class="row items-center q-mb-lg no-wrap">
        <q-skeleton type="QAvatar" size="44px" class="q-mr-md" style="border-radius: 10px" />
        <div class="col">
          <q-skeleton type="text" width="90px" height="18px" />
          <q-skeleton type="text" width="40%" height="44px" />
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
defineProps({
  variant: { type: String, default: 'detail' },
  rows: { type: Number, default: 6 },
  // Just the body (the page already shows its own header).
  bare: Boolean,
})
</script>
