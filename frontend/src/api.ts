const API_BASE = (import.meta.env.VITE_API_URL ?? 'http://localhost:5080/api').replace(/\/$/, '')

export type City = { slug: string; name: string; countryCode: string; coverImageUrl: string | null }
export type Neighborhood = { slug: string; name: string; description: string | null }
export type CityDetail = City & {
  timeZone: string; centerLatitude: number; centerLongitude: number; defaultZoom: number
  intro: string | null; neighborhoods: Neighborhood[]
}
export type Category = { slug: string; name: string; iconKey: string | null }
export type CategoryTree = Category & { description: string | null; children: Category[] }
export type Mood = { slug: string; name: string; prompt: string | null; colorHex: string | null }
export type Tag = { slug: string; name: string }
export type Taxonomy = { categories: CategoryTree[]; moods: Mood[]; tags: Tag[] }
export type Place = {
  id: string; slug: string; name: string; tagline: string | null
  categorySlug: string; categoryName: string; weirdnessLevel: number
  isHiddenGem: boolean; latitude: number; longitude: number; coverImageUrl: string | null
}
export type Page<T> = { items: T[]; page: number; pageSize: number; totalCount: number; totalPages: number }
export type PlaceDetail = {
  id: string; slug: string; name: string; tagline: string | null; weirdnessLevel: number
  localName: string | null; description: string | null; whyItsWeird: string | null
  howToFind: string | null; insiderTip: string | null; priceLevel: number | null
  isCult: boolean | null
  typicalVisitMinutes: number | null; status: string; primaryCategory: Category
  otherCategories: Category[]; moods: (Mood & { intensity: number })[]; tags: Tag[]
  neighborhood: Neighborhood | null
  location: { latitude: number; longitude: number; address: string | null; localAddress: string | null }
  contact: { website: string | null; instagramHandle: string | null; phone: string | null }
  hours: { note: string | null; isAppointmentOnly: boolean; weekly: { dayOfWeek: number; opensAt: string; closesAt: string; closesNextDay: boolean }[] }
  photos: { url: string | null; width: number | null; height: number | null; altText: string | null; caption: string | null; credit: string | null }[]
  lastVerifiedAt: string | null
}
export type CollectionSummary = { slug: string; title: string; subtitle: string | null; coverImageUrl: string | null; isFeatured: boolean; placeCount: number }
export type CollectionDetail = { slug: string; title: string; subtitle: string | null; intro: string | null; coverImageUrl: string | null; author: { id: string; displayName: string; avatarUrl: string | null } | null; publishedAt: string | null; places: { place: Place; note: string | null }[] }
export type ItinerarySummary = { slug: string; title: string; summary: string | null; coverImageUrl: string | null; dayCount: number; estimatedMinutes: number | null; stopCount: number }
export type ItineraryDetail = { slug: string; title: string; summary: string | null; body: string | null; coverImageUrl: string | null; author: { id: string; displayName: string; avatarUrl: string | null } | null; dayCount: number; estimatedMinutes: number | null; publishedAt: string | null; days: { dayNumber: number; stops: { order: number; place: Place; suggestedTime: string | null; durationMinutes: number | null; note: string | null }[] }[] }
export type MapData = { type: 'FeatureCollection'; features: { type: 'Feature'; geometry: { type: 'Point'; coordinates: [number, number] }; properties: { slug: string; name: string; categorySlug: string; iconKey: string | null; weirdnessLevel: number } }[] }

export type Role = 'User' | 'Admin'
export type User = { id: string; email: string; displayName: string; role: Role }
export type AuthResponse = { token: string; expiresAt: string; user: User }
export type NewPlace = {
  name: string; slug?: string; localName?: string; tagline?: string; description?: string
  whyItsWeird?: string; howToFind?: string; insiderTip?: string
  category: string; neighborhood?: string; weirdnessLevel: number; priceLevel?: number
  isHiddenGem: boolean; isSurpriseEligible: boolean; isCult?: boolean; typicalVisitMinutes?: number
  latitude: number; longitude: number; address?: string; localAddress?: string
  website?: string; instagramHandle?: string; phone?: string; hoursNote?: string
  moods: { slug: string; intensity: number }[]; tags: string[]; publish: boolean
}
export type CreatedPlace = { id: string; slug: string; city: string; status: string }

