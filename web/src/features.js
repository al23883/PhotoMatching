// Switches for parts of the app that are built but not in use yet.

/**
 * The grading process: the Questionnaire and Grading steps of the setup, and the grading panel on the shirt page.
 * The questions are answered there, the candidate match's photos are confirmed there (the results page only compiles
 * evidence), and the grade is calculated from both.
 */
export const GRADING_ENABLED = true

/**
 * The authentication report and certificate: the setup's Report step, the Report Builder, and choosing photos and
 * games for the report on the results page. Hidden for now; set to true to bring them back.
 */
export const REPORT_ENABLED = false
export const DOCUMENTS_ENABLED = true // Documents & COA step: the authentication report and the certificate, after Grading
