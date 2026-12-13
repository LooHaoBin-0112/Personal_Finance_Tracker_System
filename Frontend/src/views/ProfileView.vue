<script setup>
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { apiRequest, getCurrentUser, setCurrentUser } from '../api'

const router = useRouter()
const profile = reactive({ firstName: '', lastName: '', gender: '', dateOfBirth: '' })
const busy = ref(false)
const error = ref('')
const fieldErrors = reactive({ firstName: '', lastName: '', gender: '', dateOfBirth: '' })
const maxDate = new Date().toISOString().slice(0, 10)

onMounted(async () => {
  try {
    const user = await apiRequest('/api/auth/me')
    profile.firstName = user.firstName || ''
    profile.lastName = user.lastName || ''
    profile.gender = user.gender || ''
    profile.dateOfBirth = user.dateOfBirth || ''
  } catch (requestError) {
    error.value = requestError.message
  }
})

function clearFieldError(field) {
  fieldErrors[field] = ''
  error.value = ''
}

function validateProfile() {
  Object.keys(fieldErrors).forEach((field) => { fieldErrors[field] = '' })
  let valid = true

  if (!profile.firstName.trim()) {
    fieldErrors.firstName = 'You are required to fill in your First Name.'
    valid = false
  } else if (profile.firstName.trim().length > 30) {
    fieldErrors.firstName = 'First Name cannot exceed 30 characters.'
    valid = false
  }

  if (!profile.lastName.trim()) {
    fieldErrors.lastName = 'You are required to fill in your Last Name.'
    valid = false
  } else if (profile.lastName.trim().length > 30) {
    fieldErrors.lastName = 'Last Name cannot exceed 30 characters.'
    valid = false
  }

  if (!profile.gender) {
    fieldErrors.gender = 'You are required to select your Gender.'
    valid = false
  }

  if (!profile.dateOfBirth) {
    fieldErrors.dateOfBirth = 'You are required to select your Date of Birth.'
    valid = false
  } else if (profile.dateOfBirth > maxDate) {
    fieldErrors.dateOfBirth = 'Please enter a valid Date of Birth.'
    valid = false
  }

  return valid
}

async function save() {
  error.value = ''
  if (!validateProfile()) return

  busy.value = true
  try {
    const updatedProfile = {
      firstName: profile.firstName.trim(),
      lastName: profile.lastName.trim(),
      gender: profile.gender,
      dateOfBirth: profile.dateOfBirth
    }
    await apiRequest('/api/auth/profile', {
      method: 'PUT',
      body: JSON.stringify(updatedProfile)
    })
    setCurrentUser({
      ...(getCurrentUser() || {}),
      ...updatedProfile,
      profileCompleted: true
    })
    await router.replace('/')
  } catch (requestError) {
    const message = requestError.message || 'Unable to save your profile. Please try again.'
    if (/first name/i.test(message)) fieldErrors.firstName = message
    else if (/last name/i.test(message)) fieldErrors.lastName = message
    else if (/gender/i.test(message)) fieldErrors.gender = message
    else if (/date of birth/i.test(message)) fieldErrors.dateOfBirth = message
    else error.value = message
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <div class="profile-page">
    <div class="page-heading">
      <div>
        <h1>Complete Your Profile</h1>
        <p>One last step before you start using EasyFin.</p>
      </div>
    </div>

    <section class="profile-card">
      <div class="profile-card-heading">
        <h2>Personal Information</h2>
      </div>

      <form class="profile-form" novalidate @submit.prevent="save">
        <div class="profile-field">
          <label for="first-name">First Name *</label>
          <input id="first-name" v-model="profile.firstName" :class="{ 'is-invalid': fieldErrors.firstName }" :aria-invalid="!!fieldErrors.firstName" type="text" maxlength="30" autocomplete="given-name" @input="clearFieldError('firstName')" />
          <small v-if="fieldErrors.firstName" class="field-error" role="alert">{{ fieldErrors.firstName }}</small>
        </div>
        <div class="profile-field">
          <label for="last-name">Last Name *</label>
          <input id="last-name" v-model="profile.lastName" :class="{ 'is-invalid': fieldErrors.lastName }" :aria-invalid="!!fieldErrors.lastName" type="text" maxlength="30" autocomplete="family-name" @input="clearFieldError('lastName')" />
          <small v-if="fieldErrors.lastName" class="field-error" role="alert">{{ fieldErrors.lastName }}</small>
        </div>
        <div class="profile-field">
          <label for="gender">Gender *</label>
          <select id="gender" v-model="profile.gender" :class="{ 'is-invalid': fieldErrors.gender }" :aria-invalid="!!fieldErrors.gender" @change="clearFieldError('gender')">
            <option value="" disabled>Select gender</option>
            <option value="Male">Male</option>
            <option value="Female">Female</option>
          </select>
          <small v-if="fieldErrors.gender" class="field-error" role="alert">{{ fieldErrors.gender }}</small>
        </div>
        <div class="profile-field">
          <label for="date-of-birth">Date of Birth *</label>
          <input id="date-of-birth" v-model="profile.dateOfBirth" :class="{ 'is-invalid': fieldErrors.dateOfBirth }" :aria-invalid="!!fieldErrors.dateOfBirth" type="date" :max="maxDate" @change="clearFieldError('dateOfBirth')" />
          <small v-if="fieldErrors.dateOfBirth" class="field-error" role="alert">{{ fieldErrors.dateOfBirth }}</small>
        </div>

        <p v-if="error" class="profile-alert profile-alert-error" role="alert">{{ error }}</p>
        <div class="profile-form-footer">
          <button class="profile-save-button" :disabled="busy">
            {{ busy ? 'Saving...' : 'Save and Continue' }}
          </button>
        </div>
      </form>
    </section>
  </div>
</template>