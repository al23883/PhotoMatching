<template>
  <!-- Shown instead of an empty list: what goes here, and a button for the next step (default slot). -->
  <div class="wp-empty">
    <div class="wp-empty-icon"><q-icon :name="icon" /></div>
    <div class="wp-empty-title">{{ title }}</div>
    <div v-if="text" class="wp-empty-text">{{ text }}</div>
    <div v-if="$slots.default" class="wp-empty-actions"><slot /></div>
  </div>
</template>

<script setup>
defineProps({
  icon: { type: String, required: true },
  title: { type: String, required: true },
  text: String,
})
</script>
