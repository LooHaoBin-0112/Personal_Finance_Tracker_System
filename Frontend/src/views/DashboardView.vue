<script setup>
// Dashboard module: load authenticated financial records and render live overview and monthly trend charts.
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { Chart, registerables } from 'chart.js'
import FinancialMetric from '../components/dashboard/FinancialMetric.vue'
import { apiRequest } from '../api'

Chart.register(...registerables)
const props = defineProps({ showAmounts: { type: Boolean, default: true } })
const transactions = ref([])
const budgets = ref([])
const loading = ref(true)
const loadError = ref('')
const period = ref('Today')
const selectedMonth = ref(String(new Date().getMonth() + 1).padStart(2, '0'))
const selectedYear = ref(new Date().getFullYear())
const now = new Date()
const customStart = ref([now.getFullYear(), String(now.getMonth() + 1).padStart(2, '0'), '01'].join('-'))
const customEnd = ref([now.getFullYear(), String(now.getMonth() + 1).padStart(2, '0'), String(now.getDate()).padStart(2, '0')].join('-'))
const doughnutCanvas = ref(null)
const trendCanvas = ref(null)
let doughnutChart
let trendChart
const currentYear = new Date().getFullYear()
const months = [{ value: '01', label: 'Jan' }, { value: '02', label: 'Feb' }, { value: '03', label: 'Mar' }, { value: '04', label: 'Apr' }, { value: '05', label: 'May' }, { value: '06', label: 'Jun' }, { value: '07', label: 'Jul' }, { value: '08', label: 'Aug' }, { value: '09', label: 'Sep' }, { value: '10', label: 'Oct' }, { value: '11', label: 'Nov' }, { value: '12', label: 'Dec' }]
// Format a local calendar date without converting it to UTC.
function localDate(date = new Date()) {
  return [date.getFullYear(), String(date.getMonth() + 1).padStart(2, '0'), String(date.getDate()).padStart(2, '0')].join('-')
}
const earliestTransactionDate = computed(() => {
  const dates = transactions.value.map(x => String(x.transactionDate).slice(0, 10)).filter(x => /^\d{4}-\d{2}-\d{2}$/.test(x))
  return dates.length ? dates.sort()[0] : localDate(new Date(currentYear, 0, 1))
})
const earliestYear = computed(() => Number(earliestTransactionDate.value.slice(0, 4)))
const years = computed(() => Array.from({ length: Math.max(1, currentYear - earliestYear.value + 1) }, (_, i) => currentYear - i))
const range = computed(() => {
  if (period.value === 'Today') return { start: localDate(), end: localDate(), label: 'Today' }
  if (period.value === 'Yearly') return { start: selectedYear.value + '-01-01', end: selectedYear.value + '-12-31', label: String(selectedYear.value) }
  if (period.value === 'Custom') return { start: customStart.value, end: customEnd.value, label: 'Custom period' }
  const start = selectedYear.value + '-' + selectedMonth.value + '-01'
  const last = new Date(Number(selectedYear.value), Number(selectedMonth.value), 0)
  return { start, end: localDate(last), label: months[Number(selectedMonth.value) - 1].label + ' ' + selectedYear.value }
})
const rows = computed(() => transactions.value.filter(x => {
  const date = String(x.transactionDate).slice(0, 10)
  return date >= range.value.start && date <= range.value.end
}))
const income = computed(() => rows.value.filter(x => x.transactionType === 'Income').reduce((sum, x) => sum + Number(x.amount), 0))
const expense = computed(() => rows.value.filter(x => x.transactionType === 'Expense').reduce((sum, x) => sum + Number(x.amount), 0))
const net = computed(() => income.value - expense.value)
const totalActivity = computed(() => income.value + expense.value)
const incomePercent = computed(() => totalActivity.value > 0 ? income.value / totalActivity.value * 100 : 0)
const expensePercent = computed(() => totalActivity.value > 0 ? expense.value / totalActivity.value * 100 : 0)
const budgetRemaining = computed(() => budgets.value.filter(b => b.status === 'Active' && b.startDate <= range.value.end && b.endDate >= range.value.start).reduce((sum, b) => {
  const spent = transactions.value.filter(x => x.transactionType === 'Expense' && x.categoryId === b.categoryId && x.transactionDate >= b.startDate && x.transactionDate <= b.endDate && x.transactionDate >= range.value.start && x.transactionDate <= range.value.end).reduce((value, x) => value + Number(x.amount), 0)
  return sum + Number(b.allocatedAmount) - spent
}, 0))
const money = value => props.showAmounts ? Number(value || 0).toLocaleString('en-MY', { style: 'currency', currency: 'MYR' }) : '••••••'
const metrics = computed(() => [
  { label: 'Total Income', amount: money(income.value), change: '', changeLabel: range.value.label, icon: '↗', trend: 'positive', to: '/transactions' },
  { label: 'Total Expenses', amount: money(expense.value), change: '', changeLabel: range.value.label, icon: '↘', trend: 'neutral', to: '/transactions' },
  { label: 'Net Cash Flow', amount: money(net.value), change: '', changeLabel: range.value.label, icon: '◈', trend: net.value >= 0 ? 'positive' : 'neutral', to: '/transactions' },
  { label: 'Budget', amount: money(budgetRemaining.value), change: budgets.value.filter(x => x.status === 'Active').length, changeLabel: 'active budgets', icon: '▤', trend: 'neutral', to: '/budget' },
  { label: 'Savings', amount: '—', change: '—', changeLabel: 'Not available yet', icon: '◎', trend: 'neutral', to: '/savings', placeholder: true },
  { label: 'Outstanding Bills', amount: '—', change: '—', changeLabel: 'Not available yet', icon: '↻', trend: 'neutral', to: '/recurring', placeholder: true }
])
// Build month buckets for the currently selected period, then aggregate the user's actual transactions.
const trendData = computed(() => {
  const start = period.value === 'Custom' ? new Date(range.value.start + 'T00:00:00') : new Date(Number(selectedYear.value), 0, 1)
  const end = period.value === 'Custom' ? new Date(range.value.end + 'T00:00:00') : new Date(Number(selectedYear.value), 11, 31)
  const cursor = new Date(start.getFullYear(), start.getMonth(), 1)
  const buckets = []
  while (cursor <= end && buckets.length < 24) {
    const key = cursor.getFullYear() + '-' + String(cursor.getMonth() + 1).padStart(2, '0')
    buckets.push({ key, label: months[cursor.getMonth()].label, income: 0, expense: 0 })
    cursor.setMonth(cursor.getMonth() + 1)
  }
  const map = new Map(buckets.map(item => [item.key, item]))
  const trendRows = period.value === 'Custom' ? rows.value : transactions.value.filter(item => String(item.transactionDate).slice(0, 4) === String(selectedYear.value))
  trendRows.forEach(item => {
    const key = String(item.transactionDate).slice(0, 7)
    const bucket = map.get(key)
    if (bucket) bucket[item.transactionType === 'Income' ? 'income' : 'expense'] += Number(item.amount)
  })
  return buckets
})
// Load transaction and budget data together so every dashboard metric uses the same refresh cycle.
async function loadDashboard() {
  loading.value = true
  loadError.value = ''
  try {
    const result = await Promise.all([apiRequest('/api/finance/transactions'), apiRequest('/api/finance/budgets')])
    transactions.value = Array.isArray(result[0]) ? result[0] : []
    budgets.value = Array.isArray(result[1]) ? result[1] : []
    if (!years.value.includes(Number(selectedYear.value))) selectedYear.value = currentYear
    if (customStart.value < earliestTransactionDate.value) customStart.value = earliestTransactionDate.value
  } catch (error) {
    loadError.value = error?.message || 'Unable to load your financial data. Please refresh and try again.'
  } finally {
    loading.value = false
    await nextTick()
    if (!loadError.value) renderCharts()
  }
}
// Render one distribution doughnut and one grouped monthly chart; dispose previous instances first.
function renderCharts() {
  if (!doughnutCanvas.value || !trendCanvas.value) return
  doughnutChart?.destroy()
  trendChart?.destroy()
  const hasActivity = totalActivity.value > 0
  doughnutChart = new Chart(doughnutCanvas.value, {
    type: 'doughnut',
    data: {
      labels: ['Income', 'Expenses'],
      datasets: [{
        data: hasActivity ? [income.value, expense.value] : [1],
        backgroundColor: hasActivity ? ['#16a34a', '#5276c8'] : ['#e5e7eb'],
        borderColor: hasActivity ? ['#16a34a', '#5276c8'] : ['#e5e7eb'],
        borderWidth: 0,
        hoverOffset: 4
      }]
    },
    options: {
      responsive: true,
      maintainAspectRatio: false,
      cutout: '72%',
      plugins: {
        legend: { display: false },
        tooltip: { enabled: hasActivity, callbacks: { label: context => context.label + ': ' + money(context.raw) } }
      }
    }
  })
  const compactAmount = value => new Intl.NumberFormat('en', { notation: 'compact', maximumFractionDigits: 0 }).format(Number(value || 0))
  // Keep each month's Income and Expense bars adjacent, in that order.
  const amountLabelPlugin = {
    id: 'monthlyAmountLabels',
    afterDatasetsDraw(chartInstance) {
      const ctx = chartInstance.ctx
      ctx.save()
      ctx.fillStyle = '#111827'
      ctx.font = '600 10px Inter, sans-serif'
      ctx.textAlign = 'center'
      ctx.textBaseline = 'bottom'
      chartInstance.data.datasets.forEach((dataset, datasetIndex) => {
        const meta = chartInstance.getDatasetMeta(datasetIndex)
        meta.data.forEach((bar, index) => {
          const value = dataset.data[index]
          ctx.fillText(props.showAmounts ? compactAmount(value) : '•••', bar.x, bar.y - 5)
        })
      })
      ctx.restore()
    }
  }
  const chartOptions = {
    responsive: true,
    maintainAspectRatio: false,
    layout: { padding: { top: 25, left: 5, right: 10, bottom: 2 } },
    plugins: {
      legend: { display: false },
      tooltip: { callbacks: { label: context => context.dataset.label + ': ' + money(context.raw) } }
    },
    scales: {
      x: { grid: { display: false }, ticks: { color: '#667085', font: { size: 10 } } },
      y: {
        beginAtZero: true,
        grid: { color: '#edf0f4' },
        ticks: {
          color: '#667085',
          font: { size: 9 },
          callback: value => props.showAmounts ? compactAmount(value) : '•••'
        }
      }
    }
  }
  trendChart = new Chart(trendCanvas.value, {
    type: 'bar',
    data: {
      labels: trendData.value.map(item => item.label),
      datasets: [
        { label: 'Income', data: trendData.value.map(item => item.income), backgroundColor: '#16a34a', borderRadius: 4, maxBarThickness: 24, categoryPercentage: .72, barPercentage: .86 },
        { label: 'Expenses', data: trendData.value.map(item => item.expense), backgroundColor: '#5276c8', borderRadius: 4, maxBarThickness: 24, categoryPercentage: .72, barPercentage: .86 }
      ]
    },
    options: chartOptions,
    plugins: [amountLabelPlugin]
  })
}
watch([income, expense, incomePercent, expensePercent, trendData, () => props.showAmounts], async () => { await nextTick(); if (!loading.value && !loadError.value) renderCharts() })
watch([period, selectedMonth, selectedYear], () => { if (!years.value.includes(Number(selectedYear.value))) selectedYear.value = currentYear })
onMounted(loadDashboard)
onBeforeUnmount(() => { doughnutChart?.destroy(); trendChart?.destroy() })
</script>

