<template>
  <!-- Template text from the company's settings, placeholders filled, with **bold** words in bold. Never rendered as HTML. -->
  <template v-for="(p, n) in parts" :key="n"><b v-if="p.b">{{ p.t }}</b><template v-else>{{ p.t }}</template></template>
</template>

<script setup>
import { computed } from 'vue'
import { richText } from '../utils/branding.js'

const props = defineProps({
  text: { type: String, default: '' },
  // The placeholder values ({company}, {shortName}, {contact}...), as brandContext gives them plus the document's own.
  ctx: { type: Object, default: () => ({}) },
})
const parts = computed(() => richText(props.text, props.ctx))
</script>
