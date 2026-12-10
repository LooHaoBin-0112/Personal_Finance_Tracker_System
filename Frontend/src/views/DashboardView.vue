<script setup>
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { Chart, registerables } from 'chart.js'
import FinancialMetric from '../components/dashboard/FinancialMetric.vue'

Chart.register(...registerables)

const props = defineProps({
  showAmounts: {
    type: Boolean,
    default: true,
  },
})

const incomeCanvas = ref(null)
const trendCanvas = ref(null)
const firstChoice = ref('Income vs Expenses')
const secondChoice = ref('Spending Trend')

let incomeChart
let trendChart

const metrics = [
  {
    label: 'Total Income',
    amount: 'RM 5,240.00',
    change: '+12.8%',
    changeLabel: 'vs last month',
    icon: '↗',
    trend: 'positive',
  },
  {
    label: 'Total Expenses',
    amount: 'RM 2,180.00',
    change: '+4.2%',
    changeLabel: 'vs last month',
    icon: '↘',
    trend: 'negative',
  },
  {
    label: 'Net Cash Flow',
    amount: 'RM 3,060.00',
    change: '+18.4%',
    changeLabel: 'vs last month',
    icon: '◈',
    trend: 'positive',
  },
  {
    label: 'Savings Contribution',
    amount: 'RM 1,000.00',
    change: '+8.5%',
    changeLabel: 'vs last month',
    icon: '◎',
    trend: 'positive',
  },
  {
    label: 'Budget Remaining',
    amount: 'RM 820.00',
    change: '68%',
    changeLabel: 'budget used',
    icon: '▤',
    trend: 'neutral',
  },
  {
    label: 'Outstanding Debt',
    amount: 'RM 500.00',
    change: '2',
    changeLabel: 'active records',
    icon: '⇄',
    trend: 'neutral',
  },
]

const recentTransactions = [
  {
    id: 'MS',
    name: 'Monthly salary',
    category: 'Salary',
    date: 'Dec 04, 2026',
    paymentMethod: 'Bank Transfer',
    amount: '+ RM 4,800.00',
    type: 'income',
  },
  {
    id: 'GS',
    name: 'Grocery shopping',
    category: 'Groceries',
    date: 'Dec 03, 2026',
    paymentMethod: 'Touch ’n Go',
    amount: '- RM 186.50',
    type: 'expense',
  },
  {
    id: 'EB',
    name: 'Electricity bill',
    category: 'Utilities',
    date: 'Dec 02, 2026',
    paymentMethod: 'Online Banking',
    amount: '- RM 92.00',
    type: 'expense',
  },
]

function createIncomeChart() {
  const showCategoryBreakdown = firstChoice.value === 'Category Breakdown'

  incomeChart?.destroy()
  incomeChart = new Chart(incomeCanvas.value, {
    type: 'doughnut',
    data: {
      labels: showCategoryBreakdown
        ? ['Food', 'Transport', 'Bills', 'Other']
        : ['Income', 'Expenses'],
      datasets: [
        {
          data: showCategoryBreakdown ? [820, 420, 510, 430] : [5240, 2180],
          backgroundColor: ['#5878e7', '#dce3f3', '#91a6ed', '#b9c7ee'],
          borderWidth: 0,
          hoverOffset: 5,
        },
      ],
    },
    options: {
      responsive: true,
      maintainAspectRatio: false,
      cutout: '72%',
      plugins: {
        legend: { display: false },
      },
    },
  })
}

function createTrendChart() {
  const showIncomeTrend = secondChoice.value === 'Income Trend'

  trendChart?.destroy()
  trendChart = new Chart(trendCanvas.value, {
    type: 'line',
    data: {
      labels: ['Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'],
      datasets: [
        {
          data: showIncomeTrend
            ? [3100, 3600, 3400, 4200, 4500, 5240]
            : [1800, 2100, 1950, 2350, 2050, 2180],
          borderColor: '#5878e7',
          backgroundColor: 'rgba(88, 120, 231, 0.10)',
          fill: true,
          tension: 0.38,
          borderWidth: 2.5,
          pointRadius: 3,
          pointBackgroundColor: '#5878e7',
        },
      ],
    },
    options: {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: { display: false },
      },
      scales: {
        x: {
          grid: { display: false },
          border: { display: false },
          ticks: { color: '#9299a8', font: { size: 10 } },
        },
        y: {
          grid: { color: '#eef0f4' },
          border: { display: false },
          ticks: {
            color: '#9299a8',
            font: { size: 10 },
            callback: (value) => `RM ${Number(value).toLocaleString('en-MY')}`,
          },
        },
      },
    },
  })
}