<template>
  <div class="dashboard-page dashboard-page-compact">
    <section class="overview-panel dashboard-overview-panel">
      <div class="dashboard-top-row">
        <div class="section-heading dashboard-overview-heading"><div><h1>Dashboard</h1><h2>Financial Overview</h2></div></div>
        <div class="dashboard-period-controls">
          <template v-if="period === 'Monthly'">
            <select v-model="selectedMonth" aria-label="Choose month"><option v-for="month in months" :key="month.value" :value="month.value">{{ month.label }}</option></select>
            <select v-model.number="selectedYear" aria-label="Choose year"><option v-for="year in years" :key="year" :value="year">{{ year }}</option></select>
          </template>
          <select v-else-if="period === 'Yearly'" v-model.number="selectedYear" aria-label="Choose year"><option v-for="year in years" :key="year" :value="year">{{ year }}</option></select>
          <template v-else-if="period === 'Custom'">
            <input v-model="customStart" type="date" :min="earliestTransactionDate" :max="customEnd || localDate()" aria-label="Custom start date" />
            <input v-model="customEnd" type="date" :min="customStart > earliestTransactionDate ? customStart : earliestTransactionDate" :max="localDate()" aria-label="Custom end date" />
          </template>
          <select v-model="period" aria-label="Choose dashboard period"><option>Today</option><option>Monthly</option><option>Yearly</option><option>Custom</option></select>
        </div>
      </div>
      <div v-if="loadError" class="dashboard-load-error" role="alert">{{ loadError }} <button type="button" @click="loadDashboard">Retry</button></div>
      <div v-else-if="loading" class="dashboard-loading">Loading financial data…</div>
      <div v-else class="metrics-grid dashboard-metrics-grid">
        <template v-for="metric in metrics" :key="metric.label">
          <div v-if="metric.placeholder" class="dashboard-metric-link dashboard-metric-empty" aria-hidden="true"></div>
          <RouterLink v-else :to="metric.to" class="dashboard-metric-link">
            <FinancialMetric :metric="metric" :show-amount="props.showAmounts" />
          </RouterLink>
        </template>
      </div>
    </section>

    <section class="analytics-section dashboard-analytics-section">
      <article class="chart-card dashboard-analytics-panel">
        <div class="dashboard-analytics-heading">
          <h2>Financial Analytics</h2>
          <select class="dashboard-analytics-selector" aria-label="Chart type"><option>Income vs Expense</option></select>
        </div>
        <div class="dashboard-analytics-grid">
          <div class="dashboard-distribution-card">
            <div class="dashboard-distribution-content">
              <div class="dashboard-doughnut-wrap">
                <span v-if="totalActivity > 0" class="dashboard-chart-percent dashboard-percent-income">{{ Math.round(incomePercent) }}%</span>
                <div class="doughnut-canvas"><canvas ref="doughnutCanvas"></canvas></div>
                <span v-if="totalActivity > 0" class="dashboard-chart-percent dashboard-percent-expense">{{ Math.round(expensePercent) }}%</span>
              </div>
              <div class="dashboard-chart-legend">
                <div><i class="income-square"></i><span>Income</span><b>{{ money(income) }}</b></div>
                <div><i class="expense-square"></i><span>Expenses</span><b>{{ money(expense) }}</b></div>
              </div>
            </div>
          </div>
          <div class="dashboard-trends-panel">
            <div class="dashboard-trend-heading"><h3>Income &amp; Expense Trend</h3><div class="dashboard-trend-legend"><span><i class="income-square"></i>Income</span><span><i class="expense-square"></i>Expenses</span></div></div>
            <div class="dashboard-trend-canvas"><canvas ref="trendCanvas"></canvas></div>
          </div>
        </div>
      </article>
    </section>
  </div>
</template>
