import { api } from './api.js'

// Tells the audit log about things that only happen in the web app: opening a step of a shirt's setup, and downloading
// the report or certificate, which are made as PDFs in the browser. Never holds the person up or shows them an error.
const record = (shirtId, body) => api.quietPost(`/api/shirts/${shirtId}/activity`, body).catch(() => {})

/** A page of the site being opened. path: without anything after the "?". */
export const pageViewed = (path, page) => api.quietPost('/api/page-views', { path, page }).catch(() => {})

export const stepOpened = (shirtId, step) => record(shirtId, { activity: 'StepOpened', step: step[0].toUpperCase() + step.slice(1) })
export const reportDownloaded = (shirtId) => record(shirtId, { activity: 'ReportDownloaded' })
export const certificateDownloaded = (shirtId) => record(shirtId, { activity: 'CertificateDownloaded' })
