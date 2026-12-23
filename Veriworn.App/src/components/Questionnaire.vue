<template>
  <!--
    The inspection questionnaire as one flow, top to bottom: a numbered list of sections on the left (each ticks off
    as it is answered; click to open), and on the right only the section that's open, one question per row. The answers
    are the grading panel's form, edited in place, so they save and regrade exactly as before. In the setup, the
    shirt's details come first, as their own section (the details slot).
  -->
  <div class="wp-qn">
    <!-- Section list -->
    <nav class="wp-qn-nav">
      <div class="wp-qn-progress">
        <div class="wp-qn-progress-text"><b>{{ answered }}</b> of {{ required }} answered</div>
        <div class="wp-qn-bar"><div :style="{ width: `${required ? Math.round((answered / required) * 100) : 0}%` }" /></div>
      </div>
      <button v-for="(s, i) in sections" :key="s.key" type="button" class="wp-qn-link"
              :class="{ 'is-done': ticked[i], 'is-next': s.key === nextKey && openKey !== s.key, 'is-open': openKey === s.key, 'is-locked': locked(s.key) }"
              :aria-disabled="locked(s.key)" :aria-current="openKey === s.key ? 'step' : undefined" @click="jump(s.key)">
        <span class="wp-qn-num"><q-icon v-if="locked(s.key)" name="lock" size="13px" /><q-icon v-else-if="ticked[i]" name="check" size="14px" /><template v-else>{{ i + 1 }}</template></span>
        <q-icon :name="s.icon" class="wp-qn-link-icon" />
        <span class="wp-qn-link-text">
          <span class="wp-qn-link-title">{{ s.title }}</span>
        </span>
        <q-tooltip v-if="locked(s.key)">Finish {{ sections[blockIndex].title }} first</q-tooltip>
      </button>
      <q-btn v-if="nextKey" unelevated no-caps color="primary" icon-right="arrow_forward" label="Next unanswered"
             class="q-mt-sm wp-qn-nextbtn" @click="jump(nextKey)" />
    </nav>

    <!-- Sections -->
    <div class="wp-qn-body" :class="{ 'is-back': goingBack }">
      <!-- Who the shirt is being checked for (setup only) -->
      <section v-if="hasCustomer" :id="anchor('customer')" class="wp-qn-sect" v-show="openKey === 'customer'" :class="sc('customer')">
        <header class="wp-qn-head"><span class="wp-qn-num">{{ num('customer') }}</span><div><h3>Customer Details</h3>
          <p>Who the shirt is being checked for, and how to reach them.</p></div><q-btn v-if="help" flat round dense size="sm" icon="help_outline" color="grey-7" class="wp-qn-help" :aria-label="`Guide to ${sec('customer')?.title}`" @click.stop="help.open('customer')"><q-tooltip>Guide to this section</q-tooltip></q-btn></header>
        <slot name="customer" />
      </section>

      <!-- The shirt's details (setup only) -->
      <section v-if="hasDetails" :id="anchor('shirt')" class="wp-qn-sect" v-show="openKey === 'shirt'" :class="sc('shirt')">
        <header class="wp-qn-head"><span class="wp-qn-num">{{ num('shirt') }}</span><div><h3>Shirt Details</h3>
          <p>Pick what you know — the rest is read from the photos. You can change any of it later.</p></div><q-btn v-if="help" flat round dense size="sm" icon="help_outline" color="grey-7" class="wp-qn-help" :aria-label="`Guide to ${sec('shirt')?.title}`" @click.stop="help.open('shirt')"><q-tooltip>Guide to this section</q-tooltip></q-btn></header>
        <slot name="details" />
        <!-- About the shirt itself, so with its details (answers saved with the questionnaire) -->
        <div class="wp-qn-q wp-qn-q--first" :class="{ 'is-error': err('size') }">
          <div class="wp-qn-label"><q-icon name="straighten" class="wp-qn-icon" />Size on the label<span class="wp-qn-req">*</span><small>As printed on the shirt's size label, or Unknown if there's no label or it can't be read. Shown on the report.</small><small v-if="err('size')" class="wp-qn-err"><q-icon name="error" />Choose a size, or Unknown</small></div>
          <q-select outlined v-model="a.size" :options="sizeOptions(a.size)" placeholder="Choose a size" class="wp-qn-input" :error="err('size')" hide-bottom-space />
        </div>
        <div v-if="!quick && !sigOnly" class="wp-qn-q">
          <div class="wp-qn-label"><q-icon name="texture" class="wp-qn-icon" />The kit's pattern falls differently on every shirt<small>Camouflage or sublimated designs. Only then do pattern details count as unique.</small></div>
          <q-toggle v-model="form.patternVaries" />
        </div>
      </section>

      <!-- Quick opinion -->
      <template v-if="quick">
        <section :id="anchor('opinion')" class="wp-qn-sect" v-show="openKey === 'opinion'" :class="sc('opinion')">
          <header class="wp-qn-head"><span class="wp-qn-num">{{ num('opinion') }}</span><div><h3>Quick opinion</h3>
            <p>Photos of the shirt only. No match photos, no grade, no certificate.</p></div><q-btn v-if="help" flat round dense size="sm" icon="help_outline" color="grey-7" class="wp-qn-help" :aria-label="`Guide to ${sec('opinion')?.title}`" @click.stop="help.open('opinion')"><q-tooltip>Guide to this section</q-tooltip></q-btn></header>
          <div class="wp-qn-q is-stacked" :class="{ 'is-error': err('quickOpinion') }">
            <div class="wp-qn-label"><q-icon name="rate_review" class="wp-qn-icon" />Is the shirt the correct player-spec version for the claimed player and season?<span class="wp-qn-req">*</span><small v-if="err('quickOpinion')" class="wp-qn-err"><q-icon name="error" />Choose an opinion</small></div>
            <ChoiceTiles v-model="a.quickOpinion" :cols="2" :options="QUICK" />
          </div>
          <div v-if="a.quickOpinion === 'ConcernsFound'" class="wp-qn-q is-stacked">
            <TextList v-model="a.quickOpinionConcerns" label="Concerns found" hint="One per line. Each becomes a line of the written opinion." />
          </div>
          <div v-if="!hasDetails" class="wp-qn-q" :class="{ 'is-error': err('size') }">
            <div class="wp-qn-label"><q-icon name="straighten" class="wp-qn-icon" />Size on the label<span class="wp-qn-req">*</span><small>As printed on the shirt's size label, or Unknown if there's no label or it can't be read. Shown on the report.</small><small v-if="err('size')" class="wp-qn-err"><q-icon name="error" />Choose a size, or Unknown</small></div>
            <q-select outlined v-model="a.size" :options="sizeOptions(a.size)" placeholder="Choose a size" class="wp-qn-input" :error="err('size')" hide-bottom-space />
          </div>
        </section>
      </template>

      <template v-else-if="!sigOnly">
        <!-- Game details: the claim -->
        <section :id="anchor('claim')" class="wp-qn-sect" v-show="openKey === 'claim'" :class="sc('claim')">
          <header class="wp-qn-head"><span class="wp-qn-num">{{ num('claim') }}</span><div><h3>Game Details</h3>
            <p>What the customer says about the shirt, and which search results are graded.</p></div><q-btn v-if="help" flat round dense size="sm" icon="help_outline" color="grey-7" class="wp-qn-help" :aria-label="`Guide to ${sec('claim')?.title}`" @click.stop="help.open('claim')"><q-tooltip>Guide to this section</q-tooltip></q-btn></header>
          <div class="wp-qn-q" :class="{ 'is-yes': a.gameKnown === true, 'is-unsure': a.gameKnown === false, 'is-error': err('gameKnown') }">
            <div class="wp-qn-label"><q-icon name="help_outline" class="wp-qn-icon" />Do you know which game the shirt was worn in?<span class="wp-qn-req">*</span><small>If not, the shirt is still checked against every game in the results.</small><small v-if="err('gameKnown')" class="wp-qn-err"><q-icon name="error" />Choose Yes or No</small></div>
            <q-btn-toggle no-caps unelevated v-model="a.gameKnown" :options="GAME_KNOWN" class="wp-qn-ync" @update:model-value="gameKnownChanged" />
          </div>
          <div v-if="a.gameKnown" class="wp-qn-q" :class="{ 'is-error': err('declaredGame') }">
            <div class="wp-qn-label"><q-icon name="stadium" class="wp-qn-icon" />Game the customer declared<span class="wp-qn-req">*</span><small>Pick a game from the results, or type the one the customer named. If 2 or more of its photos contradict the shirt and no photo matches, the shirt fails.</small><small v-if="err('declaredGame')" class="wp-qn-err"><q-icon name="error" />Enter the game, or answer No above</small></div>
            <!-- Pick from the games in the results, or type one: the customer's claim can come before any analysis has run -->
            <q-select outlined v-model="a.declaredGame" :options="gameOptions" emit-value map-options clearable class="wp-qn-input" :error="err('declaredGame')" hide-bottom-space
                      use-input fill-input hide-selected input-debounce="0" new-value-mode="add-unique" @input-value="typedGame"
                      :placeholder="a.declaredGame ? '' : gameOptions.length ? 'Choose or type a game' : 'Type the game, e.g. Wolves v Everton'" @update:model-value="gamePicked">
              <template #no-option><q-item dense><q-item-section class="text-grey-7">Press Enter to use what you typed</q-item-section></q-item></template>
            </q-select>
          </div>
          <div v-if="a.gameKnown" class="wp-qn-q">
            <div class="wp-qn-label"><q-icon name="event" class="wp-qn-icon" />Date of the game<small>Optional. Filled in from the captions when you pick a game they date.</small></div>
            <q-input outlined readonly :model-value="ukDate(a.declaredGameDate)" placeholder="Choose a date" class="wp-qn-input wp-qn-date">
              <template #append>
                <q-icon v-if="a.declaredGameDate" name="cancel" class="cursor-pointer" @click.stop="a.declaredGameDate = null" />
                <q-icon name="event" class="cursor-pointer" />
              </template>
              <q-popup-proxy anchor="bottom right" self="top right" :offset="[0, 4]" style="overflow-x: hidden" transition-show="scale" transition-hide="scale">
                <q-date v-model="a.declaredGameDate" mask="YYYY-MM-DD" first-day-of-week="1" today-btn minimal>
                  <div class="row justify-end"><q-btn v-close-popup flat no-caps color="primary" label="Done" /></div>
                </q-date>
              </q-popup-proxy>
            </q-input>
          </div>
          <div class="wp-qn-q" :class="{ 'is-error': err('competition') }">
            <div class="wp-qn-label"><q-icon name="emoji_events" class="wp-qn-icon" />Competition<span class="wp-qn-req">*</span><small>The competition the shirt was declared for. Shown on the report. The list is managed under Admin, Reference Data.</small><small v-if="err('competition')" class="wp-qn-err"><q-icon name="error" />Choose a competition</small></div>
            <q-select outlined v-model="a.competition" :options="competitionOptions" use-input input-debounce="0" @filter="filterCompetitions"
                      :placeholder="a.competition ? '' : 'Choose a competition'" class="wp-qn-input" :error="err('competition')" hide-bottom-space>
              <template #no-option><q-item dense><q-item-section class="text-grey-7">No competition matches: an admin can add it under Reference Data</q-item-section></q-item></template>
            </q-select>
          </div>
          <div v-if="!hasDetails" class="wp-qn-q" :class="{ 'is-error': err('size') }">
            <div class="wp-qn-label"><q-icon name="straighten" class="wp-qn-icon" />Size on the label<span class="wp-qn-req">*</span><small>As printed on the shirt's size label, or Unknown if there's no label or it can't be read. Shown on the report.</small><small v-if="err('size')" class="wp-qn-err"><q-icon name="error" />Choose a size, or Unknown</small></div>
            <q-select outlined v-model="a.size" :options="sizeOptions(a.size)" placeholder="Choose a size" class="wp-qn-input" :error="err('size')" hide-bottom-space />
          </div>
          <div class="wp-qn-q">
            <div class="wp-qn-label"><q-icon name="image_search" class="wp-qn-icon" />Results whose photos are graded<small>Which analysis the photo match comes from. Usually the latest.</small></div>
            <q-select outlined v-model="form.runId" :options="runOptions" emit-value map-options class="wp-qn-input" />
          </div>
          <div v-if="!hasDetails" class="wp-qn-q">
            <div class="wp-qn-label"><q-icon name="texture" class="wp-qn-icon" />The kit's pattern falls differently on every shirt<small>Camouflage or sublimated designs. Only then do pattern details count as unique.</small></div>
            <q-toggle v-model="form.patternVaries" />
          </div>
        </section>

        <!-- Pre-checks: only while they're part of the questionnaire (for now a person does them at human review) -->
        <section v-if="PRE_CHECKS_REQUIRED" :id="anchor('prechecks')" class="wp-qn-sect" v-show="openKey === 'prechecks'" :class="sc('prechecks')">
          <header class="wp-qn-head"><span class="wp-qn-num">{{ num('prechecks') }}</span><div><h3>Pre-checks</h3>
            <p>Does the shirt fit what the customer declared? Any No goes to human review.</p></div><q-btn v-if="help" flat round dense size="sm" icon="help_outline" color="grey-7" class="wp-qn-help" :aria-label="`Guide to ${sec('prechecks')?.title}`" @click.stop="help.open('prechecks')"><q-tooltip>Guide to this section</q-tooltip></q-btn></header>
          <div v-for="pc in PRE_CHECKS" :key="pc.value" class="wp-qn-q" :class="tone(a.preChecks[pc.value])">
            <div class="wp-qn-label"><q-icon :name="pc.icon" class="wp-qn-icon" />{{ pc.label }}</div>
            <q-btn-toggle no-caps unelevated v-model="a.preChecks[pc.value]" :options="YNC" class="wp-qn-ync" />
          </div>
        </section>

        <!-- 3. Condition -->
        <section :id="anchor('condition')" class="wp-qn-sect" v-show="openKey === 'condition'" :class="sc('condition')">
          <header class="wp-qn-head"><span class="wp-qn-num">{{ num('condition') }}</span><div><h3>Condition</h3>
            <p>From the physical inspection, never from the AI.</p></div><q-btn v-if="help" flat round dense size="sm" icon="help_outline" color="grey-7" class="wp-qn-help" :aria-label="`Guide to ${sec('condition')?.title}`" @click.stop="help.open('condition')"><q-tooltip>Guide to this section</q-tooltip></q-btn></header>
          <div class="wp-qn-q is-stacked" :class="{ 'is-error': err('washed') }">
            <div class="wp-qn-label"><q-icon name="local_laundry_service" class="wp-qn-icon" />Has the shirt been washed?<span class="wp-qn-req">*</span><small v-if="err('washed')" class="wp-qn-err"><q-icon name="error" />Choose Unwashed or Washed</small></div>
            <ChoiceTiles v-model="a.washed" :cols="2" :options="WASHED" />
          </div>
          <div class="wp-qn-q is-stacked" :class="{ 'is-error': err('wear') }">
            <div class="wp-qn-label"><q-icon name="sports_soccer" class="wp-qn-icon" />What wear can be seen?<span class="wp-qn-req">*</span><small v-if="err('wear')" class="wp-qn-err"><q-icon name="error" />Choose None, Signs of wear or Clear match wear</small></div>
            <ChoiceTiles v-model="a.wear" :cols="3" :options="WEAR" />
          </div>
        </section>

        <!-- 4. Authenticity -->
        <section :id="anchor('authenticity')" class="wp-qn-sect" v-show="openKey === 'authenticity'" :class="sc('authenticity')">
          <header class="wp-qn-head"><span class="wp-qn-num">{{ num('authenticity') }}</span><div><h3>Authenticity</h3>
            <p>Is it genuine and player spec, and has anything changed since the match?</p></div><q-btn v-if="help" flat round dense size="sm" icon="help_outline" color="grey-7" class="wp-qn-help" :aria-label="`Guide to ${sec('authenticity')?.title}`" @click.stop="help.open('authenticity')"><q-tooltip>Guide to this section</q-tooltip></q-btn></header>
          <div class="wp-qn-q" :class="[tone(a.genuine), { 'is-error': err('genuine') }]">
            <div class="wp-qn-label"><q-icon name="verified_user" class="wp-qn-icon" />Genuine shirt with correct details<span class="wp-qn-req">*</span><small v-if="err('genuine')" class="wp-qn-err"><q-icon name="error" />Choose an answer</small></div>
            <q-btn-toggle no-caps unelevated v-model="a.genuine" :options="YNC" class="wp-qn-ync" />
          </div>
          <div class="wp-qn-q" :class="[tone(a.playerSpec), { 'is-error': err('playerSpec') }]">
            <div class="wp-qn-label"><q-icon name="sports_soccer" class="wp-qn-icon" />Confirmed player spec, correct for the player and season<span class="wp-qn-req">*</span><small v-if="err('playerSpec')" class="wp-qn-err"><q-icon name="error" />Choose an answer</small></div>
            <q-btn-toggle no-caps unelevated v-model="a.playerSpec" :options="YNC" class="wp-qn-ync" />
          </div>
          <div class="wp-qn-q is-stacked">
            <TextList v-model="a.alterations" label="Alterations after the match"
                      hint="Replaced patch, reprinted name or number, repaired seam. Always disclosed; rules out 10★ and 10 (graded 9 at best)." />
          </div>
          <div class="wp-qn-q is-stacked">
            <TextList v-model="a.inconsistencies" label="Other details that don't fit"
                      hint="Anything not covered by the pre-checks that doesn't fit the claimed season, game or player." />
          </div>
        </section>

        <!-- 5. Provenance -->
        <section :id="anchor('provenance')" class="wp-qn-sect" v-show="openKey === 'provenance'" :class="sc('provenance')">
          <header class="wp-qn-head"><span class="wp-qn-num">{{ num('provenance') }}</span><div><h3>Provenance</h3>
            <p>A customer's word is not provenance. Tick every document supplied.</p></div><q-btn v-if="help" flat round dense size="sm" icon="help_outline" color="grey-7" class="wp-qn-help" :aria-label="`Guide to ${sec('provenance')?.title}`" @click.stop="help.open('provenance')"><q-tooltip>Guide to this section</q-tooltip></q-btn></header>
          <div class="wp-qn-q is-stacked" :class="{ 'is-error': err('provenanceDocuments') }">
            <div class="wp-qn-label"><q-icon name="description" class="wp-qn-icon" />Documents supplied<span class="wp-qn-req">*</span><small v-if="err('provenanceDocuments')" class="wp-qn-err"><q-icon name="error" />Tick the documents supplied, or None supplied</small></div>
            <ChoiceTiles v-model="docs" multiple blocks :options="DOC_OPTIONS" />
          </div>
          <div class="wp-qn-q">
            <div class="wp-qn-label"><q-icon name="event_available" class="wp-qn-icon" />The documents link the shirt to a specific game</div>
            <q-toggle v-model="a.provenanceLinksGame" />
          </div>
          <div v-if="a.provenanceLinksGame" class="wp-qn-q">
            <div class="wp-qn-label"><q-icon name="stadium" class="wp-qn-icon" />That game</div>
            <q-input outlined v-model="a.provenanceGame" placeholder="Home v Away" class="wp-qn-input" />
          </div>
          <div class="wp-qn-q" :class="[tone(a.provenanceFitsEvidence), { 'is-error': err('provenanceFitsEvidence') }]">
            <div class="wp-qn-label"><q-icon name="link" class="wp-qn-icon" />The provenance fits the evidence<span class="wp-qn-req">*</span><small v-if="err('provenanceFitsEvidence')" class="wp-qn-err"><q-icon name="error" />Choose an answer</small></div>
            <q-btn-toggle no-caps unelevated v-model="a.provenanceFitsEvidence" :options="YNC" class="wp-qn-ync" />
          </div>
          <div class="wp-qn-q is-stacked">
            <div class="wp-qn-label"><q-icon name="edit_note" class="wp-qn-icon" />Provenance notes</div>
            <q-input outlined v-model="a.provenanceNotes" type="textarea" autogrow placeholder="Anything about where the shirt came from" />
          </div>
        </section>
      </template>

      <!-- Supporting documents (setup only) -->
      <section v-if="hasDocuments" :id="anchor('documents')" class="wp-qn-sect" v-show="openKey === 'documents'" :class="sc('documents')">
        <header class="wp-qn-head"><span class="wp-qn-num">{{ num('documents') }}</span><div><h3>Documents</h3>
          <p>Optional. Provenance letters, signed statements, auction records and anything else that backs up this shirt.</p></div></header>
        <slot name="documents" />
      </section>

      <!-- Physical inspection (full authentication and signature only): the report's inspection table and hologram label -->
      <section v-if="!quick" :id="anchor('inspection')" class="wp-qn-sect" v-show="openKey === 'inspection'" :class="sc('inspection')">
        <header class="wp-qn-head"><span class="wp-qn-num">{{ num('inspection') }}</span><div><h3>Physical Inspection</h3>
          <p>Each check becomes a row of the report's inspection table. Optional, but the report is stronger with it.</p></div><q-btn v-if="help" flat round dense size="sm" icon="help_outline" color="grey-7" class="wp-qn-help" :aria-label="`Guide to ${sec('inspection')?.title}`" @click.stop="help.open('inspection')"><q-tooltip>Guide to this section</q-tooltip></q-btn></header>
        <div class="wp-qn-q">
          <div class="wp-qn-label"><q-icon name="verified" class="wp-qn-icon" />Where the label is fixed<small>Shown with the report reference, e.g. “inside wash label”.</small></div>
          <q-input outlined v-model="a.hologramLocation" maxlength="100" placeholder="inside wash label" class="wp-qn-input" />
        </div>
        <div class="wp-qn-q is-stacked">
          <InspectionList v-model="a.inspection" :presets="sigOnly ? SIGNATURE_INSPECTION_CHECKS : INSPECTION_CHECKS" />
        </div>
      </section>

      <!-- Signature (last in all) -->
      <section :id="anchor('signature')" class="wp-qn-sect" v-show="openKey === 'signature'" :class="sc('signature')">
        <header class="wp-qn-head"><span class="wp-qn-num">{{ num('signature') }}</span><div><h3>Signature</h3>
          <p v-if="sigOnly">Only the signature is graded. The shirt itself is not graded.</p>
          <p v-else>Its own result, shown beside the {{ quick ? 'opinion' : 'grade' }}. It never raises or lowers the grade.</p></div><q-btn v-if="help" flat round dense size="sm" icon="help_outline" color="grey-7" class="wp-qn-help" :aria-label="`Guide to ${sec('signature')?.title}`" @click.stop="help.open('signature')"><q-tooltip>Guide to this section</q-tooltip></q-btn></header>
        <div class="wp-qn-q is-stacked" :class="{ 'is-error': err('signed') || err('signatureResult') || err('signatureAuthenticator') }">
          <SignatureAnswers v-model="form.answers" :only="sigOnly" />
          <small v-if="err('signed')" class="wp-qn-err"><q-icon name="error" />Choose Signed or Not signed</small>
          <small v-if="err('signatureResult') || err('signatureAuthenticator')" class="wp-qn-err"><q-icon name="error" />Record the result and the authenticator</small>
        </div>
      </section>

      <!-- Back and on through the sections, in order -->
      <div class="wp-qn-next">
        <q-btn v-if="prevSection" flat no-caps color="primary" icon="arrow_back" :label="prevSection.title" @click="jump(prevSection.key)" />
        <q-space />
        <q-btn v-if="nextSection" unelevated no-caps color="primary" icon-right="arrow_forward" :label="`Continue: ${nextSection.title}`" @click="goOn" />
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, watch, nextTick, useSlots, inject, onBeforeUnmount } from 'vue'
import ChoiceTiles from './ChoiceTiles.vue'
import TextList from './TextList.vue'
import SignatureAnswers, { signatureLabelOf } from './SignatureAnswers.vue'
import InspectionList from './InspectionList.vue'
import { YNC, PRE_CHECKS, QUICK, WASHED, WEAR, DOCUMENTS, INSPECTION_CHECKS, SIGNATURE_INSPECTION_CHECKS, sizeOptions } from '../constants/gradingOptions.js'
import { gradingProgress, missingAnswers, PRE_CHECKS_REQUIRED } from '../utils/gradingProgress.js'
import { lookups } from '../stores/lookups.js'
import { alphabetical } from '../utils/lib.js'
import { sectionHelp } from '../constants/stepHelp.js'
import { scrollToFirstError } from '../composables/validation.js'

