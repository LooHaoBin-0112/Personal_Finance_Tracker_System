<script setup>
import { computed, onMounted, reactive, ref } from 'vue'

const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL || 'http://localhost:5012').replace(/\/$/, '')
const USER_ID = localStorage.getItem('easyfin-user-id') || 'CUS0001'
const passwordSectionExpanded = ref(false)
const securitySectionExpanded = ref(false)
const isSavingPassword = ref(false)
const isSavingQuestions = ref(false)
const passwordMessage = ref('')
const passwordError = ref('')
const securityMessage = ref('')
const securityError = ref('')
const passwordForm = reactive({ currentPassword: '', newPassword: '', confirmPassword: '' })
const availableQuestions = ["Father's Name", "Mother's Name", 'Primary School Name', 'Secondary School Name', 'Favourite Hobby']
const securityQuestions = reactive([{ question: '', answer: '' }, { question: '', answer: '' }, { question: '', answer: '' }])
const selectedQuestions = computed(() => securityQuestions.map(item => item.question).filter(Boolean))
function questionChoices(index) {
  return availableQuestions.filter(question => !selectedQuestions.value.includes(question) || securityQuestions[index].question === question)
}
async function readApiError(response) {
  const body = await response.text()
  if (!body) return `Request failed (HTTP ${response.status}).`
  try { const data = JSON.parse(body); return data.message || data.title || body } catch { return body }
}
async function loadSecurityQuestions() {
  try {
    const response = await fetch(`${API_BASE_URL}/api/finance/security-questions?userId=${encodeURIComponent(USER_ID)}`)
    if (!response.ok) throw new Error(await readApiError(response))
    const data = await response.json()
    data.questions?.forEach((saved, index) => { if (saved.question) securityQuestions[index].question = saved.question })
  } catch (error) { securityError.value = error.message || 'Unable to load security questions.' }
}
async function updatePassword() {
  passwordMessage.value = ''; passwordError.value = ''
  if (passwordForm.newPassword !== passwordForm.confirmPassword) { passwordError.value = 'The new passwords do not match.'; return }
  if (passwordForm.newPassword.length < 8 || passwordForm.newPassword.length > 20) { passwordError.value = 'Password must be between 8 and 20 characters.'; return }
  isSavingPassword.value = true
  try {
    const response = await fetch(`${API_BASE_URL}/api/finance/change-password?userId=${encodeURIComponent(USER_ID)}`, {
      method: 'PUT', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ userId: USER_ID, ...passwordForm }),
    })
    if (!response.ok) throw new Error(await readApiError(response))
    const result = await response.json()
    passwordMessage.value = result.message || 'Your password has been changed successfully.'
    passwordForm.currentPassword = ''; passwordForm.newPassword = ''; passwordForm.confirmPassword = ''
  } catch (error) { passwordError.value = error.message || 'Unable to change your password.' }
  finally { isSavingPassword.value = false }
}
async function saveSecurityQuestions() {
  securityMessage.value = ''; securityError.value = ''
  if (securityQuestions.some(item => !item.question || !item.answer.trim())) { securityError.value = 'Please select and answer all three security questions.'; return }
  if (new Set(selectedQuestions.value).size !== 3) { securityError.value = 'Please choose three different questions.'; return }
  isSavingQuestions.value = true
  try {
    const response = await fetch(`${API_BASE_URL}/api/finance/security-questions?userId=${encodeURIComponent(USER_ID)}`, {
      method: 'PUT', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ userId: USER_ID, question1: securityQuestions[0].question, answer1: securityQuestions[0].answer, question2: securityQuestions[1].question, answer2: securityQuestions[1].answer, question3: securityQuestions[2].question, answer3: securityQuestions[2].answer }),
    })
    if (!response.ok) throw new Error(await readApiError(response))
    const result = await response.json()
    securityMessage.value = result.message || 'Your security questions have been saved.'
    securityQuestions.forEach(item => { item.answer = '' })
  } catch (error) { securityError.value = error.message || 'Unable to save your security questions.' }
  finally { isSavingQuestions.value = false }
}
onMounted(loadSecurityQuestions)
</script>

