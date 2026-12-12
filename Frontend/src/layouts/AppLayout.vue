<script setup>
import { computed, onMounted, onUnmounted, ref } from 'vue'
import { apiRequest, setCurrentUser, subscribeCurrentUser } from '../api'
import { useRoute, useRouter } from 'vue-router'

const route = useRoute()
const router = useRouter()
const showAmounts = ref(true)
const accountMenuOpen = ref(false)
const account = ref({ firstName: 'User', lastName: '', email: '' })
const accountInitials = computed(() => {
  const first = account.value.firstName?.trim()?.[0] || ''
  const last = account.value.lastName?.trim()?.[0] || ''
  if (first || last) return (first + last).toUpperCase()
  return (account.value.email?.trim()?.slice(0, 2) || 'US').toUpperCase()
})
const unsubscribeCurrentUser = subscribeCurrentUser(user => {
  account.value = user || { firstName: 'User', lastName: '', email: '' }
})
onMounted(async () => {
  try {
    const user = await apiRequest('/api/auth/me')
    setCurrentUser(user)
  } catch {
    await router.replace('/login')
  }
})
onUnmounted(() => unsubscribeCurrentUser())

const navigationItems = [
  { label: 'Dashboard', path: '/', icon: '▦' },
  { label: 'Transactions', path: '/transactions', icon: '⇄' },
  { label: 'Budgets', path: '/budget', icon: '▤' },
  { label: 'Savings Goals', path: '/savings', icon: '◎' },
  { label: 'Bills & Recurring', path: '/recurring', icon: '↻' },
  { label: 'Borrow & Lend', path: '/debt', icon: '⇆' },
]

function addTransaction() {
  accountMenuOpen.value = false
  router.push({ path: '/transactions', query: { action: 'new' } })
}

function openAccountPage(path) {
  accountMenuOpen.value = false
  router.push(path)
}

async function logOut() { accountMenuOpen.value = false; try { await apiRequest('/api/auth/logout', { method: 'POST' }) } finally { setCurrentUser(null); await router.replace('/login') } }
</script>

<template>
  <div class="app-shell">
    <aside class="sidebar">
      <RouterLink to="/" class="brand" aria-label="EasyFin home">
        <span class="brand-mark">E</span>
        <span class="brand-name">EasyFin</span>
      </RouterLink>

      <div class="navigation-label">MENU</div>

      <nav class="side-nav" aria-label="Main navigation">
        <RouterLink
          v-for="item in navigationItems"
          :key="item.path"
          :to="item.path"
          class="side-link"
          :class="{ active: route.path === item.path }"
        >
          <span class="nav-symbol" aria-hidden="true">{{ item.icon }}</span>
          <span>{{ item.label }}</span>
        </RouterLink>
      </nav>

      <div class="account-area">
        <div v-if="accountMenuOpen" class="account-popover" role="menu">
          <button class="account-menu-link" type="button" role="menuitem" @click="openAccountPage('/profile')">
            <span class="account-menu-icon account-menu-avatar" aria-hidden="true">{{ accountInitials }}</span>
            <span>User Profile</span>
          </button>
          <button class="account-menu-link" type="button" role="menuitem" @click="openAccountPage('/settings')">
            <svg class="account-menu-icon account-menu-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <circle cx="12" cy="12" r="3"></circle>
              <path d="m19.4 15 .1.1 1.4 1.1-1.4 2.4-1.7-.7a8 8 0 0 1-1.7 1l-.3 1.8h-2.8l-.3-1.8a8 8 0 0 1-1.7-1l-1.7.7-1.4-2.4 1.4-1.1a7 7 0 0 1 0-2l-1.4-1.1 1.4-2.4 1.7.7a8 8 0 0 1 1.7-1l.3-1.8h2.8l.3 1.8a8 8 0 0 1 1.7 1l1.7-.7 1.4 2.4-1.4 1.1a7 7 0 0 1 0 2Z"></path>
            </svg>
            <span>Settings</span>
          </button>
          <div class="account-menu-divider"></div>
          <button class="account-menu-link logout-option" type="button" role="menuitem" @click="logOut">
            <svg class="account-menu-icon account-menu-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <path d="M10 4H5a2 2 0 0 0-2 2v12a2 2 0 0 0 2 2h5"></path>
              <path d="M14 16l4-4-4-4"></path>
              <path d="M18 12H9"></path>
            </svg>
            <span>Log out</span>
          </button>
        </div>

        <button
          class="account-button"
          :class="{ 'account-button-active': accountMenuOpen || route.path === '/profile' || route.path === '/settings' }"
          type="button"
          :aria-expanded="accountMenuOpen"
          aria-haspopup="menu"
          @click="accountMenuOpen = !accountMenuOpen"
        >
          <span class="avatar" aria-hidden="true">{{ accountInitials }}</span>
          <span class="account-info">
            <b>{{ account.firstName }} {{ account.lastName }}</b>
            <small>{{ account.email }}</small>
          </span>
        </button>
      </div>
    </aside>

    <section class="workspace">
      <header class="global-topbar">
        <div class="breadcrumb" aria-label="Breadcrumb">
          <RouterLink to="/" class="breadcrumb-home">
            <span aria-hidden="true">⌂</span>
            Home
          </RouterLink>
          <span class="breadcrumb-separator">/</span>
          <span class="breadcrumb-current">{{ route.meta.title || 'Dashboard' }}</span>
        </div>

        <div class="top-actions">
          <button
            class="eye-button"
            type="button"
            :aria-label="showAmounts ? 'Hide amounts' : 'Show amounts'"
            @click="showAmounts = !showAmounts"
          >
            {{ showAmounts ? '◉' : '⊘' }}
          </button>
          <button class="add-button" type="button" @click="addTransaction">
            <span aria-hidden="true">＋</span>
            Add Transaction
          </button>
        </div>
      </header>

      <main class="main-content">
        <RouterView :show-amounts="showAmounts" />
      </main>
    </section>
  </div>
</template>
