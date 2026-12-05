<script setup>
import { reactive, ref } from 'vue'

const initialProfile = {
  firstName: 'Alex',
  lastName: 'Carter',
  email: 'alex.carter@email.com',
  birthday: '',
  gender: '',
  phoneNumber: '',
  address: '',
}

const profile = reactive({ ...initialProfile })
const saveMessage = ref('')
const showResetConfirmation = ref(false)

function saveProfile() {
  saveMessage.value = 'Profile changes are a preview. Saving to your account will be connected with the User Account module.'
}

function confirmReset() {
  Object.assign(profile, initialProfile)
  saveMessage.value = ''
  showResetConfirmation.value = false
}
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

      <form class="profile-form" @submit.prevent="saveProfile">
        <div class="profile-field">
          <label for="first-name">First Name <span class="required-mark">*</span></label>
          <input id="first-name" v-model.trim="profile.firstName" type="text" maxlength="50" autocomplete="given-name" placeholder="Enter your first name (e.g., Alex)" required>
        </div>

        <div class="profile-field">
          <label for="last-name">Last Name <span class="required-mark">*</span></label>
          <input id="last-name" v-model.trim="profile.lastName" type="text" maxlength="50" autocomplete="family-name" placeholder="Enter your last name (e.g., Carter)" required>
        </div>

        <div class="profile-field profile-field-wide">
          <label for="email-address">Email Address <span class="profile-readonly-badge"><span aria-hidden="true">⌑</span> Read-only</span> <span class="required-mark">*</span></label>
          <input id="email-address" class="profile-email-locked" :value="profile.email" type="email" autocomplete="email" readonly tabindex="-1" aria-readonly="true" required>
          <small class="profile-readonly-hint">Your registered sign-in email cannot be changed.</small>
        </div>

        <div class="profile-field">
          <label for="birthday">Date of Birth</label>
          <input id="birthday" v-model="profile.birthday" type="date" autocomplete="bday">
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
          <label for="phone-number">Phone Number <span class="profile-readonly-badge"><span aria-hidden="true">⌑</span> Read-only</span> <span class="required-mark">*</span></label>
          <input id="phone-number" class="profile-email-locked" :value="profile.phoneNumber" type="tel" autocomplete="tel" readonly tabindex="-1" aria-readonly="true" required>
          <small class="profile-readonly-hint">Your registered phone number cannot be changed.</small>
        </div>

        <div class="profile-field profile-field-wide">
          <label for="address">Address (Optional)</label>
          <input id="address" v-model.trim="profile.address" type="text" maxlength="255" autocomplete="street-address" placeholder="e.g. TAR UMT Penang Branch, 77 Lorong Lembah Permai 3, 11200 Tanjung Bungah, Penang">
        </div>

        <div class="profile-form-footer">
          <button class="profile-cancel-button profile-reset-button" type="button" @click="showResetConfirmation = true">Reset</button>
          <p v-if="saveMessage" class="profile-save-message" role="status">{{ saveMessage }}</p>
          <button class="profile-save-button" type="submit">Save Changes</button>
        </div>
      </form>
    </section>

    <div v-if="showResetConfirmation" class="confirmation-backdrop" @click.self="showResetConfirmation = false">
      <section class="confirmation-dialog" role="dialog" aria-modal="true" aria-labelledby="reset-title">
        <div class="confirmation-icon" aria-hidden="true">!</div>
        <h2 id="reset-title">Reset profile changes?</h2>
        <p>Your unsaved changes will be discarded and the editable fields will return to their previous values. Your registered email address will remain unchanged.</p>
        <div class="confirmation-actions">
          <button class="profile-cancel-button" type="button" @click="showResetConfirmation = false">Cancel</button>
          <button class="confirmation-reset-button" type="button" @click="confirmReset">Reset Changes</button>
        </div>
      </section>
    </div>
  </div>
</template>
