<script setup>
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'

const route = useRoute()
const router = useRouter()

const showAmounts = ref(true)
const accountOpen = ref(false)

const navigationItems = [
  { label: 'Dashboard', path: '/', icon: '▦' },
  { label: 'Transactions', path: '/transactions', icon: '⇄' },
  { label: 'Budget', path: '/budget', icon: '▤' },
  { label: 'Savings Goals', path: '/savings', icon: '◎' },
  { label: 'Recurring', path: '/recurring', icon: '↻' },
  { label: 'Debt & Lending', path: '/debt', icon: '⇆' },
]

function addTransaction() {
  router.push({
    path: '/transactions',
    query: { action: 'new' },
  })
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
        <div v-if="accountOpen" class="account-popover">
          <button type="button" @click="accountOpen = false">Edit Profile</button>
          <button type="button" @click="accountOpen = false">Log Out</button>
        </div>

        <button
          class="account-button"
          :class="{ 'account-button-active': accountOpen }"
          type="button"
          :aria-expanded="accountOpen"
          @click="accountOpen = !accountOpen"
        >
          <span class="avatar-ring">
            <span class="avatar">AC</span>
          </span>
          <span class="account-info">
            <b>Alex Carter</b>
            <small>alex.carter@email.com</small>
          </span>
          <span class="account-chevron" aria-hidden="true">⌄</span>
        </button>
      </div>
    </aside>

    <section class="workspace">
      <header class="global-topbar">
        <div class="breadcrumb" aria-label="Breadcrumb">
          <RouterLink to="/">Home</RouterLink>
          <span class="breadcrumb-separator">/</span>
          <span class="breadcrumb-current">{{ route.meta.title || 'Dashboard' }}</span>
        </div>

        <div class="top-actions">
          <button class="date-control" type="button" aria-label="Selected period: December 2026">
            <span class="calendar-icon" aria-hidden="true">▦</span>
            <span>Dec 2026</span>
            <span class="date-chevron" aria-hidden="true">⌄</span>
          </button>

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
