<template>
  <!-- The step-by-step guide: one screenshot at a time with an arrow at each point, or every step on one page (also how it
       prints). The step is in the address (?step=photos), so a link can open the guide at the right place. -->
  <div class="page wp-ug">
    <Breadcrumbs v-if="auth.user" :items="[{ label: 'Help Guide' }]" />
    <!-- Pinned under the site's top bar, so Back and Next stay in the same place however far down the page you are -->
    <div ref="bar" class="wp-ug-bar">
    <PageHeader :title="`How To Use ${PRODUCT.name}`" icon="menu_book" subtitle="Every step from signing in to sending the customer their certificate, with arrows showing where to click.">
      <q-btn outline color="primary" :icon="showAll ? 'touch_app' : 'view_agenda'" :label="showAll ? 'One At A Time' : 'All Steps'" :aria-label="showAll ? 'One At A Time' : 'All Steps'" class="no-print wp-ug-tool" @click="showAll = !showAll" />
      <q-btn outline color="primary" icon="print" label="Print" aria-label="Print" class="no-print wp-ug-tool" @click="print" />
      <template v-if="!showAll">
        <q-btn outline color="primary" icon="arrow_back" label="Back" class="no-print wp-ug-back" :disable="atStart" @click="move(-1)" />
        <q-btn unelevated color="primary" icon-right="arrow_forward" label="Next" class="no-print wp-ug-next" :disable="atEnd" @click="move(1)" />
      </template>
    </PageHeader>
    </div>

    <!-- One at a time -->
    <div v-if="!showAll" class="wp-ug-body">
      <nav ref="nav" class="wp-ug-nav" aria-label="Guide chapters">
        <div v-for="c in GUIDE_CHAPTERS" :key="c.title" class="wp-ug-chapter">
          <div class="wp-ug-chapter-title"><q-icon :name="c.icon" size="18px" />{{ c.title }}</div>
          <button v-for="s in c.screens" :key="s.key" type="button" class="wp-ug-link" :class="{ 'is-open': s.key === screen.key }"
                  :aria-current="s.key === screen.key ? 'step' : undefined" @click="open(s.key)">{{ s.title }}</button>
        </div>
      </nav>

      <q-card ref="card" class="wp-ug-card">
        <q-select class="wp-field wp-ug-pick" outlined dense emit-value map-options label="Go To" :model-value="screen.key" :options="pickOptions" @update:model-value="open" />
        <div class="wp-ug-top">
          <div class="col">
            <div class="wp-ug-eyebrow">{{ screen.chapter }} · {{ index + 1 }} of {{ GUIDE_SCREENS.length }}</div>
            <h2 class="wp-ug-title">{{ screen.title }}</h2>
            <div class="wp-ug-intro">{{ screen.intro }}</div>
          </div>
        </div>
        <q-linear-progress :value="progress" color="primary" rounded size="4px" class="q-mb-md" aria-label="Progress through the guide" />

        <div class="wp-ug-view">
          <!-- Stays in sight while you read down the points -->
          <div class="wp-ug-shot"><GuideShot :screen="screen" :active="point" @pick="(i) => (point = i)" /></div>
          <div>
            <ol class="wp-ug-points">
              <li v-for="(p, i) in screen.points" :key="i">
                <button type="button" class="wp-ug-point" :class="{ 'is-open': i === point }" :aria-current="i === point ? 'true' : undefined" @click="point = i">
                  <span class="wp-ug-num">{{ i + 1 }}</span>
                  <span><b>{{ p.title }}</b><span class="wp-ug-text">{{ p.text }}</span></span>
                </button>
              </li>
            </ol>
            <div class="wp-ug-tip"><q-icon name="lightbulb" size="20px" /><div><b>Tip</b><div>{{ screen.tip }}</div></div></div>
          </div>
        </div>
      </q-card>
    </div>

    <!-- Every step on one page -->
    <div v-else class="wp-ug-all">
      <q-card v-for="(s, n) in GUIDE_SCREENS" :key="s.key" class="wp-ug-card">
        <div class="wp-ug-eyebrow">{{ s.chapter }} · {{ n + 1 }} of {{ GUIDE_SCREENS.length }}</div>
        <h2 class="wp-ug-title">{{ s.title }}</h2>
        <div class="wp-ug-intro q-mb-md">{{ s.intro }}</div>
        <div class="wp-ug-view">
          <GuideShot :screen="s" />
          <div>
            <ol class="wp-ug-points">
              <li v-for="(p, i) in s.points" :key="i" class="wp-ug-point">
                <span class="wp-ug-num">{{ i + 1 }}</span>
                <span><b>{{ p.title }}</b><span class="wp-ug-text">{{ p.text }}</span></span>
              </li>
            </ol>
            <div class="wp-ug-tip"><q-icon name="lightbulb" size="20px" /><div><b>Tip</b><div>{{ s.tip }}</div></div></div>
          </div>
        </div>
      </q-card>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, watch, nextTick, onMounted, onBeforeUnmount } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Breadcrumbs from '../components/Breadcrumbs.vue'