// form: the grading panel's form ({ runId, patternVaries, answers }), edited in place.
const props = defineProps({
  form: { type: Object, required: true },
  runOptions: { type: Array, default: () => [] },
  gameOptions: { type: Array, default: () => [] },
  // The Shirt Details section's line in the list ({ done, status }), when the details slot is given.
  detailsStatus: { type: Object, default: null },
  // The Customer Details section ({ done }), when the customer slot is given.
  customerStatus: { type: Object, default: null },
  // How many supporting documents the shirt has, when the documents slot is given.
  documentCount: { type: Number, default: 0 },
})
// check-details: Continue was pressed on Shirt Details with something missing, so its own fields should show their errors.
// check-customer: the same for Customer Details.
const emit = defineEmits(['check-details', 'check-customer'])
const slots = useSlots()
const hasDetails = computed(() => !!slots.details)
const hasCustomer = computed(() => !!slots.customer)
const hasDocuments = computed(() => !!slots.documents)
// The setup page's help drawer (absent elsewhere): each section's header opens that section's guide.
const help = inject('stepHelp', null)

const a = computed(() => props.form.answers)
const quick = computed(() => a.value.service === 'QuickOpinion')
const sigOnly = computed(() => a.value.service === 'SignatureOnly')
const progress = computed(() => gradingProgress(a.value))
const answered = computed(() => progress.value.answered)
const required = computed(() => progress.value.required)

