<script setup>
// Finance module view: coordinate Transaction, Budget, Savings, Recurring, and Debt module screens.
import { computed, onMounted, provide, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import TransactionOptionDropdown from '../components/TransactionOptionDropdown.vue'

const props = defineProps({ showAmounts: { type: Boolean, default: true } })
const route = useRoute()
const router = useRouter()
const userId = localStorage.getItem('easyfin-user-id') || 'CUS0001'
const apiBase = (import.meta.env.VITE_API_BASE_URL || 'http://localhost:5012').replace(/\/$/, '')
const pageKey = computed(() => ({
  '/transactions': 'transactions',
  '/budget': 'budgets',
  '/savings': 'savings',
  '/recurring': 'recurring',
  '/debt': 'debts',
}[route.path] || 'transactions'))
const pageTitle = computed(() => route.meta.title || 'Transactions')
const pageDescription = computed(() => route.meta.description || '')

// Coordinate all custom selectors in this view; opening one closes the previously expanded selector.
const openFinanceDropdown = ref('')
provide('financeOpenDropdown', openFinanceDropdown)
const loading = ref(false)
const saving = ref(false)
const errorMessage = ref('')
const successMessage = ref('')
const showForm = ref(false)
const search = ref('')
const filterType = ref('All')
const dateFilter = ref('')
const categoryFilter = ref('All')
const paymentFilter = ref('All')
const transactions = ref([])
const categories = ref([])
const paymentMethods = ref([])
const budgets = ref([])
const goals = ref([])
const contributions = ref([])
const schedules = ref([])
const occurrences = ref([])
const debts = ref([])
const repayments = ref([])
const selectedGoalId = ref('')
const selectedDebtId = ref('')
const showCategoryForm = ref(false)
const showPaymentForm = ref(false)
const editingTransactionId = ref('')
const editingBudgetId = ref('')
const budgetDeleteTarget = ref(null)
const budgetOverlapTarget = ref(null)
const transactionDeleteTarget = ref(null)
const budgetErrors = reactive({ category: '', amount: '', startDate: '', endDate: '' })
const budgetPeriods = [{ value: 'Weekly', label: 'Weekly' }, { value: 'Monthly', label: 'Monthly' }, { value: 'Yearly', label: 'Yearly' }, { value: 'Custom', label: 'Custom' }]
const categoryToDelete = ref(null)
const paymentMethodToDelete = ref(null)
const categoryDraft = reactive({ categoryName: '', categoryType: 'Expense' })
const paymentDraft = reactive({ paymentMethodName: '' })
const transactionErrors = reactive({ amount: '', date: '', time: '', category: '', paymentMethod: '', description: '', categoryName: '', paymentMethodName: '' })

function getLocalDate() {
  const now = new Date()
  return [now.getFullYear(), String(now.getMonth() + 1).padStart(2, '0'), String(now.getDate()).padStart(2, '0')].join('-')
}
function getLocalTime() { return new Date().toTimeString().slice(0, 5) }
function isValidDateOnly(value) {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value || '')) return false
  const parsed = new Date(value + 'T00:00:00')
  return Number.isFinite(parsed.getTime()) && parsed.getFullYear() === Number(value.slice(0, 4)) && parsed.getMonth() + 1 === Number(value.slice(5, 7)) && parsed.getDate() === Number(value.slice(8, 10))
}
function isValidMoneyInput(value) {
  const raw = String(value ?? '').trim()
  if (!/^\d+(?:\.\d{1,2})?$/.test(raw)) return false
  const amount = Number(raw)
  return Number.isFinite(amount) && amount > 0 && amount <= 99999999.99
}
function hasControlCharacters(value) { return /[\u0000-\u001F\u007F]/.test(value || '') }
const today = getLocalDate()
const nowTime = getLocalTime()
const transactionDraft = reactive({ amount: '', transactionDate: today, transactionTime: nowTime, transactionType: 'Expense', description: '', categoryId: '', paymentMethodId: '' })
const budgetDraft = reactive({ allocatedAmount: '', periodType: 'Weekly', startDate: today, endDate: '', categoryId: '' })
const goalDraft = reactive({ goalName: '', targetAmount: '', targetDate: '', description: '' })
const contributionDraft = reactive({ amount: '', contributionDate: today, description: '' })
const scheduleDraft = reactive({ scheduleTitle: '', scheduleType: 'Expense', amount: '', frequency: 'Monthly', nextDueDate: today, descriptionSchedule: '', categoryId: '' })
const completeDraft = reactive({ paymentMethodId: '', description: '' })
const debtDraft = reactive({ debtType: 'Borrowed', personName: '', principalAmount: '', debtDate: today, dueDate: '', repaymentDurationMonths: '', description: '' })
const repaymentDraft = reactive({ amount: '', repaymentDate: today, description: '' })

const activeCategories = computed(() => categories.value.filter(x => x.status === 'Active' && x.categoryType === transactionDraft.transactionType))
const activePaymentMethods = computed(() => paymentMethods.value.filter(x => x.status === 'Active'))
const expenseCategories = computed(() => categories.value.filter(x => x.status === 'Active' && x.categoryType === 'Expense'))
const activeBudgets = computed(() => budgets.value.filter(x => x.status === 'Active'))
const filteredTransactions = computed(() => transactions.value.filter(x =>
  (filterType.value === 'All' || x.transactionType === filterType.value) &&
  (!dateFilter.value || String(x.transactionDate).slice(0, 10) === dateFilter.value) &&
  (categoryFilter.value === 'All' || x.categoryId === categoryFilter.value) &&
  (paymentFilter.value === 'All' || x.paymentMethodId === paymentFilter.value)
))
const totalIncome = computed(() => transactions.value.filter(x => x.transactionType === 'Income').reduce((s, x) => s + Number(x.amount), 0))
const totalExpense = computed(() => transactions.value.filter(x => x.transactionType === 'Expense').reduce((s, x) => s + Number(x.amount), 0))

const expenseCategoryBreakdown = computed(() => {
  const totals = new Map()
  transactions.value.filter(x => x.transactionType === 'Expense').forEach(x => {
    const name = categoryName(x.categoryId)
    totals.set(name, (totals.get(name) || 0) + Number(x.amount))
  })
  return [...totals.entries()].map(([name, amount]) => ({ name, amount })).sort((a,b) => b.amount-a.amount).slice(0,5)
})
const monthlyExpenseTrend = computed(() => {
  const months = []
  const now = new Date()
  for (let offset = 5; offset >= 0; offset--) {
    const date = new Date(now.getFullYear(), now.getMonth()-offset, 1)
    const key = date.getFullYear() + '-' + String(date.getMonth()+1).padStart(2,'0')
    const amount = transactions.value.filter(x => x.transactionType === 'Expense' && String(x.transactionDate).slice(0,7) === key).reduce((sum,x) => sum + Number(x.amount),0)
    months.push({ label: date.toLocaleDateString('en-MY',{month:'short'}), amount })
  }
  return months
})
const maxMonthlyExpense = computed(() => Math.max(1, ...monthlyExpenseTrend.value.map(x => x.amount)))
const maxCategoryExpense = computed(() => Math.max(1, ...expenseCategoryBreakdown.value.map(x => x.amount)))
const selectedGoal = computed(() => goals.value.find(x => x.goalId === selectedGoalId.value))
const selectedDebt = computed(() => debts.value.find(x => x.debt?.debtId === selectedDebtId.value))
const selectedDebtRepayments = computed(() => repayments.value.filter(x => x.debtId === selectedDebtId.value))
const selectedGoalContributions = computed(() => contributions.value.filter(x => x.goalId === selectedGoalId.value))

function categoryName(id) { return categories.value.find(x => x.categoryId === id)?.categoryName || 'Category' }
function paymentName(id) { return paymentMethods.value.find(x => x.paymentMethodId === id)?.paymentMethodName || 'Payment method' }
function money(value) {
  return props.showAmounts ? Number(value || 0).toLocaleString('en-MY', { style: 'currency', currency: 'MYR' }) : '••••••'
}
function dateLabel(value) {
  if (!value) return '—'
  return new Date(value + 'T00:00:00').toLocaleDateString('en-MY', { day: '2-digit', month: 'short', year: 'numeric' })
}
function percentage(value, target) { return target > 0 ? Math.min(100, Math.round((Number(value) / Number(target)) * 100)) : 0 }

