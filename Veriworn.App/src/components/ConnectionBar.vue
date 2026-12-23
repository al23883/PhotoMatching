<template>
  <!-- A slim line under the header while the server can't be reached. It goes by itself when the connection is back. -->
  <div v-if="connection.lost" class="wp-key-bar" role="alert">
    <q-icon name="cloud_off" size="18px" class="wp-key-bar-icon" />
    <span class="wp-key-bar-text">{{ UNREACHABLE }} New changes won’t be saved until it’s back.</span>
    <q-btn flat dense no-caps class="wp-key-bar-link" label="Try Again" :loading="connection.checking" @click="checkConnection" />
  </div>
</template>

<script setup>
import { nextTick, watch } from 'vue'
import { connection, checkConnection, UNREACHABLE } from '../stores/connection.js'

// The setup's step bar sits right under the header, and measures it again when the window changes size.
watch(() => connection.lost, () => nextTick(() => window.dispatchEvent(new Event('resize'))))
</script>