const count = (vals) => vals.filter((v) => v != null && v !== '').length

// Required answers (gradingProgress.js): each has an asterisk, and once checked (validate(), from the setup's Next) an
// unanswered one is outlined in dark red with a message saying what to pick. Answering it clears that at once.
const missing = computed(() => new Set(missingAnswers(a.value)))
const checked = ref(false)
// Continue checks just the section it's on, so sections not reached yet don't open already marked in red.
const checkedSections = ref(new Set())
const err = (key) => (checked.value || checkedSections.value.has(openKey.value)) && missing.value.has(key)
function validate() {
  checked.value = true
  // Only the open section shows its errors: open the first one with something missing.
  const first = sections.value.find((s) => REQUIRED.includes(s.key) && !s.done)
  if (first) openKey.value = first.key
  return missing.value.size === 0
}
// validateShirt: just the Customer and Shirt Details sections, which are all a new shirt needs to be created.
function validateShirt() {
  checkedSections.value.add('shirt')
  openKey.value = sec('customer')?.done === false ? 'customer' : 'shirt'
  return !missing.value.has('size')
}
defineExpose({ validate, validateShirt })

// Competitions come from the reference data (Admin, Reference Data, Competitions). A competition saved before this
// was a list still shows, so it can be kept.
const allCompetitions = computed(() => {
  const list = lookups.competitions
  const cur = a.value.competition
  return cur && !list.includes(cur) ? alphabetical([cur, ...list]) : list
})
const competitionFilter = ref('')
const competitionOptions = computed(() => {
  const n = competitionFilter.value.toLowerCase()
  return n ? allCompetitions.value.filter((c) => c.toLowerCase().includes(n)) : allCompetitions.value
})
function filterCompetitions(val, update) { update(() => { competitionFilter.value = val || '' }) }
// Optional sections need nothing filled in: each counts as done once it has something in it, once you've moved on past
// it, or (coming back later) once the signature, the last section, is answered.
const OPTIONAL = ['documents', 'inspection']
const passed = ref(new Set())
const sections = computed(() => {
  const x = a.value
  const m = missing.value
  const shirt = hasDetails.value ? [{ key: 'shirt', title: 'Shirt Details', icon: 'checkroom', done: !!props.detailsStatus?.done && !m.has('size'), status: props.detailsStatus?.status || '' }] : []
  // Signature: answered when unsigned, signed without the add-on, or the authenticator's result and name are in.
  const sigDone = sigOnly.value ? x.signed === true && !!x.signatureResult && !!x.signatureAuthenticator?.trim() : x.signed === false || (x.signed === true && (!x.signatureAddOn || (!!x.signatureResult && !!x.signatureAuthenticator?.trim())))
  const sig = { key: 'signature', title: 'Signature', icon: 'draw', done: sigDone,
    status: x.signed == null ? 'To answer' : !x.signed ? 'Not signed' : !x.signatureAddOn ? 'Signed, not checked'
      : !x.signatureResult ? 'Result to record' : !x.signatureAuthenticator?.trim() ? 'Authenticator to add' : signatureLabelOf(x) }
  const skipped = (key) => passed.value.has(key) || x.signed != null
  const customer = hasCustomer.value ? [{ key: 'customer', title: 'Customer Details', icon: 'contact_mail', done: !!props.customerStatus?.done, status: props.customerStatus?.done ? 'Complete' : 'To fill in' }] : []
  const insp = { key: 'inspection', title: 'Physical Inspection', icon: 'search', done: !!x.inspection?.length || skipped('inspection'),
    status: x.inspection?.length ? `${x.inspection.length} check${x.inspection.length === 1 ? '' : 's'}` : 'Optional' }
  const documents = hasDocuments.value ? [{ key: 'documents', title: 'Documents', icon: 'folder_open',
    done: props.documentCount > 0 || !!x.noProvenanceDocuments || skipped('documents'),
    status: props.documentCount ? `${props.documentCount} document${props.documentCount === 1 ? '' : 's'}` : 'Optional' }] : []
  if (sigOnly.value) return [...customer, ...shirt, ...documents, insp, sig]
  if (quick.value) return [
    ...customer,
    ...shirt,
    { key: 'opinion', title: 'Quick opinion', icon: 'rate_review', done: !!x.quickOpinion && (hasDetails.value || !m.has('size')), status: x.quickOpinion ? 'Answered' : 'To answer' },
    ...documents,
    sig,
  ]
  const pre = count(PRE_CHECKS.map((p) => x.preChecks[p.value]))
  const cond = count([x.washed, x.wear])
  const auth = count([x.genuine, x.playerSpec])
  return [
    ...customer,
    ...shirt,
    { key: 'claim', title: 'Game Details', icon: 'assignment',
      done: !m.has('gameKnown') && !m.has('declaredGame') && !m.has('competition') && (hasDetails.value || !m.has('size')),
      status: x.gameKnown === false ? 'Game not known' : x.gameKnown ? x.declaredGame || 'Enter the game' : 'Game known?' },
    ...(PRE_CHECKS_REQUIRED ? [{ key: 'prechecks', title: 'Pre-checks', icon: 'fact_check', done: pre === PRE_CHECKS.length, status: `${pre} of ${PRE_CHECKS.length}` }] : []),
    { key: 'condition', title: 'Condition', icon: 'local_laundry_service', done: cond === 2, status: `${cond} of 2` },
    { key: 'authenticity', title: 'Authenticity', icon: 'verified_user', done: auth === 2, status: `${auth} of 2` },
    { key: 'provenance', title: 'Provenance', icon: 'history_edu', done: !m.has('provenanceDocuments') && !m.has('provenanceFitsEvidence'),
      status: x.provenanceDocuments.length ? `${x.provenanceDocuments.length} document${x.provenanceDocuments.length === 1 ? '' : 's'}` : x.noProvenanceDocuments ? 'None supplied' : 'To answer' },
    ...documents,
    insp,
    sig,
  ]
})
// The first section with a required answer missing.
const REQUIRED = ['customer', 'shirt', 'opinion', 'claim', 'prechecks', 'condition', 'authenticity', 'provenance', 'signature']
// Each section ticks as soon as it is answered, whatever order the sections are filled in.
const ticked = computed(() => sections.value.map((s) => !!s.done))
const nextKey = computed(() => sections.value.find((s) => REQUIRED.includes(s.key) && !s.done)?.key ?? null)

