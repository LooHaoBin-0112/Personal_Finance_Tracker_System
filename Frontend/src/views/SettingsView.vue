<script setup>
import { ref } from 'vue'
const currentPassword = ref('')
const newPassword = ref('')
const confirmPassword = ref('')
const saveMessage = ref('')
function updatePassword() {
  if (newPassword.value !== confirmPassword.value) {
    saveMessage.value = 'The new passwords do not match.'
    return
  }
  saveMessage.value = 'Password updating will be connected when authentication is implemented.'
}
</script>
<template>
  <div class="settings-page">
    <div class="page-heading settings-heading"><div><h1>Settings</h1><p>Manage your account password.</p></div></div>
    <section class="settings-card">
      <div class="profile-card-heading"><div><h2>Change Password</h2><p>Choose a strong password to keep your account secure.</p></div></div>
      <form class="settings-form" @submit.prevent="updatePassword">
        <div class="profile-field"><label for="current-password">Current Password <span class="required-mark">*</span></label><input id="current-password" v-model="currentPassword" type="password" autocomplete="current-password" required></div>
        <div class="profile-field"><label for="new-password">New Password <span class="required-mark">*</span></label><input id="new-password" v-model="newPassword" type="password" minlength="8" autocomplete="new-password" required></div>
        <div class="profile-field"><label for="confirm-password">Confirm New Password <span class="required-mark">*</span></label><input id="confirm-password" v-model="confirmPassword" type="password" minlength="8" autocomplete="new-password" required></div>
        <div class="profile-form-footer"><p v-if="saveMessage" class="profile-save-message" role="status">{{ saveMessage }}</p><div class="profile-actions"><button class="profile-save-button" type="submit">Update Password</button></div></div>
      </form>
    </section>
  </div>
</template>