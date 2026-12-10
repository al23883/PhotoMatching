<template>
  <q-card class="wp-ob-card wp-ob-card--framed">
    <q-card-section class="wp-ob-head">
      <span class="wp-sec-icon q-mr-md"><q-icon name="checkroom" /></span>
      <div>
        <div class="wp-ob-title">Shirt Details</div>
        <div class="wp-ob-sub">Pick what you know — the rest is read from the photos. You can change any of it later.</div>
      </div>
    </q-card-section>

    <q-card-section class="q-pt-none">
      <!-- Club or national team: drives which list the dropdown below offers -->
      <q-checkbox v-model="form.isCountry" color="primary" class="q-mb-sm"
        label="This is a national team (country) shirt" @update:model-value="clubOrCountryChanged" />
      <div class="row q-col-gutter-md">
        <q-select class="col-12 col-sm-6 wp-field" outlined v-model="form.club" :label="form.isCountry ? 'Country' : 'Club'"
          use-input input-debounce="0" :options="clubOptions" @filter="filterClubs"
          new-value-mode="add-unique" fill-input hide-selected clearable autofocus
          :hint="form.isCountry ? 'Type to search the national teams' : 'Type to search or add your own'">
          <template #prepend><ClubSwatch v-if="form.club" :club="form.club" /></template>
          <template #option="scope">
            <q-item v-bind="scope.itemProps">
              <q-item-section avatar style="min-width: 0"><ClubSwatch :club="scope.opt" /></q-item-section>
              <q-item-section>{{ scope.opt }}</q-item-section>
            </q-item>
          </template>
        </q-select>
        <q-select class="col-12 col-sm-6 wp-field" outlined v-model="form.season" label="Season"
          :options="seasons" clearable options-dense />
        <q-select class="col-12 col-sm-6 wp-field" outlined v-model="form.kitType" label="Kit"
          :options="lookups.kitTypes" clearable />
        <q-select class="col-12 col-sm-6 wp-field" outlined v-model="form.manufacturer" label="Manufacturer"
          use-input input-debounce="0" :options="mfrOptions" @filter="filterMfr"
          new-value-mode="add-unique" fill-input hide-selected clearable />
        <q-select class="col-12 col-sm-6 wp-field" outlined v-model="form.sleeveLength" label="Sleeves"
          :options="sleeveOptions" emit-value map-options clearable />
        <q-input class="col-12 col-sm-6 wp-field" outlined v-model="form.playerName" label="Player" />
        <q-input class="col-12 col-sm-6 wp-field" outlined v-model="form.squadNumber" label="No." />
        <q-input class="col-12 col-sm-6 wp-field" outlined v-model="form.nameOnBack" label="Nameset" />
        <q-input class="col-12 col-sm-6 wp-field" outlined v-model="form.title" label="Title"
        :placeholder="autoTitle" stack-label hint="Leave blank to use the title built from the details above" />
        <q-select class="col-12 col-sm-6 wp-field" outlined v-model="form.matchOn" :options="matchTargets"
        multiple emit-value map-options use-chips options-dense label="What Should The Analyser Match On?"
        hint="Optional — leave empty to weigh every kind of detail evenly">
        <template #selected-item="scope">
          <q-chip dense removable color="primary" text-color="white" class="wp-match-chip"
            @remove="scope.removeAtIndex(scope.index)">{{ scope.opt.label }}</q-chip>
        </template>
      </q-select>
      </div>

      <q-input class="wp-field q-mt-md" outlined v-model="form.notes" label="Notes / Provenance" type="textarea" autogrow />
    </q-card-section>
  </q-card>
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import { api, matchTargets, seasons } from '../../lib.js'
import { lookups, clubOrCountryOptions } from '../../lookups.js'
import ClubSwatch from '../ClubSwatch.vue'

// shirt: the saved shirt when coming back to this step, or null for a brand-new one.
const props = defineProps({ shirt: { type: Object, default: null } })

const blank = () => ({ title: '', club: '', isCountry: false, season: '', kitType: '', manufacturer: '', playerName: '',
  squadNumber: '', nameOnBack: '', notes: '', matchOn: [], sleeveLength: null })
const fromShirt = (s) => ({ title: s.title, club: s.club, isCountry: !!s.isCountry, season: s.season, kitType: s.kitType,
  manufacturer: s.manufacturer, playerName: s.playerName, squadNumber: s.squadNumber, nameOnBack: s.nameOnBack,
  notes: s.notes, matchOn: s.matchOn || [], sleeveLength: s.sleeveLength || null })
const form = ref(props.shirt ? fromShirt(props.shirt) : blank())
let savedJson = JSON.stringify(form.value)
watch(() => props.shirt, (s) => { if (s) { form.value = fromShirt(s); savedJson = JSON.stringify(form.value) } })

const sleeveOptions = [{ value: 'Short', label: 'Short-Sleeved' }, { value: 'Long', label: 'Long-Sleeved' }]

const clubOptions = ref([])
function filterClubs(val, update) {
  update(() => {
    const n = (val || '').toLowerCase()
    const all = clubOrCountryOptions(form.value.isCountry)
    clubOptions.value = n ? all.filter((c) => c.toLowerCase().includes(n)) : all
  })
}
// Switching between club and country clears a pick that isn't in the other list.
function clubOrCountryChanged(isCountry) {
  if (form.value.club && !clubOrCountryOptions(isCountry).includes(form.value.club)) form.value.club = ''
}
const mfrOptions = ref([])
function filterMfr(val, update) {
  update(() => {
    const n = (val || '').toLowerCase()
    mfrOptions.value = n ? lookups.manufacturers.filter((m) => m.toLowerCase().includes(n)) : lookups.manufacturers
  })
}

// A readable title assembled from the details, used when the user doesn't type one.
const autoTitle = computed(() => {
  const lead = [form.value.season, form.value.club, form.value.kitType].filter(Boolean).join(' ')
  const who = [form.value.playerName, form.value.squadNumber && `#${form.value.squadNumber}`].filter(Boolean).join(' ')
  return [lead, who].filter(Boolean).join(' — ')
})

// Creates the shirt (first time) or saves changes to it, and returns its id.
async function submit() {
  const payload = { ...form.value, title: form.value.title?.trim() || autoTitle.value || 'Untitled Shirt' }
  if (props.shirt) {
    if (JSON.stringify(form.value) !== savedJson) await api.put(`/api/shirts/${props.shirt.id}`, payload)
    savedJson = JSON.stringify(form.value)
    return props.shirt.id
  }
  const { id } = await api.post('/api/shirts', payload)
  savedJson = JSON.stringify(form.value)
  return id
}
// The fields the grading pre-checks need; the stepper shows how many are filled in, live.
const REQUIRED = [['club', 'club or country'], ['season', 'season'], ['kitType', 'kit'], ['playerName', 'player']]
const emit = defineEmits(['status'])
watch(form, (f) => {
  const missing = REQUIRED.filter(([k]) => !String(f[k] ?? '').trim()).map(([, label]) => label)
  emit('status', { missing, required: REQUIRED.length, dirty: JSON.stringify(f) !== savedJson })
}, { deep: true, immediate: true })
defineExpose({ submit })
</script>
