import { afterEach, expect, it, vi } from 'vitest'
import { reactive } from 'vue'
import * as C from '../support/components.js'
import { settle, show } from '../support/page.js'
import { photoShape } from '../../src/utils/photoShape.js'

const asked = []
const loading = () => { asked.length = 0; vi.stubGlobal('Image', class { constructor() { asked.push(this) } }) }
const loaded = (img, w, h) => { Object.assign(img, { naturalWidth: w, naturalHeight: h }); img.onload() }
afterEach(() => vi.unstubAllGlobals())

it('says a photo’s shape once it has loaded, asking for it once', () => {
  loading(); expect(photoShape('/a')).toBeNull(); expect(photoShape('/a')).toBeNull(); expect(asked).toHaveLength(1)
  loaded(asked[0], 800, 1000); expect(photoShape('/a')).toBe(0.8); photoShape('/b'); loaded(asked[1], 0, 0); expect(photoShape('/b')).toBe(1)
})

it('zooms every close-up so the ring is the same size round a small mark and a large one', async () => {
  loading()
  const f = (id, box) => ({ shirtFeatureId: id, area: 'MudAndStains', category: 'MudOrStain', certainty: 'High', result: 'Consistent', refImageId: 31, refBox: box, matchBox: box })
  const w = await show(C.PhotoDetails, { props: { comparison: reactive({ id: 5, image: { id: 91 }, findings: [f(1, [500, 500, 40, 60]), f(2, [300, 300, 200, 200]), f(3, [980, 0, 20, 20])] }) } })
  asked.forEach((i) => loaded(i, 800, 1000)); await settle()
  const pictures = w.findAllComponents(C.BoxOverlay).filter((b) => b.props('src').includes('kind=source'))
  const cut = pictures.map((b) => new URL(b.props('src'), 'http://x').searchParams.get('box').split(',').map(Number))
  for (const [x, y, cw, ch] of cut) { expect(cw * 0.8 / ch).toBeCloseTo(1, 1); expect(x).toBeGreaterThanOrEqual(0); expect(y).toBeGreaterThanOrEqual(0); expect(x + cw).toBeLessThanOrEqual(1001) }
  expect(cut[1][2]).toBeGreaterThan(cut[0][2] * 3)
  for (const b of pictures) { const [, , bw, bh] = b.props('boxes')[0].box; expect(Math.max(bw, bh)).toBeCloseTo(1000 / 1.7, 0) }
})