import PageHeader from '../components/PageHeader.vue'
import GuideShot from '../components/GuideShot.vue'
import { PRODUCT } from '../constants/product.js'
import { auth } from '../stores/auth.js'
import { GUIDE_CHAPTERS, GUIDE_SCREENS } from '../constants/userGuide.js'

const route = useRoute()
const router = useRouter()
const showAll = ref(false)
const point = ref(0)

const index = computed(() => Math.max(0, GUIDE_SCREENS.findIndex((s) => s.key === route.query.step)))
const screen = computed(() => GUIDE_SCREENS[index.value])
const atStart = computed(() => index.value === 0 && point.value === 0)
const atEnd = computed(() => index.value === GUIDE_SCREENS.length - 1 && point.value === screen.value.points.length - 1)
const progress = computed(() => (index.value + (point.value + 1) / screen.value.points.length) / GUIDE_SCREENS.length)
const pickOptions = GUIDE_SCREENS.map((s, i) => ({ value: s.key, label: `${i + 1}. ${s.title}` }))

// replace, not push: the browser's Back button leaves the guide instead of walking through every step.
async function open(key, at = 0) {
  await router.replace({ query: { ...route.query, step: key } })
  point.value = at
}

// Next goes to the next arrow, then the next screenshot; Back does the opposite.
function move(by) {
  if (by > 0 ? atEnd.value : atStart.value) return
  const to = point.value + by
  if (to >= 0 && to < screen.value.points.length) { point.value = to; return }
  const next = GUIDE_SCREENS[index.value + by]
  open(next.key, by > 0 ? 0 : next.points.length - 1)
}

// Have the next screenshot ready, so it doesn't flash in.
watch(index, (i) => { const next = GUIDE_SCREENS[i + 1]; if (next) new Image().src = next.image }, { immediate: true })

// Keep the open step in sight in the chapter list. Only the list scrolls, not the page.
const nav = ref(null)
watch([screen, nav], async () => {
  await nextTick()
  const link = nav.value?.querySelector('.is-open')
  if (!link) return
  const l = link.getBoundingClientRect(), n = nav.value.getBoundingClientRect()
  if (l.top < n.top + 30 || l.bottom > n.bottom - 30) nav.value.scrollTop += l.top - n.top - n.height / 2
})

// Keep the open point in sight, and start each new screen at its top. On one column the picture is already above the text.
const card = ref(null)
watch([screen, point], async ([now], [before]) => {
  await nextTick()
  const el = card.value?.$el
  if (!el) return
  if (now !== before && point.value === 0) {
    if (el.getBoundingClientRect().top < bar.value.getBoundingClientRect().bottom) el.scrollIntoView({ block: 'start' })
  } else if (window.innerWidth >= 900) el.querySelector('.wp-ug-point.is-open')?.scrollIntoView({ block: 'nearest' })
})

function onKey(e) {
  if (showAll.value || e.altKey || e.ctrlKey || e.metaKey || e.target.closest?.('input, textarea, .q-field, .q-menu')) return
  if (e.key === 'ArrowRight') move(1)
  else if (e.key === 'ArrowLeft') move(-1)
  else return
  e.preventDefault()
}
// The pinned header sits right under the site's top bar, and the chapter list under both.
const bar = ref(null)
const sizes = new ResizeObserver(() => {
  const page = bar.value?.parentElement
  page?.style.setProperty('--wp-top', `${document.querySelector('.wp-header')?.offsetHeight ?? 0}px`)
  page?.style.setProperty('--wp-bar', `${bar.value.offsetHeight}px`)
})
onMounted(() => {
  window.addEventListener('keydown', onKey)
  sizes.observe(bar.value)
  const top = document.querySelector('.wp-header')
  if (top) sizes.observe(top)
})
onBeforeUnmount(() => { window.removeEventListener('keydown', onKey); sizes.disconnect() })

// Printing uses the all-steps page, once its pictures have loaded.
async function print() {
  showAll.value = true
  await nextTick()
  await Promise.all([...document.querySelectorAll('.wp-ug-all img')].map((img) => img.decode().catch(() => {})))
  window.print()
}
</script>

