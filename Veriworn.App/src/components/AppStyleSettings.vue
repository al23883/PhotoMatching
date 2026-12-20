<template>
  <!--
    App Style: how the company's buttons, setup stepper and menu look. Every change shows at once, in the samples here and
    on the page itself (its header and buttons); nobody else sees it until it's saved.
  -->
  <div class="wp-as">
    <q-card>
      <q-card-section>
        <div class="wp-as-title"><q-icon name="smart_button" />Buttons</div>
        <div class="wp-as-sample">
          <q-btn color="primary" unelevated icon="add" label="New Shirt" />
          <q-btn color="primary" unelevated icon-right="arrow_forward" label="Continue" />
          <q-btn color="primary" outline icon="menu_book" label="Guide" />
          <q-btn color="primary" flat icon="edit_note" label="Edit" />
          <q-btn color="negative" outline icon="delete" label="Delete" />
        </div>
        <div class="wp-as-fields">
          <StyleChoice v-for="f in fields.buttons" :key="f.key" v-model="style.buttons[f.key]" :label="f.label" :options="styleOptions.buttons[f.key]" :disable="!canManage" />
          <StyleColour v-model="style.buttons.color" label="Colour" :company="company" :disable="!canManage" />
        </div>
      </q-card-section>
    </q-card>

    <q-card>
      <q-card-section>
        <div class="wp-as-title"><q-icon name="linear_scale" />Stepper</div>
        <div class="wp-as-sample wp-as-sample--wide"><OnboardingStepper v-model="sampleStep" :steps="sampleSteps" /></div>
        <div class="wp-as-fields">
          <StyleChoice v-for="f in fields.stepper" :key="f.key" v-model="style.stepper[f.key]" :label="f.label" :options="styleOptions.stepper[f.key]" :disable="!canManage" />
          <StyleColour v-model="style.stepper.color" label="Colour" :company="company" :disable="!canManage" />
          <div>
            <div class="wp-as-label">Show</div>
            <q-toggle v-model="style.stepper.numbers" label="“Step 1” above the name" :disable="!canManage" />
            <q-toggle v-model="style.stepper.hints" label="Status under the name" :disable="!canManage" />
          </div>
        </div>
      </q-card-section>
    </q-card>

    <q-card>
      <q-card-section>
        <div class="wp-as-title"><q-icon name="menu" />Menu</div>
        <div class="wp-as-menu">
          <q-tabs v-model="sampleTab" shrink inline-label class="wp-tabs" active-color="white">
            <q-tab name="shirts" icon="checkroom" label="Shirts" />
            <q-tab name="libraries" icon="photo_library" label="Photo Libraries" />
            <q-tab name="results" icon="fact_check" label="Results" />
            <q-tab name="settings" icon="tune" label="Settings" />
          </q-tabs>
        </div>
        <div class="wp-as-fields">
          <StyleChoice v-for="f in fields.menu" :key="f.key" v-model="style.menu[f.key]" :label="f.label" :options="styleOptions.menu[f.key]" :disable="!canManage" />
          <StyleColour v-model="style.menu.color" label="Highlight Colour" :company="company" :disable="!canManage" />
          <div>
            <div class="wp-as-label">Show</div>
            <q-toggle v-model="style.menu.icons" label="Icons" :disable="!canManage" />
          </div>
        </div>
        <div class="text-caption text-grey-7 q-mt-md">The bar itself is your secondary colour, set in Logo &amp; Colours.</div>
      </q-card-section>
    </q-card>

    <div v-if="canManage" class="wp-as-save">
      <span v-if="changed" class="text-caption">Not saved yet. Only you can see this preview.</span>
      <q-space />
      <q-btn flat no-caps icon="restart_alt" label="Standard Look" color="grey-8" :disable="isStandard" @click="style = appStyle()" />
      <q-btn flat no-caps icon="undo" label="Undo Changes" color="grey-8" :disable="!changed" @click="style = appStyle(company.appStyle)" />
      <q-btn color="primary" unelevated icon="save" label="Save Style" :disable="!changed" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<script setup>