<template>
  <div class="settings-page">
    <div class="page-heading settings-heading"><div><h1>Settings</h1><p>Manage your password and account recovery options.</p></div></div>
    <div class="settings-accordion">
      <section class="settings-card settings-expandable-card">
        <button class="settings-card-toggle" type="button" :aria-expanded="passwordSectionExpanded" @click="passwordSectionExpanded = !passwordSectionExpanded">
          <span class="settings-card-icon" aria-hidden="true">⌑</span>
          <span class="settings-card-title"><strong>Password</strong><small>Change your account password</small></span>
          <span class="settings-card-chevron" :class="{ expanded: passwordSectionExpanded }" aria-hidden="true">⌄</span>
        </button>
        <form v-if="passwordSectionExpanded" class="settings-expanded-content" @submit.prevent="updatePassword">
          <div class="settings-form-fields">
            <div class="profile-field"><label for="current-password">Current Password <span class="required-mark">*</span></label><input id="current-password" v-model="passwordForm.currentPassword" type="password" maxlength="20" autocomplete="current-password" placeholder="Enter current password" required></div>
            <div class="profile-field"><label for="new-password">New Password <span class="required-mark">*</span></label><input id="new-password" v-model="passwordForm.newPassword" type="password" minlength="8" maxlength="20" autocomplete="new-password" placeholder="Enter new password" required><small class="settings-field-hint">Use 8–20 characters.</small></div>
            <div class="profile-field"><label for="confirm-password">Confirm New Password <span class="required-mark">*</span></label><input id="confirm-password" v-model="passwordForm.confirmPassword" type="password" minlength="8" maxlength="20" autocomplete="new-password" placeholder="Re-enter new password" required></div>
          </div>
          <div v-if="passwordError" class="profile-alert profile-alert-error" role="alert">{{ passwordError }}</div>
          <div v-if="passwordMessage" class="settings-success-message" role="status">{{ passwordMessage }}</div>
          <div class="settings-form-actions"><button class="profile-save-button" type="submit" :disabled="isSavingPassword">{{ isSavingPassword ? 'Updating...' : 'Update Password' }}</button></div>
        </form>
      </section>

      <section class="settings-card settings-expandable-card">
        <button class="settings-card-toggle" type="button" :aria-expanded="securitySectionExpanded" @click="securitySectionExpanded = !securitySectionExpanded">
          <span class="settings-card-icon settings-security-icon" aria-hidden="true">◇</span>
          <span class="settings-card-title"><strong>Security Questions</strong><small>Set three questions for account recovery</small></span>
          <span class="settings-card-chevron" :class="{ expanded: securitySectionExpanded }" aria-hidden="true">⌄</span>
        </button>
        <form v-if="securitySectionExpanded" class="settings-expanded-content" @submit.prevent="saveSecurityQuestions">
          <p class="settings-section-description">Choose three different questions and provide an answer for each one. All three answers are required.</p>
          <div class="settings-security-fields">
            <div v-for="(item, index) in securityQuestions" :key="index" class="settings-security-row">
              <div class="profile-field"><label :for="`security-question-${index}`">Security Question {{ index + 1 }} <span class="required-mark">*</span></label><select :id="`security-question-${index}`" v-model="item.question" required><option value="" disabled>Select a question</option><option v-for="question in questionChoices(index)" :key="question" :value="question">{{ question }}</option></select></div>
              <div class="profile-field"><label :for="`security-answer-${index}`">Your Answer <span class="required-mark">*</span></label><input :id="`security-answer-${index}`" v-model="item.answer" type="text" maxlength="100" autocomplete="off" placeholder="Enter your answer" required></div>
            </div>
          </div>
          <div v-if="securityError" class="profile-alert profile-alert-error" role="alert">{{ securityError }}</div>
          <div v-if="securityMessage" class="settings-success-message" role="status">{{ securityMessage }}</div>
          <div class="settings-form-actions"><button class="profile-save-button" type="submit" :disabled="isSavingQuestions">{{ isSavingQuestions ? 'Saving...' : 'Save Security Questions' }}</button></div>
        </form>
      </section>
    </div>
  </div>
</template>