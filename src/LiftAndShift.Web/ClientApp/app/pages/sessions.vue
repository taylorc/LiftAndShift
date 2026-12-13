<script setup lang="ts">
import type { PagedResult, WorkoutSessionSummary } from '~/types'

const PER_PAGE = 20

const identity = useIdentityStore()
const api = useApi()

if (!identity.familyMemberId) {
  await navigateTo('/')
}

const sessionsUrl = `/FamilyMembers/${identity.familyMemberId}/WorkoutSessions`

const { data: firstPage, status } = await useAsyncData('workout-sessions', () =>
  api<PagedResult<WorkoutSessionSummary>>(sessionsUrl, { query: { page: 1, per_page: PER_PAGE } })
)

const sessions = ref<WorkoutSessionSummary[]>(firstPage.value?.items ?? [])
const page = ref(firstPage.value?.page ?? 1)
const totalPages = ref(firstPage.value?.totalPages ?? 0)
const loadingMore = ref(false)
const loadError = ref<string | null>(null)

watch(firstPage, (value) => {
  sessions.value = value?.items ?? []
  page.value = value?.page ?? 1
  totalPages.value = value?.totalPages ?? 0
})

async function loadMore() {
  loadError.value = null
  loadingMore.value = true
  try {
    const next = await api<PagedResult<WorkoutSessionSummary>>(sessionsUrl, {
      query: { page: page.value + 1, per_page: PER_PAGE }
    })
    sessions.value.push(...next.items)
    page.value = next.page
    totalPages.value = next.totalPages
  } catch {
    loadError.value = "Couldn't load more sessions. Try again."
  } finally {
    loadingMore.value = false
  }
}
</script>

<template>
  <div class="max-w-xl">
    <h1 class="font-display text-5xl font-black tracking-tight">Sessions</h1>
    <p class="mt-1 text-sm text-ink/60">Training as {{ identity.name }}. Every workout you've logged, newest first.</p>

    <ul v-if="sessions.length > 0" class="mt-8 border-t border-chalk">
      <li
        v-for="session in sessions"
        :key="session.id"
        class="flex items-center justify-between border-b border-l-4 border-chalk border-l-iron py-4 pl-4"
      >
        <div>
          <span class="font-display text-2xl font-bold">Workout {{ session.workout }}</span>
          <p class="text-sm text-ink/50">{{ formatDate(session.performedOn) }}</p>
          <ul class="mt-2 text-sm text-ink/80">
            <li v-for="lift in groupLoggedSets(session.loggedSets)" :key="lift.lift">
              {{ formatLiftName(lift.lift) }} {{ lift.weightKg }}kg
              <span class="text-ink/50">· {{ lift.repsPerSet.join(' / ') }}</span>
            </li>
          </ul>
          <p v-if="session.notes" class="mt-2 whitespace-pre-line text-sm italic text-ink/70">{{ session.notes }}</p>
        </div>
        <span class="text-sm tracking-widest text-ink/50">PHASE {{ session.trainingPhase }}</span>
      </li>
    </ul>

    <p v-else-if="status === 'success'" class="mt-8 border-t border-chalk pt-6 text-ink/60">
      No sessions yet. Log your first workout to start your history.
    </p>

    <div v-if="page < totalPages" class="mt-6">
      <button
        type="button"
        class="border border-ink px-4 py-2 transition-colors hover:border-iron hover:text-iron"
        :disabled="loadingMore"
        @click="loadMore"
      >
        {{ loadingMore ? 'Loading…' : 'Load more' }}
      </button>
      <p v-if="loadError" class="mt-2 text-sm text-iron">{{ loadError }}</p>
    </div>
  </div>
</template>