async function api(path, options = {}) {
  const response = await fetch(apiBase + path, {
    ...options,
    credentials: 'include',
    headers: { 'Content-Type': 'application/json', ...(options.headers || {}) },
  })
  const body = await response.text()
  let data
  try { data = body ? JSON.parse(body) : null } catch { data = body }
  if (!response.ok) {
    const validationDetails = data?.errors && typeof data.errors === 'object' ? Object.values(data.errors).flat().filter(Boolean).join(' ') : ''
    const message = typeof data === 'string' ? data : data?.message || data?.detail || validationDetails || data?.title
    if (response.status === 401) {
      throw new Error(message || 'Your session has expired. Please log in again.')
    }
    const error = new Error(message || `The request failed (HTTP ${response.status}). Please try again.`)
    error.status = response.status
    throw error
  }
  return data
}
function query(path) { return path + '?userId=' + encodeURIComponent(userId) }
function resetMessages() { errorMessage.value = ''; successMessage.value = '' }
function fail(error) {
  errorMessage.value = error?.message || 'Unable to connect to EasyFin API.'
  successMessage.value = ''
}
async function loadShared() {
  const [cats, methods] = await Promise.all([
    api(query('/api/finance/categories')),
    api(query('/api/finance/payment-methods')),
  ])
  categories.value = cats
  paymentMethods.value = methods
  const defaults = ['Food & Dining', 'Transport', 'Shopping', 'Utilities']
  const activeNames = new Set(cats.filter(x => x.categoryType === 'Expense').map(x => x.categoryName.toLowerCase()))
  for (const name of defaults) {
    if (!activeNames.has(name.toLowerCase())) {
      try { await api('/api/finance/categories', { method: 'POST', body: JSON.stringify({ categoryName: name, categoryType: 'Expense', userId }) }) } catch {}
    }
  }
  if (defaults.some(name => !activeNames.has(name.toLowerCase()))) categories.value = await api(query('/api/finance/categories'))
}
async function loadModule() {
  loading.value = true
  resetMessages()
  try {
    if (pageKey.value === 'transactions') {
      const [rows] = await Promise.all([api(query('/api/finance/transactions')), loadShared()])
      transactions.value = rows
    } else if (pageKey.value === 'budgets') {
      const [rows, txs] = await Promise.all([api(query('/api/finance/budgets')), api(query('/api/finance/transactions')), loadShared()])
      budgets.value = rows
      transactions.value = txs
    } else if (pageKey.value === 'savings') {
      goals.value = await api(query('/api/finance/savings-goals'))
      if (goals.value.length && !selectedGoalId.value) selectedGoalId.value = goals.value[0].goalId
      if (selectedGoalId.value) await loadContributions()
    } else if (pageKey.value === 'recurring') {
      const [s, o] = await Promise.all([api(query('/api/finance/recurring-schedules')), api(query('/api/finance/recurring-occurrences')), loadShared()])
      schedules.value = s
      occurrences.value = o
    } else if (pageKey.value === 'debts') {
      debts.value = await api(query('/api/finance/debts'))
      if (selectedDebtId.value) await loadRepayments()
    }
  } catch (error) { fail(error) }
  finally { loading.value = false }
}
async function loadContributions() {
  if (!selectedGoalId.value) { contributions.value = []; return }
  contributions.value = await api(query('/api/finance/savings-goals/' + encodeURIComponent(selectedGoalId.value) + '/contributions'))
}
async function loadRepayments() {
  if (!selectedDebtId.value) { repayments.value = []; return }
  repayments.value = await api(query('/api/finance/debts/' + encodeURIComponent(selectedDebtId.value) + '/repayments'))
}
watch(pageKey, () => {
  showForm.value = false
  search.value = ''
  loadModule()
})
watch(() => route.query.action, action => {
  if (action === 'new' && pageKey.value === 'transactions') { openCreate(); router.replace({ path: '/transactions' }) }
}, { immediate: true })
watch(() => transactionDraft.transactionType, () => {
  if (!activeCategories.value.some(item => item.categoryId === transactionDraft.categoryId)) transactionDraft.categoryId = ''
})
watch(categories, () => {
  if (transactionDraft.categoryId && !activeCategories.value.some(item => item.categoryId === transactionDraft.categoryId)) transactionDraft.categoryId = ''
  if (categoryFilter.value !== 'All' && !categories.value.some(item => item.categoryId === categoryFilter.value && item.status === 'Active')) categoryFilter.value = 'All'
  if (budgetDraft.categoryId && !expenseCategories.value.some(item => item.categoryId === budgetDraft.categoryId)) budgetDraft.categoryId = ''
})
watch(paymentMethods, () => {
  if (transactionDraft.paymentMethodId && !activePaymentMethods.value.some(item => item.paymentMethodId === transactionDraft.paymentMethodId)) transactionDraft.paymentMethodId = ''
  if (paymentFilter.value !== 'All' && !activePaymentMethods.value.some(item => item.paymentMethodId === paymentFilter.value)) paymentFilter.value = 'All'
})
watch(selectedGoalId, async () => {
  if (pageKey.value === 'savings' && selectedGoalId.value) {
    try { await loadContributions() } catch (error) { fail(error) }
  }
})
watch(selectedDebtId, async () => {
  if (pageKey.value === 'debts' && selectedDebtId.value) {
    try { await loadRepayments() } catch (error) { fail(error) }
  }
})
onMounted(loadModule)

