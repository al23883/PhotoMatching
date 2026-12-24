<template>
  <!-- bare: inside the questionnaire's Shirt Details section, which gives it its heading and frame -->
  <q-card :flat="bare" :class="bare ? 'wp-sd-bare' : 'wp-ob-card wp-ob-card--framed'">
    <q-card-section v-if="!bare" class="wp-ob-head">
      <span class="wp-sec-icon q-mr-md"><q-icon name="checkroom" /></span>
      <div>
        <div class="wp-ob-title">Shirt Details</div>
        <div class="wp-ob-sub">Pick what you know — the rest is read from the photos. You can change any of it later.</div>
      </div>
    </q-card-section>

    <q-card-section :class="bare ? 'wp-sd-body' : 'q-pt-none'">
      <!-- The team and its kit. Club or national team decides which list the team dropdown offers. -->
      <div class="wp-sd-group">
        <div class="wp-sd-group-head">
          <span class="wp-sd-group-title"><q-icon name="shield" />Team &amp; Kit</span>
          <q-btn-toggle v-model="form.isCountry" no-caps unelevated toggle-color="primary" color="transparent" text-color="grey-8"
            class="wp-sd-type" :options="TEAM_TYPES" @update:model-value="clubOrCountryChanged" />
        </div>
        <div class="row q-col-gutter-md">
          <q-select class="col-12 col-md-8 wp-field wp-required" outlined hide-bottom-space v-model="form.club" :label="form.isCountry ? 'Country' : 'Club'"
            :error="v.error('club')" :error-message="v.message('club')" @blur="v.touch('club')" @update:model-value="v.touch('club')"
            use-input input-debounce="0" :options="clubOptions" @filter="filterClubs"
            new-value-mode="add-unique" fill-input hide-selected clearable autofocus>
            <template #prepend><ClubSwatch v-if="form.club" :club="form.club" /><q-icon v-else name="search" size="20px" /></template>
            <template #option="scope">
              <q-item v-bind="scope.itemProps">
                <q-item-section avatar style="min-width: 0"><ClubSwatch :club="scope.opt" /></q-item-section>
                <q-item-section>{{ scope.opt }}</q-item-section>
              </q-item>
            </template>
          </q-select>
          <q-select class="col-12 col-sm-6 col-md-4 wp-field wp-required" outlined hide-bottom-space v-model="form.season" label="Season"
            :error="v.error('season')" :error-message="v.message('season')" @blur="v.touch('season')" @update:model-value="v.touch('season')"
            :options="seasons" clearable options-dense />
          <q-select class="col-12 col-sm-6 col-md-4 wp-field wp-required" outlined hide-bottom-space v-model="form.kitType" label="Kit"
            :error="v.error('kitType')" :error-message="v.message('kitType')" @blur="v.touch('kitType')" @update:model-value="v.touch('kitType')"
            :options="lookups.kitTypes" clearable />
          <q-select class="col-12 col-sm-6 col-md-4 wp-field wp-required" outlined hide-bottom-space v-model="form.manufacturer" label="Manufacturer"
            :error="v.error('manufacturer')" :error-message="v.message('manufacturer')" @blur="v.touch('manufacturer')" @update:model-value="v.touch('manufacturer')"
            use-input input-debounce="0" :options="mfrOptions" @filter="filterMfr"
            new-value-mode="add-unique" fill-input hide-selected clearable />
          <q-select class="col-12 col-sm-6 col-md-4 wp-field wp-required" outlined hide-bottom-space v-model="form.sleeveLength" label="Sleeves"
            :error="v.error('sleeveLength')" :error-message="v.message('sleeveLength')" @blur="v.touch('sleeveLength')" @update:model-value="v.touch('sleeveLength')"
            :options="sleeveOptions" emit-value map-options clearable />
        </div>
      </div>

      <!-- The player, and the name printed on the back -->
      <div class="wp-sd-group">
        <div class="wp-sd-group-head">
          <span class="wp-sd-group-title"><q-icon name="person" />Player</span>
        </div>
        <div class="row q-col-gutter-md">
          <q-input class="col-12 col-sm-8 col-md-5 wp-field wp-required" outlined hide-bottom-space v-model="form.playerName" label="Player" maxlength="100"
            :error="v.error('playerName')" :error-message="v.message('playerName')" @blur="v.touch('playerName')" />
          <q-input class="col-12 col-sm-4 col-md-2 wp-field wp-required" outlined hide-bottom-space v-model="form.squadNumber" label="No." maxlength="3" inputmode="numeric"
            :error="v.error('squadNumber')" :error-message="v.message('squadNumber')" @blur="v.touch('squadNumber')" />
          <div class="col-12 col-md-5">
            <q-input class="wp-field wp-required" outlined hide-bottom-space v-model="form.nameOnBack" label="Nameset" maxlength="60" input-class="text-uppercase"
                     :error="v.error('nameOnBack')" :error-message="v.message('nameOnBack')" @blur="namesetLeft">
              <template v-if="nameAuto && form.nameOnBack" #append>
                <q-badge outline color="grey-7" label="Auto" class="wp-sd-auto">
                  <q-tooltip max-width="240px">Worked out from the player’s name: change it if the shirt says something else</q-tooltip>
                </q-badge>
              </template>
            </q-input>
            <!-- Other ways the name could be printed (a spaced double-barrel, or the plain surname) -->
            <div v-if="otherNamesets.length" class="wp-ns-chips">
              <span class="text-caption text-grey-7">Or:</span>
              <q-chip v-for="s in otherNamesets" :key="s" dense clickable outline color="primary" icon="badge" @click="pickNameset(s)">{{ s }}</q-chip>
            </div>
          </div>
        </div>
      </div>

      <!-- What the AI should look for: required, and what every check is based on -->
      <div class="wp-sd-group">
        <AiLookFor v-model="form.notes" :error="v.error('notes')" :error-message="v.message('notes')" :analysed="shirt?.fingerprintStatus === 'Ready'"
          @blur="v.touch('notes')" />
      </div>

      <!-- Optional -->
      <div class="wp-sd-group">
        <div class="wp-sd-group-head">
          <span class="wp-sd-group-title"><q-icon name="edit_note" />Title</span>
        </div>
        <div class="row q-col-gutter-md">
          <q-input class="col-12 wp-field" outlined v-model="form.title" label="Title" maxlength="200"
            :error="v.error('title')" :error-message="v.message('title')" @blur="v.touch('title')"
            :placeholder="autoTitle" stack-label hint="Leave blank to use the one built from the details" />
        </div>
      </div>
    </q-card-section>
  </q-card>
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import { namesetSuggestions, capitalNameset } from '../../utils/nameset.js'
import { api } from '../../services/api.js'
import { seasons } from '../../utils/lib.js'
import { lookups, clubOrCountryOptions } from '../../stores/lookups.js'
import { useValidation, required, maxLength, pattern } from '../../composables/validation.js'
import { SHIRT_REQUIRED, missingDetails } from '../../constants/shirtDetails.js'
import ClubSwatch from '../ClubSwatch.vue'
import AiLookFor from '../AiLookFor.vue'

