<template>
  <!-- A Reference Data page of Administration: one dropdown list, or the players. The side menu (AdminLayout) moves between them. -->
  <div class="page">
    <PageHeader :icon="info.icon" :title="info.label" :tab-title="`Administration · ${info.label}`" :subtitle="info.sub" />
    <PlayerList v-if="info.slug === 'players'" />
    <LookupList v-else :kind="info.slug" />
  </div>
</template>

<script setup>
import { computed } from 'vue'
import { dataKinds, dataKindBySlug } from '../constants/dataKinds.js'
import LookupList from '../components/LookupList.vue'
import PlayerList from '../components/PlayerList.vue'

const props = defineProps({ kind: { type: String, required: true } })

// The route passes the page's slug (/admin/data/kit-types); unknown slugs show the first list.
const info = computed(() => dataKindBySlug(props.kind) || dataKinds[0])
</script>
