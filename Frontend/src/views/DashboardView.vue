<script setup>
import { computed, onMounted, onBeforeUnmount, ref, watch } from 'vue'
import { Chart, registerables } from 'chart.js'
Chart.register(...registerables)
const props=defineProps({showAmounts:{type:Boolean,default:true}})
const incomeCanvas=ref(null), trendCanvas=ref(null)
const firstChoice=ref('Income vs Expenses'), secondChoice=ref('Spending Trend')
let firstChart, secondChart
const metrics=[
 ['Total Income','RM 5,240.00','+12.8%','↗'],['Total Expenses','RM 2,180.00','+4.2%','↘'],['Net Cash Flow','RM 3,060.00','+18.4%','◈'],
 ['Savings Contribution','RM 1,000.00','This month','◎'],['Budget Remaining','RM 820.00','68% used','▤'],['Outstanding Debt','RM 500.00','2 active records','⇄']
]
const visibleMetrics=computed(()=>metrics.map(m=>({...m,amount:props.showAmounts?m[1]:'••••••'})))
const transactions=[
 ['MS','Monthly salary','Salary','Dec 04, 2026','Bank Transfer','+ RM 4,800.00','income'],
 ['GS','Grocery shopping','Groceries','Dec 03, 2026','Touch ’n Go','- RM 186.50','expense'],
 ['EB','Electricity bill','Utilities','Dec 02, 2026','Online Banking','- RM 92.00','expense']
]
function drawCharts(){
 if(!incomeCanvas.value||!trendCanvas.value)return
 firstChart?.destroy();secondChart?.destroy()
 const breakdown=firstChoice.value==='Category Breakdown'
 firstChart=new Chart(incomeCanvas.value,{type:'doughnut',data:{labels:breakdown?['Food','Transport','Bills','Other']:['Income','Expenses'],datasets:[{data:breakdown?[820,420,510,430]:[5240,2180],backgroundColor:['#5878e7','#dce3f3','#91a6ed','#b9c7ee'],borderWidth:0,hoverOffset:5}]},options:{responsive:true,maintainAspectRatio:false,cutout:'72%',plugins:{legend:{display:false}}}})
 const income=secondChoice.value==='Income Trend'
 secondChart=new Chart(trendCanvas.value,{type:'line',data:{labels:['Jul','Aug','Sep','Oct','Nov','Dec'],datasets:[{data:income?[3100,3600,3400,4200,4500,5240]:[1800,2100,1950,2350,2050,2180],borderColor:'#5878e7',backgroundColor:'rgba(88,120,231,.10)',fill:true,tension:.38,borderWidth:2.5,pointRadius:3,pointBackgroundColor:'#5878e7'}]},options:{responsive:true,maintainAspectRatio:false,plugins:{legend:{display:false}},scales:{x:{grid:{display:false},border:{display:false},ticks:{color:'#9299a8',font:{size:10}}},y:{grid:{color:'#eef0f4'},border:{display:false},ticks:{color:'#9299a8',font:{size:10},callback:v=>'RM '+Number(v).toLocaleString('en-MY')}}}}})
}
onMounted(drawCharts);watch([firstChoice,secondChoice],drawCharts);onBeforeUnmount(()=>{firstChart?.destroy();secondChart?.destroy()})
</script>
<template>
 <div class="page-heading"><div><div class="eyebrow">YOUR FINANCES AT A GLANCE</div><h1>Dashboard</h1><p>Welcome back, Alex. Here's what's happening with your money.</p></div><div class="period-switch"><button class="selected">Month</button><button>Week</button><button>Year</button><button>Custom</button></div></div>
 <section class="overview-panel">
  <div class="section-heading"><div><h2>Financial Overview</h2><p>Your financial snapshot for December 2026</p></div><span class="section-tag">DEC 2026</span></div>
  <div class="metrics-grid"><article v-for="(m,i) in visibleMetrics" :key="m[0]" class="metric-cell" :class="{'right-divider':i%3!==2,'bottom-divider':i<3}"><div class="metric-top"><span>{{m[0]}}</span><i>{{m[3]}}</i></div><strong class="metric-value">{{m.amount}}</strong><small :class="{positive:i===0||i===2}">{{m[2]}}</small></article></div>
 </section>
 <section class="analytics-section"><div class="section-heading analytics-title"><div><h2>Financial Analytics</h2><p>Explore the patterns behind your finances</p></div><button class="link-button">Customize charts ↗</button></div>
  <div class="charts-grid">
   <article class="chart-card"><div class="chart-heading"><div><h3>{{firstChoice}}</h3><p>December 2026</p></div><select v-model="firstChoice" aria-label="Choose chart one"><option>Income vs Expenses</option><option>Category Breakdown</option></select></div><div class="doughnut-content"><div class="doughnut-canvas"><canvas ref="incomeCanvas"></canvas></div><div class="chart-legend"><div><i class="blue-dot"></i><span>Income</span><b>RM 5,240</b></div><div><i class="pale-dot"></i><span>Expenses</span><b>RM 2,180</b></div></div></div></article>
   <article class="chart-card"><div class="chart-heading"><div><h3>{{secondChoice}}</h3><p>Last 6 months</p></div><select v-model="secondChoice" aria-label="Choose chart two"><option>Spending Trend</option><option>Income Trend</option></select></div><div class="trend-canvas"><canvas ref="trendCanvas"></canvas></div></article>
  </div>
 </section>
 <section class="recent-section"><div class="section-heading"><div><h2>Recent Transactions</h2><p>Your latest financial activity</p></div><RouterLink class="link-button" to="/transactions">View all →</RouterLink></div>
  <div class="transaction-table"><div class="transaction-row table-head"><span>TRANSACTION</span><span>CATEGORY</span><span>DATE</span><span>PAYMENT METHOD</span><span class="amount-col">AMOUNT</span></div>
   <div v-for="t in transactions" :key="t[0]" class="transaction-row"><div class="transaction-name"><i :class="t[6]">{{t[0]}}</i><b>{{t[1]}}</b></div><span>{{t[2]}}</span><span>{{t[3]}}</span><span>{{t[4]}}</span><b class="amount-col" :class="t[6]">{{props.showAmounts?t[5]:'••••••'}}</b></div>
  </div>
 </section>
</template>