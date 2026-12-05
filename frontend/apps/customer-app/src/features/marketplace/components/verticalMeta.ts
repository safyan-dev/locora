import { MerchantType } from '@locora/types'

export interface VerticalMeta {
  slug: 'restaurants' | 'grocery' | 'pharmacy'
  type: MerchantType
  title: string
  tagline: string
}

export const verticals: Record<VerticalMeta['slug'], VerticalMeta> = {
  restaurants: {
    slug: 'restaurants',
    type: MerchantType.Restaurant,
    title: 'Restaurants',
    tagline: 'Menus from local kitchens, delivered hot.',
  },
  grocery: {
    slug: 'grocery',
    type: MerchantType.Grocery,
    title: 'Grocery',
    tagline: 'Everyday essentials from stores near you.',
  },
  pharmacy: {
    slug: 'pharmacy',
    type: MerchantType.Pharmacy,
    title: 'Pharmacy',
    tagline: 'Health and wellbeing, supplied by registered pharmacies.',
  },
}

export function verticalFor(type: MerchantType): VerticalMeta {
  const entry = Object.values(verticals).find((meta) => meta.type === type)

  return entry ?? verticals.restaurants
}