// A section's number, from its place in the list (so hiding one renumbers the rest).
const num = (key) => sections.value.findIndex((s) => s.key === key) + 1
const anchor = (key) => `qn-${key}`
function scrollTo(key) { nextTick(() => document.getElementById(anchor(key))?.scrollIntoView({ behavior: 'smooth', block: 'start' })) }
function jump(key) { if (locked(key)) return; openKey.value = key; scrollTo(key) }
// Sections open in order: everything after the first one with a required answer missing is locked until it's filled in.
// Optional sections (Documents, Physical Inspection) never hold up the ones after them.
const blockIndex = computed(() => sections.value.findIndex((s) => s.key === nextKey.value))
const locked = (key) => blockIndex.value >= 0 && sections.value.findIndex((s) => s.key === key) > blockIndex.value
// Continue: on to the next section, or if this one isn't finished, show what's missing.
function goOn() {
  if (!locked(nextSection.value.key)) { jump(nextSection.value.key); return }
  checkedSections.value.add(openKey.value)
  if (openKey.value === 'shirt') emit('check-details')
  if (openKey.value === 'customer') emit('check-customer')
  scrollToFirstError()
}

// One section at a time: only the open one is on the page, and one is always open. The rest stay mounted but hidden,
// so nothing typed in them is lost.
const openKey = ref(nextKey.value ?? sections.value[0]?.key ?? null)
watch(() => sections.value.map((s) => s.key).join(), () => {
  if (openKey.value && !sections.value.some((s) => s.key === openKey.value)) openKey.value = nextKey.value ?? sections.value[0]?.key ?? null
})
watch(openKey, (key) => {
  const at = sections.value.findIndex((s) => s.key === key)
  for (const s of sections.value.slice(0, Math.max(at, 0))) if (OPTIONAL.includes(s.key)) passed.value.add(s.key)
}, { immediate: true })
// If the open section becomes locked (an earlier answer was cleared, or the service changed), go back to the one to finish.
watch(() => locked(openKey.value), (isLocked) => { if (isLocked) openKey.value = nextKey.value })
const sec = (key) => sections.value.find((s) => s.key === key) ?? null
const sc = (key) => ({ 'is-done': !!sec(key)?.done })
// The drawer lists the sections shown here, and while it shows a section's guide it follows the open section.
watch(sections, (list) => { if (help) help.sections.value = list.filter((s) => sectionHelp[s.key]).map((s) => ({ key: s.key, title: s.title, icon: s.icon })) }, { immediate: true })
onBeforeUnmount(() => { if (help) { help.sections.value = []; if (help.topic.value) help.topic.value = null } })
watch(openKey, (key) => { if (help && sectionHelp[key] && help.isOpen.value && help.topic.value) help.topic.value = key })
// Which way the opening section slides in: from the right going on, from the left going back.
const goingBack = ref(false)
watch(openKey, (key, old) => { const at = (k) => sections.value.findIndex((s) => s.key === k); goingBack.value = at(key) < at(old) })
const openIndex = computed(() => sections.value.findIndex((s) => s.key === openKey.value))
const prevSection = computed(() => sections.value[openIndex.value - 1] ?? null)
const nextSection = computed(() => sections.value[openIndex.value + 1] ?? null)
// The game's date: shown as 21/08/2022, saved as 2022-08-21. Picking a game the captions date fills it in when empty.
function ukDate(iso) { const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso || ''); return m ? `${m[3]}/${m[2]}/${m[1]}` : '' }
// What's typed is kept as the declared game as you go, so it's saved even without pressing Enter.
function typedGame(v) { if (v && v !== a.value.declaredGame) a.value.declaredGame = v }
function gamePicked(game) {
  const d = props.gameOptions.find((o) => o.value === game)?.date
  if (d && !a.value.declaredGameDate && /^\d{4}-\d{2}-\d{2}/.test(d)) a.value.declaredGameDate = d.slice(0, 10)
}
const GAME_KNOWN = [{ label: 'Yes', value: true, icon: 'check' }, { label: 'No', value: false, icon: 'close' }]
// Not known: the declared game and its date go (the server clears them too).
function gameKnownChanged(v) { if (v === false) { a.value.declaredGame = null; a.value.declaredGameDate = null } }
const tone = (v) => ({ Yes: 'is-yes', No: 'is-no', CantTell: 'is-unsure' }[v] || '')

