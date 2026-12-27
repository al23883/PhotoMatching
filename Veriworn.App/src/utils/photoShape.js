import { reactive } from 'vue'

// The shape (width / height) of photos, needed to cut a square close-up out of one: boxes are in thousandths of each side.
const shapes = reactive(new Map())
const asked = new Set()

/** A photo's width / height, or null until it has loaded (whatever is using it then updates). */
export function photoShape(url) {
  if (!asked.has(url)) {
    asked.add(url)
    const img = new Image()
    img.onload = () => shapes.set(url, img.naturalWidth / img.naturalHeight || 1)
    img.src = url
  }
  return shapes.get(url) ?? null
}
