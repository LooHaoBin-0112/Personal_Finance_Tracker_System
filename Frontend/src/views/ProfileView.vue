<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { onBeforeRouteLeave } from 'vue-router'

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5012'
const USER_ID = localStorage.getItem('easyfin-user-id') || 'CUS0001'

const profile = reactive({
  firstName: '',
  lastName: '',
  email: '',
  birthday: '',
  gender: '',
  phoneNumber: '',
  address: '',
})

const savedProfile = ref(null)
const phoneChangeAvailable = ref(true)
const nextPhoneChangeAt = ref('')
const isLoading = ref(true)
const isSaving = ref(false)
const saveMessage = ref('')
const errorMessage = ref('')
const showResetConfirmation = ref(false)
const showDiscardConfirmation = ref(false)
let resolveRouteDecision = null

const hasUnsavedProfileChanges = computed(() => {
  if (!savedProfile.value) return false
  return Object.keys(profile).some((fieldName) => profile[fieldName] !== savedProfile.value[fieldName])
})

const phoneChangeHint = computed(() => {
  if (phoneChangeAvailable.value) {
    return 'For security verification. Phone number can only be changed once every 30 days.'
  }

  const availableDate = nextPhoneChangeAt.value
    ? new Date(nextPhoneChangeAt.value).toLocaleDateString('en-MY', { day: 'numeric', month: 'short', year: 'numeric' })
    : 'after the 30-day cooling period'

  return `Phone number was recently updated. You can change it again on ${availableDate}.`
})

function getPhoneDigits(value) {
  let digits = String(value || '').replace(/\\D/g, '')
  if (digits.startsWith('60')) digits = digits.slice(2)
  if (digits.startsWith('0')) digits = digits.slice(1)
  return digits.slice(0, 10)
}

function updatePhoneDigits(event) {
  profile.phoneNumber = event.target.value.replace(/\\D/g, '').slice(0, 10)
}

function copyProfileValues(source) {
  Object.keys(profile).forEach((fieldName) => {
    profile[fieldName] = source[fieldName] ?? ''
  })
}

async function readApiError(response) {
  const responseText = await response.text()
  if (!responseText) return `Request failed (HTTP ${response.status}).`

  try {
    const responseData = JSON.parse(responseText)
    return responseData.message || responseData.title || responseText
  } catch {
    return responseText
  }
}

async function loadProfile() {
  isLoading.value = true
  errorMessage.value = ''

  try {
    const response = await fetch(`${API_BASE_URL}/api/finance/profile?userId=${encodeURIComponent(USER_ID)}`)
    if (!response.ok) throw new Error(await readApiError(response))

    const profileData = await response.json()
    const loadedProfile = {
      firstName: profileData.firstName || '',
      lastName: profileData.lastName || '',
      email: profileData.email || '',
      birthday: profileData.dateOfBirth || '',
      gender: profileData.gender || '',
      phoneNumber: getPhoneDigits(profileData.phoneNumber),
      address: profileData.address || '',
    }

    copyProfileValues(loadedProfile)
    savedProfile.value = { ...loadedProfile }
    phoneChangeAvailable.value = profileData.phoneChangeAvailable !== false
    nextPhoneChangeAt.value = profileData.nextPhoneChangeAt || ''
  } catch (error) {
    errorMessage.value = error.message || 'Unable to load your profile. Please try again.'
  } finally {
    isLoading.value = false
  }
}