// Documents supplied, with "None supplied" as its own tile: picking it clears the documents, and ticking a document
// clears it. It answers the question (the section goes green) without counting as documented provenance.
const NONE = '__none'
const DOC_OPTIONS = [...DOCUMENTS, { value: NONE, label: 'None supplied', icon: 'block', tone: 'gold' }]
const docs = computed({
  get: () => (a.value.noProvenanceDocuments ? [NONE] : a.value.provenanceDocuments),
  set: (v) => {
    const pickedNone = v.includes(NONE) && !a.value.noProvenanceDocuments
    a.value.noProvenanceDocuments = pickedNone
    a.value.provenanceDocuments = pickedNone ? [] : v.filter((x) => x !== NONE)
  },
})
</script>

<style scoped>
.wp-qn { display: grid; grid-template-columns: 240px minmax(0, 1fr); gap: 24px; align-items: start; }

/* Section list */
.wp-qn-nav { position: sticky; top: calc(var(--wp-head-h, 96px) + 130px); display: flex; flex-direction: column; gap: 4px; }
.wp-qn-progress { margin-bottom: 8px; }
.wp-qn-progress-text { font-size: 12.5px; color: var(--wp-muted); margin-bottom: 5px; }
.wp-qn-progress-text b { color: var(--wp-text); }
.wp-qn-bar { height: 6px; border-radius: 999px; background: rgba(0,0,0,.07); overflow: hidden; }
.wp-qn-bar > div { height: 100%; border-radius: 999px; background: var(--wp-selected); transition: width .3s; }
.wp-qn-link { display: flex; align-items: center; gap: 10px; width: 100%; padding: 8px 10px; border: 1px solid transparent; border-radius: 10px;
  background: none; text-align: left; cursor: pointer; color: var(--wp-text); font: inherit; transition: background .15s; }
