<script setup lang="ts">
import type { Lift, WarmUpSet } from '~/types'

const props = withDefaults(
  defineProps<{
    lift: Lift
    workWeightKg: number | null
    /** Show the closing "Work sets" row. Off where the work weight is already on screen. */
    showWorkSets?: boolean
    /** One line per set, for embedding in a form. */
    compact?: boolean
  }>(),
  { showWorkSets: true, compact: false }
)

// Only these lifts can have extra intermediate sets added for very heavy work weights.
const LIFTS_WITH_EXTRA_STEPS = ['Squat', 'Deadlift']
const MAX_EXTRA_STEPS = 2

const api = useApi()
const identity = useIdentityStore()

const sets = ref<WarmUpSet[]>([])
const loading = ref(true)
const loadError = ref(false)
const extraSteps = ref(0)
const stepError = ref(false)

const canAddStep = computed(
  () => LIFTS_WITH_EXTRA_STEPS.includes(props.lift.name) && extraSteps.value < MAX_EXTRA_STEPS
)

async function load(steps = extraSteps.value) {
  loading.value = true
  try {
    sets.value = await api<WarmUpSet[]>(
      `/FamilyMembers/${identity.familyMemberId}/WorkWeights/${props.lift.name}/WarmUp`,
      { query: { extraSteps: steps } }
    )
    extraSteps.value = steps
  } finally {
    loading.value = false
  }
}

// Only counts the new step once the longer ladder has actually loaded.
async function addStep() {
  stepError.value = false
  try {
    await load(extraSteps.value + 1)
  } catch {
    stepError.value = true
  }
}

const setPlates = (set: WarmUpSet) => platesLabel(set.platesPerSide, props.lift.usesPlates)

onMounted(async () => {
  try {
    await load()
  } catch {
    loadError.value = true
  }
})
</script>

<template>
  <div :class="compact ? 'mt-3' : 'pb-6 pl-4 pr-2'">
    <span class="text-sm font-medium tracking-widest text-ink/50">WARM-UP</span>
    <p v-if="loading && !sets.length" class="mt-2 text-ink/60">Loading…</p>
    <p v-else-if="loadError" class="mt-2 text-sm text-terracotta">Couldn't load the warm-up. Try again later.</p>
    <p v-else-if="!sets.length" class="mt-2 text-sm text-ink/60">No warm-up sets for this weight.</p>
    <ol v-else class="mt-2 divide-y divide-chalk">
      <template v-if="compact">
        <li v-for="(set, index) in sets" :key="index" class="flex items-baseline gap-3 py-1.5">
          <span class="text-sm text-ink/50">Set {{ index + 1 }}</span>
          <span class="ml-auto text-xs text-ink/50">{{ setPlates(set) }}</span>
          <span class="font-display text-lg font-bold"
            >{{ set.weightKg }}kg
            <span class="text-sm font-normal text-ink/50"
              >× {{ set.reps }}<template v-if="set.sets > 1"> × {{ set.sets }}</template></span
            ></span
          >
        </li>
      </template>
      <template v-else>
        <li v-for="(set, index) in sets" :key="index" class="py-2">
          <div class="flex items-baseline justify-between">
            <span class="text-sm text-ink/50">Set {{ index + 1 }}</span>
            <span class="font-display text-xl font-bold"
              >{{ set.weightKg }}kg
              <span class="text-sm font-normal text-ink/50"
                >× {{ set.reps }}<template v-if="set.sets > 1"> × {{ set.sets }}</template></span
              ></span
            >
          </div>
          <p v-if="setPlates(set)" class="text-right text-xs text-ink/50">{{ setPlates(set) }}</p>
        </li>
      </template>
      <li v-if="showWorkSets" class="flex items-baseline justify-between py-2">
        <span class="text-sm text-ink/50">Work sets</span>
        <span class="font-display text-xl font-bold text-iron">{{ workWeightKg }}kg</span>
      </li>
    </ol>
    <button
      v-if="canAddStep && !loading && !loadError"
      type="button"
      class="mt-3 border border-chalk px-3 py-1 text-sm text-ink/70 transition-colors hover:border-iron hover:text-iron"
      @click="addStep"
    >
      Add step
    </button>
    <p v-if="stepError" class="mt-2 text-sm text-terracotta">Couldn't add a step. Try again.</p>
  </div>
</template>
