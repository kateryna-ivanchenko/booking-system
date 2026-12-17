<script setup lang="ts">
import { computed, onMounted, onUnmounted, reactive, ref } from 'vue'
import {
  ArrowRight,
  CalendarDays,
  Check,
  Compass,
  House,
  LayoutDashboard,
  LogIn,
  LogOut,
  MapPin,
  Menu,
  Pencil,
  Search,
  ShieldCheck,
  Star,
  Trash2,
  UserRound,
  UsersRound,
  X,
} from '@lucide/vue'
import {
  clearSession,
  approveProperty,
  cancelBooking,
  confirmOwner,
  createCity,
  createBooking,
  createReview,
  deleteCity,
  deleteProperty,
  deleteReview,
  deleteUser,
  getBookings,
  getCities,
  getProfile,
  getProperties,
  getReviews,
  getSession,
  login,
  logout,
  register,
  saveProperty,
  setBookingStatus,
  type Booking,
  type City,
  type ClientSession,
  type Property,
  type Review,
  type UserProfile,
  updateCity,
  updateReview,
} from './api'

type View = 'explore' | 'bookings' | 'host' | 'admin'
type Dialog = 'auth' | 'booking' | 'details' | 'listing' | 'review' | 'info' | null
type AuthMode = 'login' | 'register'

const photos = [
  'photo-1600210492486-724fe5c67fb0',
  'photo-1600607687939-ce8a6c25118c',
  'photo-1600566753086-00f18fb6b3ea',
  'photo-1600607687920-4e2a09cf159d',
  'photo-1600210491369-e753d80a41f3',
  'photo-1600566753190-17f0baa2a6c3',
]
const photoUrl = (id: number, width = 900) =>
  `https://images.unsplash.com/${photos[(id - 1) % photos.length]}?auto=format&fit=crop&w=${width}&q=85`

const today = new Date()
const localDate = (date: Date) => {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}
const futureDate = (days: number) => {
  const date = new Date()
  date.setDate(date.getDate() + days)
  return localDate(date)
}

const page = ref<View>('explore')
const dialog = ref<Dialog>(null)
const authMode = ref<AuthMode>('login')
const mobileMenuOpen = ref(false)
const loading = ref(true)
const pageError = ref('')
const actionMessage = ref('')
const cities = ref<City[]>([])
const properties = ref<Property[]>([])
const selectedProperty = ref<Property | null>(null)
const propertyReviews = ref<Review[]>([])
const detailsLoading = ref(false)
const detailsError = ref('')
const session = ref<ClientSession | null>(getSession())
const profile = ref<UserProfile | null>(null)
const pendingBooking = ref<Property | null>(null)
const myBookings = ref<Booking[]>([])
const myReviews = ref<Review[]>([])
const reviewError = ref('')
const reviewBooking = ref<Booking | null>(null)
const editingReview = ref<Review | null>(null)
const ownerProperties = ref<Property[]>([])
const ownerBookings = ref<Booking[]>([])
const adminProperties = ref<Property[]>([])
const adminBookings = ref<Booking[]>([])
const adminReviews = ref<Review[]>([])
const adminCities = ref<City[]>([])
const adminUser = ref<UserProfile | null>(null)
const adminUserId = ref('')
const editingCityId = ref<number | null>(null)
const cityForm = reactive({ name: '', country: '' })
const busyAction = ref('')
const modalError = ref('')
const modalSuccess = ref('')
const editingProperty = ref<Property | null>(null)
const authError = ref('')

const filters = reactive({
  cityId: '',
  checkIn: futureDate(14),
  checkOut: futureDate(17),
  guests: '2',
  maxPrice: '',
})
const authForm = reactive({
  name: '',
  surname: '',
  email: '',
  password: '',
  registerAsOwner: false,
})
function clearAuthForm(): void {
  authForm.name = ''
  authForm.surname = ''
  authForm.email = ''
  authForm.password = ''
  authForm.registerAsOwner = false
}
const bookingForm = reactive({
  checkIn: futureDate(14),
  checkOut: futureDate(17),
  guestsCount: '2',
})
const listingForm = reactive({
  title: '',
  description: '',
  address: '',
  pricePerNight: '',
  maxGuests: '2',
  cityId: '',
})
const reviewForm = reactive({
  rating: '5',
  comment: '',
})

const selectedCity = computed(() => cities.value.find((city) => String(city.id) === filters.cityId))
const stayNights = computed(() => {
  if (!bookingForm.checkIn || !bookingForm.checkOut) return 0
  const start = new Date(`${bookingForm.checkIn}T00:00:00`)
  const end = new Date(`${bookingForm.checkOut}T00:00:00`)
  return Math.max(0, Math.round((end.getTime() - start.getTime()) / 86_400_000))
})
const estimatedTotal = computed(
  () => (selectedProperty.value?.pricePerNight ?? 0) * stayNights.value,
)
const averageRating = computed(() => {
  if (!propertyReviews.value.length) return null
  const total = propertyReviews.value.reduce((sum, review) => sum + review.rating, 0)
  return (total / propertyReviews.value.length).toFixed(1)
})
const ownerConfirmed = computed(() => profile.value?.isConfirmedOwner === true)
const canManageListings = computed(() => session.value?.role === 'Admin' || ownerConfirmed.value)
const pendingProperties = computed(() => adminProperties.value.filter((property) => !property.isApproved))
const pendingBookings = computed(() => adminBookings.value.filter((booking) => booking.status === 'Pending'))
const formattedCurrency = (amount: number) =>
  new Intl.NumberFormat('en-US', { style: 'currency', currency: 'EUR', maximumFractionDigits: 0 }).format(amount)
const formattedDate = (value: string) =>
  new Intl.DateTimeFormat('en-US', { month: 'short', day: 'numeric', year: 'numeric' }).format(new Date(value))

async function loadBrowse(): Promise<void> {
  loading.value = true
  pageError.value = ''
  try {
    const [cityList, result] = await Promise.all([getCities(), getProperties()])
    cities.value = cityList
    properties.value = result.items
  } catch (error) {
    pageError.value = error instanceof Error ? error.message : 'Could not load properties right now.'
  } finally {
    loading.value = false
  }
}

async function applySearch(): Promise<void> {
  loading.value = true
  pageError.value = ''
  try {
    const result = await getProperties({
      cityId: filters.cityId ? Number(filters.cityId) : undefined,
      maxPrice: filters.maxPrice ? Number(filters.maxPrice) : undefined,
      minGuests: filters.guests ? Number(filters.guests) : undefined,
    })
    properties.value = result.items
  } catch (error) {
    pageError.value = error instanceof Error ? error.message : 'Could not update your search.'
  } finally {
    loading.value = false
  }
}

function resetSearch(): void {
  filters.cityId = ''
  filters.checkIn = futureDate(14)
  filters.checkOut = futureDate(17)
  filters.guests = '2'
  filters.maxPrice = ''
  void loadBrowse()
}

