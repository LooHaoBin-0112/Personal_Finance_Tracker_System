<script setup>
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { RouterLink } from 'vue-router'
import { Chart, registerables } from 'chart.js'
import FinancialMetric from '../components/dashboard/FinancialMetric.vue'
import { apiRequest } from '../api'

Chart.register(...registerables)
const props = defineProps({ showAmounts: { type: Boolean, default: true } })
const transactions = ref([])
const budgets = ref([])
const loading = ref(true)
const loadError = ref('')
const period = ref('Monthly')
const selectedMonth = ref(String(new Date().getMonth() + 1).padStart(2, '0'))
const selectedYear = ref(new Date().getFullYear())
const now = new Date()
const customStart = ref([now.getFullYear(), String(now.getMonth() + 1).padStart(2, '0'), '01'].join('-'))
const customEnd = ref([now.getFullYear(), String(now.getMonth() + 1).padStart(2, '0'), String(now.getDate()).padStart(2, '0')].join('-'))
const chartCanvas = ref(null)
let chart
const currentYear = new Date().getFullYear()
function today() {
  const d = new Date()
  return [d.getFullYear(), String(d.getMonth() + 1).padStart(2, '0'), String(d.getDate()).padStart(2, '0')].join('-')
}
const earliestYear = computed(() => {
  const years = transactions.value.map(x => Number(String(x.transactionDate).slice(0, 4))).filter(Number.isFinite)
  return years.length ? Math.min(currentYear, ...years) : currentYear
})
const years = computed(() => Array.from({ length: currentYear - earliestYear.value + 1 }, (_, i) => currentYear - i))
const earliestTransactionDate = computed(() => {
  const dates = transactions.value.map(x => String(x.transactionDate).slice(0, 10)).filter(x => /^\\d{4}-\\d{2}-\\d{2}$/.test(x))
  return dates.length ? dates.sort()[0] : currentYear + '-01-01'
})
const months = [{ value: '01', label: 'January' }, { value: '02', label: 'February' }, { value: '03', label: 'March' }, { value: '04', label: 'April' }, { value: '05', label: 'May' }, { value: '06', label: 'June' }, { value: '07', label: 'July' }, { value: '08', label: 'August' }, { value: '09', label: 'September' }, { value: '10', label: 'October' }, { value: '11', label: 'November' }, { value: '12', label: 'December' }]
const range = computed(() => {
  if (period.value === 'Today') return { start: today(), end: today(), label: 'Today' }
  if (period.value === 'Yearly') return { start: selectedYear.value + '-01-01', end: selectedYear.value + '-12-31', label: String(selectedYear.value) }
  if (period.value === 'Custom') return { start: customStart.value, end: customEnd.value, label: 'Custom period' }
  const start = selectedYear.value + '-' + selectedMonth.value + '-01'
  const last = new Date(Number(selectedYear.value), Number(selectedMonth.value), 0)
  const end = [last.getFullYear(), String(last.getMonth() + 1).padStart(2, '0'), String(last.getDate()).padStart(2, '0')].join('-')
  return { start, end, label: months[Number(selectedMonth.value) - 1].label + ' ' + selectedYear.value }
})
const rows = computed(() => transactions.value.filter(x => {
  const date = String(x.transactionDate).slice(0, 10)
  return date >= range.value.start && date <= range.value.end
}))
const income = computed(() => rows.value.filter(x => x.transactionType === 'Income').reduce((s, x) => s + Number(x.amount), 0))
const expense = computed(() => rows.value.filter(x => x.transactionType === 'Expense').reduce((s, x) => s + Number(x.amount), 0))
const net = computed(() => income.value - expense.value)
const budgetRemaining = computed(() => budgets.value.filter(b => b.status === 'Active' && b.startDate <= range.value.end && b.endDate >= range.value.start).reduce((sum, b) => {
  const spent = transactions.value.filter(x => x.transactionType === 'Expense' && x.categoryId === b.categoryId && x.transactionDate >= b.startDate && x.transactionDate <= b.endDate && x.transactionDate >= range.value.start && x.transactionDate <= range.value.end).reduce((s, x) => s + Number(x.amount), 0)
  return sum + Number(b.allocatedAmount) - spent
}, 0))
const incomePercent = computed(() => income.value + expense.value > 0 ? income.value / (income.value + expense.value) * 100 : 0)
const expensePercent = computed(() => income.value + expense.value > 0 ? 100 - incomePercent.value : 0)
const money = value => props.showAmounts ? Number(value || 0).toLocaleString('en-MY', { style: 'currency', currency: 'MYR' }) : '••••••'
const metrics = computed(() => [
  { label: 'Budget Remaining', amount: money(budgetRemaining.value), change: budgets.value.filter(x => x.status === 'Active').length, changeLabel: 'active budgets', icon: '▤', trend: 'neutral', to: '/budget' },
  { label: 'Savings', amount: '—', change: '—', changeLabel: 'Not available yet', icon: '◎', trend: 'neutral', to: '/savings', placeholder: true },
  { label: 'Outstanding Bills', amount: '—', change: '—', changeLabel: 'Not available yet', icon: '↻', trend: 'neutral', to: '/recurring', placeholder: true },
  { label: 'Total Income', amount: money(income.value), change: '', changeLabel: range.value.label, icon: '↗', trend: 'positive', to: '/transactions' },
  { label: 'Total Expenses', amount: money(expense.value), change: '', changeLabel: range.value.label, icon: '↘', trend: 'neutral', to: '/transactions' },
  { label: 'Net Cash Flow', amount: money(net.value), change: '', changeLabel: range.value.label, icon: '◈', trend: net.value >= 0 ? 'positive' : 'neutral', to: '/transactions' },
])
const centerLabel = computed(() => props.showAmounts ? incomePercent.value.toFixed(1) + '%' : '•••')
async function loadDashboard() {
  loading.value = true
  loadError.value = ''
  try {
    const result = await Promise.all([apiRequest('/api/finance/transactions'), apiRequest('/api/finance/budgets')])
    transactions.value = Array.isArray(result[0]) ? result[0] : []
    budgets.value = Array.isArray(result[1]) ? result[1] : []
    if (!years.value.includes(Number(selectedYear.value))) selectedYear.value = currentYear
  } catch (e) {
    loadError.value = e?.message || 'Unable to load your financial overview. Please refresh and try again.'
  } finally {
    loading.value = false
    await nextTick()
    if (!loadError.value) renderChart()
  }
}
function renderChart() {
  if (!chartCanvas.value) return
  chart?.destroy()
  chart = new Chart(chartCanvas.value, {
    type: 'doughnut',
    data: { labels: ['Income', 'Expenses'], datasets: [{ data: [income.value, expense.value], backgroundColor: ['#20a477', '#8793a8'], hoverBackgroundColor: ['#168a64', '#6f7c92'], borderWidth: 0, hoverOffset: 5 }] },
    options: { responsive: true, maintainAspectRatio: false, cutout: '74%', plugins: { legend: { display: false }, tooltip: { callbacks: { label: c => c.label + ': ' + money(c.raw) } } } },
    plugins: [{
      id: 'incomeShareCenter',
      afterDraw(instance) {
        const area = instance.chartArea
        if (!area) return
        const ctx = instance.ctx
        const x = (area.left + area.right) / 2
        const y = (area.top + area.bottom) / 2
        ctx.save()
        ctx.textAlign = 'center'
        ctx.textBaseline = 'middle'
        ctx.fillStyle = '#263248'
        ctx.font = '700 22px Inter, sans-serif'
        ctx.fillText(centerLabel.value, x, y - 5)
        ctx.fillStyle = '#8993a4'
        ctx.font = '500 10px Inter, sans-serif'
        ctx.fillText('Income share', x, y + 16)
        ctx.restore()
      }
    }]
  })
}
watch([income, expense, centerLabel, () => props.showAmounts], renderChart)
watch(period, () => { if (!years.value.includes(Number(selectedYear.value))) selectedYear.value = currentYear })
onMounted(loadDashboard)
onBeforeUnmount(() => chart?.destroy())
</script>

