<script setup>
import { computed, nextTick, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'

const route = useRoute()
const router = useRouter()
const mode = computed(() => route.query.mode === 'register' ? 'register' : 'login')
const isRegister = computed(() => mode.value === 'register')
const stage = ref(1)
const pin = ref('')
const firstPin = ref('')
const errorMessage = ref('')
const pinInput = ref(null)

const heading = computed(() => {
  if (!isRegister.value) return 'Enter your PIN'
  return stage.value === 1 ? 'Create your PIN' : 'Confirm your PIN'
})
const description = computed(() => {
  if (!isRegister.value) return 'Enter your 6-digit PIN to securely access your account.'
  return stage.value === 1 ? 'Create a 6-digit PIN for quick and secure access.' : 'Enter your 6-digit PIN one more time to confirm.'
})

const digits = computed(() => Array.from({ length: 6 }, (_, index) => pin.value[index] || ''))

onMounted(focusPin)

function focusPin() {
  nextTick(() => pinInput.value?.focus())
}

function handlePinInput(event) {
  pin.value = event.target.value.replace(/\D/g, '').slice(0, 6)
  errorMessage.value = ''
  if (pin.value.length === 6) {
    if (!isRegister.value) {
      finishLogin()
    } else if (stage.value === 1) {
      firstPin.value = pin.value
      stage.value = 2
      pin.value = ''
      focusPin()
    } else if (pin.value !== firstPin.value) {
      errorMessage.value = 'Those PINs do not match. Please try again.'
      pin.value = ''
      focusPin()
    } else {
      finishRegistration()
    }
  }
}

function finishLogin() {
  sessionStorage.setItem('easyfin-demo-pin-entered', 'true')
  sessionStorage.setItem('easyfin-demo-authenticated', 'true')
  router.replace('/home')
}

function finishRegistration() {
  sessionStorage.setItem('easyfin-demo-pin-created', 'true')
  sessionStorage.setItem('easyfin-demo-authenticated', 'true')
  router.replace('/home')
}

function goBack() {
  if (isRegister.value && stage.value === 2) {
    stage.value = 1
    pin.value = ''
    errorMessage.value = ''
    focusPin()
    return
  }
  router.replace(isRegister.value ? '/register' : '/login')
}
</script>

<template>
  <main class="pin-page">
    <section class="pin-card">
      <div class="pin-brand"><span class="brand-dot">E</span><span>EasyFin</span></div>
      <div class="pin-lock-icon">
        <svg viewBox="0 0 48 48" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><rect x="9" y="20" width="30" height="22" rx="5"/><path d="M16 20v-7a8 8 0 0 1 16 0v7"/><circle cx="24" cy="30" r="2.5"/><path d="M24 32.5v4"/></svg>
      </div>
      <h1>{{ heading }}</h1>
      <p class="pin-description">{{ description }}</p>
      <div class="pin-slots" @click="focusPin" aria-label="Six digit PIN input">
        <span v-for="(digit, index) in digits" :key="index" class="pin-slot" :class="{ filled: digit, current: pin.length === index }">{{ digit ? '•' : '' }}</span>
      </div>
      <input ref="pinInput" class="pin-hidden-input" v-model="pin" type="password" inputmode="numeric" autocomplete="one-time-code" maxlength="6" aria-label="Enter six digit PIN" @input="handlePinInput" />
      <p v-if="errorMessage" class="pin-error" role="alert">{{ errorMessage }}</p>
      <p v-else class="pin-security-note"><span>●</span> Your PIN is private and should not be shared.</p>
      <button class="pin-back" type="button" @click="goBack">← Back</button>
      <p class="pin-demo-note">Frontend demonstration only — PIN verification will be connected to the backend later.</p>
    </section>
  </main>
</template>
