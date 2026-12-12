<script setup>
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { apiRequest } from '../api'

const router = useRouter()
const form = reactive({ email: '', password: '', confirmPassword: '' })
const busy = ref(false)
const error = ref('')
const success = ref('')

async function submit() {
  error.value = ''
  success.value = ''

  const email = form.email.trim()
  if (!/^[0-9]{20}@gmail\.com$/.test(email)) {
    error.value = 'Email must be exactly 20 digits followed by @gmail.com.'
    return
  }
  if (form.password.length < 8 || form.password.length > 64 || /\s/.test(form.password)) {
    error.value = 'Password must be 8–64 characters without spaces.'
    return
  }
  if (form.password !== form.confirmPassword) {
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
    success.value = 'Account created. Your User ID is ' + result.userId + '. Please log in.'
    window.setTimeout(() => router.push('/login'), 1500)
  } catch (requestError) {
    error.value = requestError.message
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <main class="auth-page">
    <section class="auth-shell auth-register">
      <aside class="auth-promo">
        <div class="promo-border"></div>
        <b>EASYFIN</b>
        <div>
          <p class="auth-kicker">START YOUR FINANCIAL JOURNEY</p>
          <h1>Make your<br />money matter.</h1>
          <p>Understand your spending, plan your budget and reach your goals.</p>
          <p class="benefits">
            01　Track income and expenses<br /><br />
            02　Stay on top of your budget<br /><br />
            03　Build healthier money habits
          </p>
        </div>
        <small>Your money. Your goals. Your future.</small>
      </aside>

      <section class="auth-panel">
        <div class="auth-content">
          <span class="auth-kicker">CREATE YOUR ACCOUNT</span>
          <h2>Sign Up</h2>
          <p>Create an account to get started.</p>

          <form @submit.prevent="submit">
            <label>
              Email Address
              <input v-model="form.email" type="email" maxlength="30" autocomplete="email" required />
            </label>
            <label>
              Password
              <input v-model="form.password" type="password" maxlength="64" autocomplete="new-password" required />
            </label>
            <label>
              Confirm Password
              <input v-model="form.confirmPassword" type="password" maxlength="64" autocomplete="new-password" required />
            </label>

            <p v-if="error" class="auth-error">{{ error }}</p>
            <p v-if="success" class="auth-success">{{ success }}</p>
            <button class="auth-submit" :disabled="busy">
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
