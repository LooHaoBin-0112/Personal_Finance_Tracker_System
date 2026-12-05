import { createRouter, createWebHistory } from 'vue-router'
import AppLayout from '../layouts/AppLayout.vue'
import DashboardView from '../views/DashboardView.vue'
import ModuleView from '../views/ModuleView.vue'
import ProfileView from '../views/ProfileView.vue'
import SettingsView from '../views/SettingsView.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [{
    path: '/',
    component: AppLayout,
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
  }],
})
export default router