function chooseView(next: View): void {
  mobileMenuOpen.value = false
  if (next === 'host' && !session.value) {
    pendingBooking.value = null
    openAuth('login')
    return
  }
  if (next === 'host' && session.value?.role !== 'Owner') {
    actionMessage.value = 'Host tools require an owner account. Sign up as a property owner to continue.'
    return
  }
  if (next === 'admin' && session.value?.role !== 'Admin') {
    actionMessage.value = 'Admin tools require an administrator account.'
    return
  }
  page.value = next
  actionMessage.value = ''
  if (next === 'bookings') void loadMyBookings()
  if (next === 'host') void loadHostDashboard()
  if (next === 'admin') void loadAdminDashboard()
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

function openAuth(mode: AuthMode): void {
  authMode.value = mode
  authError.value = ''
  modalError.value = ''
  modalSuccess.value = ''
  dialog.value = 'auth'
}

function resetModalMessages(): void {
  modalError.value = ''
  modalSuccess.value = ''
}

async function submitAuth(): Promise<void> {
  authError.value = ''
  busyAction.value = 'auth'
  try {
    if (authMode.value === 'register') {
      await register({
        name: authForm.name.trim(),
        surname: authForm.surname.trim(),
        email: authForm.email.trim(),
        password: authForm.password,
        registerAsOwner: authForm.registerAsOwner,
      })
      authMode.value = 'login'
      authForm.password = ''
      modalSuccess.value = authForm.registerAsOwner
        ? 'Registration complete. Sign in; an administrator must confirm owner accounts before listings can be created.'
        : 'Registration complete. Sign in to continue.'
      return
    }

    session.value = await login(authForm.email.trim(), authForm.password)
    authForm.password = ''
    profile.value = await getProfile(session.value.userId).catch(() => null)
    dialog.value = null
    actionMessage.value = `Logged in${profile.value?.name ? ` as ${profile.value.name}` : ''}.`
    if (pendingBooking.value) {
      const property = pendingBooking.value
      pendingBooking.value = null
      openBooking(property)
    } else if (page.value === 'host' && session.value.role === 'Owner') {
      void loadHostDashboard()
    }
  } catch (error) {
    authError.value = error instanceof Error ? error.message : 'We could not sign you in.'
  } finally {
    busyAction.value = ''
  }
}

async function signOut(): Promise<void> {
  busyAction.value = 'logout'
  try {
    await logout()
  } catch (error) {
    actionMessage.value = error instanceof Error ? error.message : 'Sign out could not be completed.'
  } finally {
    clearSession()
    session.value = null
    profile.value = null
    myBookings.value = []
    myReviews.value = []
    reviewError.value = ''
    ownerProperties.value = []
    ownerBookings.value = []
    page.value = 'explore'
    dialog.value = null
    clearAuthForm()
    busyAction.value = ''
  }
}

async function openDetails(property: Property): Promise<void> {
  selectedProperty.value = property
  propertyReviews.value = []
  detailsError.value = ''
  detailsLoading.value = true
  dialog.value = 'details'
  try {
    propertyReviews.value = await getReviews(property.id)
  } catch (error) {
    detailsError.value = error instanceof Error ? error.message : 'Reviews are unavailable right now.'
  } finally {
    detailsLoading.value = false
  }
}

function openBooking(property: Property): void {
  selectedProperty.value = property
  bookingForm.checkIn = filters.checkIn || futureDate(14)
  bookingForm.checkOut = filters.checkOut || futureDate(17)
  bookingForm.guestsCount = String(Math.min(Number(filters.guests) || 2, property.maxGuests))
  resetModalMessages()
  if (!session.value) {
    pendingBooking.value = property
    openAuth('login')
    authError.value = 'Log in to request a booking, or create an account.'
    return
  }
  if (property.ownerId === session.value.userId) {
    actionMessage.value = 'You cannot book your own listing.'
    return
  }
  dialog.value = 'booking'
}

async function submitBooking(): Promise<void> {
  if (!selectedProperty.value || !session.value) return
  resetModalMessages()
  busyAction.value = 'booking'
  try {
    await createBooking({
      propertyId: selectedProperty.value.id,
      checkInDate: `${bookingForm.checkIn}T00:00:00`,
      checkOutDate: `${bookingForm.checkOut}T00:00:00`,
      guestsCount: Number(bookingForm.guestsCount),
    })
    modalSuccess.value = 'Booking request sent. Check its status in My bookings.'
    await loadMyBookings()
  } catch (error) {
    modalError.value = error instanceof Error ? error.message : 'Your booking request could not be sent.'
  } finally {
    busyAction.value = ''
  }
}

async function loadMyBookings(): Promise<void> {
  if (!session.value) return
  const guestId = session.value.userId
  busyAction.value = 'bookings'
  pageError.value = ''
  reviewError.value = ''
  try {
    const bookings = await getBookings({ guestId })
    myBookings.value = bookings.filter((booking) => booking.guestId === guestId)
    try {
      const reviews = await getReviews()
      const guestBookingIds = new Set(myBookings.value.map((booking) => booking.id))
      myReviews.value = reviews.filter(
        (review) => review.reviewerId === guestId && guestBookingIds.has(review.bookingId),
      )
    } catch (error) {
      myReviews.value = []
      reviewError.value = error instanceof Error ? error.message : 'Could not load your reviews.'
    }
  } catch (error) {
    pageError.value = error instanceof Error ? error.message : 'Could not load your bookings.'
  } finally {
    busyAction.value = ''
  }
}

function getBookingReview(booking: Booking): Review | undefined {
  return myReviews.value.find(
    (review) => review.bookingId === booking.id && review.reviewerId === session.value?.userId,
  )
}

function openReviewDialog(booking: Booking): void {
  if (booking.status !== 'Completed' || booking.guestId !== session.value?.userId) return
  const existingReview = getBookingReview(booking)
  reviewBooking.value = booking
  editingReview.value = existingReview ?? null
  reviewForm.rating = String(existingReview?.rating ?? 5)
  reviewForm.comment = existingReview?.comment ?? ''
  resetModalMessages()
  dialog.value = 'review'
}

async function submitReview(): Promise<void> {
  if (!reviewBooking.value || !session.value) return
  if (reviewBooking.value.guestId !== session.value.userId || reviewBooking.value.status !== 'Completed') {
    modalError.value = 'Only the guest can review a completed booking.'
    return
  }
  const input = {
    bookingId: reviewBooking.value.id,
    rating: Number(reviewForm.rating),
    comment: reviewForm.comment.trim(),
  }
  if (!input.comment || !Number.isInteger(input.rating) || input.rating < 1 || input.rating > 5) {
    modalError.value = 'Choose a rating and enter a comment.'
    return
  }
  busyAction.value = 'review'
  modalError.value = ''
  try {
    const savedReview = editingReview.value
      ? await updateReview(editingReview.value.id, input)
      : await createReview(input)
    const existingIndex = myReviews.value.findIndex((review) => review.id === savedReview.id)
    if (existingIndex < 0) myReviews.value = [...myReviews.value, savedReview]
    else myReviews.value[existingIndex] = savedReview
    const wasEditing = Boolean(editingReview.value)
    closeDialog()
    actionMessage.value = wasEditing ? 'Review updated.' : 'Review submitted.'
  } catch (error) {
    modalError.value = error instanceof Error ? error.message : 'Your review could not be saved.'
  } finally {
    busyAction.value = ''
  }
}

async function cancelMyBooking(booking: Booking): Promise<void> {
  if (!window.confirm(`Cancel your booking for “${booking.propertyTitle}”?`)) return
  busyAction.value = `cancel-${booking.id}`
  try {
    await cancelBooking(booking.id)
    await loadMyBookings()
    actionMessage.value = 'Your booking has been cancelled.'
  } catch (error) {
    actionMessage.value = error instanceof Error ? error.message : 'The booking could not be cancelled.'
  } finally {
    busyAction.value = ''
  }
}

async function loadHostDashboard(): Promise<void> {
  if (!session.value) return
  busyAction.value = 'host'
  pageError.value = ''
  try {
    const [listings, requests] = await Promise.all([
      getProperties({ ownerId: session.value.userId }),
      getBookings({ ownerId: session.value.userId }),
    ])
    ownerProperties.value = listings.items
    ownerBookings.value = requests
    if (!profile.value) profile.value = await getProfile(session.value.userId)
  } catch (error) {
    pageError.value = error instanceof Error ? error.message : 'Could not load your host dashboard.'
  } finally {
    busyAction.value = ''
  }
}

async function loadAdminDashboard(): Promise<void> {
  if (session.value?.role !== 'Admin') return
  busyAction.value = 'admin'
  pageError.value = ''
  try {
    const [propertyPage, bookings, reviews, cityList] = await Promise.all([
      getProperties({ includeUnapproved: true }),
      getBookings(),
      getReviews(),
      getCities(),
    ])
    adminProperties.value = propertyPage.items
    adminBookings.value = bookings
    adminReviews.value = reviews
    adminCities.value = cityList
  } catch (error) {
    pageError.value = error instanceof Error ? error.message : 'Could not load admin data.'
  } finally {
    busyAction.value = ''
  }
}

async function refreshRoleDashboard(): Promise<void> {
  if (session.value?.role === 'Admin') await loadAdminDashboard()
  else await loadHostDashboard()
}

async function lookupAdminUser(): Promise<void> {
  const id = Number(adminUserId.value)
  if (!Number.isInteger(id) || id <= 0) {
    pageError.value = 'Enter a positive user ID.'
    adminUser.value = null
    return
  }
  pageError.value = ''
  adminUser.value = null
  busyAction.value = 'user-lookup'
  try {
    adminUser.value = await getProfile(id)
  } catch (error) {
    pageError.value = error instanceof Error ? error.message : 'Could not find that user.'
  } finally {
    busyAction.value = ''
  }
}

async function confirmAdminOwner(): Promise<void> {
  if (!adminUser.value || adminUser.value.role !== 'Owner' || adminUser.value.isConfirmedOwner) return
  busyAction.value = `confirm-owner-${adminUser.value.id}`
  pageError.value = ''
  try {
    await confirmOwner(adminUser.value.id)
    adminUser.value = { ...adminUser.value, isConfirmedOwner: true }
    actionMessage.value = 'Property owner confirmed.'
  } catch (error) {
    pageError.value = error instanceof Error ? error.message : 'Could not confirm this owner.'
  } finally {
    busyAction.value = ''
  }
}

async function removeAdminUser(): Promise<void> {
  if (!adminUser.value || adminUser.value.id === session.value?.userId) return
  if (!window.confirm(`Delete the account for ${adminUser.value.email}? This cannot be undone.`)) return
  busyAction.value = `delete-user-${adminUser.value.id}`
  pageError.value = ''
  try {
    await deleteUser(adminUser.value.id)
    adminUser.value = null
    adminUserId.value = ''
    await loadAdminDashboard()
    actionMessage.value = 'User account deleted.'
  } catch (error) {
    pageError.value = error instanceof Error ? error.message : 'Could not delete this user.'
  } finally {
    busyAction.value = ''
  }
}

function editCity(city: City): void {
  editingCityId.value = city.id
  cityForm.name = city.name
  cityForm.country = city.country
  pageError.value = ''
}

function resetCityForm(): void {
  editingCityId.value = null
  cityForm.name = ''
  cityForm.country = ''
}

async function saveCity(): Promise<void> {
  const input = { name: cityForm.name.trim(), country: cityForm.country.trim() }
  if (!input.name || !input.country) {
    pageError.value = 'Enter both a city and country.'
    return
  }
  busyAction.value = 'city-save'
  pageError.value = ''
  try {
    if (editingCityId.value === null) await createCity(input)
    else await updateCity(editingCityId.value, input)
    resetCityForm()
    await Promise.all([loadAdminDashboard(), loadBrowse()])
    actionMessage.value = 'City saved.'
  } catch (error) {
    pageError.value = error instanceof Error ? error.message : 'Could not save this city.'
  } finally {
    busyAction.value = ''
  }
}

async function removeCity(city: City): Promise<void> {
  if (!window.confirm(`Delete ${city.name}, ${city.country}?`)) return
  busyAction.value = `delete-city-${city.id}`
  pageError.value = ''
  try {
    await deleteCity(city.id)
    await Promise.all([loadAdminDashboard(), loadBrowse()])
    actionMessage.value = 'City deleted.'
  } catch (error) {
    pageError.value = error instanceof Error ? error.message : 'Could not delete this city.'
  } finally {
    busyAction.value = ''
  }
}

async function approveAdminProperty(property: Property): Promise<void> {
  busyAction.value = `approve-property-${property.id}`
  pageError.value = ''
  try {
    await approveProperty(property.id)
    property.isApproved = true
    await loadBrowse()
    actionMessage.value = 'Property approved.'
  } catch (error) {
    pageError.value = error instanceof Error ? error.message : 'Could not approve this property.'
  } finally {
    busyAction.value = ''
  }
}

async function removeAdminReview(review: Review): Promise<void> {
  if (!window.confirm(`Delete the review for “${review.propertyTitle}”?`)) return
  busyAction.value = `delete-review-${review.id}`
  pageError.value = ''
  try {
    await deleteReview(review.id)
    adminReviews.value = adminReviews.value.filter((item) => item.id !== review.id)
    actionMessage.value = 'Review deleted.'
  } catch (error) {
    pageError.value = error instanceof Error ? error.message : 'Could not delete this review.'
  } finally {
    busyAction.value = ''
  }
}

function openNewListing(): void {
  editingProperty.value = null
  listingForm.title = ''
  listingForm.description = ''
  listingForm.address = ''
  listingForm.pricePerNight = ''
  listingForm.maxGuests = '2'
  listingForm.cityId = String(cities.value[0]?.id ?? '')
  resetModalMessages()
  dialog.value = 'listing'
}

function editListing(property: Property): void {
  editingProperty.value = property
  listingForm.title = property.title
  listingForm.description = property.description
  listingForm.address = property.address
  listingForm.pricePerNight = String(property.pricePerNight)
  listingForm.maxGuests = String(property.maxGuests)
  listingForm.cityId = String(property.cityId)
  resetModalMessages()
  dialog.value = 'listing'
}

async function submitListing(): Promise<void> {
  if (!canManageListings.value) {
    modalError.value = 'Your owner account needs administrator confirmation before you can publish a listing.'
    return
  }
  if (!listingForm.cityId) {
    modalError.value = 'Choose a city for your listing.'
    return
  }
  busyAction.value = 'listing'
  resetModalMessages()
  try {
    await saveProperty({
      title: listingForm.title.trim(),
      description: listingForm.description.trim(),
      address: listingForm.address.trim(),
      pricePerNight: Number(listingForm.pricePerNight),
      maxGuests: Number(listingForm.maxGuests),
      cityId: Number(listingForm.cityId),
    }, editingProperty.value?.id)
    dialog.value = null
    actionMessage.value = editingProperty.value ? 'Your listing has been updated.' : 'Your listing was submitted for approval.'
    await Promise.all([refreshRoleDashboard(), loadBrowse()])
  } catch (error) {
    modalError.value = error instanceof Error ? error.message : 'Your listing could not be saved.'
  } finally {
    busyAction.value = ''
  }
}

async function removeListing(property: Property): Promise<void> {
  if (!window.confirm(`Delete “${property.title}”? This also removes its associated bookings and reviews.`)) return
  busyAction.value = `delete-${property.id}`
  try {
    await deleteProperty(property.id)
    actionMessage.value = 'Listing deleted.'
    await Promise.all([refreshRoleDashboard(), loadBrowse()])
  } catch (error) {
    actionMessage.value = error instanceof Error ? error.message : 'The listing could not be deleted.'
  } finally {
    busyAction.value = ''
  }
}

async function updateRequest(
  booking: Booking,
  status: 'Confirmed' | 'Rejected' | 'Completed',
): Promise<void> {
  busyAction.value = `request-${booking.id}`
  try {
    await setBookingStatus(booking.id, status)
    await refreshRoleDashboard()
    actionMessage.value = `Booking marked ${status.toLowerCase()}.`
  } catch (error) {
    actionMessage.value = error instanceof Error ? error.message : 'The booking status could not be changed.'
  } finally {
    busyAction.value = ''
  }
}

function closeDialog(): void {
  if (dialog.value === 'review') {
    reviewBooking.value = null
    editingReview.value = null
    reviewForm.rating = '5'
    reviewForm.comment = ''
  }
  dialog.value = null
  modalError.value = ''
  modalSuccess.value = ''
}

function handleKeydown(event: KeyboardEvent): void {
  if (event.key === 'Escape') {
    closeDialog()
    mobileMenuOpen.value = false
  }
}

onMounted(async () => {
  window.addEventListener('keydown', handleKeydown)
  if (session.value) {
    try {
      profile.value = await getProfile(session.value.userId)
      session.value = getSession()
    } catch {
      clearSession()
      session.value = null
    }
  }
  await loadBrowse()
})

onUnmounted(() => window.removeEventListener('keydown', handleKeydown))
</script>

<template>
  <div class="app-shell">
    <header class="site-header">
      <div class="header-inner">
        <a class="brand" href="#" aria-label="Staykind home" @click.prevent="chooseView('explore')">
          <span class="brand-mark"><House :size="19" :stroke-width="2.4" /></span>
          <span>staykind<span class="brand-dot">.</span></span>
        </a>

        <nav class="desktop-nav" aria-label="Main navigation">
          <a :class="{ active: page === 'explore' }" href="#discover" @click.prevent="chooseView('explore')">Explore</a>
          <a v-if="session" :class="{ active: page === 'bookings' }" href="#my-bookings" @click.prevent="chooseView('bookings')">My bookings</a>
          <a v-if="session?.role === 'Owner'" :class="{ active: page === 'host' }" href="#host" @click.prevent="chooseView('host')">Host dashboard</a>
          <a v-if="session?.role === 'Admin'" :class="{ active: page === 'admin' }" href="#admin" @click.prevent="chooseView('admin')">Admin</a>
        </nav>

        <div class="header-actions">
          <button v-if="session?.role !== 'Admin'" class="text-button host-link" type="button" @click="chooseView('host')">
            <span>List property</span><ArrowRight :size="15" />
          </button>
          <template v-if="session">
            <button class="avatar-button" type="button" :aria-label="`Signed in as ${session.email}`" @click="chooseView(session.role === 'Owner' ? 'host' : 'bookings')">
              <UserRound :size="17" />
            </button>
            <button class="button button-dark header-signout" type="button" :disabled="busyAction === 'logout'" @click="signOut">
              <LogOut :size="15" /><span>Sign out</span>
            </button>
          </template>
          <template v-else>
            <button class="text-button sign-in" type="button" @click="openAuth('login')">Log in</button>
            <button class="button button-dark" type="button" @click="openAuth('register')">Sign up</button>
          </template>
          <button class="mobile-menu-trigger" type="button" :aria-expanded="mobileMenuOpen" aria-label="Toggle menu" @click="mobileMenuOpen = !mobileMenuOpen">
            <X v-if="mobileMenuOpen" :size="21" /><Menu v-else :size="21" />
          </button>
        </div>
      </div>

      <Transition name="drop">
        <nav v-if="mobileMenuOpen" class="mobile-menu" aria-label="Mobile navigation">
          <a href="#discover" @click.prevent="chooseView('explore')"><Compass :size="17" /> Explore</a>
          <button v-if="session?.role !== 'Admin'" type="button" @click="chooseView('host')"><House :size="17" /> List property</button>
          <a v-if="session" href="#my-bookings" @click.prevent="chooseView('bookings')"><CalendarDays :size="17" /> My bookings</a>
          <a v-if="session?.role === 'Owner'" href="#host" @click.prevent="chooseView('host')"><LayoutDashboard :size="17" /> Host dashboard</a>
          <a v-if="session?.role === 'Admin'" href="#admin" @click.prevent="chooseView('admin')"><ShieldCheck :size="17" /> Admin</a>
          <button v-if="!session" type="button" @click="mobileMenuOpen = false; openAuth('login')"><LogIn :size="17" /> Log in</button>
          <button v-if="!session" class="mobile-signup" type="button" @click="mobileMenuOpen = false; openAuth('register')"><UserRound :size="17" /> Create account</button>
        </nav>
      </Transition>
    </header>

    <main>
      <div v-if="actionMessage" class="toast-message" role="status">
        <Check :size="16" /><span>{{ actionMessage }}</span>
        <button type="button" aria-label="Dismiss message" @click="actionMessage = ''"><X :size="15" /></button>
      </div>

      <template v-if="page === 'explore'">
        <section class="page-intro section-wrap">
          <div>
            <span class="eyebrow"><Compass :size="14" /> Find a property</span>
            <h1>Find a place to stay</h1>
            <p>Search properties, choose dates, and send a booking request.</p>
          </div>
        </section>

        <section id="discover" class="search-section section-wrap" aria-label="Search properties">
          <form class="search-panel" @submit.prevent="applySearch">
            <label class="search-field destination-field">
              <span class="field-label"><MapPin :size="14" /> Destination</span>
              <select v-model="filters.cityId" aria-label="Choose a destination">
                <option value="">Anywhere</option>
                <option v-for="city in cities" :key="city.id" :value="String(city.id)">{{ city.name }}, {{ city.country }}</option>
              </select>
            </label>
            <label class="search-field">
              <span class="field-label"><CalendarDays :size="14" /> Check in</span>
              <input v-model="filters.checkIn" type="date" :min="localDate(today)" aria-label="Check-in date" />
            </label>
            <label class="search-field">
              <span class="field-label"><CalendarDays :size="14" /> Check out</span>
              <input v-model="filters.checkOut" type="date" :min="filters.checkIn || localDate(today)" aria-label="Check-out date" />
            </label>
            <label class="search-field">
              <span class="field-label"><UsersRound :size="14" /> Guests</span>
              <select v-model="filters.guests" aria-label="Number of guests">
                <option value="">Any number</option>
                <option v-for="count in 8" :key="count" :value="String(count)">{{ count }} {{ count === 1 ? 'guest' : 'guests' }}</option>
              </select>
            </label>
            <label class="search-field price-field">
              <span class="field-label">Max / night</span>
              <input v-model="filters.maxPrice" type="number" min="1" step="5" placeholder="No limit" aria-label="Maximum price per night in euros" />
            </label>
            <button class="search-submit" type="submit" :disabled="loading" aria-label="Search stays"><Search :size="20" /><span>Find a stay</span></button>
          </form>
          <div class="search-help">
            <p class="search-note"><ShieldCheck :size="14" /> Availability is checked when you send a booking request.</p>
            <button type="button" class="info-link" @click="dialog = 'info'">Booking information <ArrowRight :size="14" /></button>
          </div>
        </section>

        <section class="stays-section section-wrap">
          <div class="section-heading">
            <div>
              <span class="eyebrow section-eyebrow">Available properties</span>
              <h2>{{ selectedCity ? `Properties in ${selectedCity.name}` : 'Browse properties' }}</h2>
              <p>Review property details and submit a booking request.</p>
            </div>
            <button class="subtle-link" type="button" @click="resetSearch">Clear filters <X :size="15" /></button>
          </div>

          <div v-if="pageError" class="notice notice-error" role="alert">
            <span>{{ pageError }}</span><button type="button" @click="loadBrowse">Try again</button>
          </div>
          <div v-else-if="loading && !properties.length" class="property-grid">
            <div v-for="index in 3" :key="index" class="property-skeleton" aria-hidden="true"><div class="skeleton-image"></div><div class="skeleton-line"></div><div class="skeleton-line short"></div></div>
          </div>
          <div v-else-if="!properties.length" class="empty-state">
            <span class="empty-icon"><Search :size="22" /></span>
            <h3>No properties found</h3>
            <p>Try changing the city or search filters.</p>
            <button class="button button-outline" type="button" @click="resetSearch">Clear filters</button>
          </div>
          <div v-else class="property-grid">
            <article v-for="(property, index) in properties" :key="property.id" class="property-card" :style="{ '--card-index': index }">
              <button class="property-photo" type="button" :aria-label="`View ${property.title} details`" @click="openDetails(property)">
                <img :src="photoUrl(property.id)" :alt="`Interior of ${property.title}`" loading="lazy" />
                <span v-if="property.isApproved" class="approved-badge"><ShieldCheck :size="13" /> Approved</span>
                <span class="photo-arrow"><ArrowRight :size="17" /></span>
              </button>
              <div class="property-card-info">
                <div class="property-title-row">
                  <button class="property-title" type="button" @click="openDetails(property)">{{ property.title }}</button>
                  <span class="property-price">{{ formattedCurrency(property.pricePerNight) }}<small> / night</small></span>
                </div>
                <p class="property-location"><MapPin :size="13" /> {{ property.cityName }} <span>·</span> {{ property.address }}</p>
                <div class="property-meta">
                  <span><UsersRound :size="14" /> Up to {{ property.maxGuests }} guests</span>
                  <button type="button" @click="openBooking(property)">Request booking <ArrowRight :size="14" /></button>
                </div>
              </div>
            </article>
          </div>
        </section>

      </template>

      <section v-else-if="page === 'bookings'" id="my-bookings" class="workspace-section section-wrap">
        <div class="workspace-heading">
          <div><span class="eyebrow"><CalendarDays :size="14" /> Booking history</span><h1>My bookings</h1><p>Bookings where you are the guest.</p></div>
          <button class="button button-outline" type="button" @click="chooseView('explore')"><Compass :size="16" /> Browse properties</button>
        </div>
        <div v-if="reviewError" class="notice notice-error" role="alert"><span>Review history unavailable: {{ reviewError }}</span><button type="button" @click="loadMyBookings">Retry</button></div>
        <div v-if="pageError" class="notice notice-error" role="alert"><span>{{ pageError }}</span><button type="button" @click="loadMyBookings">Try again</button></div>
        <div v-else-if="busyAction === 'bookings' && !myBookings.length" class="loading-line">Loading bookings…</div>
        <div v-else-if="!myBookings.length" class="empty-state lined">
          <span class="empty-icon"><CalendarDays :size="22" /></span><h3>No bookings yet</h3><p>Your guest bookings will appear here.</p><button class="button button-dark" type="button" @click="chooseView('explore')">Browse properties <ArrowRight :size="16" /></button>
        </div>
        <div v-else class="booking-list">
          <article v-for="booking in myBookings" :key="booking.id" class="booking-card">
            <img :src="photoUrl(booking.propertyId, 640)" :alt="`Interior of ${booking.propertyTitle}`" loading="lazy" />
            <div class="booking-info"><div class="booking-heading"><h2>{{ booking.propertyTitle }}</h2><span class="status-pill" :class="`status-${booking.status.toLowerCase()}`">{{ booking.status }}</span></div><p><CalendarDays :size="14" /> {{ formattedDate(booking.checkInDate) }} — {{ formattedDate(booking.checkOutDate) }}</p><p><UsersRound :size="14" /> {{ booking.guestsCount }} {{ booking.guestsCount === 1 ? 'guest' : 'guests' }} <span class="booking-divider">·</span> {{ formattedCurrency(booking.totalPrice) }} total</p><div v-if="booking.status === 'Pending' || booking.status === 'Confirmed'" class="booking-actions"><button type="button" :disabled="busyAction === `cancel-${booking.id}`" @click="cancelMyBooking(booking)">{{ busyAction === `cancel-${booking.id}` ? 'Cancelling…' : 'Cancel booking' }}</button></div><div v-if="booking.status === 'Completed'" class="booking-actions review-actions"><span v-if="getBookingReview(booking)" class="muted-small">{{ getBookingReview(booking)?.rating }}/5 review submitted</span><button type="button" @click="openReviewDialog(booking)">{{ getBookingReview(booking) ? 'Edit review' : 'Leave review' }}</button></div></div>
          </article>
        </div>
      </section>

      <section v-else-if="page === 'admin'" id="admin" class="workspace-section admin-workspace section-wrap">
        <div class="workspace-heading">
          <div><span class="eyebrow"><ShieldCheck :size="14" /> Administration</span><h1>Admin dashboard</h1><p>Review listings, bookings, reviews, cities, and user accounts.</p></div>
          <button class="button button-outline" type="button" @click="loadAdminDashboard"><ArrowRight :size="16" /> Refresh</button>
        </div>
        <div v-if="pageError" class="notice notice-error" role="alert"><span>{{ pageError }}</span><button type="button" @click="loadAdminDashboard">Try again</button></div>
        <div class="admin-stat-grid" aria-label="Admin overview">
          <div class="admin-stat"><span>Needs approval</span><strong>{{ pendingProperties.length }}</strong></div>
          <div class="admin-stat"><span>Pending bookings</span><strong>{{ pendingBookings.length }}</strong></div>
          <div class="admin-stat"><span>Cities</span><strong>{{ adminCities.length }}</strong></div>
          <div class="admin-stat"><span>Reviews</span><strong>{{ adminReviews.length }}</strong></div>
        </div>

        <div v-if="busyAction === 'admin' && !adminProperties.length && !adminCities.length" class="loading-line">Loading admin data…</div>
        <div v-else class="admin-grid">
          <section class="dashboard-panel admin-panel admin-panel-wide">
            <div class="panel-heading"><div><span class="eyebrow">Property moderation</span><h2>Properties <span class="count-bubble">{{ adminProperties.length }}</span></h2></div></div>
            <div v-if="!adminProperties.length" class="panel-empty"><House :size="22" /><p>No properties to review.</p></div>
            <div v-else class="admin-list">
              <article v-for="property in adminProperties" :key="property.id" class="admin-row">
                <div class="admin-row-main">
                  <strong>{{ property.title }}</strong>
                  <p>{{ property.cityName }} · {{ property.ownerName }} · {{ formattedCurrency(property.pricePerNight) }} / night</p>
                  <span class="status-pill" :class="property.isApproved ? 'status-confirmed' : 'status-pending'">{{ property.isApproved ? 'Approved' : 'Needs approval' }}</span>
                </div>
                <div class="admin-row-actions">
                  <button v-if="!property.isApproved" class="button button-dark button-small" type="button" :disabled="busyAction === `approve-property-${property.id}`" @click="approveAdminProperty(property)">Approve</button>
                  <button class="button button-outline button-small" type="button" @click="editListing(property)">Edit</button>
                  <button class="icon-button danger-icon" type="button" :aria-label="`Delete ${property.title}`" @click="removeListing(property)"><Trash2 :size="15" /></button>
                </div>
              </article>
            </div>
          </section>

          <section class="dashboard-panel admin-panel">
            <div class="panel-heading"><div><span class="eyebrow">Location data</span><h2>Cities <span class="count-bubble">{{ adminCities.length }}</span></h2></div></div>
            <form class="admin-city-form" @submit.prevent="saveCity">
              <label class="form-field"><span>City</span><input v-model="cityForm.name" maxlength="100" required /></label>
              <label class="form-field"><span>Country</span><input v-model="cityForm.country" maxlength="100" required /></label>
              <div class="admin-row-actions">
                <button class="button button-dark button-small" type="submit" :disabled="busyAction === 'city-save'">{{ editingCityId === null ? 'Add city' : 'Save city' }}</button>
                <button v-if="editingCityId !== null" class="button button-outline button-small" type="button" @click="resetCityForm">Cancel</button>
              </div>
            </form>
            <div v-if="!adminCities.length" class="panel-empty"><MapPin :size="22" /><p>No cities found.</p></div>
            <div class="admin-list">
              <article v-for="city in adminCities" :key="city.id" class="admin-row">
                <div class="admin-row-main"><strong>{{ city.name }}</strong><p>{{ city.country }}</p></div>
                <div class="admin-row-actions">
                  <button class="icon-button" type="button" :aria-label="`Edit ${city.name}`" @click="editCity(city)"><Pencil :size="15" /></button>
                  <button class="icon-button danger-icon" type="button" :aria-label="`Delete ${city.name}`" @click="removeCity(city)"><Trash2 :size="15" /></button>
                </div>
              </article>
            </div>
          </section>

          <section class="dashboard-panel admin-panel">
            <div class="panel-heading"><div><span class="eyebrow">Account tools</span><h2>Find a user</h2></div></div>
            <p class="admin-help">Look up an account by ID to confirm an owner or remove an account. The current API does not provide a user directory.</p>
            <form class="admin-lookup-form" @submit.prevent="lookupAdminUser">
              <label class="form-field"><span>User ID</span><input v-model="adminUserId" type="number" min="1" step="1" required /></label>
              <button class="button button-dark button-small" type="submit" :disabled="busyAction === 'user-lookup'"><Search :size="15" /> Find user</button>
            </form>
            <article v-if="adminUser" class="admin-user-card">
              <div class="admin-user-info">
                <strong>{{ adminUser.name }} {{ adminUser.surname }}</strong>
                <span>{{ adminUser.email }}</span>
                <span class="status-pill">{{ adminUser.role }}<template v-if="adminUser.role === 'Owner'"> · {{ adminUser.isConfirmedOwner ? 'Confirmed' : 'Unconfirmed' }}</template></span>
              </div>
              <div class="admin-row-actions">
                <button v-if="adminUser.role === 'Owner' && !adminUser.isConfirmedOwner" class="button button-dark button-small" type="button" :disabled="busyAction === `confirm-owner-${adminUser.id}`" @click="confirmAdminOwner">Confirm owner</button>
                <button class="button button-outline button-small danger-button" type="button" :disabled="adminUser.id === session?.userId || busyAction === `delete-user-${adminUser.id}`" @click="removeAdminUser">Delete account</button>
              </div>
            </article>
          </section>

          <section class="dashboard-panel admin-panel admin-panel-wide">
            <div class="panel-heading"><div><span class="eyebrow">Booking oversight</span><h2>Bookings <span class="count-bubble">{{ adminBookings.length }}</span></h2></div></div>
            <div v-if="!adminBookings.length" class="panel-empty"><CalendarDays :size="22" /><p>No bookings found.</p></div>
            <div v-else class="admin-list">
              <article v-for="booking in adminBookings" :key="booking.id" class="admin-row admin-booking">
                <div class="admin-row-main">
                  <div class="booking-heading"><strong>{{ booking.propertyTitle }}</strong><span class="status-pill" :class="`status-${booking.status.toLowerCase()}`">{{ booking.status }}</span></div>
                  <p>{{ booking.guestName }} · {{ formattedDate(booking.checkInDate) }} — {{ formattedDate(booking.checkOutDate) }} · {{ formattedCurrency(booking.totalPrice) }}</p>
                </div>
                <div v-if="booking.status === 'Pending' || booking.status === 'Confirmed'" class="admin-row-actions">
                  <template v-if="booking.status === 'Pending'">
                    <button class="button button-outline button-small" type="button" :disabled="busyAction === `request-${booking.id}`" @click="updateRequest(booking, 'Rejected')">Reject</button>
                    <button class="button button-dark button-small" type="button" :disabled="busyAction === `request-${booking.id}`" @click="updateRequest(booking, 'Confirmed')">Confirm</button>
                  </template>
                  <button v-else class="button button-outline button-small" type="button" :disabled="busyAction === `request-${booking.id}`" @click="updateRequest(booking, 'Completed')">Mark complete</button>
                </div>
              </article>
            </div>
          </section>

          <section class="dashboard-panel admin-panel admin-panel-wide">
            <div class="panel-heading"><div><span class="eyebrow">Content moderation</span><h2>Reviews <span class="count-bubble">{{ adminReviews.length }}</span></h2></div></div>
            <div v-if="!adminReviews.length" class="panel-empty"><Star :size="22" /><p>No reviews found.</p></div>
            <div v-else class="admin-list">
              <article v-for="review in adminReviews" :key="review.id" class="admin-row">
                <div class="admin-row-main">
                  <strong>{{ review.propertyTitle }} · {{ review.rating }}/5</strong>
                  <p>{{ review.reviewerName }} · {{ formattedDate(review.createdAt) }}</p>
                  <p class="admin-review-comment">{{ review.comment }}</p>
                </div>
                <button class="button button-outline button-small danger-button" type="button" :disabled="busyAction === `delete-review-${review.id}`" @click="removeAdminReview(review)">Delete review</button>
              </article>
            </div>
          </section>
        </div>
      </section>

      <section v-else-if="page === 'host'" class="workspace-section host-workspace section-wrap">
        <div class="workspace-heading">
          <div><span class="eyebrow"><LayoutDashboard :size="14" /> Owner tools</span><h1>Host dashboard</h1><p>Manage your properties and guest bookings.</p></div>
          <button class="button button-dark" type="button" :disabled="!ownerConfirmed" @click="openNewListing"><House :size="16" /> Add property</button>
        </div>
        <div v-if="profile && !ownerConfirmed" class="notice notice-warm" role="status"><ShieldCheck :size="18" /><span><strong>Owner account confirmation required.</strong> An administrator must confirm your account before you can create or publish listings.</span></div>
        <div v-if="pageError" class="notice notice-error" role="alert"><span>{{ pageError }}</span><button type="button" @click="loadHostDashboard">Try again</button></div>
        <div class="host-columns">
          <section class="dashboard-panel">
            <div class="panel-heading"><div><span class="eyebrow">Your properties</span><h2>Listings <span class="count-bubble">{{ ownerProperties.length }}</span></h2></div><button class="mini-action" type="button" :disabled="!ownerConfirmed" @click="openNewListing"><span>New property</span><ArrowRight :size="15" /></button></div>
            <div v-if="busyAction === 'host' && !ownerProperties.length" class="loading-line">Gathering your listings…</div>
            <div v-else-if="!ownerProperties.length" class="panel-empty"><House :size="22" /><p>No properties listed.</p></div>
            <article v-for="property in ownerProperties" :key="property.id" class="host-listing">
              <img :src="photoUrl(property.id, 420)" :alt="`Interior of ${property.title}`" loading="lazy" />
              <div class="host-listing-main"><div class="host-listing-title"><strong>{{ property.title }}</strong><span :class="['status-pill', property.isApproved ? 'status-confirmed' : 'status-pending']">{{ property.isApproved ? 'Live' : 'In review' }}</span></div><p><MapPin :size="13" /> {{ property.cityName }} · {{ formattedCurrency(property.pricePerNight) }} / night</p></div>
              <div class="host-listing-actions"><button class="icon-button" type="button" :aria-label="`Edit ${property.title}`" @click="editListing(property)"><Pencil :size="15" /></button><button class="icon-button danger-icon" type="button" :aria-label="`Delete ${property.title}`" @click="removeListing(property)"><Trash2 :size="15" /></button></div>
            </article>
          </section>

          <section class="dashboard-panel">
            <div class="panel-heading"><div><span class="eyebrow">Bookings at your properties</span><h2>Guest bookings <span class="count-bubble">{{ ownerBookings.length }}</span></h2></div></div>
            <div v-if="!ownerBookings.length" class="panel-empty"><CalendarDays :size="22" /><p>No guest bookings yet.</p></div>
            <article v-for="booking in ownerBookings" :key="booking.id" class="request-card">
              <div class="request-topline"><span class="request-guest"><span class="guest-avatar">{{ booking.guestName.slice(0, 1) }}</span><span><strong>{{ booking.guestName }}</strong><small>{{ booking.propertyTitle }}</small></span></span><span class="status-pill" :class="`status-${booking.status.toLowerCase()}`">{{ booking.status }}</span></div>
              <div class="request-details"><span><CalendarDays :size="14" /> {{ formattedDate(booking.checkInDate) }} — {{ formattedDate(booking.checkOutDate) }}</span><span><UsersRound :size="14" /> {{ booking.guestsCount }} guests</span><strong>{{ formattedCurrency(booking.totalPrice) }}</strong></div>
              <div v-if="booking.status === 'Pending'" class="request-actions">
                <span v-if="!ownerConfirmed" class="muted-small">Available after account confirmation</span>
                <template v-else><button class="button button-outline request-reject" type="button" :disabled="busyAction === `request-${booking.id}`" @click="updateRequest(booking, 'Rejected')">Decline</button><button class="button button-dark request-confirm" type="button" :disabled="busyAction === `request-${booking.id}`" @click="updateRequest(booking, 'Confirmed')"><Check :size="15" /> Confirm booking</button></template>
              </div>
            </article>
          </section>
        </div>
      </section>
    </main>

    <footer class="site-footer">
      <div class="footer-main">
        <a class="brand footer-brand" href="#" @click.prevent="chooseView('explore')"><span class="brand-mark"><House :size="18" :stroke-width="2.4" /></span><span>staykind<span class="brand-dot">.</span></span></a>
        <nav class="footer-links" aria-label="Footer navigation">
          <a href="#discover" @click.prevent="chooseView('explore')">Explore properties</a>
          <a v-if="session" href="#my-bookings" @click.prevent="chooseView('bookings')">My bookings</a>
          <a v-if="session?.role === 'Owner'" href="#host" @click.prevent="chooseView('host')">Host dashboard</a>
          <a v-if="session?.role === 'Admin'" href="#admin" @click.prevent="chooseView('admin')">Admin</a>
          <button type="button" @click="dialog = 'info'">Booking information</button>
        </nav>
      </div>
      <div class="footer-meta"><span>© 2026 Staykind</span><span>Property booking service</span></div>
    </footer>

    <Teleport to="body">
      <Transition name="modal">
        <div v-if="dialog" class="modal-backdrop" @click.self="closeDialog">
          <section class="modal-card" :class="`modal-${dialog}`" role="dialog" aria-modal="true" :aria-label="dialog === 'auth' ? (authMode === 'login' ? 'Log in' : 'Create an account') : dialog === 'booking' ? 'Request a booking' : dialog === 'details' ? 'Property details' : dialog === 'listing' ? 'Manage a property' : dialog === 'review' ? (editingReview ? 'Edit review' : 'Leave review') : 'Booking information'">
            <button class="modal-close" type="button" aria-label="Close dialog" @click="closeDialog"><X :size="19" /></button>

            <template v-if="dialog === 'auth'">
              <div class="modal-icon"><UserRound :size="20" /></div>
              <span class="eyebrow">{{ authMode === 'login' ? 'Account' : 'Create account' }}</span>
              <h2>{{ authMode === 'login' ? 'Log in' : 'Create an account' }}</h2>
              <p class="modal-lead">{{ authMode === 'login' ? 'Log in to book properties or manage your listings.' : 'Create an account to book properties or list a property.' }}</p>
              <div v-if="modalSuccess" class="notice notice-success" role="status">{{ modalSuccess }}</div>
              <form class="stacked-form" @submit.prevent="submitAuth">
                <template v-if="authMode === 'register'">
                  <div class="form-pair"><label class="form-field"><span>First name</span><input v-model="authForm.name" autocomplete="given-name" required /></label><label class="form-field"><span>Last name</span><input v-model="authForm.surname" autocomplete="family-name" required /></label></div>
                </template>
                <label class="form-field"><span>Email address</span><input v-model="authForm.email" type="email" autocomplete="email" placeholder="you@example.com" required /></label>
                <label class="form-field"><span>Password</span><input v-model="authForm.password" type="password" :autocomplete="authMode === 'login' ? 'current-password' : 'new-password'" minlength="8" :pattern="authMode === 'register' ? '(?=.*[a-z])(?=.*[A-Z])(?=.*\\d).{8,}' : undefined" :title="authMode === 'register' ? 'Use at least 8 characters, including an uppercase letter, a lowercase letter, and a number.' : undefined" placeholder="At least 8 characters" required /></label>
                <label v-if="authMode === 'register'" class="check-row"><input v-model="authForm.registerAsOwner" type="checkbox" /><span class="check-box"><Check :size="13" /></span><span><strong>Register as a property owner</strong><small>An administrator must confirm owner accounts before they can create listings.</small></span></label>
                <p v-if="authError" class="form-error" role="alert">{{ authError }}</p>
                <button class="button button-dark form-submit" type="submit" :disabled="busyAction === 'auth'"><span>{{ busyAction === 'auth' ? 'Just a moment…' : authMode === 'login' ? 'Log in' : 'Create account' }}</span><ArrowRight v-if="busyAction !== 'auth'" :size="16" /></button>
              </form>
              <p class="modal-switch">{{ authMode === 'login' ? 'Need an account?' : 'Already registered?' }} <button type="button" @click="authMode = authMode === 'login' ? 'register' : 'login'; authError = ''; modalSuccess = ''">{{ authMode === 'login' ? 'Create account' : 'Log in' }}</button></p>
            </template>

            <template v-else-if="dialog === 'details' && selectedProperty">
              <div class="detail-photo"><img :src="photoUrl(selectedProperty.id, 1100)" :alt="`Interior of ${selectedProperty.title}`" /></div>
              <div class="detail-content">
                <div class="detail-overline"><span><MapPin :size="14" /> {{ selectedProperty.cityName }} · {{ selectedProperty.address }}</span><span v-if="averageRating" class="detail-rating"><Star :size="14" fill="currentColor" /> {{ averageRating }} <small>({{ propertyReviews.length }} reviews)</small></span></div>
                <h2>{{ selectedProperty.title }}</h2>
                <p class="detail-host">Hosted by {{ selectedProperty.ownerName }} <span>·</span> Up to {{ selectedProperty.maxGuests }} guests</p>
                <p class="detail-description">{{ selectedProperty.description }}</p>
                <div v-if="detailsLoading" class="loading-line">Loading reviews…</div>
                <div v-else-if="propertyReviews.length" class="review-snippet"><span class="review-stars" aria-label="Guest rating">{{ '★'.repeat(propertyReviews[0]?.rating ?? 0) }}</span><p>“{{ propertyReviews[0]?.comment }}”</p><small>{{ propertyReviews[0]?.reviewerName }} · {{ formattedDate(propertyReviews[0]?.createdAt ?? '') }}</small></div>
                <p v-else-if="detailsError" class="muted-small">{{ detailsError }}</p>
                <p v-else class="muted-small">No reviews yet.</p>
                <div class="detail-bottom"><span class="detail-price">{{ formattedCurrency(selectedProperty.pricePerNight) }} <small>/ night</small></span><button class="button button-dark" type="button" @click="openBooking(selectedProperty)">Request to book <ArrowRight :size="16" /></button></div>
              </div>
            </template>

            <template v-else-if="dialog === 'booking' && selectedProperty">
              <div class="modal-icon"><CalendarDays :size="20" /></div>
              <span class="eyebrow">New booking</span>
              <h2>Request to book</h2>
              <p class="modal-lead">{{ selectedProperty.title }} · {{ selectedProperty.cityName }}</p>
              <form class="stacked-form" @submit.prevent="submitBooking">
                <div class="form-pair"><label class="form-field"><span>Check in</span><input v-model="bookingForm.checkIn" type="date" :min="localDate(today)" required /></label><label class="form-field"><span>Check out</span><input v-model="bookingForm.checkOut" type="date" :min="bookingForm.checkIn || localDate(today)" required /></label></div>
                <label class="form-field"><span>Guests</span><select v-model="bookingForm.guestsCount" required><option v-for="count in selectedProperty.maxGuests" :key="count" :value="String(count)">{{ count }} {{ count === 1 ? 'guest' : 'guests' }}</option></select></label>
                <div class="estimate-row"><span>{{ formattedCurrency(selectedProperty.pricePerNight) }} × {{ stayNights }} nights</span><strong>{{ formattedCurrency(estimatedTotal) }}</strong></div>
                <p class="booking-note"><ShieldCheck :size="15" /> The host must confirm your request. This API does not process payments.</p>
                <p v-if="modalError" class="form-error" role="alert">{{ modalError }}</p>
                <div v-if="modalSuccess" class="notice notice-success" role="status">{{ modalSuccess }} <button type="button" class="inline-action" @click="closeDialog(); chooseView('bookings')">View my bookings</button></div>
                <button v-if="!modalSuccess" class="button button-dark form-submit" type="submit" :disabled="busyAction === 'booking' || stayNights < 1"><span>{{ busyAction === 'booking' ? 'Sending request…' : 'Send booking request' }}</span><ArrowRight :size="16" /></button>
              </form>
            </template>

            <template v-else-if="dialog === 'listing'">
              <div class="modal-icon"><House :size="20" /></div>
              <span class="eyebrow">{{ editingProperty ? 'Edit property' : 'New property' }}</span>
              <h2>{{ editingProperty ? 'Edit property details' : 'Add a property' }}</h2>
              <p class="modal-lead">Enter the property details and submit them for approval.</p>
              <form class="stacked-form" @submit.prevent="submitListing">
                <label class="form-field"><span>Property name</span><input v-model="listingForm.title" maxlength="120" required /></label>
                <label class="form-field"><span>Description</span><textarea v-model="listingForm.description" rows="3" maxlength="1200" required></textarea></label>
                <label class="form-field"><span>Street address</span><input v-model="listingForm.address" maxlength="200" placeholder="Street and number" required /></label>
                <div class="form-pair"><label class="form-field"><span>City</span><select v-model="listingForm.cityId" required><option value="" disabled>Choose a city</option><option v-for="city in cities" :key="city.id" :value="String(city.id)">{{ city.name }}, {{ city.country }}</option></select></label><label class="form-field"><span>Guests</span><input v-model="listingForm.maxGuests" type="number" min="1" max="100" required /></label></div>
                <label class="form-field"><span>Price per night (€)</span><input v-model="listingForm.pricePerNight" type="number" min="1" max="100000" step="1" required /></label>
                <p v-if="modalError" class="form-error" role="alert">{{ modalError }}</p>
                <button class="button button-dark form-submit" type="submit" :disabled="busyAction === 'listing' || !canManageListings"><span>{{ busyAction === 'listing' ? 'Saving property…' : editingProperty ? 'Save changes' : 'Submit for review' }}</span><ArrowRight :size="16" /></button>
              </form>
            </template>

            <template v-else-if="dialog === 'review' && reviewBooking">
              <div class="modal-icon"><Star :size="20" /></div>
              <span class="eyebrow">Completed booking</span>
              <h2>{{ editingReview ? 'Edit your review' : 'Leave a review' }}</h2>
              <p class="modal-lead">{{ reviewBooking.propertyTitle }}</p>
              <form class="stacked-form" @submit.prevent="submitReview">
                <label class="form-field"><span>Rating</span><select v-model="reviewForm.rating" required><option v-for="rating in [5, 4, 3, 2, 1]" :key="rating" :value="String(rating)">{{ rating }} out of 5</option></select></label>
                <label class="form-field"><span>Your review</span><textarea v-model="reviewForm.comment" rows="4" maxlength="2000" placeholder="Share your experience" required></textarea></label>
                <p v-if="modalError" class="form-error" role="alert">{{ modalError }}</p>
                <div class="review-form-actions">
                  <button class="button button-outline" type="button" @click="closeDialog">Cancel</button>
                  <button class="button button-dark" type="submit" :disabled="busyAction === 'review'"><span>{{ busyAction === 'review' ? 'Saving…' : editingReview ? 'Save changes' : 'Submit review' }}</span><ArrowRight v-if="busyAction !== 'review'" :size="16" /></button>
                </div>
              </form>
            </template>

            <template v-else-if="dialog === 'info'">
              <div class="modal-icon"><CalendarDays :size="20" /></div>
              <span class="eyebrow">Booking information</span>
              <h2>How bookings work</h2>
              <p class="modal-lead">Choose a property and dates, then send a booking request. Availability is checked when the request is submitted.</p>
              <div class="info-list">
                <p><strong>Guests</strong><span>Your bookings list includes reservations where you are the guest.</span></p>
                <p><strong>Property owners</strong><span>Owners confirm or decline requests from their host dashboard. Owner accounts require administrator confirmation.</span></p>
                <p><strong>Payments</strong><span>Payments are not processed by this application.</span></p>
              </div>
              <button class="button button-dark form-submit" type="button" @click="closeDialog">Close</button>
            </template>
          </section>
        </div>
      </Transition>
    </Teleport>
  </div>
</template>