import { ref, computed, watch, onBeforeUnmount } from 'vue'
import { useQuasar } from 'quasar'
import { api } from '../services/api.js'
import { currentCompany, refreshMe } from '../stores/auth.js'
import { appStyle, styleOptions } from '../utils/appStyle.js'
import { applyAppColours } from '../utils/appTheme.js'
import OnboardingStepper from './OnboardingStepper.vue'
import StyleChoice from './StyleChoice.vue'
import StyleColour from './StyleColour.vue'

// company: its settings. The model is the style being edited, kept by the page so it survives a look at another tab.
const props = defineProps({ company: { type: Object, required: true }, canManage: Boolean })
const emit = defineEmits(['saved'])
const style = defineModel({ type: Object, required: true })
const $q = useQuasar()

const fields = {
  buttons: [{ key: 'shape', label: 'Shape' }, { key: 'fill', label: 'Main Buttons' }, { key: 'text', label: 'Lettering' }],
  stepper: [{ key: 'layout', label: 'Layout' }, { key: 'marker', label: 'Number Shape' }, { key: 'line', label: 'Line Between Steps' }],
  menu: [{ key: 'active', label: 'Open Page' }, { key: 'text', label: 'Lettering' }],
}
const sampleStep = ref('photos')
const sampleTab = ref('shirts')
const sampleSteps = [
  { key: 'details', label: 'Shirt Details', done: true, hint: 'All answered' },
  { key: 'photos', label: 'Shirt Photos', hint: '2 photos' },
  { key: 'images', label: 'Library Images', attention: true, hint: 'Choose photos' },
  { key: 'result', label: 'Results', locked: true, lockedHint: 'Start an analysis first' },
]

const same = (a, b) => JSON.stringify(a) === JSON.stringify(b)
const changed = computed(() => !same(style.value, appStyle(props.company.appStyle)))
const isStandard = computed(() => same(style.value, appStyle()))

// The page wears the draft while this is open, and goes back to what's saved afterwards.
watch(style, (s) => applyAppColours({ ...props.company, appStyle: s }), { deep: true, immediate: true })
onBeforeUnmount(() => applyAppColours(currentCompany()))

const saving = ref(false)
async function save() {
  saving.value = true
  try {
    emit('saved', await api.put('/api/settings/app-style', { appStyle: isStandard.value ? null : style.value }))
    await refreshMe()
    $q.notify({ type: 'positive', icon: 'check', message: 'Style saved. Everyone in the company sees it the next time they open or refresh a page.' })
  } finally { saving.value = false }
}
</script>

<style scoped>
.wp-as { display: flex; flex-direction: column; gap: 20px; }
.wp-as-title { display: flex; align-items: center; gap: 8px; font: 700 20px/1.3 var(--wp-display); margin-bottom: 12px; }
.wp-as-title .q-icon { color: var(--q-primary); }
.wp-as-sample { display: flex; flex-wrap: wrap; align-items: center; gap: 10px; padding: 20px; margin-bottom: 18px; background: var(--wp-bg); border-radius: 10px; }
.wp-as-sample--wide { display: block; }
.wp-as-menu { display: flex; justify-content: center; height: 72px; margin-bottom: 18px; background: var(--wp-header); border-radius: 10px; overflow: hidden; }
.wp-as-menu .q-tabs { height: 72px; max-width: 100%; }
.wp-as-fields { display: grid; grid-template-columns: repeat(auto-fit, minmax(300px, 1fr)); gap: 18px 28px; }
.wp-as-fields :deep(.wp-as-label) { font-size: 13px; font-weight: 700; margin-bottom: 6px; }
.wp-as-save { position: sticky; bottom: 0; z-index: 5; display: flex; flex-wrap: wrap; align-items: center; gap: 8px; padding: 12px 16px; background: var(--wp-surface); border: 1px solid var(--wp-line-strong); border-radius: 12px; }
</style>
