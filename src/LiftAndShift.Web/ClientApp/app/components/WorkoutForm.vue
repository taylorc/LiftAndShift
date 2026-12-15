<script setup lang="ts">
import type { Lift, LiftName, WorkoutSessionInput, WorkWeightsByLift } from '~/types'

const props = defineProps<{
  liftsInWorkout: Lift[]
  workWeights: WorkWeightsByLift
  /** Plates to load per side for each lift's work weight, keyed by lift name. */
  platesByLift?: Record<LiftName, number[]>
  submitting: boolean
  submitError: string | null
}>()

const emit = defineEmits<{
  submit: [payload: WorkoutSessionInput]
  cancel: []
}>()

const workPlates = (lift: Lift) => platesLabel(props.platesByLift?.[lift.name] ?? [], lift.usesPlates)

const performedOn = ref(todayIsoDate())
const notes = ref('')
const confirmingCancel = ref(false)
const repsBySet = ref<Record<LiftName, number[]>>({})

watch(
  () => props.liftsInWorkout,
  (lifts) => {
    repsBySet.value = Object.fromEntries(
      lifts.map((lift) => [lift.name, Array.from({ length: lift.workSetCount }, () => 0)])
    )
  },
  { immediate: true }
)

const percent = computed(() => workoutProgressPercent(repsBySet.value))
const level = computed(() => progressLevel(percent.value))
const levelLabel = computed(() => ({ red: 'Just started', orange: 'In progress', green: 'Complete' })[level.value])
const levelClasses = {
  red: { bar: 'bg-red-600', text: 'text-red-700' },
  orange: { bar: 'bg-orange-500', text: 'text-orange-700' },
  green: { bar: 'bg-green-600', text: 'text-green-700' }
} as const

function cancel() {
  // Nothing is saved until the session is logged, so only ask when there's something to lose.
  if (percent.value > 0 || notes.value.trim() !== '') {
    confirmingCancel.value = true
    return
  }
  emit('cancel')
}

function submit() {
  emit('submit', {
    performedOn: performedOn.value,
    notes: notes.value.trim() || undefined,
    loggedLifts: props.liftsInWorkout.map((lift) => ({
      lift: lift.name,
      weightKg: props.workWeights[lift.name]!,
      repsPerSet: repsBySet.value[lift.name]!
    }))
  })
}
</script>

<template>
  <form class="mt-6" @submit.prevent="submit">
    <label class="flex flex-col gap-1">
      <span class="text-sm font-medium text-ink/70">Date</span>
      <input
        v-model="performedOn"
        type="date"
        required
        class="w-48 border border-ink bg-paper px-3 py-2 focus:outline-2 focus:outline-iron"
      />
    </label>

    <div
      class="sticky top-0 z-10 mt-6 border border-chalk bg-paper px-4 py-3"
      role="status"
      :data-level="level"
      data-testid="workout-progress"
    >
      <div class="flex items-center justify-between text-sm font-medium">
        <span class="flex items-center gap-2" :class="levelClasses[level].text">
          <span class="inline-block h-3 w-3 rounded-full" :class="levelClasses[level].bar" aria-hidden="true" />
          {{ levelLabel }}
        </span>
        <span :class="levelClasses[level].text">{{ Math.round(percent) }}% of reps done</span>
      </div>
      <div class="mt-2 h-2 w-full bg-chalk">
        <div class="h-2 transition-all" :class="levelClasses[level].bar" :style="{ width: `${percent}%` }" />
      </div>
    </div>

    <div v-for="lift in liftsInWorkout" :key="lift.name" class="mt-8 border-t border-chalk pt-6">
      <div class="flex items-baseline justify-between">
        <span class="font-display text-2xl font-bold">{{ formatLiftName(lift.name) }}</span>
        <span class="font-display text-2xl font-bold text-iron">{{ workWeights[lift.name] }}kg</span>
      </div>
      <p v-if="workPlates(lift)" class="text-right text-xs text-ink/50">{{ workPlates(lift) }}</p>
      <WarmUpPanel
        :lift="lift"
        :work-weight-kg="workWeights[lift.name] ?? null"
        :show-work-sets="false"
        compact
      />
      <div class="mt-4 flex flex-wrap gap-4">
        <label v-for="(_, setIndex) in repsBySet[lift.name]" :key="setIndex" class="flex flex-col gap-1">
          <span class="text-xs font-medium tracking-widest text-ink/50">SET {{ setIndex + 1 }}</span>
          <input
            v-model.number="repsBySet[lift.name]![setIndex]"
            type="number"
            inputmode="numeric"
            min="0"
            max="20"
            required
            class="w-20 border border-ink bg-paper px-3 py-2 text-center focus:outline-2 focus:outline-iron"
          />
        </label>
      </div>
    </div>

    <label class="mt-8 flex flex-col gap-1 border-t border-chalk pt-6">
      <span class="text-sm font-medium text-ink/70">Notes <span class="text-ink/40">(optional)</span></span>
      <textarea
        v-model="notes"
        rows="3"
        maxlength="2000"
        placeholder="How did it feel? Anything to remember next time?"
        class="w-full border border-ink bg-paper px-3 py-2 focus:outline-2 focus:outline-iron"
      />
    </label>

    <div class="mt-8 flex flex-wrap items-center gap-4">
      <button
        type="submit"
        :disabled="submitting"
        class="bg-iron px-6 py-3 font-medium text-paper transition-colors hover:bg-iron-dark disabled:opacity-50"
      >
        Log Session
      </button>
      <button
        v-if="!confirmingCancel"
        type="button"
        :disabled="submitting"
        class="border border-ink px-6 py-3 font-medium text-ink transition-colors hover:border-terracotta hover:text-terracotta disabled:opacity-50"
        @click="cancel"
      >
        Cancel workout
      </button>
      <div v-else class="flex flex-wrap items-center gap-3 text-sm">
        <span class="text-ink/80">Discard this workout? Nothing will be saved.</span>
        <button
          type="button"
          class="bg-terracotta px-4 py-2 font-medium text-paper hover:opacity-90"
          @click="emit('cancel')"
        >
          Yes, discard
        </button>
        <button type="button" class="px-2 py-2 text-ink/60 hover:text-ink" @click="confirmingCancel = false">
          Keep going
        </button>
      </div>
    </div>
    <p v-if="submitError" class="mt-3 text-sm text-terracotta">{{ submitError }}</p>
  </form>
</template>