function updateCharts() {
  if (!incomeCanvas.value || !trendCanvas.value) {
    return
  }

  createIncomeChart()
  createTrendChart()
}

onMounted(updateCharts)

watch([firstChoice, secondChoice], updateCharts)

onBeforeUnmount(() => {
  incomeChart?.destroy()
  trendChart?.destroy()
})
</script>

<template>
  <div class="page-heading">
    <div>
      <h1>Dashboard</h1>
    </div>
  </div>

  <section class="overview-panel">
    <div class="section-heading">
      <div>
        <h2>Financial Overview</h2>
        <p>December 2026</p>
      </div>
      <button class="date-control overview-date-control" type="button" aria-label="Selected period: December 2026">
        <span class="calendar-icon" aria-hidden="true">▦</span>
        <span>Dec 2026</span>
        <span class="date-chevron" aria-hidden="true">⌄</span>
      </button>
    </div>

    <div class="metrics-grid">
      <FinancialMetric
        v-for="(metric, index) in metrics"
        :key="metric.label"
        :metric="metric"
        :show-amount="props.showAmounts"
        :class="{
          'right-divider': index % 3 !== 2,
          'bottom-divider': index < 3,
        }"
      />
    </div>
  </section>

  <section class="analytics-section">
    <div class="section-heading analytics-title">
      <div>
        <h2>Financial Analytics</h2>
        <p>Income and spending patterns</p>
      </div>
      <button class="link-button" type="button">Customize charts ↗</button>
    </div>

    <div class="charts-grid">
      <article class="chart-card">
        <div class="chart-heading">
          <div>
            <h3>{{ firstChoice }}</h3>
            <p>December 2026</p>
          </div>
          <select v-model="firstChoice" aria-label="Choose first chart">
            <option>Income vs Expenses</option>
            <option>Category Breakdown</option>
          </select>
        </div>

        <div class="doughnut-content">
          <div class="doughnut-canvas">
            <canvas ref="incomeCanvas"></canvas>
          </div>
          <div class="chart-legend">
            <div>
              <i class="blue-dot"></i>
              <span>Income</span>
              <b>RM 5,240</b>
            </div>
            <div>
              <i class="pale-dot"></i>
              <span>Expenses</span>
              <b>RM 2,180</b>
            </div>
          </div>
        </div>
      </article>

      <article class="chart-card">
        <div class="chart-heading">
          <div>
            <h3>{{ secondChoice }}</h3>
            <p>Last 6 months</p>
          </div>
          <select v-model="secondChoice" aria-label="Choose second chart">
            <option>Spending Trend</option>
            <option>Income Trend</option>
          </select>
        </div>

        <div class="trend-canvas">
          <canvas ref="trendCanvas"></canvas>
        </div>
      </article>
    </div>
  </section>

  <section class="recent-section">
    <div class="section-heading">
      <div>
        <h2>Recent Transactions</h2>
        <p>Your latest transactions</p>
      </div>
      <RouterLink class="link-button" to="/home/transactions">View all →</RouterLink>
    </div>

    <div class="transaction-table">
      <div class="transaction-row table-head">
        <span>TRANSACTION</span>
        <span>CATEGORY</span>
        <span>DATE</span>
        <span>PAYMENT METHOD</span>
        <span class="amount-col">AMOUNT</span>
      </div>

      <div
        v-for="transaction in recentTransactions"
        :key="transaction.id"
        class="transaction-row"
      >
        <div class="transaction-name">
          <i :class="transaction.type">{{ transaction.id }}</i>
          <b>{{ transaction.name }}</b>
        </div>
        <span>{{ transaction.category }}</span>
        <span>{{ transaction.date }}</span>
        <span>{{ transaction.paymentMethod }}</span>
        <b class="amount-col" :class="transaction.type">
          {{ props.showAmounts ? transaction.amount : '••••••' }}
        </b>
      </div>
    </div>
  </section>
</template>
