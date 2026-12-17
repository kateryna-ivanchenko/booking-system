export interface City {
  id: number
  name: string
  country: string
  propertyCount: number
}

export interface CityInput {
  name: string
  country: string
}

export interface Property {
  id: number
  title: string
  description: string
  address: string
  pricePerNight: number
  maxGuests: number
  isApproved: boolean
  cityId: number
  cityName: string
  ownerId: number
  ownerName: string
}

export interface Page<T> {
  items: T[]
  totalCount: number
  totalPages: number
  page: number
  pageSize: number
}

export interface Booking {
  id: number
  checkInDate: string
  checkOutDate: string
  guestsCount: number
  totalPrice: number
  status: string
  propertyId: number
  propertyTitle: string
  guestId: number
  guestName: string
  ownerId: number
}

export interface Review {
  id: number
  rating: number
  comment: string
  createdAt: string
  bookingId: number
  reviewerId: number
  reviewerName: string
  propertyId: number
  propertyTitle: string
}

export interface ReviewInput {
  bookingId: number
  rating: number
  comment: string
}

export interface UserProfile {
  id: number
  name: string
  surname: string
  email: string
  role: string
  isConfirmedOwner: boolean
}

export interface ClientSession {
  accessToken: string
  refreshToken: string
  expiresInSeconds: number
  expiresAt: number
  userId: number
  email: string
  role: string
}

export interface PropertyInput {
  title: string
  description: string
  address: string
  pricePerNight: number
  maxGuests: number
  cityId: number
}

export interface BookingInput {
  propertyId: number
  checkInDate: string
  checkOutDate: string
  guestsCount: number
}

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? '/api'
const SESSION_KEY = 'staykind-session'
let session: ClientSession | null = readSession()
let refreshInFlight: Promise<ClientSession | null> | null = null

function readSession(): ClientSession | null {
  try {
    const stored = sessionStorage.getItem(SESSION_KEY)
    if (!stored) return null
    const parsed: unknown = JSON.parse(stored)
    if (
      typeof parsed === 'object' &&
      parsed !== null &&
      'accessToken' in parsed &&
      'refreshToken' in parsed &&
      'expiresAt' in parsed &&
      'userId' in parsed &&
      typeof parsed.accessToken === 'string' &&
      typeof parsed.refreshToken === 'string' &&
      typeof parsed.expiresAt === 'number' &&
      typeof parsed.userId === 'number'
    ) {
      return parsed as ClientSession
    }
  } catch {
    sessionStorage.removeItem(SESSION_KEY)
  }
  return null
}

function saveSession(next: ClientSession | null): void {
  session = next
  if (next) sessionStorage.setItem(SESSION_KEY, JSON.stringify(next))
  else sessionStorage.removeItem(SESSION_KEY)
}

export function getSession(): ClientSession | null {
  return session
}

function makeSession(payload: Omit<ClientSession, 'expiresAt'>): ClientSession {
  return { ...payload, expiresAt: Date.now() + payload.expiresInSeconds * 1000 }
}

async function renewSession(): Promise<ClientSession | null> {
  if (!session?.refreshToken) return null
  if (refreshInFlight) return refreshInFlight

  refreshInFlight = (async () => {
    try {
      const response = await fetch(`${apiBaseUrl}/auth/refresh`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken: session?.refreshToken }),
      })
      if (!response.ok) {
        saveSession(null)
        return null
      }
      const payload = (await response.json()) as Omit<ClientSession, 'expiresAt'>
      const next = makeSession(payload)
      saveSession(next)
      return next
    } finally {
      refreshInFlight = null
    }
  })()

  return refreshInFlight
}

async function freshSession(): Promise<ClientSession | null> {
  if (!session) return null
  if (session.expiresAt > Date.now() + 30_000) return session
  return renewSession()
}