<style scoped>
/* --wp-top: the height of the site's own top bar, measured, as it differs between a phone and a computer. */
.wp-ug-bar { position: sticky; top: var(--wp-top, 72px); z-index: 20; margin: 0 -8px 16px; padding: 10px 8px; background: var(--wp-bg); }
.wp-ug-bar :deep(.wp-page-head) { margin-bottom: 0; }
.wp-ug-body { display: grid; grid-template-columns: 230px minmax(0, 1fr); gap: 20px; align-items: start; }
.wp-ug-nav { position: sticky; top: calc(var(--wp-top, 72px) + var(--wp-bar, 90px) + 10px); max-height: calc(100vh - var(--wp-top, 72px) - var(--wp-bar, 90px) - 30px); overflow-y: auto; }
.wp-ug-chapter { margin-bottom: 14px; }
.wp-ug-chapter-title { display: flex; align-items: center; gap: 8px; margin-bottom: 4px; font-weight: 700; }
.wp-ug-chapter-title .q-icon { color: var(--q-primary); }
.wp-ug-link { display: block; width: 100%; padding: 5px 10px 5px 26px; border: 0; border-radius: 8px; background: none; color: var(--wp-muted); font: inherit; font-size: 13.5px; text-align: left; cursor: pointer; }
.wp-ug-link:hover { background: var(--wp-tint); color: var(--wp-text); }
.wp-ug-link.is-open { background: var(--wp-tint); color: var(--q-primary); font-weight: 700; }
.wp-ug-card { padding: 20px; }
.wp-ug-pick { display: none; }
.wp-ug-top { display: flex; gap: 20px; align-items: flex-start; margin-bottom: 14px; }
.wp-ug-eyebrow { color: var(--wp-muted); font-size: 12.5px; font-weight: 600; }
.wp-ug-title { margin: 2px 0 4px; font-size: 22px; line-height: 1.25; font-weight: 700; letter-spacing: -.01em; }
.wp-ug-intro { color: var(--wp-muted); }
.wp-ug-view { display: grid; grid-template-columns: minmax(0, 1fr) 380px; gap: 20px; align-items: start; }
.wp-ug-shot { position: sticky; top: calc(var(--wp-top, 72px) + var(--wp-bar, 90px) + 10px); }
.wp-ug-body .wp-ug-card, .wp-ug-body .wp-ug-point { scroll-margin: calc(var(--wp-top, 72px) + var(--wp-bar, 90px) + 10px) 0 16px; }
.wp-ug-points { margin: 0; padding: 0; list-style: none; }
.wp-ug-point { display: flex; gap: 12px; width: 100%; padding: 10px; border: 0; border-radius: 10px; background: none; color: inherit; font: inherit; text-align: left; }
button.wp-ug-point { cursor: pointer; }
button.wp-ug-point:hover, .wp-ug-point.is-open { background: var(--wp-tint); }
.wp-ug-num { flex: none; width: 26px; height: 26px; border-radius: 50%; background: var(--wp-chip-neutral); color: #fff; font-size: 13px; font-weight: 700; line-height: 26px; text-align: center;
  -webkit-print-color-adjust: exact; print-color-adjust: exact; }
.is-open .wp-ug-num, .wp-ug-all .wp-ug-num { background: var(--q-primary); }
.wp-ug-text { display: block; color: var(--wp-muted); font-size: 14px; line-height: 1.5; }
.wp-ug-tip { display: flex; gap: 10px; margin-top: 12px; padding: 12px; border-radius: 10px; background: var(--wp-surface-2); border: 1px solid var(--wp-line); font-size: 13.5px; line-height: 1.45; }
.wp-ug-tip .q-icon { flex: none; color: var(--q-primary); }
.wp-ug-all { display: grid; gap: 20px; }
@media (max-width: 1279px) {
  .wp-ug-body { grid-template-columns: minmax(0, 1fr); }
  .wp-ug-nav { display: none; }
  .wp-ug-pick { display: block; margin-bottom: 14px; }
}
@media (max-width: 1199px) { .wp-ug-view { grid-template-columns: minmax(0, 1fr) 320px; } }
@media (max-width: 899px) {
  .wp-ug-view { grid-template-columns: minmax(0, 1fr); }
  .wp-ug-shot { position: static; }
  /* Only the point the arrow is on, so its text is always next to the picture. The numbers on the picture open the others. */
  .wp-ug-body .wp-ug-point:not(.is-open) { display: none; }
}
@media (max-width: 599px) {
  /* Leave the height to the picture: the header is one row of buttons (the line above it already says Guide) */
  .wp-ug-body .wp-ug-eyebrow, .wp-ug-bar :deep(.wp-page-head-text) { display: none; }
  .wp-ug-bar { padding: 8px; margin-bottom: 8px; }
  .wp-ug-bar :deep(.wp-page-head-actions) { flex: 1; min-width: 0; flex-wrap: nowrap; }
  .wp-ug-back, .wp-ug-next { flex: 1; }
  .wp-ug-bar :deep(.wp-ug-tool .block) { display: none !important; }
  .wp-ug-bar :deep(.q-btn__content) { flex-wrap: nowrap; }
  .wp-ug-bar :deep(.wp-ug-tool .on-left) { margin-right: 0 !important; }
  .wp-ug :deep(.wp-breadcrumbs) { margin-bottom: 0; }
  .wp-ug-card { padding: 14px; }
  .wp-ug-top { margin-bottom: 12px; }
}
@media print {
  .wp-ug-bar { position: static; }
  .wp-ug-card { break-inside: avoid; box-shadow: none; border: 1px solid #ddd; padding: 12px; }
  .wp-ug-view { grid-template-columns: minmax(0, 1fr) 280px; gap: 12px; }
}
</style>
