<template>
  <span>© {{ new Date().getFullYear() }} {{ PRODUCT.owner }}</span>
</template>

<script setup>
import { PRODUCT } from '../constants/product.js'
</script>