<template>
  <div class="dashboard-page">
    <div class="page-heading"><div><h1>Dashboard</h1><p>Your financial position at a glance.</p></div></div>
    <section class="overview-panel">
      <div class="section-heading dashboard-overview-heading">
        <div><h2>Financial Overview</h2><p>{{ range.label }}</p></div>
        <div class="dashboard-period-controls">
          <select v-model="period" aria-label="Choose dashboard period">
            <option value="Today">Today</option><option value="Monthly">Monthly</option><option value="Yearly">Yearly</option><option value="Custom">Custom</option>
          </select>
          <select v-if="period === 'Monthly'" v-model="selectedMonth" aria-label="Choose month">
            <option v-for="month in months" :key="month.value" :value="month.value">{{ month.label }}</option>
          </select>
          <select v-if="period === 'Monthly' || period === 'Yearly'" v-model.number="selectedYear" aria-label="Choose year">
            <option v-for="year in years" :key="year" :value="year">{{ year }}</option>
          </select>
          <template v-if="period === 'Custom'">
            <input v-model="customStart" type="date" :min="earliestTransactionDate" :max="customEnd || today()" aria-label="Custom start date" />
            <input v-model="customEnd" type="date" :min="customStart > earliestTransactionDate ? customStart : earliestTransactionDate" :max="today()" aria-label="Custom end date" />
          </template>
        </div>
      </div>
      <div v-if="loadError" class="dashboard-load-error" role="alert">{{ loadError }} <button type="button" @click="loadDashboard">Retry</button></div>
      <div v-else-if="loading" class="dashboard-loading">Loading your financial data…</div>
      <div v-else class="metrics-grid">
        <RouterLink v-for="(metric, index) in metrics" :key="metric.label" :to="metric.to" class="dashboard-metric-link">
          <FinancialMetric :metric="metric" :show-amount="props.showAmounts" :class="{ 'right-divider': index % 3 !== 2, 'bottom-divider': index < 3, 'metric-placeholder': metric.placeholder }" />
        </RouterLink>
      </div>
    </section>
    <section class="analytics-section">
      <div class="section-heading analytics-title"><div><h2>Financial Analytics</h2><p>Income and expenses for {{ range.label.toLowerCase() }}</p></div></div>
      <article class="chart-card dashboard-income-expense-card">
        <div class="chart-heading">
          <div><h3>Income vs Expenses</h3><p>{{ range.label }}</p></div>
          <select aria-label="Chart selection"><option>Income vs Expenses</option></select>
        </div>
        <div v-if="!loading && !loadError" class="doughnut-content dashboard-doughnut-content">
          <div class="doughnut-canvas"><canvas ref="chartCanvas"></canvas></div>
          <div class="chart-legend dashboard-chart-legend">
            <div><i class="income-dot"></i><span>Income</span><b>{{ money(income) }}</b><small>{{ incomePercent.toFixed(1) }}%</small></div>
            <div><i class="expense-dot"></i><span>Expenses</span><b>{{ money(expense) }}</b><small>{{ expensePercent.toFixed(1) }}%</small></div>
          </div>
        </div>
        <div v-if="!loading && !loadError && income + expense === 0" class="dashboard-chart-empty">No income or expense records in this period yet.</div>
      </article>
    </section>
  </div>
</template>