async function submitTransaction() {
  if (saving.value) return
  resetMessages()
  Object.assign(transactionErrors, { amount: '', date: '', time: '', category: '', paymentMethod: '', description: '', categoryName: '', paymentMethodName: '' })
  const rawAmount = String(transactionDraft.amount ?? '').trim()
  const amount = Number(rawAmount)
  const date = transactionDraft.transactionDate
  const time = transactionDraft.transactionTime
  const description = String(transactionDraft.description ?? '').trim()
  if (!rawAmount) transactionErrors.amount = 'Please enter an amount.'
  else if (!/^\d+(?:\.\d{1,2})?$/.test(rawAmount)) transactionErrors.amount = 'Enter a valid amount with up to 2 decimal places.'
  else if (!isValidMoneyInput(rawAmount)) transactionErrors.amount = 'Enter an amount greater than RM 0.00 with no more than 2 decimal places.'
  if (!date || !isValidDateOnly(date)) transactionErrors.date = 'Please enter a valid transaction date.'
  else if (date > getLocalDate()) transactionErrors.date = 'Date cannot be later than today.'
  if (!time || !/^(?:[01]\d|2[0-3]):[0-5]\d$/.test(time)) transactionErrors.time = 'Please enter a valid transaction time.'
  if (!['Income', 'Expense'].includes(transactionDraft.transactionType)) transactionErrors.category = 'Please select a valid transaction type.'
  if (!activeCategories.value.some(item => item.categoryId === transactionDraft.categoryId)) transactionErrors.category = 'Please select an active category for this transaction type.'
  if (!activePaymentMethods.value.some(item => item.paymentMethodId === transactionDraft.paymentMethodId)) transactionErrors.paymentMethod = 'Please select an active payment method.'
  if (Array.from(description).length > 30) transactionErrors.description = 'Description cannot exceed 30 characters.'
  else if (hasControlCharacters(description)) transactionErrors.description = 'Description contains unsupported control characters.'
  if (Object.values(transactionErrors).some(Boolean)) return
  saving.value = true
  try {
    const payload = { amount, transactionDate: date, transactionTime: time + ':00', transactionType: transactionDraft.transactionType, description: description || null, categoryId: transactionDraft.categoryId, paymentMethodId: transactionDraft.paymentMethodId }
    await api(editingTransactionId.value ? '/api/finance/transactions/' + encodeURIComponent(editingTransactionId.value) : '/api/finance/transactions', { method: editingTransactionId.value ? 'PUT' : 'POST', body: JSON.stringify(payload) })
    Object.assign(transactionDraft, { amount: '', transactionType: 'Expense', description: '', categoryId: '', paymentMethodId: '' })
    editingTransactionId.value = ''
    showForm.value = false
    await refreshTransactions()
  } catch (error) {
    if (error.status === 404 && editingTransactionId.value) {
      fail(new Error('This transaction was deleted or is no longer available. The records have been refreshed.'))
      showForm.value = false
      editingTransactionId.value = ''
      await refreshTransactions()
    } else if (error.status === 400 && /amount|balance/i.test(error.message)) transactionErrors.amount = 'Please check the amount and try again.'
    else if (error.status === 400 && /date/i.test(error.message)) transactionErrors.date = error.message
    else if (error.status === 400 && /time/i.test(error.message)) transactionErrors.time = error.message
    else if (error.status === 400 && /category|type/i.test(error.message)) {
      transactionErrors.category = error.message
      await loadShared()
    } else if (error.status === 400 && /payment/i.test(error.message)) {
      transactionErrors.paymentMethod = error.message
      await loadShared()
    } else if (error.status === 400 && /description/i.test(error.message)) transactionErrors.description = error.message
    else if (error.status === 409) {
      await refreshTransactions()
      fail(error)
    } else fail(error)
  } finally { saving.value = false }
}
async function submitCategory() {
  if (saving.value) return
  resetMessages()
  const name = categoryDraft.categoryName.trim()
  const type = transactionDraft.transactionType
  if (!name) { transactionErrors.categoryName = 'Please enter a category name.'; return }
  if (Array.from(name).length > 30) { transactionErrors.categoryName = 'Category name cannot exceed 30 characters.'; return }
  if (hasControlCharacters(name)) { transactionErrors.categoryName = 'Category name contains unsupported characters.'; return }
  transactionErrors.categoryName = ''
  saving.value = true
  try {
    await api('/api/finance/categories', { method: 'POST', body: JSON.stringify({ categoryName: name, categoryType: type, userId }) })
    await loadShared()
    const created = activeCategories.value.find(item => item.categoryName.toLowerCase() === name.toLowerCase())
    if (created) transactionDraft.categoryId = created.categoryId
    transactionErrors.category = ''
    categoryDraft.categoryName = ''
    showCategoryForm.value = false
    successMessage.value = 'Category created.'
  } catch (error) { fail(error) } finally { saving.value = false }
}
async function submitPaymentMethod() {
  if (saving.value) return
  resetMessages()
  const name = paymentDraft.paymentMethodName.trim()
  if (!name) { transactionErrors.paymentMethodName = 'Please enter a payment method name.'; return }
  if (Array.from(name).length > 30) { transactionErrors.paymentMethodName = 'Payment method name cannot exceed 30 characters.'; return }
  if (hasControlCharacters(name)) { transactionErrors.paymentMethodName = 'Payment method name contains unsupported characters.'; return }
  transactionErrors.paymentMethodName = ''
  saving.value = true
  try {
    await api('/api/finance/payment-methods', { method: 'POST', body: JSON.stringify({ paymentMethodName: name, userId }) })
    await loadShared()
    const created = activePaymentMethods.value.find(item => item.paymentMethodName.toLowerCase() === name.toLowerCase())
    if (created) transactionDraft.paymentMethodId = created.paymentMethodId
    transactionErrors.paymentMethod = ''
    paymentDraft.paymentMethodName = ''
    showPaymentForm.value = false
    successMessage.value = 'Payment method created.'
  } catch (error) { fail(error) } finally { saving.value = false }
}
async function submitBudget() {
  if (saving.value) return
  resetMessages()
  Object.assign(budgetErrors, { category: '', amount: '', startDate: '', endDate: '' })

  const rawAmount = String(budgetDraft.allocatedAmount ?? '').trim()
  const amount = Number(rawAmount)
  const maximumAmount = 99999999.99
  const validDate = value => {
    if (!/^\d{4}-\d{2}-\d{2}$/.test(value || '')) return false
    const parsed = new Date(value + 'T00:00:00')
    return Number.isFinite(parsed.getTime()) &&
      parsed.getFullYear() === Number(value.slice(0, 4)) &&
      parsed.getMonth() + 1 === Number(value.slice(5, 7)) &&
      parsed.getDate() === Number(value.slice(8, 10))
  }

  budgetErrors.category = !expenseCategories.value.some(item => item.categoryId === budgetDraft.categoryId) ? 'Please select an active expense category.' : ''
  if (!rawAmount) budgetErrors.amount = 'Please enter an allocated amount.'
  else if (!/^\d+(?:\.\d{1,2})?$/.test(rawAmount)) budgetErrors.amount = 'Enter a valid amount with up to 2 decimal places.'
  else if (!Number.isFinite(amount) || amount <= 0) budgetErrors.amount = 'Amount must be greater than RM 0.00.'
  else if (amount > maximumAmount) budgetErrors.amount = 'This amount is outside the supported range. Please enter a smaller amount.'

  budgetErrors.startDate = !budgetDraft.startDate
    ? 'Please select a start date.'
    : (!validDate(budgetDraft.startDate) ? 'Please enter a valid start date.' : '')
  budgetErrors.endDate = !budgetDraft.endDate
    ? 'Please select an end date.'
    : (!validDate(budgetDraft.endDate) ? 'Please enter a valid end date.' : '')
  if (!budgetErrors.startDate && !budgetErrors.endDate) {
    if (budgetDraft.endDate < budgetDraft.startDate) {
      budgetErrors.endDate = 'End date cannot be earlier than start date.'
    } else if (budgetDraft.periodType !== 'Custom' && budgetDraft.endDate !== periodEnd(budgetDraft.startDate, budgetDraft.periodType)) {
      budgetErrors.endDate = 'End date does not match the selected period.'
    }
  }

  if (Object.values(budgetErrors).some(Boolean)) return

  saving.value = true
  try {
    const payload = { ...budgetDraft, allocatedAmount: amount, status: 'Active', userId }
    const path = editingBudgetId.value ? '/api/finance/budgets/' + encodeURIComponent(editingBudgetId.value) : '/api/finance/budgets'
    await api(path, { method: editingBudgetId.value ? 'PUT' : 'POST', body: JSON.stringify(payload) })
    // Close and reset directly: closeBudgetForm() intentionally blocks while saving is true.
    showForm.value = false
    resetBudgetDraft()
    await refreshBudgets()
  } catch (error) {
    if (error.status === 410) {
      fail(error)
      showForm.value = false
      editingBudgetId.value = ''
      await refreshBudgets()
    } else if (error.status === 409) {
      budgetOverlapTarget.value = { ...budgetDraft, editingBudgetId: editingBudgetId.value }
    } else if (error.status === 400 && /amount/i.test(error.message)) {
      budgetErrors.amount = 'Please check the allocated amount and try again.'
    } else if (error.status === 400 && /category/i.test(error.message)) {
      budgetErrors.category = error.message
      await loadShared()
    } else if (error.status === 400 && /(date|period|range)/i.test(error.message)) {
      budgetErrors.endDate = error.message
    } else {
      fail(error)
    }
  } finally { saving.value = false }
}
async function confirmReplaceBudget() {
  if (saving.value || !budgetOverlapTarget.value) return
  saving.value = true
  try {
    const target = budgetOverlapTarget.value
    const payload = { ...target, allocatedAmount: Number(target.allocatedAmount), status: 'Active', userId }
    delete payload.editingBudgetId
    const isEditing = Boolean(target.editingBudgetId)
    const path = isEditing
      ? '/api/finance/budgets/' + encodeURIComponent(target.editingBudgetId) + '?replaceOverlapping=true'
      : '/api/finance/budgets?replaceOverlapping=true'
    await api(path, { method: isEditing ? 'PUT' : 'POST', body: JSON.stringify(payload) })
    budgetOverlapTarget.value = null
    // Close and reset directly: closeBudgetForm() intentionally blocks while saving is true.
    showForm.value = false
    resetBudgetDraft()
    await refreshBudgets()
  } catch (error) {
    if (error.status === 409) await refreshBudgets()
    fail(error)
  } finally { saving.value = false }
}
function dateOnlyPlusDays(dateValue, days) {
  const date = new Date(dateValue + 'T12:00:00')
  date.setDate(date.getDate() + days)
  return [date.getFullYear(), String(date.getMonth()+1).padStart(2,'0'), String(date.getDate()).padStart(2,'0')].join('-')
}
function periodEnd(start, period) {
  const date = new Date(start + 'T12:00:00')
  if (period === 'Weekly') {
    date.setDate(date.getDate() + 6)
  } else if (period === 'Monthly' || period === 'Yearly') {
    const originalDay = date.getDate()
    date.setDate(1)
    if (period === 'Monthly') date.setMonth(date.getMonth() + 1)
    else date.setFullYear(date.getFullYear() + 1)
    const lastDay = new Date(date.getFullYear(), date.getMonth() + 1, 0).getDate()
    date.setDate(Math.min(originalDay, lastDay) - 1)
  }
  return [date.getFullYear(), String(date.getMonth()+1).padStart(2,'0'), String(date.getDate()).padStart(2,'0')].join('-')
}
function selectBudgetPeriod(period) {
  budgetDraft.periodType = period
  if (period !== 'Custom') budgetDraft.endDate = periodEnd(budgetDraft.startDate || today, period)
  else if (!budgetDraft.endDate || budgetDraft.endDate < budgetDraft.startDate) budgetDraft.endDate = budgetDraft.startDate
  budgetErrors.endDate = ''
}
function onBudgetStartDateChange() {
  budgetDraft.periodType = 'Custom'
  if (!budgetDraft.endDate || budgetDraft.endDate < budgetDraft.startDate) budgetDraft.endDate = budgetDraft.startDate
  budgetErrors.startDate = ''
  budgetErrors.endDate = ''
}
function resetBudgetDraft() {
  Object.assign(budgetDraft, { allocatedAmount: '', periodType: 'Weekly', startDate: today, endDate: periodEnd(today, 'Weekly'), categoryId: '' })
  Object.assign(budgetErrors, { category: '', amount: '', startDate: '', endDate: '' })
  editingBudgetId.value = ''
}
function openEditBudget(item) {
  resetMessages()
  editingBudgetId.value = item.budgetId
  const periodMatchesDates = item.periodType === 'Custom' || item.endDate === periodEnd(item.startDate, item.periodType)
  Object.assign(budgetDraft, {
    allocatedAmount: String(item.allocatedAmount),
    periodType: periodMatchesDates ? item.periodType : 'Custom',
    startDate: item.startDate,
    endDate: item.endDate,
    categoryId: item.categoryId,
  })
  Object.assign(budgetErrors, { category: '', amount: '', startDate: '', endDate: '' })
  showForm.value = true
}
function closeBudgetForm() { if (saving.value) return; showForm.value = false; resetBudgetDraft() }
function deleteEditingBudget() {
  if (!editingBudgetId.value) return
  budgetDeleteTarget.value = budgets.value.find(item => item.budgetId === editingBudgetId.value) || null
}
async function confirmDeleteBudget() {
  if (saving.value || !budgetDeleteTarget.value) return
  saving.value = true
  try {
    await api('/api/finance/budgets/' + encodeURIComponent(budgetDeleteTarget.value.budgetId), { method: 'DELETE' })
    budgetDeleteTarget.value = null
    // Return to the Budget Records view after deletion; closeBudgetForm() is guarded while saving.
    showForm.value = false
    resetBudgetDraft()
    await refreshBudgets()
  } catch (error) { fail(error) } finally { saving.value = false }
}
async function submitGoal() {
  resetMessages()
  saving.value = true
  try {
    await api('/api/finance/savings-goals', { method: 'POST', body: JSON.stringify({ ...goalDraft, targetAmount: Number(goalDraft.targetAmount), targetDate: goalDraft.targetDate || null, userId }) })
    Object.assign(goalDraft, { goalName: '', targetAmount: '', targetDate: '', description: '' })
    showForm.value = false
    await loadModule()
    successMessage.value = 'Savings goal created.'
  } catch (error) { fail(error) } finally { saving.value = false }
}
async function submitContribution() {
  resetMessages()
  saving.value = true
  try {
    await api('/api/finance/savings-contributions', { method: 'POST', body: JSON.stringify({ ...contributionDraft, amount: Number(contributionDraft.amount), goalId: selectedGoalId.value, userId }) })
    Object.assign(contributionDraft, { amount: '', contributionDate: today, description: '' })
    await loadModule()
    successMessage.value = 'Contribution added.'
  } catch (error) { fail(error) } finally { saving.value = false }
}
async function submitSchedule() {
  resetMessages()
  saving.value = true
  try {
    await api('/api/finance/recurring-schedules', { method: 'POST', body: JSON.stringify({ ...scheduleDraft, amount: Number(scheduleDraft.amount), userId }) })
    Object.assign(scheduleDraft, { scheduleTitle: '', scheduleType: 'Expense', amount: '', frequency: 'Monthly', nextDueDate: today, descriptionSchedule: '', categoryId: '' })
    showForm.value = false
    await loadModule()
    successMessage.value = 'Recurring schedule created.'
  } catch (error) { fail(error) } finally { saving.value = false }
}
async function completeOccurrence(item) {
  resetMessages()
  if (!completeDraft.paymentMethodId) { errorMessage.value = 'Choose a payment method before completing this occurrence.'; return }
  saving.value = true
  try {
    await api(query('/api/finance/recurring-occurrences/' + encodeURIComponent(item.occurrenceId) + '/complete'), {
      method: 'POST', body: JSON.stringify({ ...completeDraft }),
    })
    completeDraft.paymentMethodId = ''
    completeDraft.description = ''
    await loadModule()
    successMessage.value = 'Occurrence completed and transaction recorded.'
  } catch (error) { fail(error) } finally { saving.value = false }
}
async function submitDebt() {
  resetMessages()
  saving.value = true
  try {
    await api('/api/finance/debts', { method: 'POST', body: JSON.stringify({ ...debtDraft, principalAmount: Number(debtDraft.principalAmount), repaymentDurationMonths: debtDraft.repaymentDurationMonths ? Number(debtDraft.repaymentDurationMonths) : null, dueDate: debtDraft.dueDate || null, userId }) })
    Object.assign(debtDraft, { debtType: 'Borrowed', personName: '', principalAmount: '', debtDate: today, dueDate: '', repaymentDurationMonths: '', description: '' })
    showForm.value = false
    await loadModule()
    successMessage.value = 'Borrow & Lend record created.'
  } catch (error) { fail(error) } finally { saving.value = false }
}
async function submitRepayment() {
  resetMessages()
  saving.value = true
  try {
    await api('/api/finance/debt-repayments', { method: 'POST', body: JSON.stringify({ ...repaymentDraft, amount: Number(repaymentDraft.amount), debtId: selectedDebtId.value, userId }) })
    Object.assign(repaymentDraft, { amount: '', repaymentDate: today, description: '' })
    await loadModule()
    await loadRepayments()
    successMessage.value = 'Repayment recorded.'
  } catch (error) { fail(error) } finally { saving.value = false }
}
function budgetSpent(budget) {
  return transactions.value.filter(x => x.transactionType === 'Expense' && x.categoryId === budget.categoryId && x.transactionDate >= budget.startDate && x.transactionDate <= budget.endDate).reduce((sum, x) => sum + Number(x.amount), 0)
}
async function confirmDeleteCategory() {
  if (!categoryToDelete.value) return
  saving.value = true
  try {
    const id = categoryToDelete.value.categoryId
    await api('/api/finance/categories/' + encodeURIComponent(id), { method: 'DELETE' })
    if (transactionDraft.categoryId === id) transactionDraft.categoryId = ''
    categoryToDelete.value = null
    await loadShared()
    successMessage.value = 'Category deactivated. Existing transaction history is preserved.'
  } catch (error) { fail(error) } finally { saving.value = false }
}
async function confirmDeletePaymentMethod() {
  if (!paymentMethodToDelete.value) return
  saving.value = true
  try {
    const id = paymentMethodToDelete.value.paymentMethodId
    await api('/api/finance/payment-methods/' + encodeURIComponent(id), { method: 'DELETE' })
    if (transactionDraft.paymentMethodId === id) transactionDraft.paymentMethodId = ''
    paymentMethodToDelete.value = null
    await loadShared()
    successMessage.value = 'Payment method deactivated. Existing transaction history is preserved.'
  } catch (error) { fail(error) } finally { saving.value = false }
}
function openEdit(item) {
  resetMessages()
  editingTransactionId.value = item.transactionId
  Object.assign(transactionDraft, { amount: String(item.amount), transactionType: item.transactionType, transactionDate: item.transactionDate, transactionTime: String(item.transactionTime || '00:00:00').slice(0,5), description: item.description || '', categoryId: item.categoryId, paymentMethodId: item.paymentMethodId || '' })
  Object.assign(transactionErrors, { amount: '', date: '', time: '', category: '', paymentMethod: '', description: '', categoryName: '', paymentMethodName: '' })
  showCategoryForm.value = false
  showPaymentForm.value = false
  showForm.value = true
}
function deleteTransaction(item) {
  if (item?.transactionId) transactionDeleteTarget.value = item
}
async function confirmDeleteTransaction() {
  if (saving.value || !transactionDeleteTarget.value) return
  saving.value = true
  try {
    await api('/api/finance/transactions/' + encodeURIComponent(transactionDeleteTarget.value.transactionId), { method: 'DELETE' })
    transactionDeleteTarget.value = null
    await refreshTransactions()
  } catch (error) {
    if (error.status === 404) {
      transactionDeleteTarget.value = null
      await refreshTransactions()
      fail(new Error('This transaction was already deleted. The records have been refreshed.'))
    } else fail(error)
  } finally { saving.value = false }
}
async function refreshTransactions() {
  transactions.value = await api(query('/api/finance/transactions'))
}
async function refreshBudgets() {
  const [rows, txs] = await Promise.all([
    api(query('/api/finance/budgets')),
    api(query('/api/finance/transactions')),
  ])
  budgets.value = rows
  transactions.value = txs
}
function setTransactionDateTime() {
  transactionDraft.transactionDate = getLocalDate()
  transactionDraft.transactionTime = getLocalTime()
}
function openCreate() {
  if (saving.value) return
  resetMessages()
  editingTransactionId.value = ''
  if (pageKey.value === 'budgets') {
    const currentDay = getLocalDate()
    resetBudgetDraft()
    Object.assign(budgetDraft, { startDate: currentDay, endDate: periodEnd(currentDay, 'Weekly') })
  }
  if (pageKey.value === 'transactions') {
    Object.assign(transactionDraft, { amount: '', transactionType: 'Expense', description: '', categoryId: '', paymentMethodId: '' })
    setTransactionDateTime()
    Object.assign(transactionErrors, { amount: '', date: '', time: '', category: '', paymentMethod: '', description: '', categoryName: '', paymentMethodName: '' })
    showCategoryForm.value = false
    showPaymentForm.value = false
  }
  showForm.value = true
}
function closeTransactionForm() {
  if (saving.value) return
  showForm.value = false
  editingTransactionId.value = ''
  Object.assign(transactionDraft, { amount: '', transactionType: 'Expense', description: '', categoryId: '', paymentMethodId: '' })
  setTransactionDateTime()
  Object.assign(transactionErrors, { amount: '', date: '', time: '', category: '', paymentMethod: '', description: '', categoryName: '', paymentMethodName: '' })
  showCategoryForm.value = false
  showPaymentForm.value = false
}
</script>

