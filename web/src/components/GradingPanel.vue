<template>
  <q-card>
    <q-card-section class="row items-center">
      <div>
        <div class="text-subtitle1 text-weight-medium row items-center">
          <span class="wp-sec-icon wp-sec-icon--sm q-mr-sm"><q-icon name="workspace_premium" /></span>Grading
        </div>
        <div class="text-caption text-grey-6">
          Answered by the person inspecting the shirt. The grade comes only from these answers and the photo-match rules.
        </div>
      </div>
      <q-space />
      <q-btn flat color="primary" icon="verified" label="Authentication Report" class="q-mr-sm" :to="`/shirts/${shirtId}/report`" />
      <q-btn color="primary" unelevated icon="save" label="Save Answers" :loading="saving" :disable="!data" @click="save" />
    </q-card-section>

    <q-card-section v-if="!data" class="text-grey-6">
      <q-spinner-dots color="primary" /> Loading…
    </q-card-section>

    <template v-else>
      <q-card-section class="q-pt-none row items-center q-gutter-sm">
        <div class="text-body2">Service bought:</div>
        <q-btn-toggle dense no-caps unelevated toggle-color="primary" v-model="form.answers.service"
                      :options="[{ label: 'Full authentication', value: 'Full' }, { label: 'Quick opinion (no grade, no COA)', value: 'QuickOpinion' }]" />
      </q-card-section>
      <!-- The result -->
      <q-card-section class="q-pt-none">
        <div class="wp-panel rounded-borders q-pa-md">
          <div class="row items-center q-gutter-md">
            <div class="wp-grade" :class="gradeClass">{{ result.grade ?? '—' }}</div>
            <div class="col">
              <div class="text-subtitle1 text-weight-medium">
                {{ isQuick ? `Quick opinion · ${quickLabel}` : result.grade ? `Grade ${result.grade} · ${result.gradeName}` : 'Not graded yet' }}<span v-if="signatureLabel" class="text-grey-7"> · Signature: {{ signatureLabel }}</span>
                <q-badge v-if="result.passed != null" :color="result.passed ? 'positive' : 'negative'" class="q-ml-sm">
                  {{ result.passed ? 'Passed' : 'Not passed' }}
                </q-badge>
                <q-badge v-if="result.needsReview" color="warning" text-color="black" class="q-ml-sm" icon="flag">Human review</q-badge>
              </div>
              <div class="text-body2 q-mt-xs">{{ result.summary }}</div>
              <div v-if="!isQuick" class="text-caption text-grey-6 q-mt-xs">
                Photo match: {{ result.photoMatch }}<span v-if="result.matchedGame"> · {{ result.matchedGame }}</span>
              </div>
            </div>
          </div>
          <div v-if="dirty" class="text-caption text-warning q-mt-sm"><q-icon name="info" /> Unsaved changes: save to recalculate.</div>
          <ul v-if="result.reviewReasons.length" class="q-mt-sm q-mb-none text-body2">
            <li v-for="(r, i) in result.reviewReasons" :key="'r' + i"><q-icon name="flag" color="warning" /> {{ r }}</li>
          </ul>
          <div v-if="result.missing.length" class="text-caption text-grey-6 q-mt-sm">Still to answer: {{ result.missing.join(' · ') }}</div>
          <q-expansion-item dense dense-toggle switch-toggle-side label="How this grade was reached" class="q-mt-sm text-caption">
            <ul class="q-my-xs">
              <li v-for="(s, i) in result.steps" :key="'s' + i">{{ s }}</li>
              <li v-for="(c, i) in result.caps" :key="'c' + i" class="text-grey-6">{{ c }}</li>
            </ul>
          </q-expansion-item>
        </div>
      </q-card-section>

      <q-card-section v-if="isQuick" class="row q-col-gutter-lg">
        <div class="col-12 col-md-6">
          <div class="text-overline text-grey-6">Quick opinion (photos of the shirt only; no match photos)</div>
          <div class="row items-center no-wrap q-mb-xs">
            <div class="col text-body2">Is the shirt the correct player-spec version for the claimed player and season?</div>
          </div>
          <q-btn-toggle dense no-caps unelevated toggle-color="primary" v-model="form.answers.quickOpinion"
                        :options="[{ label: 'Consistent with player spec', value: 'ConsistentWithPlayerSpec' }, { label: 'Concerns found', value: 'ConcernsFound' }]" />
          <TextList v-if="form.answers.quickOpinion === 'ConcernsFound'" class="q-mt-sm" v-model="form.answers.quickOpinionConcerns"
                    label="Concerns found" hint="One per line. Each becomes a line of the written opinion." />
          <q-input class="q-mt-sm" dense outlined v-model="form.answers.size" label="Size on label" maxlength="20" style="max-width: 200px" />
        </div>
        <div class="col-12 col-md-6"><SignatureAnswers v-model="form.answers" /></div>
      </q-card-section>

      <q-card-section v-else class="row q-col-gutter-lg">
        <!-- Photos -->
        <div class="col-12 col-md-6">
          <div class="text-overline text-grey-6">Photo match</div>
          <q-select dense outlined v-model="form.runId" :options="runOptions" emit-value map-options label="Run whose photos are graded"
                    :hint="data.runs.length ? '' : 'No completed run yet: the grade is set without a photo match.'" />
          <q-select dense outlined class="q-mt-sm" v-model="form.answers.declaredGame" :options="gameOptions" emit-value map-options clearable
                    label="Game the customer declared (optional)" />
          <div class="row q-col-gutter-sm q-mt-none">
            <q-input class="col-4" dense outlined v-model="form.answers.size" label="Size on label" maxlength="20" />
            <q-input class="col-8" dense outlined v-model="form.answers.competition" label="Competition (e.g. Premier League)" maxlength="100" />
          </div>
          <q-toggle class="q-mt-sm" v-model="form.patternVaries" label="The kit's pattern falls differently on every shirt" />
          <div class="text-caption text-grey-6">Pattern features only count as unique when it does (e.g. camouflage or sublimated designs).</div>
          <q-list dense bordered separator class="rounded-borders q-mt-sm" v-if="data.games.length">
            <q-item v-for="g in data.games" :key="g.game">
              <q-item-section>
                <q-item-label>{{ g.game }}</q-item-label>
                <q-item-label caption>{{ levelLabel(g.level) }} · {{ g.photosCombined }} matching photo{{ g.photosCombined === 1 ? '' : 's' }} ·
                  {{ g.distinctiveAgreements }} unique feature{{ g.distinctiveAgreements === 1 ? '' : 's' }} ({{ g.nonMudAgreements }} not mud)
                  <span v-if="!g.confirmed" class="text-warning"> · game/date not confirmed</span></q-item-label>
              </q-item-section>
              <q-item-section side><q-icon name="help_outline" size="18px"><q-tooltip max-width="360px" class="pre-wrap">{{ g.explanation }}</q-tooltip></q-icon></q-item-section>
            </q-item>
          </q-list>
        </div>

        <!-- Pre-checks -->
        <div class="col-12 col-md-6">
          <div class="text-overline text-grey-6">Pre-checks (any No goes to human review)</div>
          <div v-for="pc in PRE_CHECKS" :key="pc.value" class="row items-center no-wrap q-mb-xs">
            <div class="col text-body2">{{ pc.label }}</div>
            <q-btn-toggle dense no-caps unelevated toggle-color="primary" size="sm" v-model="form.answers.preChecks[pc.value]" :options="YNC" />
          </div>
        </div>

        <!-- Condition -->
        <div class="col-12 col-md-6">
          <div class="text-overline text-grey-6">Condition (from the physical inspection)</div>
          <div class="row items-center no-wrap q-mb-xs">
            <div class="col text-body2">Has the shirt been washed?</div>
            <q-btn-toggle dense no-caps unelevated toggle-color="primary" size="sm" v-model="form.answers.washed" :options="[{ label: 'Yes', value: true }, { label: 'No', value: false }]" />
          </div>
          <div class="row items-center no-wrap q-mb-xs">
            <div class="col text-body2">Wear seen</div>
            <q-btn-toggle dense no-caps unelevated toggle-color="primary" size="sm" v-model="form.answers.wear"
                          :options="[{ label: 'None', value: 'None' }, { label: 'Signs of wear', value: 'SignsOfWear' }, { label: 'Clear match wear', value: 'ClearMatchWear' }]" />
          </div>
          <div class="row items-center no-wrap q-mb-xs">
            <div class="col text-body2">Genuine shirt with correct details</div>
            <q-btn-toggle dense no-caps unelevated toggle-color="primary" size="sm" v-model="form.answers.genuine" :options="YNC" />
          </div>
          <div class="row items-center no-wrap q-mb-xs">
            <div class="col text-body2">Confirmed player spec, correct for player and season</div>
            <q-btn-toggle dense no-caps unelevated toggle-color="primary" size="sm" v-model="form.answers.playerSpec" :options="YNC" />
          </div>
          <TextList class="q-mt-sm" v-model="form.answers.alterations" label="Alterations after the match"
                    hint="Replaced patch, reprinted name or number, repaired seam. Always disclosed; rules out 10★ and 10." />
          <TextList class="q-mt-sm" v-model="form.answers.inconsistencies" label="Other details that don't fit"
                    hint="Anything not covered by the pre-checks that doesn't fit the claimed season, game or player." />
        </div>

        <!-- Provenance -->
        <div class="col-12 col-md-6">
          <div class="text-overline text-grey-6">Provenance (a customer's word is not provenance)</div>
          <q-select dense outlined v-model="form.answers.provenanceDocuments" :options="DOCUMENTS" emit-value map-options multiple use-chips
                    label="Documents supplied" />
          <q-toggle class="q-mt-sm" v-model="form.answers.provenanceLinksGame" label="The documents link the shirt to a specific game" />
          <q-input v-if="form.answers.provenanceLinksGame" dense outlined v-model="form.answers.provenanceGame" label="That game (Home v Away)" />
          <div class="row items-center no-wrap q-mt-sm">
            <div class="col text-body2">The provenance fits the evidence</div>
            <q-btn-toggle dense no-caps unelevated toggle-color="primary" size="sm" v-model="form.answers.provenanceFitsEvidence" :options="YNC" clearable />
          </div>
          <q-input dense outlined class="q-mt-sm" v-model="form.answers.provenanceNotes" type="textarea" autogrow label="Provenance notes" />
        </div>
        <div class="col-12 col-md-6"><SignatureAnswers v-model="form.answers" /></div>
      </q-card-section>

      <q-card-section v-if="data.updatedUtc" class="q-pt-none text-caption text-grey-6">
        Last saved {{ fmtDate(data.updatedUtc) }}<span v-if="data.updatedBy"> by {{ data.updatedBy }}</span>
      </q-card-section>
    </template>
  </q-card>
</template>

<script setup>
import { ref, computed, watch, onMounted } from 'vue'
import { useQuasar } from 'quasar'
import { api, fmtDate } from '../lib.js'
import TextList from './TextList.vue'
import SignatureAnswers, { signatureLabelOf } from './SignatureAnswers.vue'

const props = defineProps({ shirtId: { type: Number, required: true } })
const $q = useQuasar()

const YNC = [{ label: 'Yes', value: 'Yes' }, { label: 'No', value: 'No' }, { label: 'Can’t tell', value: 'CantTell' }]
const PRE_CHECKS = [
  { value: 'ClubOrCountry', label: 'Matches the declared club or country' },
  { value: 'SeasonAndKit', label: 'Matches the declared season and kit' },
  { value: 'ManufacturerAndDesign', label: 'Manufacturer and design correct for the season' },
  { value: 'SleeveLength', label: 'Sleeve length matches the declared game photos' },
  { value: 'NameAndNumber', label: 'Name and number match the declared player' },
  { value: 'CompetitionPatches', label: 'Competition patches correct for competition and date' },
  { value: 'OneOffPrints', label: 'One-off prints correct for the date' },
]
const DOCUMENTS = [
  { value: 'Letter', label: 'Letter' },
  { value: 'SignedStatement', label: 'Signed statement' },
  { value: 'ClubOrKitStaffRecord', label: 'Club or kit-staff record' },
  { value: 'AuctionRecordWithHistory', label: 'Auction record with history' },
  { value: 'PhotoOfPlayerWithShirt', label: 'Photo of the player with the shirt' },
]
const LEVELS = { Full: 'Photo-matched (3 photos)', SinglePhoto: 'Single photo match', Contradicted: 'Contradicted', None: 'No match' }
const levelLabel = (l) => LEVELS[l] || l

const data = ref(null)
const form = ref(null)
const saving = ref(false)
const savedJson = ref('')

const result = computed(() => data.value.result)
const isQuick = computed(() => form.value?.answers.service === 'QuickOpinion')
const quickLabel = computed(() => ({ ConsistentWithPlayerSpec: 'Consistent with player spec', ConcernsFound: 'Concerns found' }[form.value?.answers.quickOpinion] || 'not given yet'))
const signatureLabel = computed(() => form.value ? signatureLabelOf(form.value.answers) : '')
const dirty = computed(() => form.value && JSON.stringify(form.value) !== savedJson.value)
const runOptions = computed(() => [
  { label: 'Latest completed run', value: null },
  ...data.value.runs.map((r) => ({ label: `Report #${r.id} · ${r.libraryName} · ${fmtDate(r.createdUtc)}`, value: r.id })),
])
const gameOptions = computed(() => data.value.games.map((g) => ({ label: g.game, value: g.game })))
const gradeClass = computed(() => result.value.passed == null ? 'wp-grade--none' : result.value.passed ? 'wp-grade--pass' : 'wp-grade--fail')

function fill(d) {
  data.value = d
  const a = d.answers
  form.value = {
    runId: d.runId,
    patternVaries: d.patternVaries,
    answers: {
      preChecks: { ...(a.preChecks || {}) },
      washed: a.washed ?? null,
      provenanceDocuments: [...(a.provenanceDocuments || [])],
      provenanceLinksGame: !!a.provenanceLinksGame,
      provenanceGame: a.provenanceGame ?? '',
      provenanceFitsEvidence: a.provenanceFitsEvidence ?? null,
      provenanceNotes: a.provenanceNotes ?? '',
      alterations: [...(a.alterations || [])],
      wear: a.wear ?? null,
      playerSpec: a.playerSpec ?? null,
      genuine: a.genuine ?? null,
      inconsistencies: [...(a.inconsistencies || [])],
      declaredGame: a.declaredGame ?? null,
      signed: !!a.signed,
      service: a.service || 'Full',
      signatureAddOn: !!a.signatureAddOn,
      signatureResult: a.signatureResult ?? null,
      signatureAuthenticator: a.signatureAuthenticator ?? '',
      quickOpinion: a.quickOpinion ?? null,
      quickOpinionConcerns: [...(a.quickOpinionConcerns || [])],
      size: a.size ?? '',
      competition: a.competition ?? '',
    },
  }
  savedJson.value = JSON.stringify(form.value)
}

async function load() { fill(await api.get(`/api/shirts/${props.shirtId}/grading`)) }

async function save() {
  saving.value = true
  try {
    fill(await api.put(`/api/shirts/${props.shirtId}/grading`, form.value))
    $q.notify({ color: 'positive', icon: 'check', message: result.value.grade ? `Saved: grade ${result.value.grade}` : 'Saved' })
  } finally { saving.value = false }
}

onMounted(load)
watch(() => props.shirtId, load)
defineExpose({ reload: load })
</script>

<style scoped>
.wp-grade { min-width: 72px; height: 72px; border-radius: 12px; display: flex; align-items: center; justify-content: center;
  font-family: 'Barlow Condensed', sans-serif; font-weight: 800; font-size: 38px; padding: 0 10px; }
.wp-grade--pass { background: var(--wp-emerald, #0F7A52); color: #fff; }
.wp-grade--fail { background: #B3261E; color: #fff; }
.wp-grade--none { background: rgba(0, 0, 0, .06); color: #5E6B64; }
</style>
