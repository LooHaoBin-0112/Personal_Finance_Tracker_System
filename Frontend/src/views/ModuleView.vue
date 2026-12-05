<script setup>
import { computed } from 'vue'
import { useRoute } from 'vue-router'
const route = useRoute()
const title = computed(() => route.meta.title || 'Workspace')
</script>
<template>
  <div class="module-page">
    <div class="page-heading module-heading"><div><h1>{{ title }}</h1><p>{{ route.meta.description }}</p></div></div>
    <section class="module-placeholder">
      <div class="placeholder-icon">✦</div>
      <h2>{{ route.query.action === 'new' ? 'Ready to add a transaction' : title + ' workspace' }}</h2>
      <p>{{ route.query.action === 'new' ? 'The transaction form will be developed here in the Transactions module.' : 'This page is part of the EasyFin layout foundation. We will build its features module by module.' }}</p>
    </section>
  </div>
</template>