<template>
  <div class="finance-module" :class="`finance-module-${pageKey}`">
    <div class="page-heading finance-page-heading">
      <div><h1>{{ pageTitle }}</h1><p>{{ pageDescription }}</p></div>
      <button v-if="['budgets','savings','recurring','debts'].includes(pageKey)" class="finance-primary-button" type="button" @click="openCreate">
        <span aria-hidden="true">＋</span> {{ pageKey === 'transactions' ? 'Add Transaction' : pageKey === 'budgets' ? 'Create Budget' : pageKey === 'savings' ? 'New Goal' : pageKey === 'recurring' ? 'New Schedule' : 'Add Record' }}
      </button>
    </div>

    <div v-if="errorMessage" class="finance-alert finance-alert-error" role="alert"><span>!</span>{{ errorMessage }}<button type="button" aria-label="Dismiss" @click="errorMessage = ''">×</button></div>
    

    <div v-if="loading" class="finance-loading"><span class="finance-spinner"></span> Loading your {{ pageTitle.toLowerCase() }}…</div>


    <template v-if="pageKey === 'transactions'">
      <div class="finance-transaction-overview transaction-summary-row">
        <article class="finance-stat-card"><span>Total Income</span><strong>{{ money(totalIncome) }}</strong></article>
        <article class="finance-stat-card"><span>Total Expenses</span><strong>{{ money(totalExpense) }}</strong></article>
        <article class="finance-stat-card"><span>Net Cash Flow</span><strong :class="totalIncome-totalExpense >= 0 ? 'finance-positive' : 'finance-negative'">{{ money(totalIncome-totalExpense) }}</strong></article>
      </div>
      <div v-if="showForm" class="finance-form-backdrop transaction-modal-backdrop" @click.self="closeTransactionForm">
        <section class="finance-panel finance-form-panel finance-transaction-modal transaction-modal-no-scroll">
          <div class="finance-panel-heading"><div><h2>{{ editingTransactionId ? 'Edit Transaction' : 'New Transaction' }}</h2></div><button class="finance-icon-button" type="button" aria-label="Close" @click="closeTransactionForm">×</button></div>
          <form class="finance-form-grid transaction-entry-form" novalidate @submit.prevent="submitTransaction">
            <div class="transaction-type-field">
              <span class="transaction-field-label">Transaction Type<b class="required-star">*</b></span>
              <div class="transaction-type-switch" role="group" aria-label="Transaction type">
                <button type="button" :class="{ active: transactionDraft.transactionType === 'Expense' }" @click="transactionDraft.transactionType = 'Expense'">Expense</button>
                <button type="button" :class="{ active: transactionDraft.transactionType === 'Income' }" @click="transactionDraft.transactionType = 'Income'">Income</button>
              </div>
            </div>
            <label class="transaction-field"><span>Amount (RM)<b class="required-star">*</b></span>
              <input v-model="transactionDraft.amount" :class="{ 'is-invalid': transactionErrors.amount }" type="number" min="0.01" step="0.01" inputmode="decimal" placeholder="0.00" @input="transactionErrors.amount = ''" />
              <small v-if="transactionErrors.amount" class="transaction-field-error">{{ transactionErrors.amount }}</small>
            </label>
            <label class="transaction-field"><span>Date<b class="required-star">*</b></span>
              <input v-model="transactionDraft.transactionDate" :class="{ 'is-invalid': transactionErrors.date }" type="date" :max="getLocalDate()" @change="transactionErrors.date = ''" />
              <small v-if="transactionErrors.date" class="transaction-field-error">{{ transactionErrors.date }}</small>
            </label>
            <label class="transaction-field"><span>Time<b class="required-star">*</b></span><input v-model="transactionDraft.transactionTime" :class="{ 'is-invalid': transactionErrors.time }" type="time" @change="transactionErrors.time = ''" /><small v-if="transactionErrors.time" class="transaction-field-error">{{ transactionErrors.time }}</small></label>
            <div class="transaction-field-group">
              <TransactionOptionDropdown label="Category" v-model="transactionDraft.categoryId" :options="activeCategories" id-key="categoryId" name-key="categoryName" placeholder="Select category" add-label="+ Add new category" :invalid="Boolean(transactionErrors.category)" :error="transactionErrors.category" @clear-error="transactionErrors.category = ''" @add="categoryDraft.categoryName = ''; categoryDraft.categoryType = transactionDraft.transactionType; transactionErrors.categoryName = ''; showCategoryForm = true" @remove="categoryToDelete = $event" />
              <div v-if="showCategoryForm" class="transaction-inline-create">
                <input v-model.trim="categoryDraft.categoryName" :class="{ 'is-invalid': transactionErrors.categoryName }" maxlength="30" placeholder="New category name" />
                <small v-if="transactionErrors.categoryName" class="transaction-field-error">{{ transactionErrors.categoryName }}</small>
                <div><button class="finance-primary-button" type="button" :disabled="saving" @click="submitCategory">Add category</button><button class="finance-secondary-button" type="button" @click="showCategoryForm = false; transactionErrors.categoryName = ''">Cancel</button></div>
              </div>
            </div>
            <div class="transaction-field-group">
              <TransactionOptionDropdown label="Payment Method" v-model="transactionDraft.paymentMethodId" :options="activePaymentMethods" id-key="paymentMethodId" name-key="paymentMethodName" placeholder="Select payment method" add-label="+ Add new payment method" :invalid="Boolean(transactionErrors.paymentMethod)" :error="transactionErrors.paymentMethod" @clear-error="transactionErrors.paymentMethod = ''" @add="paymentDraft.paymentMethodName = ''; transactionErrors.paymentMethodName = ''; showPaymentForm = true" @remove="paymentMethodToDelete = $event" />
              <div v-if="showPaymentForm" class="transaction-inline-create">
                <input v-model.trim="paymentDraft.paymentMethodName" :class="{ 'is-invalid': transactionErrors.paymentMethodName }" maxlength="30" placeholder="New payment method name" />
                <small v-if="transactionErrors.paymentMethodName" class="transaction-field-error">{{ transactionErrors.paymentMethodName }}</small>
                <div><button class="finance-primary-button" type="button" :disabled="saving" @click="submitPaymentMethod">Add payment method</button><button class="finance-secondary-button" type="button" @click="showPaymentForm = false; transactionErrors.paymentMethodName = ''">Cancel</button></div>
              </div>
            </div>
            <label class="finance-full-field transaction-field"><span>Description</span><input v-model="transactionDraft.description" :class="{ 'is-invalid': transactionErrors.description }" maxlength="30" placeholder="What was this transaction for?" @input="transactionErrors.description = ''" />
              <small v-if="transactionErrors.description" class="transaction-field-error">{{ transactionErrors.description }}</small></label>
            <div class="finance-form-footer finance-full-field transaction-form-actions">
              <button class="finance-secondary-button" type="button" @click="closeTransactionForm">Cancel</button>
              <span class="transaction-form-action-right">
                <button class="finance-primary-button" type="submit" :disabled="saving">{{ saving ? 'Saving…' : editingTransactionId ? 'Save Changes' : 'Add Transaction' }}</button>
              </span>
            </div>
          </form>
        </section>
      </div>
      <div v-if="transactionDeleteTarget || categoryToDelete || paymentMethodToDelete" class="finance-form-backdrop" @click.self="transactionDeleteTarget = null; categoryToDelete = null; paymentMethodToDelete = null">
        <section class="finance-panel transaction-confirm-dialog" role="alertdialog" aria-modal="true">
          <h2>Delete {{ transactionDeleteTarget ? 'Transaction' : categoryToDelete ? 'Category' : 'Payment Method' }}?</h2>
          <p v-if="transactionDeleteTarget">Are you sure you want to delete this {{ transactionDeleteTarget.transactionType.toLowerCase() }} transaction of {{ money(transactionDeleteTarget.amount) }}? This action cannot be undone.</p>
          <p v-else>Are you sure you want to delete “{{ categoryToDelete?.categoryName || paymentMethodToDelete?.paymentMethodName }}”?</p>
          <div><button class="finance-secondary-button" type="button" @click="transactionDeleteTarget = null; categoryToDelete = null; paymentMethodToDelete = null">Cancel</button><button class="finance-danger-button" type="button" :disabled="saving" @click="transactionDeleteTarget ? confirmDeleteTransaction() : categoryToDelete ? confirmDeleteCategory() : confirmDeletePaymentMethod()">Delete</button></div>
        </section>
      </div>
      <section class="finance-panel">
        <div class="finance-panel-heading finance-transactions-heading">
          <div><h2>Transaction Records</h2><p>{{ filteredTransactions.length }} records</p></div>
        </div>
        <div class="finance-table-wrap transaction-records-table-wrap">
          <table class="finance-table transaction-record-table">
            <colgroup>
              <col class="transaction-col-time" /><col class="transaction-col-type" /><col class="transaction-col-category" /><col class="transaction-col-payment" /><col class="transaction-col-amount" /><col class="transaction-col-actions" />
            </colgroup>
            <thead><tr>
              <th>TRANSACTION TIME<input v-model="dateFilter" class="transaction-header-filter transaction-date-filter" type="date" aria-label="Filter by transaction date" /></th>
              <th>TYPE<select v-model="filterType" class="transaction-header-filter" aria-label="Filter by transaction type"><option value="All">All</option><option value="Income">Income</option><option value="Expense">Expense</option></select></th>
              <th>CATEGORY
                <TransactionOptionDropdown label="Category" v-model="categoryFilter" :options="categories.filter(x => x.status === 'Active')" id-key="categoryId" name-key="categoryName" placeholder="All categories" add-label="" :filter-mode="true" all-label="All categories" @remove="categoryToDelete = $event" />
              </th>
              <th>PAYMENT METHOD
                <TransactionOptionDropdown label="Payment Method" v-model="paymentFilter" :options="activePaymentMethods" id-key="paymentMethodId" name-key="paymentMethodName" placeholder="All payment methods" add-label="" :filter-mode="true" all-label="All payment methods" @remove="paymentMethodToDelete = $event" />
              </th>
              <th>AMOUNT</th><th aria-label="Actions"></th>
            </tr></thead>
            <tbody>
              <tr v-for="item in filteredTransactions" :key="item.transactionId">
                <td class="transaction-time-cell">{{ dateLabel(item.transactionDate) }} · {{ item.transactionTime?.slice(0,5) }}</td>
                <td><span class="finance-pill" :class="item.transactionType === 'Income' ? 'pill-income' : 'pill-expense'">{{ item.transactionType }}</span></td>
                <td>{{ categoryName(item.categoryId) }}</td>
                <td>{{ item.paymentMethodId ? paymentName(item.paymentMethodId) : '—' }}</td>
                <td class="finance-align-right transaction-amount-cell" :class="item.transactionType === 'Income' ? 'transaction-amount-income' : 'transaction-amount-expense'"><b>{{ item.transactionType === 'Income' ? '+' : '−' }} {{ money(item.amount) }}</b></td>
                <td class="finance-align-right">
                  <span class="transaction-row-actions">
                    <button type="button" class="finance-secondary-button transaction-edit-button" @click="openEdit(item)">Edit</button>
                    <button type="button" class="transaction-row-delete" aria-label="Delete transaction" title="Delete transaction" :disabled="saving" @click="deleteTransaction(item)">×</button>
                  </span>
                </td>
              </tr>
              <tr v-if="!filteredTransactions.length" class="transaction-empty-table-row">
                <td colspan="6">
                  <div class="finance-empty transaction-table-empty"><b>No transactions found</b><p>Start tracking your income and expenses.</p><button type="button" class="finance-primary-button" @click="openCreate">Add Transaction</button></div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>
    </template>

    <template v-else-if="pageKey === 'budgets'">
      <div class="finance-stat-grid budget-summary-grid">
        <article class="finance-stat-card"><span>Active Budgets</span><strong>{{ activeBudgets.length }}</strong></article>
        <article class="finance-stat-card"><span>Total Allocated</span><strong>{{ money(activeBudgets.reduce((sum,x)=>sum+Number(x.allocatedAmount),0)) }}</strong></article>
        <article class="finance-stat-card"><span>Total Spent</span><strong>{{ money(activeBudgets.reduce((sum,x)=>sum+budgetSpent(x),0)) }}</strong></article>
      </div>
      <section class="finance-panel budget-records-panel">
        <div class="finance-panel-heading"><div><h2>Budget Records</h2></div></div>
        <div v-if="activeBudgets.length" class="finance-budget-grid budget-card-grid">
          <article v-for="item in activeBudgets" :key="item.budgetId" class="finance-budget-card budget-record-card">
            <div class="finance-budget-top"><span class="finance-pill" :class="item.status === 'Active' ? 'pill-income' : 'pill-neutral'">{{ item.status }}</span><span>{{ item.periodType }}</span></div>
            <h3>{{ categoryName(item.categoryId) }}</h3>
            <p>{{ dateLabel(item.startDate) }} – {{ dateLabel(item.endDate) }}</p>
            <div class="budget-amount-line"><span>Allocated</span><b>{{ money(item.allocatedAmount) }}</b></div>
            <div class="budget-amount-line"><span>Spent</span><b>{{ money(budgetSpent(item)) }}</b></div>
            <div class="finance-progress"><i :class="{ 'progress-over': budgetSpent(item) > item.allocatedAmount, 'progress-no-spend': budgetSpent(item) <= 0 }" :style="{ width: percentage(budgetSpent(item), item.allocatedAmount) + '%' }"></i></div>
            <div class="budget-progress-caption" :class="{ 'budget-progress-empty': budgetSpent(item) <= 0 }"><b>{{ percentage(budgetSpent(item), item.allocatedAmount) }}% used</b><span>{{ money(Number(item.allocatedAmount)-budgetSpent(item)) }} remaining</span></div>
            <div v-if="item.status === 'Active'" class="budget-card-actions"><button type="button" class="finance-secondary-button" @click="openEditBudget(item)">Edit</button></div>
          </article>
        </div>
        <div v-else class="finance-empty"><span>▤</span><b>No active budgets</b><p>Create a budget to start tracking spending by category and period.</p><button class="finance-primary-button" type="button" @click="openCreate">Create Budget</button></div>
      </section>
      <div v-if="budgetOverlapTarget" class="finance-form-backdrop budget-delete-backdrop" @click.self="budgetOverlapTarget = null">
        <section class="finance-panel transaction-confirm-dialog" role="alertdialog" aria-modal="true">
          <h2>Replace overlapping budget?</h2>
          <p>One or more active budgets for <strong>{{ categoryName(budgetOverlapTarget.categoryId) }}</strong> overlap this date range. If you continue, every overlapping budget will be marked as Inactive and removed from active tracking. Their saved records and existing transaction history will be preserved. This cannot be undone automatically. Do you want to replace them?</p>
          <div><button class="finance-secondary-button" type="button" @click="budgetOverlapTarget = null">Keep Existing</button><button class="finance-danger-button" type="button" :disabled="saving" @click="confirmReplaceBudget">Replace Budget</button></div>
        </section>
      </div>
      <div v-if="budgetDeleteTarget" class="finance-form-backdrop budget-delete-backdrop" @click.self="budgetDeleteTarget = null">
        <section class="finance-panel transaction-confirm-dialog" role="alertdialog" aria-modal="true">
          <h2>Delete Budget?</h2>
          <p>Are you sure you want to deactivate the {{ categoryName(budgetDeleteTarget.categoryId) }} budget? Its record and transaction history will be preserved.</p>
          <div><button class="finance-secondary-button" type="button" @click="budgetDeleteTarget = null">Cancel</button><button class="finance-danger-button" type="button" :disabled="saving" @click="confirmDeleteBudget">Delete</button></div>
        </section>
      </div>
      <div v-if="showForm" class="finance-form-backdrop" @click.self="closeBudgetForm">
        <section class="finance-panel finance-form-panel finance-transaction-modal budget-modal">
          <div class="finance-panel-heading"><div><h2>{{ editingBudgetId ? 'Edit Budget' : 'Create Budget' }}</h2></div><button class="finance-icon-button" type="button" aria-label="Close" @click="closeBudgetForm">×</button></div>
          <form class="finance-form-grid budget-form-grid" novalidate @submit.prevent="submitBudget">
            <div class="transaction-field-group budget-category-field">
              <TransactionOptionDropdown label="Category" v-model="budgetDraft.categoryId" :options="expenseCategories" id-key="categoryId" name-key="categoryName" placeholder="Select category" add-label="" :invalid="Boolean(budgetErrors.category)" :error="budgetErrors.category" @clear-error="budgetErrors.category = ''" />
            </div>
            <label class="transaction-field"><span class="transaction-field-label">Allocated Amount (RM) <b class="required-star">*</b></span>
              <input v-model="budgetDraft.allocatedAmount" :class="{ 'is-invalid': budgetErrors.amount }" type="number" min="0.01" step="0.01" inputmode="decimal" placeholder="0.00" @input="budgetErrors.amount = ''" />
              <small v-if="budgetErrors.amount" class="transaction-field-error">{{ budgetErrors.amount }}</small>
            </label>
            <div class="budget-period-field finance-full-field">
              <span class="transaction-field-label">Period Type <b class="required-star">*</b></span>
              <div class="budget-period-options">
                <button v-for="period in budgetPeriods" :key="period.value" type="button" :class="{ active: budgetDraft.periodType === period.value }" @click="selectBudgetPeriod(period.value)">{{ period.label }}</button>
              </div>
            </div>
            <label class="transaction-field"><span class="transaction-field-label">Start Date <b class="required-star">*</b></span>
              <input v-model="budgetDraft.startDate" :class="{ 'is-invalid': budgetErrors.startDate }" type="date" @change="onBudgetStartDateChange" />
              <small v-if="budgetErrors.startDate" class="transaction-field-error">{{ budgetErrors.startDate }}</small>
            </label>
            <label class="transaction-field"><span class="transaction-field-label">End Date <b class="required-star">*</b></span>
              <input v-model="budgetDraft.endDate" :class="{ 'is-invalid': budgetErrors.endDate }" type="date" :min="budgetDraft.startDate" :disabled="budgetDraft.periodType !== 'Custom'" @change="budgetErrors.endDate = ''" />
              <small v-if="budgetErrors.endDate" class="transaction-field-error">{{ budgetErrors.endDate }}</small>
            </label>
            <div class="finance-form-footer finance-full-field budget-form-footer">
              <button v-if="editingBudgetId" class="finance-danger-button" type="button" :disabled="saving" @click="deleteEditingBudget">Delete</button>
              <button class="finance-primary-button" type="submit" :disabled="saving">{{ saving ? 'Saving…' : editingBudgetId ? 'Save Changes' : 'Create Budget' }}</button>
            </div>
          </form>
        </section>
      </div>
    </template>

    <template v-else-if="pageKey === 'savings'">
      <section v-if="showForm" class="finance-panel finance-form-panel"><div class="finance-panel-heading"><div><h2>New Savings Goal</h2><p>Give your savings a clear target.</p></div><button class="finance-icon-button" @click="showForm = false">×</button></div>
        <form class="finance-form-grid" @submit.prevent="submitGoal"><label>Goal Name<input v-model.trim="goalDraft.goalName" maxlength="50" placeholder="e.g. New laptop" required /></label><label>Target Amount (RM)<input v-model="goalDraft.targetAmount" type="number" min="0.01" step="0.01" required placeholder="0.00" /></label><label>Target Date <small>(optional)</small><input v-model="goalDraft.targetDate" type="date" /></label><label>Description<input v-model.trim="goalDraft.description" maxlength="255" placeholder="What are you saving for?" /></label><div class="finance-form-footer finance-full-field"><span>Contributions can exceed the target; progress display is capped at 100%.</span><button class="finance-primary-button" :disabled="saving">Create Goal</button></div></form>
      </section>
      <div class="finance-savings-layout"><section class="finance-panel"><div class="finance-panel-heading"><div><h2>Savings Goals</h2><p>{{ goals.length }} goals</p></div><button class="finance-text-button" @click="loadModule">↻ Refresh</button></div>
        <div v-if="goals.length" class="finance-goal-list"><button v-for="goal in goals" :key="goal.goalId" class="finance-goal-item" :class="{ 'goal-selected': selectedGoalId === goal.goalId }" @click="selectedGoalId = goal.goalId"><span class="goal-icon">◎</span><span class="goal-main"><b>{{ goal.goalName }}</b><small>{{ dateLabel(goal.targetDate) === '—' ? 'No target date' : 'Target ' + dateLabel(goal.targetDate) }}</small><i class="finance-progress"><em :style="{ width: percentage(goal.savedAmount, goal.targetAmount) + '%' }"></em></i></span><span class="goal-amount"><b>{{ percentage(goal.savedAmount, goal.targetAmount) }}%</b><small>{{ money(goal.savedAmount) }} / {{ money(goal.targetAmount) }}</small></span></button></div>
        <div v-else class="finance-empty"><span>◎</span><b>No savings goals yet</b><p>Create a goal and start tracking your contributions.</p><button class="finance-primary-button" @click="showForm = true">Create a savings goal</button></div>
      </section>
      <section class="finance-panel"><template v-if="selectedGoal"><div class="finance-panel-heading"><div><h2>{{ selectedGoal.goalName }}</h2><p>Contribution history</p></div><span class="finance-pill" :class="Number(selectedGoal.savedAmount) >= Number(selectedGoal.targetAmount) ? 'pill-income' : 'pill-neutral'">{{ Number(selectedGoal.savedAmount) >= Number(selectedGoal.targetAmount) ? 'Completed' : 'In progress' }}</span></div>
        <div class="finance-goal-summary"><strong>{{ money(selectedGoal.savedAmount) }}</strong><span>saved of {{ money(selectedGoal.targetAmount) }}</span><div class="finance-progress"><i :style="{ width: percentage(selectedGoal.savedAmount, selectedGoal.targetAmount) + '%' }"></i></div><small>{{ money(Math.max(0, Number(selectedGoal.savedAmount)-Number(selectedGoal.targetAmount))) }} above target</small></div>
        <form v-if="Number(selectedGoal.savedAmount) < Number(selectedGoal.targetAmount)" class="finance-inline-contribution" @submit.prevent="submitContribution"><b>Add Contribution</b><input v-model="contributionDraft.amount" type="number" min="0.01" step="0.01" placeholder="Amount (RM)" required /><input v-model="contributionDraft.contributionDate" type="date" required /><input v-model.trim="contributionDraft.description" maxlength="255" placeholder="Note (optional)" /><button class="finance-primary-button" :disabled="saving">Add</button></form>
        <div v-else class="finance-complete-note">✓ This goal has reached its target and is now locked.</div>
        <div class="finance-history-list"><div v-for="item in selectedGoalContributions" :key="item.contributionId" class="finance-history-row"><span><b>{{ item.description || 'Savings contribution' }}</b><small>{{ dateLabel(item.contributionDate) }}</small></span><strong>+ {{ money(item.amount) }}</strong></div><div v-if="!selectedGoalContributions.length" class="finance-muted-empty">No contributions recorded yet.</div></div>
      </template><div v-else class="finance-empty"><span>↖</span><b>Select a savings goal</b><p>Choose a goal to view its contributions.</p></div></section></div>
    </template>

    <template v-else-if="pageKey === 'recurring'">
      <section v-if="showForm" class="finance-panel finance-form-panel"><div class="finance-panel-heading"><div><h2>New Recurring Schedule</h2><p>Set up a repeating income or expense.</p></div><button class="finance-icon-button" @click="showForm = false">×</button></div>
        <form class="finance-form-grid" @submit.prevent="submitSchedule"><label>Schedule Title<input v-model.trim="scheduleDraft.scheduleTitle" maxlength="50" required placeholder="e.g. Monthly rent" /></label><label>Type<select v-model="scheduleDraft.scheduleType"><option>Expense</option><option>Income</option></select></label><label>Amount (RM)<input v-model="scheduleDraft.amount" type="number" min="0.01" step="0.01" required /></label><label>Frequency<select v-model="scheduleDraft.frequency"><option>Daily</option><option>Weekly</option><option>Monthly</option><option>Yearly</option></select></label><label>Next Due Date<input v-model="scheduleDraft.nextDueDate" type="date" required /></label><label>Category<select v-model="scheduleDraft.categoryId" required><option value="" disabled>Select category</option><option v-for="item in categories.filter(x => x.status === 'Active' && x.categoryType === scheduleDraft.scheduleType)" :key="item.categoryId" :value="item.categoryId">{{ item.categoryName }}</option></select></label><label class="finance-full-field">Description<input v-model.trim="scheduleDraft.descriptionSchedule" maxlength="255" placeholder="Optional details" /></label><div class="finance-form-footer finance-full-field"><span>An initial pending occurrence will be created automatically.</span><button class="finance-primary-button" :disabled="saving">Create Schedule</button></div></form>
      </section>
      <section class="finance-panel"><div class="finance-panel-heading"><div><h2>Recurring Schedules</h2><p>Manage your repeating payments and income</p></div><button class="finance-text-button" @click="loadModule">↻ Refresh</button></div><div v-if="schedules.length" class="finance-table-wrap"><table class="finance-table"><thead><tr><th>SCHEDULE</th><th>TYPE</th><th>FREQUENCY</th><th>NEXT DUE</th><th>AMOUNT</th><th>STATUS</th></tr></thead><tbody><tr v-for="item in schedules" :key="item.scheduleId"><td><b>{{ item.scheduleTitle }}</b><small>{{ categoryName(item.categoryId) }}</small></td><td>{{ item.scheduleType }}</td><td>{{ item.frequency }}</td><td>{{ dateLabel(item.nextDueDate) }}</td><td><b>{{ money(item.amount) }}</b></td><td><span class="finance-pill pill-income">{{ item.status }}</span></td></tr></tbody></table></div><div v-else class="finance-empty"><span>↻</span><b>No recurring schedules</b><p>Set up recurring bills, expenses or income to keep track of due dates.</p><button class="finance-primary-button" @click="showForm = true">Create a schedule</button></div></section>
      <section class="finance-panel"><div class="finance-panel-heading"><div><h2>Upcoming Occurrences</h2><p>Complete an occurrence to record it as a transaction.</p></div></div><div v-if="occurrences.length" class="finance-occurrence-list"><article v-for="item in occurrences" :key="item.occurrenceId" class="finance-occurrence-row"><span class="occurrence-date">{{ new Date(item.dueDate + 'T00:00:00').getDate() }}<small>{{ new Date(item.dueDate + 'T00:00:00').toLocaleDateString('en-MY',{month:'short'}) }}</small></span><span class="occurrence-info"><b>{{ schedules.find(s => s.scheduleId === item.scheduleId)?.scheduleTitle || 'Recurring item' }}</b><small>{{ dateLabel(item.dueDate) }} · {{ item.status }}</small></span><strong>{{ money(item.scheduledAmount) }}</strong><template v-if="item.status === 'Pending' || item.status === 'Overdue'"><select v-model="completeDraft.paymentMethodId" aria-label="Payment method"><option value="" disabled>Payment method</option><option v-for="method in activePaymentMethods" :key="method.paymentMethodId" :value="method.paymentMethodId">{{ method.paymentMethodName }}</option></select><button class="finance-secondary-button" :disabled="saving" @click="completeOccurrence(item)">Mark complete</button></template><span v-else class="finance-pill pill-income">Completed</span></article></div><div v-else class="finance-muted-empty">No occurrences to display yet.</div></section>
    </template>

    <template v-else-if="pageKey === 'debts'">
      <section v-if="showForm" class="finance-panel finance-form-panel"><div class="finance-panel-heading"><div><h2>Add Borrow & Lend Record</h2><p>Track money you borrowed or lent to someone.</p></div><button class="finance-icon-button" @click="showForm = false">×</button></div>
        <form class="finance-form-grid" @submit.prevent="submitDebt"><label>Record Type<select v-model="debtDraft.debtType"><option>Borrowed</option><option>Lent</option></select></label><label>Person Name<input v-model.trim="debtDraft.personName" maxlength="50" required placeholder="Who is involved?" /></label><label>Principal Amount (RM)<input v-model="debtDraft.principalAmount" type="number" min="0.01" step="0.01" required /></label><label>Record Date<input v-model="debtDraft.debtDate" type="date" required /></label><label>Due Date <small>(optional)</small><input v-model="debtDraft.dueDate" type="date" :min="debtDraft.debtDate" /></label><label>Repayment Duration (months)<input v-model="debtDraft.repaymentDurationMonths" type="number" min="1" max="999" placeholder="Optional" /></label><label class="finance-full-field">Description<input v-model.trim="debtDraft.description" maxlength="255" placeholder="Additional details" /></label><div class="finance-form-footer finance-full-field"><span>Borrowed = you owe someone. Lent = someone owes you.</span><button class="finance-primary-button" :disabled="saving">Save Record</button></div></form>
      </section>
      <div class="finance-stat-grid"><article class="finance-stat-card"><span>Active Records</span><strong>{{ debts.filter(x => x.debt?.status === 'Active').length }}</strong><small>Borrowed and lent</small></article><article class="finance-stat-card"><span>Total Outstanding</span><strong>{{ money(debts.reduce((s,x)=>s+Number(x.outstandingAmount||0),0)) }}</strong><small>Amount yet to settle</small></article><article class="finance-stat-card"><span>Settled Records</span><strong>{{ debts.filter(x => x.debt?.status === 'Settled').length }}</strong><small>Fully repaid</small></article></div>
      <div class="finance-savings-layout"><section class="finance-panel"><div class="finance-panel-heading"><div><h2>Borrow & Lend Records</h2><p>{{ debts.length }} records</p></div><button class="finance-text-button" @click="loadModule">↻ Refresh</button></div><div v-if="debts.length" class="finance-debt-list"><button v-for="item in debts" :key="item.debt.debtId" class="finance-debt-item" :class="{ 'goal-selected': selectedDebtId === item.debt.debtId }" @click="selectedDebtId = item.debt.debtId"><span class="debt-type-icon" :class="item.debt.debtType === 'Borrowed' ? 'debt-borrowed' : 'debt-lent'">{{ item.debt.debtType === 'Borrowed' ? '↓' : '↑' }}</span><span class="goal-main"><b>{{ item.debt.personName }}</b><small>{{ item.debt.debtType }} · {{ dateLabel(item.debt.debtDate) }}</small></span><span class="goal-amount"><b>{{ money(item.outstandingAmount) }}</b><small>of {{ money(item.debt.principalAmount) }}</small></span></button></div><div v-else class="finance-empty"><span>⇄</span><b>No records yet</b><p>Add a borrowed or lent record to track outstanding money.</p><button class="finance-primary-button" @click="showForm = true">Add first record</button></div></section>
      <section class="finance-panel"><template v-if="selectedDebt"><div class="finance-panel-heading"><div><h2>{{ selectedDebt.debt.personName }}</h2><p>{{ selectedDebt.debt.debtType }} · {{ selectedDebt.debt.debtId }}</p></div><span class="finance-pill" :class="selectedDebt.debt.status === 'Settled' ? 'pill-income' : 'pill-neutral'">{{ selectedDebt.debt.status }}</span></div><div class="finance-goal-summary"><strong>{{ money(selectedDebt.outstandingAmount) }}</strong><span>outstanding of {{ money(selectedDebt.debt.principalAmount) }}</span><div class="finance-progress"><i :style="{ width: percentage(selectedDebt.repaidAmount, selectedDebt.debt.principalAmount) + '%' }"></i></div><small>{{ money(selectedDebt.repaidAmount) }} repaid</small></div>
        <form v-if="selectedDebt.debt.status !== 'Settled'" class="finance-inline-contribution" @submit.prevent="submitRepayment"><b>Record Repayment</b><input v-model="repaymentDraft.amount" type="number" min="0.01" :max="selectedDebt.outstandingAmount" step="0.01" placeholder="Amount (RM)" required /><input v-model="repaymentDraft.repaymentDate" type="date" required /><input v-model.trim="repaymentDraft.description" maxlength="255" placeholder="Note (optional)" /><button class="finance-primary-button" :disabled="saving">Record</button></form><div v-else class="finance-complete-note">✓ This record is fully settled.</div>
        <div class="finance-history-list"><div v-for="item in selectedDebtRepayments" :key="item.repaymentId" class="finance-history-row"><span><b>{{ item.description || 'Repayment' }}</b><small>{{ dateLabel(item.repaymentDate) }}</small></span><strong>− {{ money(item.amount) }}</strong></div><div v-if="!selectedDebtRepayments.length" class="finance-muted-empty">No repayments recorded yet.</div></div>
      </template><div v-else class="finance-empty"><span>⇄</span><b>Select a record</b><p>Choose a Borrow & Lend record to view repayments.</p></div></section></div>
    </template>
  </div>
</template>
