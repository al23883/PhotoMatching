<template>
  <!-- A Shirt Sizes page of Administration: the spider, or one list of what it collected. The side menu moves between them. -->
  <div class="page">
    <PageHeader :icon="current.icon" :title="current.label" :tab-title="`Administration · ${current.label}`" :subtitle="current.sub" />
    <AdminDataPanel :view="current.list || current.name" :filter="filter"
      @view="(list) => router.push(`/admin/shirt-sizes/${sizeViewFor(list)}`)" @lookups="(k) => router.push(dataPath(k))" />
  </div>
</template>

<script setup>
import { computed } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { dataPath } from '../constants/dataKinds.js'
import { sizeViews, sizeViewFor } from '../constants/sizeViews.js'
import AdminDataPanel from '../components/AdminDataPanel.vue'

const props = defineProps({ view: { type: String, required: true } })
const router = useRouter()
const route = useRoute()

// Unknown addresses show the spider.
const current = computed(() => sizeViews.find((v) => v.name === props.view) || sizeViews[0])
// A player's records, opened from Reference Data › Players (?playerId=…&player=…).
const filter = computed(() => (route.query.playerId ? { key: 'playerId', id: Number(route.query.playerId), label: route.query.player || 'Player' } : null))
</script>
