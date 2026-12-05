<script setup>
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
const route=useRoute(), router=useRouter()
const showAmounts=ref(true), accountOpen=ref(false)
const items=[['Dashboard','/','▦'],['Transactions','/transactions','⇄'],['Budget','/budget','▤'],['Savings Goals','/savings','◎'],['Recurring','/recurring','↻'],['Debt & Lending','/debt','⇆']]
function addTransaction(){router.push({path:'/transactions',query:{action:'new'}})}
</script>
<template>
  <div class="app-shell">
    <aside class="sidebar">
      <RouterLink to="/" class="brand"><span class="brand-mark">E</span><span>EasyFin</span></RouterLink>
      <div class="nav-caption">WORKSPACE</div>
      <nav class="side-nav">
        <RouterLink v-for="item in items" :key="item[1]" :to="item[1]" class="side-link" :class="{active:route.path===item[1]}">
          <span class="nav-symbol">{{item[2]}}</span><span>{{item[0]}}</span>
        </RouterLink>
      </nav>
      <div class="account-area">
        <div v-if="accountOpen" class="account-popover"><button @click="accountOpen=false">Edit Profile</button><button @click="accountOpen=false">Log Out</button></div>
        <button class="account-button" @click="accountOpen=!accountOpen" :aria-expanded="accountOpen">
          <span class="avatar">AC</span><span class="account-info"><b>Alex Carter</b><small>alex.carter@email.com</small></span><span class="account-chevron">⌄</span>
        </button>
      </div>
    </aside>
    <section class="workspace">
      <header class="global-topbar">
        <div class="breadcrumb"><span class="breadcrumb-dot"></span>Personal Finance <span class="slash">/</span><b>{{route.meta.title||'Dashboard'}}</b></div>
        <div class="top-actions">
          <button class="date-control">▦ <span>Dec 2026</span><span class="down">⌄</span></button>
          <button class="eye-button" @click="showAmounts=!showAmounts" :aria-label="showAmounts?'Hide amounts':'Show amounts'">{{showAmounts?'◉':'⊘'}}</button>
          <button class="add-button" @click="addTransaction"><span>＋</span> Add Transaction</button>
        </div>
      </header>
      <main class="main-content"><RouterView :show-amounts="showAmounts" /></main>
    </section>
  </div>
</template>