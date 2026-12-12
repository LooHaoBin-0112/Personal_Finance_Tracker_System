<script setup>
import { reactive, ref } from 'vue'
import { apiRequest } from '../api'

const form = reactive({ currentPassword: '', newPassword: '', confirmPassword: '' })
const showPassword = reactive({ current: false, next: false, confirm: false })
const fieldErrors = reactive({ currentPassword: '', newPassword: '', confirmPassword: '' })
const busy = ref(false)
const success = ref('')

function clearFieldError(field) {
  fieldErrors[field] = ''
  success.value = ''
}

function showServerError(message) {
  if (/current password/i.test(message)) {
    fieldErrors.currentPassword = message
  } else if (/new passwords do not match/i.test(message)) {
    fieldErrors.confirmPassword = 'Confirm New Password does not match New Password.'
  } else if (/new password|different password/i.test(message)) {
    fieldErrors.newPassword = 'New Password must contain 6–20 characters and must be different from your current password.'
  } else {
    fieldErrors.currentPassword = message || 'Unable to update your password. Please try again.'
  }
}

async function save() {
  Object.keys(fieldErrors).forEach((field) => { fieldErrors[field] = '' })
  success.value = ''

  // Check the current credential first. The API also verifies it before
  // evaluating the new password and confirmation.
  if (!form.currentPassword) {
    fieldErrors.currentPassword = 'You are required to fill in your Current Password.'
    return
  }

  busy.value = true
  try {
    await apiRequest('/api/auth/change-password', {
      method: 'PUT',
      body: JSON.stringify(form)
    })
    Object.assign(form, { currentPassword: '', newPassword: '', confirmPassword: '' })
    Object.keys(showPassword).forEach((field) => { showPassword[field] = false })
    success.value = 'Your password has been updated successfully.'
  } catch (requestError) {
    showServerError(requestError.message)
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <div class="settings-page">
    <div class="page-heading settings-heading">
      <div>
        <h1>Settings</h1>
        <p>Manage your account password.</p>
      </div>
    </div>

    <section class="settings-card">
      <div class="settings-expanded-content">
        <h2 class="settings-section-title">Change Password</h2>

        <form class="settings-form-fields" novalidate @submit.prevent="save">
          <div class="profile-field">
            <label for="current-password">Current Password *</label>
            <div class="auth-password settings-password">
              <input
                id="current-password"
                v-model="form.currentPassword"
                :class="{ 'is-invalid': fieldErrors.currentPassword }"
                :aria-invalid="!!fieldErrors.currentPassword"
                :type="showPassword.current ? 'text' : 'password'"
                autocomplete="current-password"
                maxlength="20"
                placeholder="Enter current password"
                @input="clearFieldError('currentPassword')"
              />
              <button class="password-visibility" type="button" :aria-label="showPassword.current ? 'Hide password' : 'Show password'" :aria-pressed="showPassword.current" @click="showPassword.current = !showPassword.current">
                <svg v-if="!showPassword.current" viewBox="0 0 24 24" aria-hidden="true"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12Z" /><circle cx="12" cy="12" r="3" /></svg>
                <svg v-else viewBox="0 0 24 24" aria-hidden="true"><path d="m3 3 18 18M10.6 10.6a2 2 0 0 0 2.8 2.8" /><path d="M9.9 5.2A10.8 10.8 0 0 1 12 5c6.4 0 10 7 10 7a16 16 0 0 1-3.1 3.8M6.2 6.2C3.5 8 2 12 2 12s3.6 7 10 7a10 10 0 0 0 4-.8" /></svg>
              </button>
            </div>
            <small v-if="fieldErrors.currentPassword" class="field-error" role="alert">{{ fieldErrors.currentPassword }}</small>
          </div>

          <div class="profile-field">
            <label for="new-password">New Password *</label>
            <div class="auth-password settings-password">
              <input
                id="new-password"
                v-model="form.newPassword"
                :class="{ 'is-invalid': fieldErrors.newPassword }"
                :aria-invalid="!!fieldErrors.newPassword"
                :type="showPassword.next ? 'text' : 'password'"
                autocomplete="new-password"
                maxlength="20"
                placeholder="Enter new password"
                @input="clearFieldError('newPassword')"
              />
              <button class="password-visibility" type="button" :aria-label="showPassword.next ? 'Hide password' : 'Show password'" :aria-pressed="showPassword.next" @click="showPassword.next = !showPassword.next">
                <svg v-if="!showPassword.next" viewBox="0 0 24 24" aria-hidden="true"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12Z" /><circle cx="12" cy="12" r="3" /></svg>
                <svg v-else viewBox="0 0 24 24" aria-hidden="true"><path d="m3 3 18 18M10.6 10.6a2 2 0 0 0 2.8 2.8" /><path d="M9.9 5.2A10.8 10.8 0 0 1 12 5c6.4 0 10 7 10 7a16 16 0 0 0-3.1 3.8M6.2 6.2C3.5 8 2 12 2 12s3.6 7 10 7a10 10 0 0 0 4-.8" /></svg>
              </button>
            </div>
            <small v-if="fieldErrors.newPassword" class="field-error" role="alert">{{ fieldErrors.newPassword }}</small>
          </div>

          <div class="profile-field">
            <label for="confirm-new-password">Confirm New Password *</label>
            <div class="auth-password settings-password">
              <input
                id="confirm-new-password"
                v-model="form.confirmPassword"
                :class="{ 'is-invalid': fieldErrors.confirmPassword }"
                :aria-invalid="!!fieldErrors.confirmPassword"
                :type="showPassword.confirm ? 'text' : 'password'"
                autocomplete="new-password"
                maxlength="20"
                placeholder="Confirm new password"
                @input="clearFieldError('confirmPassword')"
              />
              <button class="password-visibility" type="button" :aria-label="showPassword.confirm ? 'Hide password' : 'Show password'" :aria-pressed="showPassword.confirm" @click="showPassword.confirm = !showPassword.confirm">
                <svg v-if="!showPassword.confirm" viewBox="0 0 24 24" aria-hidden="true"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12Z" /><circle cx="12" cy="12" r="3" /></svg>
                <svg v-else viewBox="0 0 24 24" aria-hidden="true"><path d="m3 3 18 18M10.6 10.6a2 2 0 0 0 2.8 2.8" /><path d="M9.9 5.2A10.8 10.8 0 0 1 12 5c6.4 0 10 7 10 7s-3.6 7-10 7a10 10 0 0 1-4-.8" /></svg>
              </button>
            </div>
            <small v-if="fieldErrors.confirmPassword" class="field-error" role="alert">{{ fieldErrors.confirmPassword }}</small>
          </div>

          <p v-if="success" class="settings-success-message" role="status">{{ success }}</p>
          <div class="settings-form-actions">
            <button class="profile-save-button" :disabled="busy">
              {{ busy ? 'Updating...' : 'Update Password' }}
            </button>
          </div>
        </form>
      </div>
    </section>
  </div>
</template>