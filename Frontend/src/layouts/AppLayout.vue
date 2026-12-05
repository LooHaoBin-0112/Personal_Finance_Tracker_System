<script setup>
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'

const route = useRoute()
const router = useRouter()
const showAmounts = ref(true)
const accountMenuOpen = ref(false)

const navigationItems = [
  { label: 'Dashboard', path: '/', icon: '▦' },
  { label: 'Transactions', path: '/transactions', icon: '⇄' },
  { label: 'Budget', path: '/budget', icon: '▤' },
  { label: 'Savings Goals', path: '/savings', icon: '◎' },
  { label: 'Recurring', path: '/recurring', icon: '↻' },
  { label: 'Debt & Lending', path: '/debt', icon: '⇆' },
]

function addTransaction() {
  accountMenuOpen.value = false
  router.push({ path: '/transactions', query: { action: 'new' } })
}

function openAccountPage(path) {
  accountMenuOpen.value = false
  router.push(path)
}

function logOut() {
  accountMenuOpen.value = false
}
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
          <button type="button" role="menuitem" @click="openAccountPage('/profile')">
            <span class="account-menu-icon" aria-hidden="true">◉</span>
            User Profile
          </button>
          <button type="button" role="menuitem" @click="openAccountPage('/settings')">
            <span class="account-menu-icon" aria-hidden="true">⚙</span>
            Settings
          </button>
          <div class="account-menu-divider"></div>
          <button class="logout-option" type="button" role="menuitem" @click="logOut">
            <span class="account-menu-icon" aria-hidden="true">↪</span>
            Log out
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
          <span class="avatar" aria-hidden="true">AC</span>
          <span class="account-info">
            <b>Alex Carter</b>
            <small>alex.carter@email.com</small>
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
