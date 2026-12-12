<script setup>
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { apiRequest } from '../api'

const router = useRouter()
const form = reactive({ email: '', password: '', confirmPassword: '' })
const busy = ref(false)
const error = ref('')
const success = ref('')
const invalidFields = ref({ email: false, password: false, confirmPassword: false })

function clearFieldError(field) {
  invalidFields.value[field] = false
  error.value = ''
}

async function submit() {
  error.value = ''
  success.value = ''
  invalidFields.value = { email: false, password: false, confirmPassword: false }

  const email = form.email.trim()
  if (!/^[A-Za-z0-9.]{1,20}@gmail\.com$/.test(email)) {
    invalidFields.value.email = true
    error.value = 'Enter a valid email address.'
    return
  }
  if (form.password.length < 8 || form.password.length > 64 || /\s/.test(form.password)) {
    invalidFields.value.password = true
    error.value = 'Password must be 8–64 characters without spaces.'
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
    window.setTimeout(() => router.push('/login'), 1500)
  } catch (requestError) {
    error.value = requestError.message || 'Unable to create your account. Please try again.'
    if (/email/i.test(error.value)) invalidFields.value.email = true
    else if (/password/i.test(error.value)) invalidFields.value.password = true
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <main class="auth-page">
    <section class="auth-shell auth-register">
      <aside class="auth-promo" aria-hidden="true"></aside>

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
              <input
                id="register-password"
                v-model="form.password"
                :class="{ 'is-invalid': invalidFields.password }"
                type="password"
                maxlength="64"
                autocomplete="new-password"
                placeholder="Enter password"
                @input="clearFieldError('password')"
              />
            </label>
            <label for="register-confirm-password">
              Confirm Password
              <input
                id="register-confirm-password"
                v-model="form.confirmPassword"
                :class="{ 'is-invalid': invalidFields.confirmPassword }"
                type="password"
                maxlength="64"
                autocomplete="new-password"
                placeholder="Confirm password"
                @input="clearFieldError('confirmPassword')"
              />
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
