<script setup>
import { ref } from 'vue'

const props = defineProps({
  label: { type: String, required: true },
  modelValue: { type: String, default: '' },
  options: { type: Array, default: () => [] },
  idKey: { type: String, required: true },
  nameKey: { type: String, required: true },
  placeholder: { type: String, required: true },
  addLabel: { type: String, required: true },
  invalid: { type: Boolean, default: false },
  error: { type: String, default: '' },
})
const emit = defineEmits(['update:modelValue', 'add', 'remove', 'clearError'])
const isOpen = ref(false)
function selectOption(item) {
  emit('update:modelValue', item)
  emit('clearError')
  isOpen.value = false
}
function addOption() {
  isOpen.value = false
  emit('add')
}
function removeOption(item) {
  isOpen.value = false
  emit('remove', item)
}
</script>

<template>
  <div class="transaction-field transaction-select-field">
    <label>{{ label }}<b class="required-star">*</b></label>
    <button class="transaction-category-trigger" type="button" :class="{ 'is-invalid': invalid }" :aria-expanded="isOpen" @click="isOpen = !isOpen">
      <span>{{ options.find(item => item[idKey] === modelValue)?.[nameKey] || placeholder }}</span>
      <span class="transaction-select-chevron" aria-hidden="true"></span>
    </button>
    <div v-if="isOpen" class="transaction-category-menu">
      <div class="transaction-option-list">
        <div v-for="item in options" :key="item[idKey]" class="transaction-category-option">
          <button type="button" @click="selectOption(item)">{{ item[nameKey] }}</button>
          <button type="button" class="transaction-category-remove" :aria-label="'Delete ' + label.toLowerCase()" @click="removeOption(item)">×</button>
        </div>
        <p v-if="!options.length" class="transaction-option-empty">No {{ label.toLowerCase() }} available.</p>
      </div>
      <button type="button" class="transaction-category-add" @click="addOption">{{ addLabel }}</button>
    </div>
    <small v-if="error" class="transaction-field-error">{{ error }}</small>
  </div>
</template>
