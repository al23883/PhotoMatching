import { alphabetical } from '../utils/lib.js'

// The fixed answer options of the grading questionnaire, shared by the questionnaire and the grading panel.

// Yes / No / Can't tell: a green tick, a red cross and a grey question mark; the chosen answer fills in its colour.
export const YNC = [
  { label: 'Yes', value: 'Yes', icon: 'check', textColor: 'positive', toggleColor: 'positive', toggleTextColor: 'white' },
  { label: 'No', value: 'No', icon: 'close', textColor: 'negative', toggleColor: 'negative', toggleTextColor: 'white' },
  { label: 'Can’t tell', value: 'CantTell', icon: 'help_outline', textColor: 'grey-7', toggleColor: 'grey-7', toggleTextColor: 'white' },
]
export const PRE_CHECKS = [
  { value: 'ClubOrCountry', label: 'Matches the declared club or country', icon: 'shield' },
  { value: 'SeasonAndKit', label: 'Matches the declared season and kit', icon: 'calendar_month' },
  { value: 'ManufacturerAndDesign', label: 'Manufacturer and design correct for the season', icon: 'design_services' },
  { value: 'SleeveLength', label: 'Sleeve length matches the declared game photos', icon: 'straighten' },
  { value: 'NameAndNumber', label: 'Name and number match the declared player', icon: 'pin' },
  { value: 'CompetitionPatches', label: 'Competition patches correct for competition and date', icon: 'military_tech' },
  { value: 'OneOffPrints', label: 'One-off prints correct for the date', icon: 'auto_awesome' },
]
export const SERVICES = [
  { value: 'Full', label: 'Full authentication', icon: 'workspace_premium', hint: 'Photo match, grade and certificate' },
  { value: 'QuickOpinion', label: 'Quick opinion', icon: 'bolt', tone: 'gold', hint: 'Written opinion only' },
  { value: 'SignatureOnly', label: 'Signature only', icon: 'draw', hint: 'Signature graded, shirt not graded' },
]
// How a full authentication gets its grade: from a photo match, or set by the examiner (no match photos to search).
export const GRADED_BY = [
  { value: false, label: 'Photo match', icon: 'image_search' },
  { value: true, label: 'Grade manually', icon: 'edit_note' },
]
// What an examiner can give by hand: the server's Grade names, or Fail (saved as manualFailed).
export const MANUAL_GRADES = [
  { value: 'Iconic', label: '10★', icon: 'star' },
  { value: 'Proven', label: '10', icon: 'workspace_premium' },
  { value: 'Matched', label: '9', icon: 'workspace_premium' },
  { value: 'Issued', label: '8', icon: 'workspace_premium' },
  { value: 'Authentic', label: 'Authentic', icon: 'verified' },
  { value: 'Fail', label: 'Fail', icon: 'cancel', tone: 'fail' },
]
// The usual physical inspection checks, offered as quick-add rows. Each row is { check, result, found, ok }.
export const INSPECTION_CHECKS = [
  'Wash and size labels', 'Construction and fabric', 'Name and number', 'Badges and patches',
  'Match details', 'Wear and condition', 'Documents',
]
// Each usual check's picture, on its add button and its row. A check typed in by hand gets the general one.
const INSPECTION_ICONS = {
  'Wash and size labels': 'local_laundry_service', 'Construction and fabric': 'texture', 'Name and number': 'pin',
  'Badges and patches': 'shield', 'Match details': 'stadium', 'Wear and condition': 'sports_soccer', Documents: 'description',
  'Ink and pen': 'edit', 'Flow and pressure': 'gesture', 'Letter forms': 'text_fields', Placement: 'place',
}
export const inspectionIcon = (check) => INSPECTION_ICONS[check] || 'fact_check'
export const SIGNATURE_INSPECTION_CHECKS = ['Ink and pen', 'Flow and pressure', 'Letter forms', 'Placement']
export const QUICK = [
  { value: 'ConsistentWithPlayerSpec', label: 'Consistent with player spec', icon: 'thumb_up', tone: 'gold' },
  { value: 'ConcernsFound', label: 'Concerns found', icon: 'report_problem', tone: 'fail' },
]
export const WASHED = [
  { value: false, label: 'Unwashed', icon: 'water_drop', tone: 'gold', hint: '10★ or 10 possible when photo-matched' },
  { value: true, label: 'Washed', icon: 'local_laundry_service', tone: 'neutral', hint: 'Highest possible grade is 9' },
]
export const WEAR = [
  { value: 'None', label: 'None', icon: 'do_not_disturb_on', tone: 'neutral' },
  { value: 'SignsOfWear', label: 'Signs of wear', icon: 'texture', tone: 'gold' },
  { value: 'ClearMatchWear', label: 'Clear match wear', icon: 'sports_soccer', tone: 'gold' },
]
export const DOCUMENTS = [
  { value: 'Letter', label: 'Letter', icon: 'mail', tone: 'gold' },
  { value: 'SignedStatement', label: 'Signed statement', icon: 'gesture', tone: 'gold' },
  { value: 'ClubOrKitStaffRecord', label: 'Club or kit-staff record', icon: 'badge', tone: 'gold' },
  { value: 'AuctionRecordWithHistory', label: 'Auction record with history', icon: 'gavel', tone: 'gold' },
  { value: 'PhotoOfPlayerWithShirt', label: 'Photo of the player with the shirt', icon: 'add_a_photo', tone: 'gold' },
]

// Sizes as printed on shirt labels, and Unknown when there's no label or it can't be read. Stored as the label text,
// so older free-text sizes still load.
export const SIZES = alphabetical(['XS', 'S', 'M', 'L', 'XL', 'XXL', 'XXXL', 'Unknown'])
/** The size options, plus a saved size that isn't one of them (typed in before this was a list), so it still shows. */
export const sizeOptions = (current) => (current && !SIZES.includes(current) ? alphabetical([current, ...SIZES]) : SIZES)
