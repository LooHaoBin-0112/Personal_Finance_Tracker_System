<script setup>
// Login page module: validate credentials, create a browser-session cookie, and route the user.
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { apiRequest, setCurrentUser } from '../api'

const router = useRouter()
const form = reactive({ email: '', password: '' })
const showPassword = ref(false)
const busy = ref(false)
const error = ref('')
const emailInvalid = ref(false)
const passwordInvalid = ref(false)

// Clear validation feedback when the email field changes.
function clearEmailError() {
  emailInvalid.value = false
  passwordInvalid.value = false
  error.value = ''
}

// Clear validation feedback when the password field changes.
function clearPasswordError() {
  passwordInvalid.value = false
  emailInvalid.value = false
  error.value = ''
}

// Validate the login form and submit credentials without allowing duplicate requests.
async function submit() {
  if (busy.value) return
  error.value = ''
  emailInvalid.value = false
  passwordInvalid.value = false

  const email = form.email.trim()
  if (!email) {
    emailInvalid.value = true
    error.value = 'Enter your email address.'
    return
  }
  // Generic email syntax check is intentionally broader than Signup's Gmail-only rule.
  if (!/^[^\\s@]+@[^\\s@]+\\.[^\\s@]+$/.test(email)) {
    emailInvalid.value = true
    error.value = 'Enter a valid email address.'
    return
  }
  if (email.length > 30) {
    emailInvalid.value = true
    error.value = 'Email address cannot exceed 30 characters.'
    return
  }
  if (!form.password) {
    passwordInvalid.value = true
    error.value = 'Enter your password.'
    return
  }
  if (form.password.length > 20) {
    passwordInvalid.value = true
    error.value = 'Password cannot exceed 20 characters.'
    return
  }

  busy.value = true
  try {
    const user = await apiRequest('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({
        email,
        password: form.password
      })
    })
    setCurrentUser(user)
    await router.replace(user.profileCompleted ? '/' : '/profile')
  } catch (requestError) {
    // For credential failures, keep the email unchanged and highlight the password field.
    if (requestError.status === 401) {
      passwordInvalid.value = true
      error.value = 'Incorrect email or password. Please try again.'
    } else {
      error.value = requestError.message || 'Unable to sign in. Please try again.'
    }
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <main class="auth-page">
    <section class="auth-shell">
      <aside class="auth-promo" aria-label="EasyFin brand"><div class="auth-brand"><span class="auth-brand-mark">E</span><span class="auth-brand-name">EasyFin</span></div></aside>

      <section class="auth-panel">
        <div class="auth-content">
          <h2>Log In</h2>
          <p>Sign in to continue.</p>

          <form @submit.prevent="submit" novalidate>
            <label for="login-email">
              Email
              <input
                id="login-email"
                v-model="form.email"
                :class="{ 'is-invalid': emailInvalid }"
                type="email"
                inputmode="email"
                maxlength="30"
                autocomplete="username"
                placeholder="Enter email"
                @input="clearEmailError"
              />
            </label>

            <label for="login-password">
              Password
              <div class="auth-password">
                <input
                  id="login-password"
                  v-model="form.password"
                  :class="{ 'is-invalid': passwordInvalid }"
                  :type="showPassword ? 'text' : 'password'"
                  autocomplete="current-password"
                  maxlength="20"
                  placeholder="Enter password"
                  @input="clearPasswordError"
                />
                <button
                  class="password-visibility"
                  type="button"
                  :aria-label="showPassword ? 'Hide password' : 'Show password'"
                  :aria-pressed="showPassword"
                  @click="showPassword = !showPassword"
                >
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

            <p v-if="error" class="auth-error" role="alert">{{ error }}</p>
            <button class="auth-submit" type="submit" :disabled="busy">
              {{ busy ? 'Signing in...' : 'Log In' }}
            </button>
          </form>

          <p class="auth-switch">
            Don't have an account? <RouterLink to="/register">Sign Up</RouterLink>
          </p>
        </div>
      </section>
    </section>
  </main>
</template>