.wp-qn-link:hover { background: var(--wp-surface-2); }
/* The section you're on stands out; the next one to answer only has a dashed outline. */
.wp-qn-link.is-next { border: 1px dashed color-mix(in srgb, var(--q-primary) 60%, transparent); }
.wp-qn-link.is-open { background: color-mix(in srgb, var(--wp-selected) 10%, transparent); border-color: var(--wp-selected); }
.wp-qn-link.is-open .wp-qn-link-icon, .wp-qn-link.is-done .wp-qn-link-icon { color: var(--q-primary); }
.wp-qn-link.is-open:not(.is-done) .wp-qn-num { border-color: var(--q-primary); color: var(--q-primary); }
.wp-qn-link.is-locked { opacity: .45; filter: grayscale(1); cursor: not-allowed; }
.wp-qn-link.is-locked:hover { background: none; }
.wp-qn-link.is-locked .wp-qn-num { background: var(--wp-surface); border-color: var(--wp-muted); color: var(--wp-muted); }
.wp-qn-link.is-open .wp-qn-link-title { font-weight: 700; }
.wp-qn-link-icon { flex: none; font-size: 18px; color: var(--q-primary); }
.wp-qn-link-text { display: flex; flex-direction: column; min-width: 0; }
.wp-qn-link-status { font-size: 11.5px; color: var(--wp-muted); min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.wp-qn-link.is-done .wp-qn-link-status { color: #0B7A46; }
.wp-qn-link-title { font-weight: 600; font-size: 13.5px; min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.wp-qn-num { flex: none; width: 26px; height: 26px; border-radius: 50%; display: grid; place-items: center; font-weight: 700; font-size: 13px;
  border: 2px solid var(--q-primary); color: var(--q-primary); background: var(--wp-surface); }
/* Finished sections: the same green as every other chosen block */
.is-done .wp-qn-num { background: var(--wp-selected); border-color: var(--wp-selected); color: var(--wp-ink); }

/* Sections */
.wp-qn-body { display: flex; flex-direction: column; gap: 16px; }
.wp-qn-sect { border: 1px solid var(--wp-line); border-radius: 12px; background: var(--wp-surface); overflow: hidden;
  scroll-margin-top: calc(var(--wp-head-h, 96px) + 130px); }
.wp-qn-head { display: flex; align-items: center; gap: 12px; padding: 16px 20px; border-bottom: 1px solid var(--wp-line); background: var(--wp-surface-2); }
.wp-qn-head .wp-qn-num { width: 30px; height: 30px; font-size: 14px; }
.wp-qn-head h3 { margin: 0; font-size: 16px; font-weight: 700; line-height: 1.2; }
.wp-qn-head p { margin: 2px 0 0; font-size: 12.5px; color: var(--wp-muted); line-height: 1.35; }

/* One question per row: the question on the left, the answer on the right; tiles and lists sit underneath. */
.wp-qn-q { display: flex; align-items: center; gap: 16px; padding: 16px 20px 16px 17px; border-left: 3px solid transparent; }
.wp-qn-q + .wp-qn-q, .wp-qn-q--first { border-top: 1px solid var(--wp-line); }
.wp-qn-q.is-stacked { flex-direction: column; align-items: stretch; gap: 12px; }
.wp-qn-label { flex: 1; min-width: 0; font-size: 14px; font-weight: 500; display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
.wp-qn-label small { flex-basis: 100%; font-size: 12px; font-weight: 400; color: var(--wp-muted); }
.wp-qn-icon { font-size: 18px; color: #8A948E; }
.wp-qn-input { flex: none; width: min(360px, 50%); }
/* Yes / No / Can't tell: a light border round the group and between its buttons. */
.wp-qn-date :deep(input) { cursor: pointer; }
.wp-qn-ync { flex: none; border: 1px solid var(--wp-line-strong); border-radius: 10px; overflow: hidden; background: var(--wp-surface); }
.wp-qn-ync :deep(.q-btn) { padding: 6px 18px; min-height: 44px; border-radius: 0; font-size: 14px; font-weight: 600; }
.wp-qn-ync :deep(.q-btn + .q-btn) { border-left: 1px solid var(--wp-line-strong); }
.wp-qn-ync :deep(.q-icon) { font-size: 18px; }
.wp-qn-q.is-yes { border-left-color: #0B7A46; background: rgba(11, 122, 70, .04); }
.wp-qn-q.is-yes .wp-qn-icon { color: #0B7A46; }
.wp-qn-q.is-no { border-left-color: #B3261E; background: rgba(179, 38, 30, .05); }
.wp-qn-q.is-no .wp-qn-icon { color: #B3261E; }
.wp-qn-q.is-unsure { border-left-color: #8A948E; }
/* Required: an asterisk after the question. Unanswered once checked: a dark red outline and a message. */
.wp-qn-req { color: var(--wp-error); font-weight: 700; margin-left: -4px; }
/* Rounded and inset from the section edge, so the red box reads as its own box rather than a stripe across the card. */
.wp-qn-q.is-error { margin: 8px; padding: 12px; border-radius: 12px; border-left-color: transparent; border-top-color: transparent;
  box-shadow: inset 0 0 0 2px var(--wp-error); background: rgba(139, 26, 26, .04); }
.wp-qn-q.is-error + .wp-qn-q { border-top-color: transparent; }
.wp-qn-q.is-error .wp-qn-icon { color: var(--wp-error); }
.wp-qn-q.is-error .wp-qn-ync { border-color: var(--wp-error); }
.wp-qn-err { display: flex; align-items: center; gap: 4px; flex-basis: 100%; font-size: 12.5px; font-weight: 600; color: var(--wp-error); }

.wp-qn-next { display: flex; align-items: center; gap: 12px; }
/* The section that opens slides and fades in (the animation runs each time it goes from hidden to shown). */
.wp-qn-body { --wp-qn-from: 32px; overflow-x: clip; }
.wp-qn-body.is-back { --wp-qn-from: -32px; }
.wp-qn-sect { animation: wp-qn-in .32s cubic-bezier(.22, .8, .3, 1) backwards; }
@keyframes wp-qn-in { from { opacity: 0; transform: translateX(var(--wp-qn-from)); } }
@media (prefers-reduced-motion: reduce) { .wp-qn-sect { animation: none; } }
/* Growing text boxes measure themselves while their section is hidden, so let the browser size them to their text. */
.wp-qn-body :deep(.q-textarea textarea) { field-sizing: content; height: auto !important; }
.wp-qn-nextbtn { width: 100%; }
.wp-qn-help { flex: none; margin-left: -6px; }

@media (max-width: 900px) {
  .wp-qn { grid-template-columns: 1fr; }
  .wp-qn-nav { position: static; flex-direction: row; flex-wrap: wrap; }
  .wp-qn-progress { flex-basis: 100%; }
  .wp-qn-link { width: auto; }
  .wp-qn-q { flex-wrap: wrap; }
  .wp-qn-input { width: 100%; }
}
</style>
