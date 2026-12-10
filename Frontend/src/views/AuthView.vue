<script setup>
import { computed, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'

const route = useRoute()
const router = useRouter()
const isRegister = computed(() => route.path === '/register')
const activeMethod = ref('phone')
const countryCode = ref('+60')
const phone = ref('')
const identity = ref('')
const password = ref('')
const confirmPassword = ref('')
const showPassword = ref(false)
const showConfirmPassword = ref(false)
const settingsOpen = ref(false)
const rememberMe = ref(true)
const automaticLogin = ref(false)
const errorMessage = ref('')
const forgotMessage = ref('')

const canSubmit = computed(() => {
  const account = activeMethod.value === 'phone' ? phone.value.trim() : identity.value.trim()
  return account.length > 0 && password.value.length >= 6 &&
    (!isRegister.value || confirmPassword.value.length > 0)
})

function switchMethod(method) {
  activeMethod.value = method
  errorMessage.value = ''
}

function submitAuth() {
  errorMessage.value = ''
  forgotMessage.value = ''
  const account = activeMethod.value === 'phone' ? phone.value.trim() : identity.value.trim()
  if (!account) {
    errorMessage.value = activeMethod.value === 'phone' ? 'Please enter your phone number.' : 'Please enter your email or User ID.'
    return
  }
  if (password.value.length < 6) {
    errorMessage.value = 'Password must contain at least 6 characters.'
    return
  }
  if (isRegister.value && password.value !== confirmPassword.value) {
    errorMessage.value = 'The passwords do not match.'
    return
  }
  sessionStorage.setItem('easyfin-demo-account', account)
  sessionStorage.setItem('easyfin-demo-remember', String(rememberMe.value))
  sessionStorage.setItem('easyfin-demo-auto-login', String(automaticLogin.value))
  router.push({ path: '/pin', query: { mode: isRegister.value ? 'register' : 'login' } })
}

function showForgotPassword() {
  forgotMessage.value = 'Password recovery will be connected when the backend is implemented.'
}

function closePanel() {
  // The close control is decorative in this local demo; keep the sign-in page available.
}
</script>

<template>
  <main class="auth-page">
    <section class="auth-card" :class="{ 'auth-card-register': isRegister }">
      <aside class="auth-promo">
        <div class="promo-inner-border"></div>
        <button class="promo-close" type="button" aria-label="Close" @click="closePanel">×</button>
        <div class="promo-copy">
          <p class="promo-kicker">Smarter your money</p>
          <p class="promo-reward-label">Welcome Rewards up to</p>
          <h1 class="promo-reward">RM1,500<span>*</span></h1>
        </div>

        <div class="promo-stage" aria-label="Athlete and investment phone illustration">
          <div class="athlete-glow"></div>
          <div class="athlete-figure">
            <div class="athlete-hair"></div>
            <div class="athlete-head"></div>
            <div class="athlete-neck"></div>
            <div class="athlete-body"></div>
            <div class="athlete-arm athlete-arm-left"></div>
            <div class="athlete-arm athlete-arm-right"></div>
            <div class="athlete-shorts"></div>
            <div class="athlete-leg athlete-leg-left"></div>
            <div class="athlete-leg athlete-leg-right"></div>
            <div class="athlete-racket">
              <span></span>
            </div>
          </div>
          <div class="promo-phone">
            <div class="phone-speaker"></div>
            <div class="phone-screen">
              <div class="phone-status"><span>9:41</span><span>● ● ▰</span></div>
              <div class="phone-market">NASDAQ</div>
              <div class="phone-index">18,647.45</div>
              <div class="phone-change">↗ +1.28% today</div>
              <svg class="market-chart" viewBox="0 0 170 90" role="img" aria-label="Rising stock market line chart">
                <defs><linearGradient id="chartFill" x1="0" x2="0" y1="0" y2="1"><stop offset="0" stop-color="#54d69a" stop-opacity=".38"/><stop offset="1" stop-color="#54d69a" stop-opacity="0"/></linearGradient></defs>
                <path d="M0 70 L18 62 L31 66 L45 45 L59 53 L73 38 L89 45 L104 25 L119 34 L134 17 L149 23 L170 7 L170 90 L0 90Z" fill="url(#chartFill)"/>
                <path d="M0 70 L18 62 L31 66 L45 45 L59 53 L73 38 L89 45 L104 25 L119 34 L134 17 L149 23 L170 7" fill="none" stroke="#35c985" stroke-width="2.8" stroke-linecap="round" stroke-linejoin="round"/>
              </svg>
              <div class="phone-mini-stats"><span>1D</span><span>1W</span><b>1M</b><span>1Y</span><span>ALL</span></div>
              <div class="phone-stock-row"><span>NVDA</span><b>+2.64%</b></div>
              <div class="phone-stock-row"><span>AAPL</span><b>+1.12%</b></div>
            </div>
          </div>
          <div class="promo-orbit promo-orbit-one"></div>
          <div class="promo-orbit promo-orbit-two"></div>
        </div>

        <div class="promo-ambassador">
          <strong>Datuk Nicol David</strong>
          <span>Moomoo Brand Ambassador</span>
        </div>
        <span class="promo-footnote">*Terms and conditions apply.</span>
      </aside>

      <section class="auth-form-panel">
        <div class="auth-form-wrap">
          <div class="auth-brand-mobile"><span class="brand-dot">E</span><span>EasyFin</span></div>
          <h2 class="auth-title">{{ isRegister ? 'Sign Up' : 'Log In' }}</h2>
          <p class="auth-subtitle">{{ isRegister ? 'Create your account to get started.' : 'Welcome back. Please enter your details.' }}</p>

          <div class="auth-tabs" role="tablist" aria-label="Login method">
            <button type="button" role="tab" :aria-selected="activeMethod === 'email'" :class="{ active: activeMethod === 'email' }" @click="switchMethod('email')">Email/User ID</button>
            <button type="button" role="tab" :aria-selected="activeMethod === 'phone'" :class="{ active: activeMethod === 'phone' }" @click="switchMethod('phone')">Phone</button>
          </div>

          <form class="auth-form" @submit.prevent="submitAuth">
            <label v-if="activeMethod === 'phone'" class="auth-field-label" for="auth-phone">Phone number</label>
            <div v-if="activeMethod === 'phone'" class="auth-input-shell phone-input-shell">
              <select v-model="countryCode" aria-label="Country calling code" class="country-code">
                <option value="+60">+60</option>
                <option value="+65">+65</option>
                <option value="+1">+1</option>
                <option value="+44">+44</option>
              </select>
              <span class="field-divider"></span>
              <input id="auth-phone" v-model="phone" type="tel" inputmode="tel" autocomplete="tel" placeholder="Enter phone number" />
            </div>
            <template v-else>
              <label class="auth-field-label" for="auth-identity">Email or User ID</label>
              <div class="auth-input-shell">
                <input id="auth-identity" v-model="identity" type="text" autocomplete="username" placeholder="Enter Email or User ID" />
              </div>
            </template>

            <label class="auth-field-label password-label" for="auth-password">Password</label>
            <div class="auth-input-shell password-shell">
              <input id="auth-password" v-model="password" :type="showPassword ? 'text' : 'password'" :autocomplete="isRegister ? 'new-password' : 'current-password'" placeholder="Enter password" />
              <button class="eye-toggle" type="button" :aria-label="showPassword ? 'Hide password' : 'Show password'" @click="showPassword = !showPassword">
                <svg v-if="showPassword" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12Z"/><circle cx="12" cy="12" r="3"/></svg>
                <svg v-else viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M3 3l18 18M10.6 5.2A10.8 10.8 0 0 1 12 5c6.4 0 10 7 10 7a16 16 0 0 1-3.1 3.8M6.2 6.2C3.5 8 2 12 2 12s3.6 7 10 7c1.2 0 2.3-.2 3.3-.6"/><path d="M9.9 9.9a3 3 0 0 0 4.2 4.2"/></svg>
              </button>
            </div>

            <template v-if="isRegister">
              <label class="auth-field-label password-label" for="auth-confirm-password">Confirm password</label>
              <div class="auth-input-shell password-shell">
                <input id="auth-confirm-password" v-model="confirmPassword" :type="showConfirmPassword ? 'text' : 'password'" autocomplete="new-password" placeholder="Enter password again" />
                <button class="eye-toggle" type="button" :aria-label="showConfirmPassword ? 'Hide confirm password' : 'Show confirm password'" @click="showConfirmPassword = !showConfirmPassword">
                  <svg v-if="showConfirmPassword" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12Z"/><circle cx="12" cy="12" r="3"/></svg>
                  <svg v-else viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M3 3l18 18M10.6 5.2A10.8 10.8 0 0 1 12 5c6.4 0 10 7 10 7a16 16 0 0 1-3.1 3.8M6.2 6.2C3.5 8 2 12 2 12s3.6 7 10 7c1.2 0 2.3-.2 3.3-.6"/><path d="M9.9 9.9a3 3 0 0 0 4.2 4.2"/></svg>
                </button>
              </div>
            </template>

            <div class="auth-utility-row">
              <button v-if="!isRegister" class="text-link muted-link" type="button" @click="showForgotPassword">Forgot Password?</button>
              <span v-else class="password-hint">Use at least 6 characters.</span>
              <button class="settings-toggle" type="button" :aria-expanded="settingsOpen" aria-label="Login settings" @click="settingsOpen = !settingsOpen">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="3"/><path d="m19.4 15 .1.1 1.4 1.1-1.4 2.4-1.7-.7a8 8 0 0 1-1.7 1l-.3 1.8h-2.8l-.3-1.8a8 8 0 0 1-1.7-1l-1.7.7-1.4-2.4 1.4-1.1a7 7 0 0 1 0-2l-1.4-1.1 1.4-2.4 1.7.7a8 8 0 0 1 1.7-1l.3-1.8h2.8l.3 1.8a8 8 0 0 1 1.7 1l1.7-.7 1.4 2.4-1.4 1.1a7 7 0 0 1 0 2Z"/></svg>
              </button>
            </div>

            <Transition name="settings-expand">
              <div v-if="settingsOpen" class="auth-settings-panel">
                <label class="auth-checkbox"><input v-model="rememberMe" type="checkbox" /><span class="custom-check"></span><span>Remember me</span></label>
                <label class="auth-checkbox"><input v-model="automaticLogin" type="checkbox" /><span class="custom-check"></span><span>Automatic login</span></label>
              </div>
            </Transition>

            <p v-if="errorMessage" class="auth-feedback error-feedback" role="alert">{{ errorMessage }}</p>
            <p v-if="forgotMessage" class="auth-feedback">{{ forgotMessage }}</p>
            <button class="auth-submit" type="submit" :disabled="!canSubmit">{{ isRegister ? 'Sign Up' : 'Log In' }}</button>
          </form>

          <p class="auth-switch-copy">
            {{ isRegister ? 'Already have an account?' : "Don't have an account?" }}
            <RouterLink :to="isRegister ? '/login' : '/register'">{{ isRegister ? 'Log In' : 'Sign Up' }}</RouterLink>
          </p>
          <p class="auth-legal">By continuing, you agree to our <a href="#" @click.prevent>Terms</a> and <a href="#" @click.prevent>Privacy Policy</a>.</p>
        </div>
      </section>
    </section>
  </main>
</template>