async function saveProfile() {
  saveMessage.value = ''
  errorMessage.value = ''

  if (isSaving.value) return

  isSaving.value = true

  try {
    const response = await fetch(`${API_BASE_URL}/api/finance/profile?userId=${encodeURIComponent(USER_ID)}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        userId: USER_ID,
        firstName: profile.firstName,
        lastName: profile.lastName,
        email: profile.email,
        dateOfBirth: profile.birthday || null,
        gender: profile.gender || null,
        phoneNumber: profile.phoneNumber ? `+60${profile.phoneNumber}` : null,
        address: profile.address || null,
      }),
    })

    if (!response.ok) throw new Error(await readApiError(response))

    const updatedProfile = await response.json()
    const savedValues = {
      firstName: updatedProfile.firstName || '',
      lastName: updatedProfile.lastName || '',
      email: updatedProfile.email || '',
      birthday: updatedProfile.dateOfBirth || '',
      gender: updatedProfile.gender || '',
      phoneNumber: getPhoneDigits(updatedProfile.phoneNumber),
      address: updatedProfile.address || '',
    }

    copyProfileValues(savedValues)
    savedProfile.value = { ...savedValues }
    phoneChangeAvailable.value = updatedProfile.phoneChangeAvailable !== false
    nextPhoneChangeAt.value = updatedProfile.nextPhoneChangeAt || ''
    saveMessage.value = 'Your profile has been updated successfully.'
  } catch (error) {
    errorMessage.value = error.message || 'Unable to save your profile. Please try again.'
  } finally {
    isSaving.value = false
  }
}

function resetProfileChanges() {
  if (savedProfile.value) copyProfileValues(savedProfile.value)
  saveMessage.value = ''
  errorMessage.value = ''
  showResetConfirmation.value = false
}

function cancelDiscardConfirmation() {
  showDiscardConfirmation.value = false
  if (resolveRouteDecision) {
    resolveRouteDecision(false)
    resolveRouteDecision = null
  }
}

function discardAndLeave() {
  showDiscardConfirmation.value = false
  if (resolveRouteDecision) {
    resolveRouteDecision(true)
    resolveRouteDecision = null
  }
}

onBeforeRouteLeave(() => {
  if (!hasUnsavedProfileChanges.value) return true

  showDiscardConfirmation.value = true
  return new Promise((resolve) => {
    resolveRouteDecision = resolve
  })
})

onMounted(loadProfile)
</script>

<template>
  <div class="profile-page">
    <div class="page-heading profile-heading">
      <div>
        <h1>Profile</h1>
        <p>Manage your personal information and account details.</p>
      </div>
    </div>

    <section class="profile-card">
      <div class="profile-card-heading">
        <h2>Personal Information</h2>
      </div>

      <div v-if="isLoading" class="profile-state-message">Loading your profile...</div>
      <form v-else class="profile-form" @submit.prevent="saveProfile">
        <div class="profile-field">
          <label for="first-name">First Name <span class="required-mark">*</span></label>
          <input id="first-name" v-model.trim="profile.firstName" type="text" maxlength="30" autocomplete="given-name" placeholder="Enter your first name" required>
        </div>

        <div class="profile-field">
          <label for="last-name">Last Name <span class="required-mark">*</span></label>
          <input id="last-name" v-model.trim="profile.lastName" type="text" maxlength="30" autocomplete="family-name" placeholder="Enter your last name" required>
        </div>

        <div class="profile-field profile-field-wide">
          <label for="email-address">Email Address <span class="required-mark">*</span></label>
          <input id="email-address" v-model.trim="profile.email" type="email" maxlength="254" autocomplete="email" placeholder="Enter your email address" required>
        </div>

        <div class="profile-field">
          <label for="birthday">Date of Birth</label>
          <input id="birthday" v-model="profile.birthday" type="date" :max="new Date().toISOString().slice(0, 10)" autocomplete="bday">
        </div>

        <div class="profile-field">
          <label for="gender">Gender</label>
          <select id="gender" v-model="profile.gender">
            <option value="">Select gender</option>
            <option value="Male">Male</option>
            <option value="Female">Female</option>
          </select>
        </div>

        <div class="profile-field profile-field-wide">
          <label for="phone-number">Phone Number</label>
          <div class="profile-phone-input">
            <span class="profile-phone-prefix" aria-label="Country code +60">+60</span>
            <input
              id="phone-number"
              :value="profile.phoneNumber"
              @input="updatePhoneDigits"
              type="text"
              inputmode="numeric"
              pattern="[0-9]{9,10}"
              minlength="9"
              maxlength="10"
              autocomplete="tel-national"
              aria-label="Malaysian phone number without country code"
              placeholder=""
              :disabled="!phoneChangeAvailable"
            >
            <span v-if="!phoneChangeAvailable" class="profile-phone-lock" aria-label="Phone number locked" title="Phone number is temporarily locked">🔒</span>
          </div>
          <small class="profile-phone-hint" :class="{ 'profile-phone-locked-hint': !phoneChangeAvailable }">{{ phoneChangeHint }}</small>
        </div>

        <div class="profile-field profile-field-wide">
          <label for="address">Address (Optional)</label>
          <input id="address" v-model.trim="profile.address" type="text" maxlength="255" autocomplete="street-address" placeholder="Enter your address">
        </div>

        <div v-if="errorMessage" class="profile-alert profile-alert-error" role="alert">{{ errorMessage }}</div>
        <div class="profile-form-footer">
          <button class="profile-cancel-button profile-reset-button" type="button" :disabled="!hasUnsavedProfileChanges" @click="showResetConfirmation = true">Reset</button>
          <p v-if="saveMessage" class="profile-save-message" role="status">{{ saveMessage }}</p>
          <button class="profile-save-button" type="submit" :disabled="isSaving || !hasUnsavedProfileChanges">
            {{ isSaving ? 'Saving...' : 'Save Changes' }}
          </button>
        </div>
      </form>
    </section>

    <div v-if="showResetConfirmation || showDiscardConfirmation" class="confirmation-backdrop" @click.self="showResetConfirmation ? showResetConfirmation = false : cancelDiscardConfirmation()">
      <section class="confirmation-dialog" role="dialog" aria-modal="true" aria-labelledby="profile-confirmation-title">
        <div class="confirmation-icon" aria-hidden="true">!</div>
        <template v-if="showDiscardConfirmation">
          <h2 id="profile-confirmation-title">Discard unsaved changes?</h2>
          <p>You have unsaved changes on your profile. Leaving now will discard them.</p>
          <div class="confirmation-actions">
            <button class="profile-cancel-button" type="button" @click="cancelDiscardConfirmation">Cancel</button>
            <button class="confirmation-reset-button" type="button" @click="discardAndLeave">Discard</button>
          </div>
        </template>
        <template v-else>
          <h2 id="profile-confirmation-title">Reset profile changes?</h2>
          <p>Your unsaved changes will be discarded and the fields will return to their last saved values.</p>
          <div class="confirmation-actions">
            <button class="profile-cancel-button" type="button" @click="showResetConfirmation = false">Cancel</button>
            <button class="confirmation-reset-button" type="button" @click="resetProfileChanges">Reset</button>
          </div>
        </template>
      </section>
    </div>
  </div>
</template>
