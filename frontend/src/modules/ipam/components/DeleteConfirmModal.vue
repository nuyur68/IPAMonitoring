<script setup lang="ts">
defineProps<{
  open: boolean;
  title: string;
  loading?: boolean;
}>();

const emit = defineEmits<{
  close: [];
  confirm: [];
}>();
</script>

<template>
  <div v-if="open" class="modal-backdrop" @click.self="emit('close')">
    <div class="modal">
      <h4>Подтверждение удаления</h4>
      <p class="confirm-text">{{ title }}</p>

      <div class="modal-actions">
        <button type="button" class="ghost" @click="emit('close')">Отмена</button>
        <button type="button" class="danger" :disabled="loading" @click="emit('confirm')">
          {{ loading ? "Удаление..." : "Удалить" }}
        </button>
      </div>
    </div>
  </div>
</template>

<style scoped>
.modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 111;
  background: rgba(2, 8, 16, 0.76);
  display: grid;
  place-items: center;
  padding: 0.8rem;
}

.modal {
  width: min(460px, 100%);
  border: 1px solid rgba(103, 232, 249, 0.2);
  border-radius: 0.9rem;
  background: linear-gradient(150deg, rgba(7, 22, 40, 0.96), rgba(5, 13, 24, 0.98));
  padding: 0.9rem;
}

.modal h4 {
  margin-top: 0;
}

.confirm-text {
  margin: 0;
  color: var(--text-subtle);
}

.modal-actions {
  margin-top: 0.8rem;
  display: flex;
  justify-content: flex-end;
  gap: 0.45rem;
}

.modal-actions button {
  border: 1px solid rgba(6, 182, 212, 0.34);
  border-radius: 0.65rem;
  background: rgba(6, 182, 212, 0.16);
  color: var(--text-main);
  padding: 0.52rem 0.8rem;
  cursor: pointer;
}

.modal-actions button.ghost {
  border-color: rgba(255, 255, 255, 0.18);
  background: rgba(255, 255, 255, 0.03);
}

.modal-actions button.danger {
  background: rgba(239, 68, 68, 0.14);
  border-color: rgba(239, 68, 68, 0.2);
}

.modal-actions button:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}
</style>

