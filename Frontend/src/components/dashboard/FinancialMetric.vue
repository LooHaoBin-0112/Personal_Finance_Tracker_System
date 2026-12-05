<script setup>
defineProps({
  metric: {
    type: Object,
    required: true,
  },
  showAmount: {
    type: Boolean,
    default: true,
  },
})
</script>

<template>
  <article class="metric-cell">
    <div class="metric-label">
      <span class="metric-icon" aria-hidden="true">{{ metric.icon }}</span>
      <span>{{ metric.label }}</span>
    </div>

    <div class="metric-value-row">
      <strong class="metric-value">
        {{ showAmount ? metric.amount : '••••••' }}
      </strong>
      <span class="metric-change" :class="metric.trend">
        {{ metric.change }}
      </span>
    </div>

    <small class="metric-description">{{ metric.changeLabel }}</small>
  </article>
</template>