// shirt: the saved shirt when coming back to this step, or null for a brand-new one.
const props = defineProps({ shirt: { type: Object, default: null }, bare: Boolean })

const blank = () => ({ title: '', club: '', isCountry: false, season: '', kitType: '', manufacturer: '', playerName: '',
  squadNumber: '', nameOnBack: '', notes: '', sleeveLength: null })
const fromShirt = (s) => ({ title: s.title, club: s.club, isCountry: !!s.isCountry, season: s.season, kitType: s.kitType,
  manufacturer: s.manufacturer, playerName: s.playerName, squadNumber: s.squadNumber, nameOnBack: capitalNameset(s.nameOnBack),
  notes: s.notes || '', sleeveLength: s.sleeveLength || null })
const form = ref(props.shirt ? fromShirt(props.shirt) : blank())
let savedJson = JSON.stringify(form.value)
watch(() => props.shirt, (s) => { if (s) { form.value = fromShirt(s); savedJson = JSON.stringify(form.value) } })

// The required details (shirtDetails.js) must be filled in. Every text field must also fit the database's column size,
// and the squad number must be a number.
const v = useValidation(() => form.value, () => ({
  club: [required(form.value.isCountry ? 'Country' : 'Club'), maxLength(100, form.value.isCountry ? 'Country' : 'Club')],
  season: [required('Season')],
  kitType: [required('Kit')],
  playerName: [required('Player'), maxLength(100, 'Player')],
  squadNumber: [required('No.', 'Number is required'), pattern(/^\d{1,3}$/, 'Enter the number only, e.g. 7')],
  sleeveLength: [required('Sleeves')],
  manufacturer: [required('Manufacturer'), maxLength(60, 'Manufacturer')],
  nameOnBack: [required('Nameset'), maxLength(60, 'Nameset')],
  notes: [required('What the AI should look for', 'Tell the AI what to look for: every check is based on it')],
  title: [maxLength(200, 'Title')],
}))

