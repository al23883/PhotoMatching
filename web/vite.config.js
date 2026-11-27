import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import { quasar, transformAssetUrls } from '@quasar/vite-plugin'
import { fileURLToPath } from 'node:url'

export default defineConfig({
  plugins: [
    vue({ template: { transformAssetUrls } }),
    quasar({ sassVariables: fileURLToPath(new URL('./src/quasar-variables.sass', import.meta.url)) }),
  ],
  server: {
    port: 5174,
    proxy: { '/api': 'http://localhost:5090' },
  },
  build: {
    outDir: '../src/Wornprint.Api/wwwroot',
    emptyOutDir: true,
  },
})
