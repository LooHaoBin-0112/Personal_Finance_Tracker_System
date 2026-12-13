// Vue Router module: define public and protected routes and enforce authentication before navigation.
import { createRouter, createWebHistory } from 'vue-router'
import { loadCurrentUser, getCurrentUser } from '../api'
import AppLayout from '../layouts/AppLayout.vue'
import LoginView from '../views/LoginView.vue'
import RegisterView from '../views/RegisterView.vue'
import DashboardView from '../views/DashboardView.vue'
import ModuleView from '../views/ModuleView.vue'
import EmptyModuleView from '../views/EmptyModuleView.vue'
import ProfileView from '../views/ProfileView.vue'
import SettingsView from '../views/SettingsView.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/login', name: 'login', component: LoginView, meta: { guestOnly: true } },
    { path: '/register', name: 'register', component: RegisterView, meta: { guestOnly: true } },
    {
      path: '/',
      component: AppLayout,
      meta: { requiresAuth: true },
      children: [
        { path: '', name: 'dashboard', component: DashboardView, meta: { title: 'Dashboard' } },
        { path: 'transactions', component: ModuleView, meta: { title: 'Transactions', description: 'Track and manage your income and expenses.' } },
        { path: 'budget', component: ModuleView, meta: { title: 'Budgets', description: 'Plan your spending and stay on top of your limits.' } },
        { path: 'savings', component: EmptyModuleView, meta: { title: 'Savings Goals' } },
        { path: 'recurring', component: EmptyModuleView, meta: { title: 'Bills & Recurring' } },
        { path: 'debt', component: EmptyModuleView, meta: { title: 'Borrow & Lend' } },
        { path: 'profile', name: 'profile', component: ProfileView, meta: { title: 'Profile', allowIncompleteProfile: true } },
        { path: 'settings', name: 'settings', component: SettingsView, meta: { title: 'Settings' } },
      ],
    },
    { path: '/:pathMatch(.*)*', redirect: '/' },
  ],
})

// Resolve the server-side browser session before entering protected pages; incomplete profiles remain restricted.
router.beforeEach(async to => {
  let user = getCurrentUser()
  // Only protected routes need to resolve the server session.
  // Guest pages must remain renderable when the API is offline; otherwise a
  // failed /me request can redirect / to /login and then retry /me forever.
  if (!user && to.meta.requiresAuth) {
    try {
      user = await loadCurrentUser()
    } catch {
      return '/login'
    }
  }
  if (to.meta.requiresAuth && !user) return '/login'
  if (to.meta.guestOnly && user) return user.profileCompleted ? '/' : '/profile'
  if (user && !user.profileCompleted && !to.meta.allowIncompleteProfile) return '/profile'
})

export default router
