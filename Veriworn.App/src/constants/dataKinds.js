// The Reference Data pages of Administration: one per kind of dropdown value. The slug is the page address (/admin/data/<slug>), the value is
// the LookupKind the API uses.
export const dataKinds = [
  { slug: 'kit-types', value: 'KitType', label: 'Kit Types', single: 'Kit Type', icon: 'checkroom',
    sub: 'The kits a shirt can be: Home, Away, Third, Goalkeeper and so on.' },
  { slug: 'manufacturers', value: 'Manufacturer', label: 'Manufacturers', single: 'Manufacturer', icon: 'factory',
    sub: 'The kit makers offered when describing a shirt.' },
  { slug: 'clubs-countries', value: 'ClubCountry', label: 'Clubs & Countries', single: 'Club Or Country', icon: 'shield',
    sub: 'Clubs and national teams with their kit colours. Countries are also what clubs and competitions belong to.' },
  { slug: 'competitions', value: 'Competition', label: 'Competitions', single: 'Competition', icon: 'emoji_events',
    sub: 'Leagues, cups and tournaments, with the country each is played in.' },
  // Not a dropdown: players have their own table and a paged list (value null).
  { slug: 'players', value: null, label: 'Players', single: 'Player', icon: 'person',
    sub: 'Players named on shirt-size records. The shirt-size spider adds them; rename, add or remove them here.' },
]

export const dataKindBySlug = (slug) => dataKinds.find((k) => k.slug === slug)
export const dataPath = (value) => `/admin/data/${(dataKinds.find((k) => k.value === value) || dataKinds[0]).slug}`
