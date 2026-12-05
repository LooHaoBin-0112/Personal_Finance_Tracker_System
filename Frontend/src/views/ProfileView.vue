<script setup>
import { reactive, ref } from 'vue'

const initialProfile = {
  firstName: 'Alex',
  lastName: 'Carter',
  email: 'alex.carter@email.com',
  gender: '',
  age: '',
  address: '',
  occupation: '',
}

const profile = reactive({ ...initialProfile })
const saveMessage = ref('')

function saveProfile() {
  saveMessage.value = 'Your changes are currently a preview. Database saving will be connected when the User Account module is implemented.'
}

function resetProfile() {
  Object.assign(profile, initialProfile)
  saveMessage.value = ''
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
        <div>
          <h2>Personal Information</h2>
          <p>Keep your personal details up to date.</p>
        </div>
        <span class="profile-section-label">USER PROFILE</span>
      </div>

      <form class="profile-form" @submit.prevent="saveProfile">
        <div class="profile-field">
          <label for="first-name">First Name</label>
          <input id="first-name" v-model.trim="profile.firstName" type="text" maxlength="50" autocomplete="given-name" required>
        </div>

        <div class="profile-field">
          <label for="last-name">Last Name</label>
          <input id="last-name" v-model.trim="profile.lastName" type="text" maxlength="50" autocomplete="family-name" required>
        </div>

        <div class="profile-field profile-field-wide">
          <label for="email-address">Email Address</label>
          <input id="email-address" v-model.trim="profile.email" type="email" maxlength="100" autocomplete="email" required>
          <small>This is also your account sign-in email. It must be unique.</small>
        </div>

        <div class="profile-field">
          <label for="gender">Gender <span>(Optional)</span></label>
          <select id="gender" v-model="profile.gender">
            <option value="">Select gender</option>
            <option value="Male">Male</option>
            <option value="Female">Female</option>
          </select>
        </div>

        <div class="profile-field">
          <label for="age">Age <span>(Optional)</span></label>
          <input id="age" v-model="profile.age" type="number" min="1" max="120" placeholder="Enter your age">
        </div>

        <div class="profile-field profile-field-wide">
          <label for="address">Address <span>(Optional)</span></label>
          <input id="address" v-model.trim="profile.address" type="text" maxlength="255" autocomplete="street-address" placeholder="Enter your address">
        </div>

        <div class="profile-field profile-field-wide">
          <label for="occupation">Occupation <span>(Optional)</span></label>
          <input id="occupation" v-model.trim="profile.occupation" type="text" maxlength="80" autocomplete="organization-title" placeholder="Enter your occupation">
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
