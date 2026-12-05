<script setup>
import { reactive, ref } from 'vue'
const initialProfile = {
  firstName: 'Alex',
  lastName: 'Carter',
  email: 'alex.carter@email.com',
  birthday: '',
  gender: '',
  address: '',
}
const profile = reactive({ ...initialProfile })
const saveMessage = ref('')
function saveProfile() {
  saveMessage.value = 'Profile changes are a preview. Database saving will be connected with the User Account module.'
}
function resetProfile() {
  const confirmed = window.confirm('Reset your profile changes? Your current unsaved edits will be discarded.')
  if (!confirmed) return
  Object.assign(profile, initialProfile)
  saveMessage.value = ''
}
</script>

<template>
  <div class="profile-page">
    <div class="page-heading profile-heading">
      <div><h1>Profile</h1><p>Manage your personal information and account details.</p></div>
    </div>
    <section class="profile-card">
      <div class="profile-card-heading">
        <div><h2>Personal Information</h2><p>Update the personal details associated with your account.</p></div>
      </div>
      <form class="profile-form" @submit.prevent="saveProfile">
        <div class="profile-field">
          <label for="first-name">First Name <span class="required-mark">*</span></label>
          <input id="first-name" v-model.trim="profile.firstName" type="text" maxlength="50" autocomplete="given-name" required>
        </div>
        <div class="profile-field">
          <label for="last-name">Last Name <span class="required-mark">*</span></label>
          <input id="last-name" v-model.trim="profile.lastName" type="text" maxlength="50" autocomplete="family-name" required>
        </div>
        <div class="profile-field profile-field-wide">
          <label for="email-address">Email Address <span class="required-mark">*</span></label>
          <input id="email-address" :value="profile.email" type="email" autocomplete="email" readonly>
          <small>Your sign-in email is fixed when your account is registered and cannot be changed.</small>
        </div>
        <div class="profile-field">
          <label for="birthday">Date of Birth</label>
          <input id="birthday" v-model="profile.birthday" type="date" autocomplete="bday">
        </div>
        <div class="profile-field">
          <label for="gender">Gender</label>
          <select id="gender" v-model="profile.gender">
            <option value="">Select gender</option><option value="Male">Male</option><option value="Female">Female</option>
          </select>
        </div>
        <div class="profile-field profile-field-wide">
          <label for="address">Address <span class="required-mark">*</span></label>
          <input id="address" v-model.trim="profile.address" type="text" maxlength="255" autocomplete="street-address" placeholder="Enter your address" required>
        </div>
        <div class="profile-form-footer">
          <p v-if="saveMessage" class="profile-save-message" role="status">{{ saveMessage }}</p>
          <div class="profile-actions">
            <button class="profile-cancel-button" type="button" @click="resetProfile">Reset</button>
            <button class="profile-save-button" type="submit">Save Changes</button>
          </div>
        </div>
      </form>
    </section>
  </div>
</template>