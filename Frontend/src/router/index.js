import { createRouter, createWebHistory } from 'vue-router'
import AppLayout from '../layouts/AppLayout.vue'
import AuthView from '../views/AuthView.vue'
import PinView from '../views/PinView.vue'
import DashboardView from '../views/DashboardView.vue'
import ModuleView from '../views/ModuleView.vue'
import ProfileView from '../views/ProfileView.vue'
import SettingsView from '../views/SettingsView.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/', redirect: '/login' },
    { path: '/login', name: 'login', component: AuthView, meta: { title: 'Log In' } },
    { path: '/register', name: 'register', component: AuthView, meta: { title: 'Sign Up' } },
    { path: '/pin', name: 'pin', component: PinView, meta: { title: 'Secure PIN' } },
    {
      path: '/home',
      component: AppLayout,
      meta: { requiresDemoAuth: true },
      children: [
        { path: '', name: 'dashboard', component: DashboardView, meta: { title: 'Dashboard' } },
        { path: 'transactions', component: ModuleView, meta: { title: 'Transactions', description: 'Track and manage your income and expenses.' } },
        { path: 'budget', component: ModuleView, meta: { title: 'Budgets', description: 'Plan your spending and stay on top of your limits.' } },
        { path: 'savings', component: ModuleView, meta: { title: 'Savings Goals', description: 'Set goals and track your savings progress.' } },
        { path: 'recurring', component: ModuleView, meta: { title: 'Bills & Recurring', description: 'Manage scheduled income, expenses and upcoming bills.' } },
        { path: 'debt', component: ModuleView, meta: { title: 'Borrow & Lend', description: 'Track money you borrow, lend and repay.' } },
        { path: 'profile', name: 'profile', component: ProfileView, meta: { title: 'Profile' } },
        { path: 'settings', name: 'settings', component: SettingsView, meta: { title: 'Settings' } },
      ],
    },
  ],
})

router.beforeEach((to) => {
  if (to.matched.some((record) => record.meta.requiresDemoAuth) &&
      sessionStorage.getItem('easyfin-demo-authenticated') !== 'true') {
    return '/login'
  }
  if ((to.path === '/login' || to.path === '/register') &&
      sessionStorage.getItem('easyfin-demo-authenticated') === 'true') {
    return '/home'
  }
})

export default router