/** An error from the API. `fields` holds per-field messages when the server rejected the input. */
export class ApiError extends Error {
  constructor(message: string, readonly status: number, readonly fields: Record<string, string[]> = {}) { super(message) }
}

// The token lives in localStorage so a refresh keeps you signed in. Anything that can run script on
// this page can read it, so never render untrusted HTML here.
const TOKEN_KEY = 'weird-places.token'
export const tokenStore = {
  get: () => localStorage.getItem(TOKEN_KEY),
  set: (token: string) => localStorage.setItem(TOKEN_KEY, token),
  clear: () => localStorage.removeItem(TOKEN_KEY),
}

async function send<T>(path: string, init: { method?: string; body?: unknown } = {}): Promise<T> {
  const headers: Record<string, string> = {}
  const token = tokenStore.get()
  if (token) headers.Authorization = `Bearer ${token}`
  if (init.body !== undefined) headers['Content-Type'] = 'application/json'

  let response: Response
  try {
    response = await fetch(`${API_BASE}${path}`, { method: init.method, headers, body: init.body === undefined ? undefined : JSON.stringify(init.body) })
  } catch {
    throw new ApiError('Could not reach the server. Check that the API is running.', 0)
  }

  if (!response.ok) {
    const problem = await response.json().catch(() => null) as { errors?: Record<string, string[]> } | string | null
    const fields = typeof problem === 'object' && problem?.errors ? problem.errors : {}
    const detail = typeof problem === 'string' ? problem : Object.values(fields).flat()[0]
    throw new ApiError(detail ?? `Request failed (${response.status}).`, response.status, fields)
  }
  return response.json() as Promise<T>
}

async function request<T>(path: string): Promise<T> {
  try {
    return await send<T>(path)
  } catch (e) {
    if (e instanceof ApiError && e.status === 404) throw new Error('No results found. Try changing your filters.')
    if (e instanceof ApiError && e.status !== 0) throw new Error(`The directory could not be loaded (${e.status}). Check that the API is running.`)
    throw e
  }
}

export const api = {
  cities: () => request<City[]>('/cities'),
  city: (slug: string) => request<CityDetail>(`/cities/${encodeURIComponent(slug)}`),
  taxonomy: () => request<Taxonomy>('/taxonomy'),
  places: (city: string, filters: URLSearchParams) => request<Page<Place>>(`/cities/${encodeURIComponent(city)}/places?${filters}`),
  place: (city: string, slug: string) => request<PlaceDetail>(`/cities/${encodeURIComponent(city)}/places/${encodeURIComponent(slug)}`),
  surprise: (city: string) => request<PlaceDetail>(`/cities/${encodeURIComponent(city)}/places/surprise`),
  map: (city: string) => request<MapData>(`/cities/${encodeURIComponent(city)}/places/map`),
  collections: (city: string) => request<CollectionSummary[]>(`/cities/${encodeURIComponent(city)}/collections`),
  collection: (slug: string) => request<CollectionDetail>(`/collections/${encodeURIComponent(slug)}`),
  itineraries: (city: string) => request<ItinerarySummary[]>(`/cities/${encodeURIComponent(city)}/itineraries`),
  itinerary: (city: string, slug: string) => request<ItineraryDetail>(`/cities/${encodeURIComponent(city)}/itineraries/${encodeURIComponent(slug)}`),
  register: (email: string, password: string, displayName: string) => send<AuthResponse>('/auth/register', { method: 'POST', body: { email, password, displayName } }),
  login: (email: string, password: string) => send<AuthResponse>('/auth/login', { method: 'POST', body: { email, password } }),
  me: () => send<User>('/auth/me'),
  createPlace: (city: string, place: NewPlace) => send<CreatedPlace>(`/cities/${encodeURIComponent(city)}/places`, { method: 'POST', body: place }),
}