// The nameset follows the player's name (John Smith -> Smith) until it's typed over: once it differs from what was
// worked out, it's left alone. Other likely forms (Smith Rowe as well as Rowe) are offered as chips.
const nameAuto = ref(false)
watch(() => form.value.playerName, (name, old) => {
  const before = namesetSuggestions(old)[0] || ''
  const cur = capitalNameset(form.value.nameOnBack) || ''
  if (cur && cur !== before) return
  form.value.nameOnBack = namesetSuggestions(name)[0] || ''
  nameAuto.value = !!form.value.nameOnBack
})
watch(() => form.value.nameOnBack, (v) => { if (capitalNameset(v) !== (namesetSuggestions(form.value.playerName)[0] || '')) nameAuto.value = false })
const otherNamesets = computed(() => namesetSuggestions(form.value.playerName).filter((s) => s !== capitalNameset(form.value.nameOnBack)))
// Always in capitals, as printed on the shirt. It shows that way while typing; the text itself is changed on leaving the
// field, so the cursor doesn't jump when correcting a letter in the middle.
function namesetLeft() { form.value.nameOnBack = capitalNameset(form.value.nameOnBack); v.touch('nameOnBack') }
function pickNameset(s) { form.value.nameOnBack = s; nameAuto.value = false }

const sleeveOptions = [{ value: 'Long', label: 'Long-Sleeved' }, { value: 'Short', label: 'Short-Sleeved' }]
const TEAM_TYPES = [{ label: 'Club', value: false, icon: 'shield' }, { label: 'National Team', value: true, icon: 'flag' }]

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
  const payload = { ...form.value, nameOnBack: capitalNameset(form.value.nameOnBack), title: form.value.title?.trim() || autoTitle.value || 'Untitled Shirt' }
  if (props.shirt) {
    const sent = JSON.stringify(form.value)
    if (sent !== savedJson) await api.put(`/api/shirts/${props.shirt.id}`, payload)
    savedJson = sent
    report(form.value)
    return props.shirt.id
  }
  const { id } = await api.post('/api/shirts', payload)
  savedJson = JSON.stringify(form.value)
  return id
}
// The fields the grading pre-checks need; the stepper shows how many are filled in, live.
const emit = defineEmits(['status'])
function report(f) {
  const missing = missingDetails(f)
  emit('status', { missing, required: SHIRT_REQUIRED.length, invalid: !v.valid.value, dirty: JSON.stringify(f) !== savedJson })
}
watch(form, report, { deep: true, immediate: true })
// validate: shows every field's error (Next calls it) and returns whether the details can be saved.
defineExpose({ submit, validate: v.validate })
</script>

<style scoped>
.wp-sd-bare { background: transparent; border: 0; border-radius: 0; box-shadow: none; }
.wp-sd-body { padding: 20px; }
.wp-ns-chips { display: flex; align-items: center; flex-wrap: wrap; gap: 2px 4px; margin-top: 4px; }
.wp-sd-group + .wp-sd-group { margin-top: 24px; }
.wp-sd-group-head { display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap; margin-bottom: 12px; }
.wp-sd-group-title { display: inline-flex; align-items: center; gap: 8px; font-size: 12px; font-weight: 700; letter-spacing: 0.08em;
  text-transform: uppercase; color: var(--wp-muted); }
.wp-sd-group-title .q-icon { font-size: 18px; color: var(--q-primary); }
.wp-sd-type { border: 1px solid var(--wp-line-strong); border-radius: 10px; overflow: hidden; }
.wp-sd-type :deep(.q-btn) { border-radius: 0; padding: 6px 18px; font-weight: 600; }
.wp-sd-type :deep(.q-btn + .q-btn) { border-left: 1px solid var(--wp-line-strong); }
.wp-sd-auto { font-size: 11px; }
</style>
