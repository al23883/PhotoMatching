import { defineConfig, mergeConfig } from 'vitest/config'
import app from './vite.config.js'

// The web app's tests: "npm test", or "npm run test:coverage" to measure what they reach.
export default mergeConfig(app, defineConfig({
  test: {
    environment: 'jsdom',
    environmentOptions: { jsdom: { url: 'http://localhost/' } },
    setupFiles: ['./tests/support/setup.js'],
    include: ['tests/**/*.test.js'],
    css: false,
    testTimeout: 20000, // measuring coverage on a busy machine is slow
    restoreMocks: true,
    unstubGlobals: true,
    coverage: { provider: 'v8', include: ['src/**/*.{js,vue}'], reporter: ['json', 'json-summary', 'text-summary'], thresholds: { lines: 99, branches: 95 } },
  },
}))
