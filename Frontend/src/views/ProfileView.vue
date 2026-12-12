<script setup>
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { apiRequest, setCurrentUser } from '../api'

const router = useRouter()
const profile = reactive({ firstName: '', lastName: '', gender: '', dateOfBirth: '' })
const busy = ref(false)
const error = ref('')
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

async function save() {
  error.value = ''

  if (!profile.firstName.trim() || profile.firstName.trim().length > 30
      || !profile.lastName.trim() || profile.lastName.trim().length > 30) {
    error.value = 'First and last name are required (1–30 characters).'
    return
  }
  if (!profile.gender || !profile.dateOfBirth || profile.dateOfBirth > maxDate) {
    error.value = 'Select a gender and valid date of birth.'
    return
  }

  busy.value = true
  try {
    await apiRequest('/api/auth/profile', {
      method: 'PUT',
      body: JSON.stringify({
        firstName: profile.firstName.trim(),
        lastName: profile.lastName.trim(),
        gender: profile.gender,
        dateOfBirth: profile.dateOfBirth
      })
    })
    setCurrentUser(await apiRequest('/api/auth/me'))
    await router.replace('/')
  } catch (requestError) {
    error.value = requestError.message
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
        <p>All fields are required.</p>
      </div>

      <form class="profile-form" @submit.prevent="save">
        <div class="profile-field">
          <label for="first-name">First Name *</label>
          <input id="first-name" v-model="profile.firstName" type="text" maxlength="30" autocomplete="given-name" required />
        </div>
        <div class="profile-field">
          <label for="last-name">Last Name *</label>
          <input id="last-name" v-model="profile.lastName" type="text" maxlength="30" autocomplete="family-name" required />
        </div>
        <div class="profile-field">
          <label for="gender">Gender *</label>
          <select id="gender" v-model="profile.gender" required>
            <option value="" disabled>Select gender</option>
            <option>Male</option>
            <option>Female</option>
            <option>Other</option>
          </select>
        </div>
        <div class="profile-field">
          <label for="date-of-birth">Date of Birth *</label>
          <input id="date-of-birth" v-model="profile.dateOfBirth" type="date" :max="maxDate" required />
        </div>

        <p v-if="error" class="profile-alert profile-alert-error">{{ error }}</p>
        <div class="profile-form-footer">
          <button class="profile-save-button" :disabled="busy">
            {{ busy ? 'Saving...' : 'Save and Continue' }}
          </button>
        </div>
      </form>
    </section>
  </div>
</template>
