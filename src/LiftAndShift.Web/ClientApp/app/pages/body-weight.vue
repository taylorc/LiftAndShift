<script setup lang="ts">
import type { BodyMetric } from '~/types'

type BodyWeightPayload = { recordedOn: string; bodyWeightKg: number }

const identity = useIdentityStore()
const api = useApi()

if (!identity.familyMemberId) {
  await navigateTo('/')
}

const bodyMetricsRoute = `/FamilyMembers/${identity.familyMemberId}/BodyMetrics`

const {
  data: entries,
  refresh,
  status
} = await useAsyncData('body-metrics', () => api<{ items: BodyMetric[] }>(bodyMetricsRoute))

const logError = ref<string | null>(null)
const logging = ref(false)

async function logBodyWeight(payload: BodyWeightPayload) {
  logError.value = null
  logging.value = true
  try {
    await api(bodyMetricsRoute, { method: 'POST', body: payload })
    await refresh()
  } catch {
    logError.value = 'Could not log that entry. Check the weight and try again.'
  } finally {
    logging.value = false
  }
}

const editingId = ref<number | null>(null)
const editError = ref<string | null>(null)
const saving = ref(false)

function startEditing(id: number) {
  editError.value = null
  editingId.value = id
}

function stopEditing() {
  editError.value = null
  editingId.value = null
}

async function correctBodyWeight(id: number, payload: BodyWeightPayload) {
  editError.value = null
  saving.value = true
  try {
    await api(`${bodyMetricsRoute}/${id}`, { method: 'PUT', body: payload })
    await refresh()
    editingId.value = null
  } catch {
    editError.value = 'Could not save that correction. Check the weight and try again.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="max-w-xl">
    <h1 class="font-display text-5xl font-black tracking-tight">Bodyweight</h1>
    <p class="mt-1 text-sm text-ink/60">
      Training as {{ identity.name }}. Step on the scale, write it down.
    </p>

    <BodyWeightForm class="mt-8" :submitting="logging" :error="logError" @submit="logBodyWeight" />

    <ul v-if="(entries?.items.length ?? 0) > 0" class="mt-10 border-t border-chalk">
      <li
        v-for="entry in entries?.items"
        :key="entry.id"
        class="border-b border-l-4 border-chalk border-l-iron py-4 pl-4"
      >
        <BodyWeightForm
          v-if="editingId === entry.id"
          :initial="{ recordedOn: entry.recordedOn, bodyWeightKg: entry.bodyWeightKg }"
          submit-label="Save"
          :submitting="saving"
          :error="editError"
          @submit="correctBodyWeight(entry.id, $event)"
          @cancel="stopEditing"
        />

        <div v-else class="flex items-center justify-between gap-4">
          <span class="text-ink/70">{{ formatDate(entry.recordedOn) }}</span>
          <span class="flex items-center gap-4">
            <span class="font-display text-3xl font-black text-iron"
              >{{ entry.bodyWeightKg }}kg</span
            >
            <button
              type="button"
              class="text-sm font-medium text-ink/60 underline hover:text-iron"
              :aria-label="`Edit entry for ${formatDate(entry.recordedOn)}`"
              @click="startEditing(entry.id)"
            >
              Edit
            </button>
          </span>
        </div>
      </li>
    </ul>

    <p v-else-if="status === 'success'" class="mt-10 border-t border-chalk pt-6 text-ink/60">
      No entries yet. Log your first weigh-in above.
    </p>
  </div>
</template>
