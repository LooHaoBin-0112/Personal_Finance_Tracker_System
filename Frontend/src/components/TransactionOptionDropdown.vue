<script setup>
import { computed, inject, ref } from 'vue'

// Share one open-menu key across dropdown instances so only one selector can be expanded at a time.
let dropdownSequence = 0

const props = defineProps({
  label: { type: String, required: true },
  modelValue: { type: String, default: '' },
  options: { type: Array, default: () => [] },
  idKey: { type: String, required: true },
  nameKey: { type: String, required: true },
  placeholder: { type: String, required: true },
  addLabel: { type: String, default: '' },
  invalid: { type: Boolean, default: false },
  error: { type: String, default: '' },
  filterMode: { type: Boolean, default: false },
  allLabel: { type: String, default: 'All' },
})
const emit = defineEmits(['update:modelValue', 'add', 'remove', 'clearError'])
const sharedOpenKey = inject('financeOpenDropdown', null)
const instanceKey = `finance-dropdown-${++dropdownSequence}`
const localOpen = ref(false)
const isOpen = computed(() => sharedOpenKey ? sharedOpenKey.value === instanceKey : localOpen.value)
// Open this menu and automatically collapse any other custom dropdown in the same finance view.
function toggleMenu() {
  if (sharedOpenKey) sharedOpenKey.value = isOpen.value ? '' : instanceKey
  else localOpen.value = !localOpen.value
}
// Close this menu after selection, creation, removal, or choosing the All option.
function closeMenu() {
  if (sharedOpenKey && sharedOpenKey.value === instanceKey) sharedOpenKey.value = ''
  localOpen.value = false
}
// Emit the selected option to the parent form and clear its validation message.
function selectOption(item) {
  emit('update:modelValue', item[props.idKey])
  emit('clearError')
  closeMenu()
}
// Reset a filter dropdown to its All state.
function selectAll() {
  emit('update:modelValue', 'All')
  closeMenu()
}
// Close the selector before opening the related inline creation form.
function addOption() {
  closeMenu()
  emit('add')
}
// Close the selector before asking the parent to remove the selected option.
function removeOption(item) {
  closeMenu()
  emit('remove', item)
}
</script>

<template>
  <div v-if="props.filterMode" class="transaction-table-filter-dropdown">
    <button class="transaction-category-trigger transaction-table-filter-trigger" type="button" :aria-expanded="isOpen" @click="toggleMenu">
      <span>{{ props.options.find(item => item[props.idKey] === props.modelValue)?.[props.nameKey] || props.allLabel }}</span>
      <span class="transaction-select-chevron" aria-hidden="true"></span>
    </button>
    <div v-if="isOpen" class="transaction-category-menu transaction-table-filter-menu">
      <div class="transaction-option-list">
        <div class="transaction-category-option">
          <button type="button" @click="selectAll">{{ props.allLabel }}</button>
        </div>
        <div v-for="item in props.options" :key="item[props.idKey]" class="transaction-category-option">
          <button type="button" @click="selectOption(item)">{{ item[props.nameKey] }}</button>
          <button type="button" class="transaction-category-remove" :aria-label="'Delete ' + props.label.toLowerCase()" @click="removeOption(item)">×</button>
        </div>
        <p v-if="!props.options.length" class="transaction-option-empty">{{ props.label === 'Payment Method' ? 'No payment methods.' : `No ${props.label.toLowerCase()}s.` }}</p>
      </div>
    </div>
  </div>
  <div v-else class="transaction-field transaction-select-field">
    <label>{{ props.label }}<b class="required-star">*</b></label>
    <button class="transaction-category-trigger" type="button" :class="{ 'is-invalid': props.invalid }" :aria-expanded="isOpen" @click="toggleMenu">
      <span>{{ props.options.find(item => item[props.idKey] === props.modelValue)?.[props.nameKey] || props.placeholder }}</span>
      <span class="transaction-select-chevron" aria-hidden="true"></span>
    </button>
    <div v-if="isOpen" class="transaction-category-menu">
      <div class="transaction-option-list">
        <div v-for="item in props.options" :key="item[props.idKey]" class="transaction-category-option">
          <button type="button" @click="selectOption(item)">{{ item[props.nameKey] }}</button>
          <button type="button" class="transaction-category-remove" :aria-label="'Delete ' + props.label.toLowerCase()" @click="removeOption(item)">×</button>
        </div>
        <p v-if="!props.options.length" class="transaction-option-empty">{{ props.label === "Payment Method" ? "No payment methods." : `No ${props.label.toLowerCase()}s.` }}</p>
      </div>
      <button type="button" class="transaction-category-add" @click="addOption">{{ props.addLabel }}</button>
    </div>
    <small v-if="props.error" class="transaction-field-error">{{ props.error }}</small>
  </div>
</template>
