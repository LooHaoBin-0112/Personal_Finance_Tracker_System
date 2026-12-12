<script setup>
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { apiRequest, setCurrentUser } from '../api'

const router = useRouter()
const form = reactive({ email: '', password: '', rememberMe: false })
const showPassword = ref(false)
const busy = ref(false)
const error = ref('')

async function submit() {
  error.value = ''

  const email = form.email.trim()
  if (!/^[0-9]{20}@gmail\\.com$/.test(email)) {
    error.value = 'Please enter a valid email address.'
    return
  }
  if (!form.password) {
    error.value = 'Please enter your password.'
    return
  }

  busy.value = true
  try {
    const user = await apiRequest('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({
        email,
        password: form.password,
        rememberMe: form.rememberMe
      })
    })
    setCurrentUser(user)
    await router.replace(user.profileCompleted ? '/' : '/profile')
  } catch (requestError) {
    error.value = requestError.message || 'Invalid account or password.'
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <main class="auth-page">
    <section class="auth-shell">
      <aside class="auth-promo">
        <div class="promo-border"></div>
        <b>EASYFIN</b>
        <div>
          <p class="auth-kicker">A SMARTER WAY TO MANAGE MONEY</p>
          <h1>Smarter your<br />money.</h1>
          <p>Take control of your finances, build better habits and make every ringgit count.</p>
          <div class="promo-phone" aria-label="Decorative finance illustration">
            <small>MY BALANCE</small>
            <strong>RM 1,500.00</strong>
            <div class="promo-bars">
              <i v-for="n in 7" :key="n" :style="{ height: (n * 12 + 12) + '%' }"></i>
            </div>
          </div>
        </div>
        <small>Your money. Your goals. Your future.</small>
      </aside>

      <section class="auth-panel">
        <div class="auth-content">
          <h2>Log In</h2>
          <p>Enter your account details to continue.</p>

          <form @submit.prevent="submit">
            <label for="login-email">
              Email
              <input
                id="login-email"
                v-model="form.email"
                type="email"
                inputmode="email"
                maxlength="30"
                autocomplete="username"
                placeholder="Enter email"
                required
              />
            </label>

            <label for="login-password">
              Password
              <div class="auth-password">
                <input
                  id="login-password"
                  v-model="form.password"
                  :type="showPassword ? 'text' : 'password'"
                  autocomplete="current-password"
                  placeholder="Enter password"
                  required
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

            <label class="remember">
              <input v-model="form.rememberMe" type="checkbox" />
              Remember me
            </label>

            <p v-if="error" class="auth-error" role="alert">{{ error }}</p>
            <button class="auth-submit" type="submit" :disabled="busy">
              {{ busy ? 'Logging in...' : 'Log In' }}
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
