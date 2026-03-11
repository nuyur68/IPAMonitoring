<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from "vue";

interface SelectOption {
  value: string;
  label: string;
}

const props = withDefaults(defineProps<{
  modelValue: string | string[] | null | undefined;
  options: SelectOption[];
  placeholder?: string;
  searchPlaceholder?: string;
  emptyMessage?: string;
  emptyLabel?: string;
  multiple?: boolean;
  nullable?: boolean;
  disabled?: boolean;
}>(), {
  placeholder: "Выберите значение",
  searchPlaceholder: "Поиск",
  emptyMessage: "Ничего не найдено",
  emptyLabel: "Без значения",
  multiple: false,
  nullable: false,
  disabled: false
});

const emit = defineEmits<{
  "update:modelValue": [value: string | string[] | null];
}>();

const rootRef = ref<HTMLElement | null>(null);
const open = ref(false);
const query = ref("");

const optionMap = computed(() => {
  const map = new Map<string, string>();
  for (const option of props.options) {
    map.set(option.value, option.label);
  }

  return map;
});

const normalizedMultiValue = computed<string[]>(() => {
  if (!props.multiple) {
    return [];
  }

  return Array.isArray(props.modelValue)
    ? props.modelValue.filter((item): item is string => typeof item === "string" && item.length > 0)
    : [];
});

const normalizedSingleValue = computed<string | null>(() => {
  if (props.multiple) {
    return null;
  }

  if (typeof props.modelValue === "string" && props.modelValue.length > 0) {
    return props.modelValue;
  }

  return null;
});

const filteredOptions = computed(() => {
  const normalizedQuery = query.value.trim().toLowerCase();
  if (!normalizedQuery) {
    return props.options;
  }

  return props.options.filter((option) => {
    return option.label.toLowerCase().includes(normalizedQuery) || option.value.toLowerCase().includes(normalizedQuery);
  });
});

const selectedText = computed(() => {
  if (props.multiple) {
    const selected = normalizedMultiValue.value;
    if (!selected.length) {
      return props.placeholder;
    }

    const labels = selected.map((value) => optionMap.value.get(value) ?? value);
    if (labels.length <= 2) {
      return labels.join(", ");
    }

    return `${labels.slice(0, 2).join(", ")} +${labels.length - 2}`;
  }

  const value = normalizedSingleValue.value;
  if (!value) {
    return props.placeholder;
  }

  return optionMap.value.get(value) ?? value;
});

const hasValue = computed(() => {
  if (props.multiple) {
    return normalizedMultiValue.value.length > 0;
  }

  return normalizedSingleValue.value !== null;
});

function toggleOpen() {
  if (props.disabled) {
    return;
  }

  open.value = !open.value;
}

function close() {
  open.value = false;
}

function clearSingleValue() {
  emit("update:modelValue", null);
  close();
}

function selectSingleValue(value: string) {
  emit("update:modelValue", value);
  close();
}

function toggleMultiValue(value: string) {
  const current = new Set(normalizedMultiValue.value);

  if (current.has(value)) {
    current.delete(value);
  } else {
    current.add(value);
  }

  emit("update:modelValue", Array.from(current));
}

function isSelected(value: string): boolean {
  if (props.multiple) {
    return normalizedMultiValue.value.includes(value);
  }

  return normalizedSingleValue.value === value;
}

function onDocumentPointerDown(event: PointerEvent) {
  if (!open.value || !rootRef.value) {
    return;
  }

  if (event.target instanceof Node && !rootRef.value.contains(event.target)) {
    close();
  }
}

watch(open, (value) => {
  if (!value) {
    query.value = "";
  }
});

onMounted(() => {
  document.addEventListener("pointerdown", onDocumentPointerDown);
});

onBeforeUnmount(() => {
  document.removeEventListener("pointerdown", onDocumentPointerDown);
});
</script>

