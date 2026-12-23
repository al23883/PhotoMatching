// The made-up shirt shown by the document previews in Settings. It has the same shape as an issued report from the server,
// and its certificate is made from it exactly as a real one is, so the two previews always describe the same shirt.
// Its photos are drawings, so no real player, club or photographer appears.
import { certificateFromReport } from './certificateDoc.js'
import { bareUrl } from './branding.js'

const BODY = 'M380 150 Q500 235 620 150 L700 180 Q742 200 752 260 L745 930 Q500 975 255 930 L248 260 Q258 200 300 180 Z'
const SLEEVES = 'M300 180 Q225 205 185 300 L120 470 L245 525 L262 330 Z M700 180 Q775 205 815 300 L880 470 L755 525 L738 330 Z'
const SHIRT = `<path d="${SLEEVES}" fill="#F4F4F4" stroke="#0002" stroke-width="3"/><path d="M120 470l125 55l3-20l-120-54z M880 470l-125 55l-3-20l120-54z" fill="#1D4E89"/>
  <path d="${BODY}" fill="#1D4E89"/><path d="M330 175V945 M440 200V960 M560 200V960 M670 175V945" stroke="#2F66A8" stroke-width="26" fill="none"/>
  <path d="M380 150 Q500 235 620 150 L604 142 Q500 208 396 142Z" fill="#F4F4F4"/><circle cx="630" cy="330" r="36" fill="#fff" stroke="#C99A2E" stroke-width="7"/>
  <text x="500" y="520" text-anchor="middle" font-family="Arial Black, Arial, sans-serif" font-weight="900" font-size="76" fill="#fff">SAMPLE</text>
  <path d="M418 448l9 24l-12 16l10 34" stroke="#1D4E89" stroke-width="7" fill="none"/>
  <g fill="#5B3D1E"><ellipse cx="372" cy="838" rx="46" ry="26"/><ellipse cx="410" cy="858" rx="22" ry="13"/><circle cx="338" cy="868" r="9"/></g>
  <path d="M176 402q20 10 8 26q-10 14 14 22" stroke="#555" stroke-width="6" fill="none"/>`
// Where the shirt is in each match photo: [scale, left, top].
const PLACES = [[0.72, 140, 170], [0.62, 300, 230], [0.8, 60, 130]]
const inMatch = ([x, y, w, h], [k, left, top]) => [x * k + left, y * k + top, w * k, h * k].map(Math.round)

const DETAILS = [
  { area: 'DamagedOrPeelingPrint', caption: 'Crack in the sponsor', detail: 'The crack starts at the same point on the letter A and bends the same way.', box: [385, 440, 75, 90] },
  { area: 'MudAndStains', caption: 'Mud mark above the hem', detail: 'Same size and shape of mark, in the same place.', box: [315, 800, 125, 85] },
  { area: 'RipsPullsAndHoles', caption: 'Pulled thread on the left sleeve', detail: 'The loose thread sits at the same height above the cuff.', box: [150, 380, 75, 90] },
]

/** A drawn photo, or the part of it round a feature (thousandths of it), as the address of a picture. Same arguments as a report's photoSrc. */
export function samplePhoto(n, side, mark, part) {
  const [x, y, w, h] = part || [0, 0, 1000, 1000]
  const [k, left, top] = PLACES[n % PLACES.length]
  const scene = side === 'match'
    ? `<rect width="1000" height="1000" fill="#33465F"/><rect y="420" width="1000" height="580" fill="#3F8A43"/><path d="M0 480H1000V560H0Z M0 660H1000V760H0Z M0 880H1000V1000H0Z" fill="#4D9B4F"/>
       <g transform="translate(${left} ${top}) scale(${k})"><path d="M150 470l-40 260l75 20l60-235z M850 470l40 260l-75 20l-60-235z" fill="#B98360"/><rect x="450" y="60" width="100" height="125" fill="#A8734F"/><ellipse cx="500" cy="0" rx="88" ry="105" fill="#B98360"/><path d="M405 -10q0-115 95-120q95 5 95 120q-25-60-95-60q-70 0-95 60z" fill="#2C1D14"/>${SHIRT}</g>`
    : `<rect width="1000" height="1000" fill="#DFE3E1"/>${SHIRT}`
  return `data:image/svg+xml,${encodeURIComponent(`<svg xmlns="http://www.w3.org/2000/svg" width="800" height="${Math.round(800 * h / w)}" viewBox="${x} ${y} ${w} ${h}">${scene}</svg>`)}`
}

/**
 * The example report and its certificate: { report, certificate, reference, version, signerName, signerRole }.
 * template: the company's report template, as being edited. company: its name.
 */
export function sampleDocuments(template, company) {
  const reference = `${template.refPrefix}000123`
  const address = bareUrl(template.verifyAddress)
  const issuedOn = new Date().toLocaleDateString('en-GB', { day: 'numeric', month: 'long', year: 'numeric' })
  const game = 'Example FC v Sample Town'
  const signer = { signerName: 'Alex Example', signerRole: 'Head of Authentication' }
  const report = {
    kind: 'Full', grade: '10★', gradeName: 'Iconic', passed: true, headline: '10★ Iconic', gradeSummary: 'Photo-matched in 3 images · Unwashed',
    signature: 'Authentic', signatureGrade: false, manual: false, photosAsLinks: false, shirtImageId: 1,
    summary: Object.entries({
      Grade: '10★ Iconic', 'Photo match': 'Yes, 3 images', Washed: 'Unwashed', Autograph: 'Authentic', Provenance: 'Letter', Alterations: 'None found',
      [`Physically inspected by ${template.shortName?.trim() || company}`]: 'Yes', 'Hologram label': `${reference}, inside wash label`,
      Player: 'Sam Smith', Club: 'Example FC', 'Season and kit': '2025/26 Home, Short sleeve', 'Manufacturer and size': 'Example Sports, M', 'Name and number': 'Smith 9',
      Competition: 'Example League', 'Matched game': game, 'Match date': '17 May 2026',
      'Report reference': reference, 'Verify online': `${address ? `https://${address}` : `${window.location.origin}/verify`}/${reference}`,
      'Authenticated by': `${signer.signerName}, ${signer.signerRole}`, 'Date issued': issuedOn,
    }).map(([label, value]) => ({ label, value })),
    sentence: '', keyEvidence: ['A crack in the sponsor, a mud mark above the hem and a pulled thread on the left sleeve all match photos from the game.'],
    evidence: PLACES.map((place, n) => ({
      comparisonId: n + 1, sourceImageId: n + 1, shirtImageId: 1, matchCrop: null, shirtCrop: null, game, credit: 'Example Photos', result: 'Match',
      marks: DETAILS.map((d, i) => ({ number: i + 1, featureId: i + 1, area: d.area, matches: true, confirmed: true, caption: `${d.caption}: matches`, detail: d.detail, refBox: d.box, matchBox: inMatch(d.box, place) })),
    })),
    inspection: [
      { check: 'Wash and size labels', result: 'Correct', found: 'Right for the season and maker', ok: true },
      { check: 'Name and number', result: 'Correct', found: 'Player-issue print, correct font and size', ok: true },
    ],
    provenanceNotes: [], knownDifferences: [], imagesAnalysed: 12, imagesLicensed: 3,
  }
  const certificate = certificateFromReport(report, { reference, version: 1, issuedOn, ...signer, template })
  return { report, certificate, reference, version: 1, ...signer }
}
