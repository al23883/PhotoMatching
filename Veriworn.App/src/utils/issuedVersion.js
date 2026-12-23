// One version of a report as it was issued (the server's ApiVerifyResponse, v), and the certificate issued with it.
// base: the address its photos and signature are under. Used by the public verify page and to download old versions.
import { ensureContrast, gradedTones, isColour, readableOn, reportBranding } from './branding.js'
import { certificateBlocked, certificateFromReport } from './certificateDoc.js'

/** The verify page of a shirt's issued report (as the API gives it): the address in its QR code, so the two always agree. */
export function verifyLink(report) {
  const printed = report.issued.summary?.find((f) => f.label === 'Verify online')?.value
  return /^https?:\/\//i.test(printed || '') ? printed : `${window.location.origin}/verify/${encodeURIComponent(report.reference)}`
}

/** Who signed this version: { name, role }. */
export const versionSigner = (v) => {
  const h = v.history?.find((x) => x.issue === v.issue)
  return { name: h?.signerName || '', role: h?.signerRole || '' }
}

/** An issued evidence photo's address: its whole crop, or (part) the close-up of one feature in it. */
export const versionPhotoSrc = (base) => (n, side, mark, part) => {
  const q = [mark && `mark=${mark.number}`, part && `part=${part.join(',')}`].filter(Boolean).join('&')
  return `${base}/photos/${n}/${side}${q ? `?${q}` : ''}`
}

/** The company's branding for the certificate, with its logo. */
export const versionBranding = (v, logoUrl) => ({ ...reportBranding(v), logo: v.companyHasLogo ? logoUrl : '' })

/** The colours of its documents, as CSS variables: the certificate's paper and the report's top band, each with its gold. */
export function documentColours(v) {
  const b = reportBranding(v)
  const paper = isColour(b.certificate.paperColor) ? b.certificate.paperColor : '#0E0E0E'
  const band = isColour(b.secondary) ? b.secondary : '#0E2A24'
  const { gold } = gradedTones(b.primary, b.report.highlightColor)
  return { '--paper': paper, '--on-paper': ensureContrast(gold, paper, 3), '--band': band, '--on-band': ensureContrast(gold, band, 3), '--band-text': readableOn(band) }
}

/** The certificate's facts, or null when this version has no certificate. */
export function versionCertificate(v, base, title = '') {
  if (certificateBlocked(v.report)) return null
  const signer = versionSigner(v)
  return certificateFromReport(v.report, {
    title, reference: v.reference, version: v.issue, issuedOn: v.issuedUtc, signerName: signer.name, signerRole: signer.role,
    signatureUrl: v.hasSignature ? `${base}/signature` : '', template: reportBranding(v).report,
  })
}