<template>
  <div ref="rootRef" class="searchable-select" :class="{ open, disabled }">
    <button type="button" class="select-trigger" :disabled="disabled" @click="toggleOpen">
      <span class="selected-text" :class="{ placeholder: !hasValue }">
        {{ selectedText }}
      </span>
      <span class="chevron">{{ open ? "▴" : "▾" }}</span>
    </button>

    <div v-if="open" class="dropdown">
      <input
        v-model="query"
        type="search"
        class="dropdown-search"
        :placeholder="searchPlaceholder"
      />

      <div class="options">
        <button
          v-if="nullable && !multiple"
          type="button"
          class="option"
          :class="{ selected: !hasValue }"
          @click="clearSingleValue"
        >
          {{ emptyLabel }}
        </button>

        <template v-if="filteredOptions.length">
          <button
            v-for="option in filteredOptions"
            :key="option.value"
            type="button"
            class="option"
            :class="{ selected: isSelected(option.value) }"
            @click="multiple ? toggleMultiValue(option.value) : selectSingleValue(option.value)"
          >
            <input
              v-if="multiple"
              :checked="isSelected(option.value)"
              type="checkbox"
              tabindex="-1"
              aria-hidden="true"
            />
            <span>{{ option.label }}</span>
          </button>
        </template>

        <p v-else class="empty">{{ emptyMessage }}</p>
      </div>
    </div>
  </div>
</template>

<style scoped>
.searchable-select {
  position: relative;
  min-width: 0;
}

.select-trigger {
  width: 100%;
  min-width: 0;
  border: 1px solid rgba(255, 255, 255, 0.14);
  border-radius: 0.65rem;
  background: rgba(8, 24, 42, 0.96);
  color: var(--text-main);
  padding: 0.56rem 0.66rem;
  font: inherit;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.55rem;
  cursor: pointer;
}

.selected-text {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.selected-text.placeholder {
  color: var(--text-subtle);
}

.chevron {
  flex: 0 0 auto;
  color: var(--text-subtle);
}

.searchable-select.open .select-trigger {
  border-color: rgba(6, 182, 212, 0.55);
  box-shadow: 0 0 0 2px rgba(6, 182, 212, 0.18);
}

.searchable-select.disabled .select-trigger {
  opacity: 0.6;
  cursor: not-allowed;
}

.dropdown {
  position: absolute;
  z-index: 50;
  left: 0;
  right: 0;
  top: calc(100% + 0.35rem);
  border: 1px solid rgba(103, 232, 249, 0.22);
  border-radius: 0.72rem;
  background: linear-gradient(180deg, rgba(7, 22, 40, 0.98), rgba(5, 13, 24, 0.99));
  box-shadow: 0 18px 36px rgba(2, 8, 16, 0.48);
  padding: 0.45rem;
  display: grid;
  gap: 0.42rem;
}

.dropdown-search {
  width: 100%;
  border: 1px solid rgba(255, 255, 255, 0.16);
  border-radius: 0.62rem;
  background: rgba(8, 24, 42, 0.96);
  color: var(--text-main);
  padding: 0.5rem 0.62rem;
  font: inherit;
}

.dropdown-search:focus {
  outline: none;
  border-color: rgba(6, 182, 212, 0.55);
  box-shadow: 0 0 0 2px rgba(6, 182, 212, 0.15);
}

.options {
  max-height: 220px;
  overflow: auto;
  display: grid;
  gap: 0.25rem;
}

.option {
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 0.58rem;
  background: rgba(255, 255, 255, 0.02);
  color: var(--text-main);
  padding: 0.45rem 0.55rem;
  text-align: left;
  font: inherit;
  cursor: pointer;
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.option input[type="checkbox"] {
  margin: 0;
  inline-size: 0.95rem;
  block-size: 0.95rem;
}

.option:hover {
  border-color: rgba(6, 182, 212, 0.3);
  background: rgba(6, 182, 212, 0.12);
}

.option.selected {
  border-color: rgba(34, 211, 238, 0.48);
  background: rgba(34, 211, 238, 0.18);
}

.empty {
  margin: 0;
  padding: 0.45rem 0.32rem;
  color: var(--text-subtle);
  font-size: 0.88rem;
}
</style>
