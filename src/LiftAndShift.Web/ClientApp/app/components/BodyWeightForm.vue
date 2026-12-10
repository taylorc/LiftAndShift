<script setup lang="ts">
type BodyWeightPayload = { recordedOn: string; bodyWeightKg: number }

// With `initial`, the form edits an existing entry: it starts prefilled, keeps its values after
// submitting, and offers Cancel. Without it, the form logs a new entry and clears the weight after.
const props = withDefaults(
  defineProps<{
    submitting: boolean
    error: string | null
    initial?: BodyWeightPayload
    submitLabel?: string
  }>(),
  { initial: undefined, submitLabel: 'Log' }
)
const emit = defineEmits<{ submit: [payload: BodyWeightPayload]; cancel: [] }>()

const recordedOn = ref(props.initial?.recordedOn ?? todayIsoDate())
const bodyWeightKg = ref<number | null>(props.initial?.bodyWeightKg ?? null)

function submit() {
  if (bodyWeightKg.value === null) return
  emit('submit', { recordedOn: recordedOn.value, bodyWeightKg: bodyWeightKg.value })
  if (!props.initial) bodyWeightKg.value = null
}
</script>

<template>
  <div>
    <form class="flex flex-col gap-4 sm:flex-row sm:items-end" @submit.prevent="submit">
      <label class="flex flex-col gap-1">
        <span class="text-sm font-medium text-ink/70">Date</span>
        <input
          v-model="recordedOn"
          type="date"
          required
          class="border border-ink bg-paper px-3 py-2 focus:outline-2 focus:outline-iron"
        />
      </label>

      <label class="flex flex-1 flex-col gap-1">
        <span class="text-sm font-medium text-ink/70">Bodyweight (kg)</span>
        <input
          v-model.number="bodyWeightKg"
          type="number"
          inputmode="decimal"
          min="0.1"
          step="0.1"
          required
          class="border border-ink bg-paper px-3 py-2 focus:outline-2 focus:outline-iron"
        />
      </label>

      <button
        type="submit"
        :disabled="submitting"
        class="bg-iron px-6 py-2 font-medium text-paper transition-colors hover:bg-iron-dark disabled:opacity-50"
      >
        {{ submitLabel }}
      </button>

      <button
        v-if="initial"
        type="button"
        :disabled="submitting"
        class="border border-ink px-6 py-2 font-medium transition-colors hover:bg-chalk disabled:opacity-50"
        @click="emit('cancel')"
      >
        Cancel
      </button>
    </form>

    <p v-if="error" class="mt-3 text-sm text-terracotta">{{ error }}</p>
  </div>
</template>
