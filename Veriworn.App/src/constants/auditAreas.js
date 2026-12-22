import { alphabetical } from '../utils/lib.js'

// The parts of the site the audit log covers: the AuditArea the API uses, with how it is shown.
export const auditAreas = alphabetical([
  { value: 'SignIn', label: 'Sign In', icon: 'login' },
  { value: 'Setup', label: 'Setup Steps', icon: 'linear_scale' },
  { value: 'Shirts', label: 'Shirts', icon: 'checkroom' },
  { value: 'Analysis', label: 'Analysis', icon: 'manage_search' },
  { value: 'Grading', label: 'Grading', icon: 'grade' },
  { value: 'Reports', label: 'Reports', icon: 'verified' },
  { value: 'Certificates', label: 'Certificates', icon: 'workspace_premium' },
  { value: 'Libraries', label: 'Photo Libraries', icon: 'photo_library' },
  { value: 'Profile', label: 'Profiles', icon: 'person' },
  { value: 'Company', label: 'Companies', icon: 'business' },
  { value: 'Users', label: 'Users', icon: 'group' },
  { value: 'ReferenceData', label: 'Reference Data', icon: 'list' },
  { value: 'PageViews', label: 'Page Views', icon: 'visibility' },
])
export const auditArea = (value) => auditAreas.find((a) => a.value === value) || { value, label: value, icon: 'history' }
