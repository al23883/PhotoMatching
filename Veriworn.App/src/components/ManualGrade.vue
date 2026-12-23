<template>
  <!-- A shirt with no match photos to search: the examiner sets the grade and says what it is based on -->
  <div class="wp-mg">
    <div class="wp-mg-q">Grade<span class="wp-mg-req">*</span></div>
    <div :class="{ 'wp-invalid': checked && !choice }"><ChoiceTiles v-model="choice" compact clearable :cols="3" :options="MANUAL_GRADES" /></div>
    <div v-if="checked && !choice" class="wp-mg-err"><q-icon name="error" />Choose a grade, or Fail</div>
    <div class="wp-mg-q q-mt-md">{{ question }}<span class="wp-mg-req">*</span></div>
    <q-input v-model="answers.manualReason" outlined autogrow maxlength="5000" counter input-style="min-height: 120px" :error="checked && !reason" :error-message="failed ? 'Say why it failed' : 'Say what the grade is based on'"
             :aria-label="question" :placeholder="failed ? 'e.g. The wash labels are from a later season than the shirt' : 'e.g. Player-issue shirt with period-correct labels, and a signed letter from the club’s kit man'"
             :hint="failed ? 'Kept with the shirt’s grading' : 'Printed on the report as its key evidence. Start a new line for each paragraph; a long reason carries on to the evidence page.'" />
    <div v-if="failed" class="wp-mg-note"><q-icon name="block" />A shirt that fails gets no grade, report or certificate.</div>
    <!-- Only a report has evidence to show; anything added is kept if the shirt is graded after all -->
    <ManualEvidence v-if="!failed" :answers="answers" :shirt-id="shirtId" />
    <div v-if="!failed" class="wp-mg-note"><q-icon name="info" />The report and certificate show your grade as “Manually graded” and say the shirt hasn’t been photo-matched.</div>
  </div>
</template>

<script setup>
import { ref, computed } from 'vue'
import ChoiceTiles from './ChoiceTiles.vue'
import ManualEvidence from './ManualEvidence.vue'
import { MANUAL_GRADES } from '../constants/gradingOptions.js'

// answers: the grading panel's own answers, edited in place so they save and regrade like the rest.
const props = defineProps({ answers: { type: Object, required: true }, shirtId: { type: Number, required: true } })
const failed = computed(() => props.answers.manualFailed)
const choice = computed({
  get: () => (failed.value ? 'Fail' : props.answers.manualGrade),
  set: (v) => { props.answers.manualFailed = v === 'Fail'; props.answers.manualGrade = v === 'Fail' ? null : v },
})
const question = computed(() => (failed.value ? 'Why did it fail?' : 'What is the grade based on?'))
const reason = computed(() => !!props.answers.manualReason?.trim())
const checked = ref(false) // Continue was pressed: gaps are highlighted
function validate() { checked.value = true; return !!choice.value && reason.value }
defineExpose({ validate })
</script>

<style scoped>
/* A chosen Fail is red, not the green of a chosen grade */
.wp-mg :deep(.wp-tile--fail.is-on) { --tone: #B3261E; --on: #fff; }
.wp-mg-q { font-size: 14px; font-weight: 600; margin-bottom: 8px; }
.wp-mg-req { color: #B3261E; margin-left: 2px; }
.wp-mg-err { display: flex; align-items: center; gap: 5px; margin-top: 6px; font-size: 12px; color: #B3261E; }
.wp-mg-note { display: flex; align-items: center; gap: 6px; margin-top: 12px; font-size: 13px; color: var(--wp-muted, #5E6B64); }
</style>
