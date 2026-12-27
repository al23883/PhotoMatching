import { expect, it, vi } from 'vitest'
import { h, reactive, ref } from 'vue'
import * as C from '../support/components.js'
import { gradingProgress, missingAnswers } from '../../src/utils/gradingProgress.js'
import { changeEveryField, press, settle, show, signIn, text } from '../support/page.js'
import { blankAnswers } from '../support/samples.js'

// The questionnaire with its pre-checks switched on (they are off for now).
vi.mock('../../src/constants/features.js', async (real) => ({ ...(await real()), PRE_CHECKS_REQUIRED: true }))

it('asks the pre-checks when they’re switched on', async () => {
  signIn(); const form = reactive({ runId: null, patternVaries: false, answers: { ...blankAnswers(), preChecks: { SleeveLength: 'Yes' } } }); const guide = vi.fn(), stepHelp = { isOpen: ref(false), topic: ref(null), sections: ref([]), open: guide }; const site = await show({ provide: { stepHelp }, render: () => h(C.Questionnaire, { form }) }), w = site.findComponent(C.Questionnaire); expect(text()).toContain('Pre-checks'); expect(missingAnswers(form.answers).filter((k) => k.startsWith('preCheck:'))).toHaveLength(6); expect(gradingProgress(form.answers).required).toBe(17); await changeEveryField()
  await press('Guide to Pre-checks')
  w.vm.$.setupState.openKey = 'prechecks'; form.answers.service = 'QuickOpinion'; await settle(); expect(w.vm.$.setupState.openKey).not.toBe('prechecks'); await press('Guide to Quick opinion'); expect(guide).toHaveBeenCalledTimes(2)
})