async function apiRequest<T>(
  path: string,
  init: RequestInit = {},
  retryUnauthorized = true,
): Promise<T> {
  const activeSession = await freshSession()
  const headers = new Headers(init.headers)
  if (init.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }
  if (activeSession?.accessToken) {
    headers.set('Authorization', `Bearer ${activeSession.accessToken}`)
  }

  let response: Response
  try {
    response = await fetch(`${apiBaseUrl}${path}`, { ...init, headers })
  } catch {
    throw new Error('Unable to reach the booking service. Check that the API is running and try again.')
  }

  if (response.status === 401 && retryUnauthorized && session?.refreshToken && !path.includes('/auth/')) {
    const renewed = await renewSession()
    if (renewed) return apiRequest<T>(path, init, false)
  }

  if (!response.ok) {
    const text = await response.text()
    let message = text
    try {
      const body: unknown = JSON.parse(text)
      if (typeof body === 'object' && body !== null && 'message' in body && typeof body.message === 'string') {
        message = body.message
      } else if (typeof body === 'object' && body !== null && 'title' in body && typeof body.title === 'string') {
        message = body.title
      }
    } catch {
      // Non-JSON API responses are surfaced as plain text below.
    }
    throw new Error(message || `Request failed (${response.status}).`)
  }

  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

export async function login(email: string, password: string): Promise<ClientSession> {
  const payload = await apiRequest<Omit<ClientSession, 'expiresAt'>>('/auth/login', {
    method: 'POST',
    body: JSON.stringify({ email, password }),
  })
  const next = makeSession(payload)
  saveSession(next)
  return next
}

export async function register(input: {
  name: string
  surname: string
  email: string
  password: string
  registerAsOwner: boolean
}): Promise<UserProfile> {
  return apiRequest<UserProfile>('/users/register', {
    method: 'POST',
    body: JSON.stringify(input),
  })
}

export async function logout(): Promise<void> {
  try {
    if (session) await apiRequest('/auth/logout', { method: 'POST' }, false)
  } finally {
    saveSession(null)
  }
}

export function clearSession(): void {
  saveSession(null)
}

export async function getProfile(id: number): Promise<UserProfile> {
  return apiRequest<UserProfile>(`/users/${id}`)
}

export async function getCities(): Promise<City[]> {
  const page = await apiRequest<Page<City>>('/cities?page=1&pageSize=100')
  return page.items
}

export async function getProperties(filters: {
  cityId?: number
  maxPrice?: number
  minGuests?: number
  ownerId?: number
  includeUnapproved?: boolean
} = {}): Promise<Page<Property>> {
  const params = new URLSearchParams({ page: '1', pageSize: '100' })
  for (const [key, value] of Object.entries(filters)) {
    if (value !== undefined) params.set(key, String(value))
  }
  return apiRequest<Page<Property>>(`/properties?${params}`)
}

export async function getProperty(id: number): Promise<Property> {
  return apiRequest<Property>(`/properties/${id}`)
}

export async function getReviews(propertyId?: number): Promise<Review[]> {
  const query = propertyId === undefined ? '' : `?propertyId=${propertyId}`
  return apiRequest<Review[]>(`/reviews${query}`)
}

export async function createReview(input: ReviewInput): Promise<Review> {
  return apiRequest<Review>('/reviews', {
    method: 'POST',
    body: JSON.stringify(input),
  })
}

export async function updateReview(id: number, input: ReviewInput): Promise<Review> {
  return apiRequest<Review>(`/reviews/${id}`, {
    method: 'PUT',
    body: JSON.stringify(input),
  })
}

export async function getBookings(filters: { guestId?: number; ownerId?: number } = {}): Promise<Booking[]> {
  const params = new URLSearchParams()
  if (filters.guestId !== undefined) params.set('guestId', String(filters.guestId))
  if (filters.ownerId !== undefined) params.set('ownerId', String(filters.ownerId))
  const query = params.size ? `?${params}` : ''
  return apiRequest<Booking[]>(`/bookings${query}`)
}

export async function createBooking(input: BookingInput): Promise<Booking> {
  return apiRequest<Booking>('/bookings', {
    method: 'POST',
    body: JSON.stringify(input),
  })
}

export async function cancelBooking(id: number): Promise<void> {
  await apiRequest<void>(`/bookings/${id}/cancel`, { method: 'PATCH' })
}

export async function saveProperty(input: PropertyInput, id?: number): Promise<Property> {
  return apiRequest<Property>(id ? `/properties/${id}` : '/properties', {
    method: id ? 'PUT' : 'POST',
    body: JSON.stringify(input),
  })
}

export async function approveProperty(id: number): Promise<void> {
  await apiRequest<void>(`/properties/${id}/approve`, { method: 'PATCH' })
}

export async function deleteProperty(id: number): Promise<void> {
  await apiRequest<void>(`/properties/${id}`, { method: 'DELETE' })
}

export async function setBookingStatus(
  id: number,
  status: 'Confirmed' | 'Rejected' | 'Completed',
): Promise<void> {
  await apiRequest(`/bookings/${id}/status`, {
    method: 'PATCH',
    body: JSON.stringify({ status }),
  })
}

export async function confirmOwner(id: number): Promise<void> {
  await apiRequest<void>(`/users/${id}/confirm-owner`, { method: 'PATCH' })
}

export async function deleteUser(id: number): Promise<void> {
  await apiRequest<void>(`/users/${id}`, { method: 'DELETE' })
}

export async function createCity(input: CityInput): Promise<City> {
  return apiRequest<City>('/cities', {
    method: 'POST',
    body: JSON.stringify(input),
  })
}

export async function updateCity(id: number, input: CityInput): Promise<City> {
  return apiRequest<City>(`/cities/${id}`, {
    method: 'PUT',
    body: JSON.stringify(input),
  })
}

export async function deleteCity(id: number): Promise<void> {
  await apiRequest<void>(`/cities/${id}`, { method: 'DELETE' })
}

export async function deleteReview(id: number): Promise<void> {
  await apiRequest<void>(`/reviews/${id}`, { method: 'DELETE' })
}
