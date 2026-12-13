<script setup>
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { apiRequest } from '../api'

const router = useRouter()
const form = reactive({ email: '', password: '', confirmPassword: '' })
const showPassword = ref(false)
const showConfirmPassword = ref(false)
const busy = ref(false)
const error = ref('')
const success = ref('')
const invalidFields = ref({ email: false, password: false, confirmPassword: false })

function clearFieldError(field) {
  invalidFields.value[field] = false
  error.value = ''
}

async function submit() {
  if (busy.value) return
  error.value = ''
  success.value = ''
  invalidFields.value = { email: false, password: false, confirmPassword: false }

  const email = form.email
  if (!/^[A-Za-z0-9]{1,20}@gmail\.com$/.test(email)) {
    invalidFields.value.email = true
    error.value = 'Please enter a valid email address.'
    return
  }
  if (form.password.length < 6 || form.password.length > 20) {
    invalidFields.value.password = true
    error.value = 'Password must be 6–20 characters.'
    return
  }
  if (form.password !== form.confirmPassword) {
    invalidFields.value.confirmPassword = true
    error.value = 'Passwords do not match.'
    return
  }

  busy.value = true
  try {
    const result = await apiRequest('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify({
        email,
        password: form.password,
        confirmPassword: form.confirmPassword
      })
    })
    success.value = 'Account created successfully. Please log in.'
    await router.replace('/login')
  } catch (requestError) {
    error.value = requestError.message || 'Unable to create your account. Please try again.'
    if (/email/i.test(error.value)) invalidFields.value.email = true
    else if (/confirm|match/i.test(error.value)) invalidFields.value.confirmPassword = true
    else if (/password/i.test(error.value)) invalidFields.value.password = true
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <main class="auth-page">
    <section class="auth-shell auth-register">
      <aside class="auth-promo" aria-label="EasyFin brand"><div class="auth-brand"><span class="auth-brand-mark">E</span><span class="auth-brand-name">EasyFin</span></div></aside>

      <section class="auth-panel">
        <div class="auth-content">
          <h2>Sign Up</h2>
          <p>Create your account to get started.</p>

          <form @submit.prevent="submit" novalidate>
            <label for="register-email">
              Email Address
              <input
                id="register-email"
                v-model="form.email"
                :class="{ 'is-invalid': invalidFields.email }"
                type="email"
                maxlength="30"
                autocomplete="email"
                placeholder="Enter email"
                @input="clearFieldError('email')"
              />
            </label>
            <label for="register-password">
              Password
              <div class="auth-password">
                <input
                  id="register-password"
                  v-model="form.password"
                  :class="{ 'is-invalid': invalidFields.password }"
                  :type="showPassword ? 'text' : 'password'"
                  autocomplete="new-password"
                  maxlength="20"
                  placeholder="Enter password"
                  @input="clearFieldError('password')"
                />
                <button class="password-visibility" type="button" :aria-label="showPassword ? 'Hide password' : 'Show password'" :aria-pressed="showPassword" @click="showPassword = !showPassword">
                  <svg v-if="!showPassword" viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12Z" />
                    <circle cx="12" cy="12" r="3" />
                  </svg>
                  <svg v-else viewBox="0 0 24 24" aria-hidden="true">
                    <path d="m3 3 18 18M10.6 10.6a2 2 0 0 0 2.8 2.8" />
                    <path d="M9.9 5.2A10.8 10.8 0 0 1 12 5c6.4 0 10 7 10 7a16 16 0 0 1-3.1 3.8M6.2 6.2C3.5 8 2 12 2 12s3.6 7 10 7a10 10 0 0 0 4-.8" />
                  </svg>
                </button>
              </div>
            </label>
            <label for="register-confirm-password">
              Confirm Password
              <div class="auth-password">
                <input
                  id="register-confirm-password"
                  v-model="form.confirmPassword"
                  :class="{ 'is-invalid': invalidFields.confirmPassword }"
                  :type="showConfirmPassword ? 'text' : 'password'"
                  autocomplete="new-password"
                  maxlength="20"
                  placeholder="Confirm password"
                  @input="clearFieldError('confirmPassword')"
                />
                <button class="password-visibility" type="button" :aria-label="showConfirmPassword ? 'Hide password' : 'Show password'" :aria-pressed="showConfirmPassword" @click="showConfirmPassword = !showConfirmPassword">
                  <svg v-if="!showConfirmPassword" viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12Z" />
                    <circle cx="12" cy="12" r="3" />
                  </svg>
                  <svg v-else viewBox="0 0 24 24" aria-hidden="true">
                    <path d="m3 3 18 18M10.6 10.6a2 2 0 0 0 2.8 2.8" />
                    <path d="M9.9 5.2A10.8 10.8 0 0 1 12 5c6.4 0 10 7 10 7a16 16 0 0 1-3.1 3.8M6.2 6.2C3.5 8 2 12 2 12s3.6 7 10 7a10 10 0 0 0 4-.8" />
                  </svg>
                </button>
              </div>
            </label>

            <p v-if="error" class="auth-error" role="alert">{{ error }}</p>
            <p v-if="success" class="auth-success" role="status">{{ success }}</p>
            <button class="auth-submit" type="submit" :disabled="busy">
              {{ busy ? 'Creating...' : 'Create Account' }}
            </button>
          </form>

          <p class="auth-switch">
            Already have an account? <RouterLink to="/login">Log In</RouterLink>
          </p>
        </div>
      </section>
    </section>
  </main>
</template>
