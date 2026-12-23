import { apiUrl } from '../stores/companyAddress.js'

/** The address of the photo a shirt is shown by (the one picked, otherwise the first), or '' when it has none. */
export function shirtCover(shirt) {
  const photo = shirt?.images?.find((i) => i.isDefault) || shirt?.images?.[0]
  return photo ? apiUrl(`/api/shirt-images/${photo.id}/file`) : ''
}
