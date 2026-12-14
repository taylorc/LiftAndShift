# Feature Spec: Starting Strength Warm-up Calculator

| Field | Value |
|---|---|
| Feature ID | LS-WARMUP-001 |
| Product | LiftAndShift |
| Status | Implemented (unit + frontend tests passing; functional tests need Docker) |
| Stack | .NET / C# backend (Core domain + FastEndpoints API), Nuxt / Vue 3 frontend |
| Date | 2026-12-14 |

---

## 1. Overview

Replace the existing fixed-percentage warm-up (`WorkWeight.CalculateWarmUpSets()`: opening weight, then 40/60/80% of Work Weight) with a Starting Strength style **warm-up ladder**:

- start with the empty bar (or 70 kg for Deadlift)
- make a few evenly spaced jumps up to about 90% of the Work Weight
- lower the reps as the load rises
- show the plates to load on each side of the bar

The calculator is a **pure, deterministic function**: the same inputs always give the same ladder, so every rule below is testable.

Warm-ups are **always recalculated** from the stored Work Weight and are never persisted.

### Scope decisions (from the design review)

| Decision | Outcome |
|---|---|
| Relationship to existing warm-up | New calculator **replaces** `CalculateWarmUpSets()`. Existing GET route and `WarmUpPanel.vue` are kept and rewired. |
| Units | **kg only.** Keep `WeightKg`. lb support is a later feature. |
| Lifts | Squat, BenchPress, Press, Deadlift, Row, LatPulldown. **Power Clean dropped** (not in the Programme). Row and LatPulldown use the **Bench** parameters. |
| Per-lift parameters | Fixed constants on the `Lift` smart enum, not a config file. |
| Equipment | **One fixed profile**, no per-user settings. |
| API | Existing `GET` route only. **No `POST`**, no live-preview composable. |
| Ticking and volume | **Dropped.** No volume concept exists; warm-ups are not stored. |
| Heavy lifts | Default cap of 4 intermediate sets; the user can **add up to 2 extra steps** per view (ephemeral). |

### Non-goals (v1)

- lb, or any unit other than kg
- User-configurable bar, plates or deadlift start load
- Limited plate inventory (assume unlimited pairs of each plate)
- Rest timers, general warm-up or mobility prescriptions
- Fatigue/RPE-based adjustment
- Storing warm-ups, ticking them off, or any volume rule
- Previewing a warm-up for a weight other than the stored Work Weight

---

## 2. Glossary

Terms to add to `CONTEXT.md`: **Warm-up**, **Warm-up ladder**.

| Term | Meaning |
|---|---|
| Work Weight (W) | The family member's current load for the lift's work sets (existing term) |
| Warm-up ladder | The ordered warm-up sets leading up to, but not including, the Work Weight |
| Start set | First set of the ladder: empty bar, or 70 kg for Deadlift |
| Intermediate set | A warm-up set between the start set and the work sets |
| Top target (T) | `0.9 × W`, the target load of the last intermediate set |
| Jump size (J) | Per-lift maximum preferred gap between sets |
| Warm-up rounding (Iw) | Intermediate loads round to the nearest multiple of **5 kg** (fixed) |
| n | Number of intermediate sets: 1–4 by default, up to 6 with extra steps |

---

## 3. Requirements (EARS format)

### 3.1 Ladder generation

- **R1.** When a ladder is requested for a lift with Work Weight W, the system shall return a start set followed by up to n intermediate sets.
- **R2.** For every lift except Deadlift, the start set shall be the **bar weight (20 kg) for 2 sets of 5**.
- **R3.** For Deadlift, the start set shall be **70 kg for 1 set of 5**.
- **R4.** If the Deadlift W is less than or equal to 70 kg, the start set shall instead be the bar weight (20 kg) for 1 set of 5.
- **R5.** The system shall calculate the number of intermediate sets as `n = clamp(ceil((T − S) / J), 1, 4)`, where S is the start load, then add any extra steps (R14): `n = min(n + extraSteps, 6)`.
- **R6.** The raw load of intermediate set k (k = 1..n) shall be `S + (T − S) × k / n`.
- **R7.** Each intermediate load shall be rounded to the nearest multiple of 5 kg, rounding half away from zero. Start-set loads are not rounded.
- **R8.** *(Changed.)* After rounding, the system shall **drop duplicates and out-of-range sets first**: remove any set whose rounded load is less than or equal to the previous kept set's load, or greater than or equal to W. It shall then assign reps by the **number of surviving** intermediate sets, so a ladder never starts or ends on a gap:

  | Survivors | Reps (in order) |
  |---|---|
  | 1 | 5 |
  | 2 | 5, 3 |
  | 3 | 5, 3, 2 |
  | 4 | 5, 3, 2, 1 |
  | 5 | 5, 3, 2, 1, 1 |
  | 6 | 5, 3, 2, 1, 1, 1 |

- **R9.** If W is less than or equal to the bar weight (20 kg), the system shall return no warm-up sets.
- **R10.** The system shall return the same output for the same inputs (no randomness, no reliance on time or locale).

### 3.2 Equipment

- **R11.** The system shall use one fixed equipment profile: **20 kg bar; plates 25, 20, 15, 10, 5, 2.5, 1.25 kg** (unlimited pairs).
- **R12.** For every set of a lift that uses plates, the system shall return the plates to load **per side**, chosen greedily from heaviest to lightest.
- **R13.** Every warm-up load of a lift that uses plates shall be loadable with the fixed profile. This is a **domain invariant** (all loads are multiples of 5 kg or the 20 / 70 kg start loads), enforced by a test, not a user-facing error. LatPulldown does not use plates: its sets return an empty plate list and are not checked.

### 3.3 Extra steps

- **R14.** The system shall accept an optional `extraSteps` value from 0 to 2 (default 0). The default cap of 4 intermediate sets is raised by that many, to a ceiling of 6, and the ladder is re-spaced evenly across the larger n (R5, R6).
- **R15.** If `extraSteps` is outside 0–2, the API shall return 400 with a field-level error.
- **R16.** Extra steps are **per view and ephemeral**. Nothing is stored; a reload returns the default ladder.

### 3.4 Validation

- **R17.** *(Changed.)* The Work Weight is **not** required to be a multiple of 2.5 kg. Existing deload logic floors to whole kg (e.g. 140 → 126 kg), so stored weights can be any positive value. Warm-up loads are unaffected: they are always multiples of 5 kg. W must be positive.

### 3.5 Presentation

- **R18.** `WarmUpPanel.vue` shall show each set as `kg × reps × sets` with the plates per side (e.g. `25 + 25 + 2.5 / side`; "empty bar" when the list is empty and the lift uses plates; nothing for LatPulldown).
- **R19.** For **Squat and Deadlift only**, the panel shall show an "Add step" control that re-requests the ladder with `extraSteps` 1, then 2, then hides the control.

---

## 4. Design

### 4.1 Per-lift parameters (constants on `Lift`)

Start load reuses the existing `Lift.OpeningWeightKg` (20 for all, 70 for Deadlift).

| Lift | Start load | Start sets × reps | J (kg) | Uses plates |
|---|---|---|---|---|
| Squat | 20 | 2 × 5 | 25 | yes |
| BenchPress | 20 | 2 × 5 | 15 | yes |
| Press | 20 | 2 × 5 | 10 | yes |
| Deadlift | 70 (R4: 20 if W ≤ 70) | 1 × 5 | 30 | yes |
| Row | 20 | 2 × 5 | 15 (Bench) | yes |
| LatPulldown | 20 | 2 × 5 | 15 (Bench) | no (stack) |

New `Lift` properties: `WarmUpJumpKg`, `WarmUpStartSets`, `UsesPlates`.

### 4.2 Equipment constants

Bar 20 kg. Plates 25, 20, 15, 10, 5, 2.5, 1.25 kg. Warm-up rounding 5 kg. Held as constants in Core (an `Equipment` static class or similar).

### 4.3 Algorithm (reference pseudocode)

```
function BuildLadder(lift, W, extraSteps):
    require W > 0                                        // R17
    if W <= BAR: return []                               // R9

    (S, startSets) = lift == Deadlift && W <= 70
                       ? (BAR, 1)                        // R4
                       : (lift.OpeningWeightKg, lift.WarmUpStartSets)   // R2, R3
    ladder = [ Set(S, reps: 5, sets: startSets) ]

    T = 0.9 * W
    n = clamp(ceil((T - S) / lift.WarmUpJumpKg), 1, 4)   // R5
    n = min(n + extraSteps, 6)

    loads = []
    for k in 1..n:
        load = RoundToNearest(S + (T - S) * k / n, 5)    // R6, R7
        prev = loads.last ?? S
        if load <= prev or load >= W: continue           // R8: drop first
        loads.add(load)

    reps = RepTable[loads.count]                         // R8: reps by survivors
    for i, load in loads: ladder.add(Set(load, reps[i], sets: 1))

    if lift.UsesPlates: for set in ladder: set.platesPerSide = PlatesPerSide(set.load)   // R12
    return ladder
```

Use `decimal` (never `double`) for all load arithmetic, with `MidpointRounding.AwayFromZero`.

### 4.4 Backend (.NET)

- **Domain (`LiftAndShift.Core`):** `WarmUpCalculator`, a pure static service with no I/O.
  - Inputs: `Lift`, `WeightKg workWeight`, `int extraSteps`.
  - Output: `IReadOnlyList<WarmUpSet>`.
- **`WarmUpSet`** (existing, in `WorkWeightAggregate`): extend from `(WeightKg, Reps)` to `(WeightKg, Reps, Sets, PlatesPerSide)`.
- **`WorkWeight.CalculateWarmUpSets(int extraSteps = 0)`** now delegates to the calculator. The old percentage helpers and the `PercentageOfWorkWeight` rule used only by the ladder are removed (deload keeps its own rounding).
- **Use case:** `GetWarmUpSetsQuery` gains `ExtraSteps`; the handler passes it through.
- **API:** the existing `GET /FamilyMembers/{FamilyMemberId}/WorkWeights/{Lift}/WarmUp`, with an optional query parameter `extraSteps` (0–2, validated in `GetWarmUpSetsValidator`). 404 when the lift is not yet Ramped (unchanged).
- **Response:** `WarmUpSetRecord` is updated in place:

```json
// GET .../WorkWeights/Squat/WarmUp   (Work Weight 140)
[
  { "weightKg": 20,  "reps": 5, "sets": 2, "platesPerSide": [] },
  { "weightKg": 45,  "reps": 5, "sets": 1, "platesPerSide": [10, 2.5] },
  { "weightKg": 75,  "reps": 3, "sets": 1, "platesPerSide": [25, 2.5] },
  { "weightKg": 100, "reps": 2, "sets": 1, "platesPerSide": [25, 15] },
  { "weightKg": 125, "reps": 1, "sets": 1, "platesPerSide": [25, 25, 2.5] }
]
```

### 4.5 Frontend (Nuxt / Vue 3)

- Update the `WarmUpSet` type in `types/index.ts` (`sets`, `platesPerSide`), and expose `usesPlates` on the Lifts API (`LiftRecord`) so the panel can tell "empty bar" from "no plates".
- `WarmUpPanel.vue` renders R18 and the R19 "Add step" control (re-fetching with `?extraSteps=`). The existing "work sets" row stays.
- No new composable, no debounce, no checkboxes.

---

## 5. Acceptance tests (golden cases)

All results use the fixed equipment. Each line is the **ladder** as `load×reps×sets`.

| # | Lift | W | Ladder | Covers |
|---|---|---|---|---|
| G1 | Squat | 140 | 20×5×2, 45×5, 75×3, 100×2, 125×1 | R5–R8, n capped at 4 |
| G2 | Squat | 60 | 20×5×2, 35×5, 55×3 | n = 2 |
| G3 | BenchPress | 80 | 20×5×2, 35×5, 45×3, 60×2, 70×1 | Bench J |
| G4 | Press | 50 | 20×5×2, 30×5, 35×3, 45×2 | Press J, n = 3 |
| G5 | Deadlift | 160 | 70×5×1, 95×5, 120×3, 145×2 | R3 |
| G6 | Deadlift | 50 | 20×5×1, 45×5 | R4 |
| G8 | Press | 22.5 | 20×5×2 | R8: rounded 20 dropped as ≤ previous |
| G9 | Press | 20 | *(empty ladder)* | R9 |
| G11 | Row | 80 | 20×5×2, 35×5, 45×3, 60×2, 70×1 | Row uses Bench J |
| G12 | LatPulldown | 60 | 20×5×2, 30×5, 45×3, 55×2 (no plates) | LatPulldown, `UsesPlates` = false |
| G13 | Squat | 140, extraSteps 1 | 20×5×2, 40×5, 60×3, 85×2, 105×1, 125×1 | R14, reps for n = 5 |
| G14 | Squat | 140, extraSteps 2 | 20×5×2, 40×5, 55×3, 75×2, 90×1, 110×1, 125×1 | R14, reps for n = 6 |
| G15 | Squat | 126 | 20×5×2, 45×5, 65×3, 90×2, 115×1 (no error) | R17: non-multiple-of-2.5 Work Weight accepted |

G7 (Power Clean) and G10 (lb) from the original draft are removed with their scope.

**Plate breakdown checks (per side):**

| Load | Expected per side |
|---|---|
| 20 | none (empty bar) |
| 70 | 25 |
| 45 | 10, 2.5 |
| 75 | 25, 2.5 |
| 100 | 25, 15 |
| 125 | 25, 25, 2.5 |
| 145 | 25, 25, 10, 2.5 |

**Validation checks:**

| Input | Expected result |
|---|---|
| `extraSteps = 3` or `-1` | 400 with a field-level error (R15) |
| Lift not yet Ramped | 404 (unchanged) |
| Unknown lift | 400 (unchanged) |

**Property-based tests (FsCheck, added to `UnitTests` if not already referenced)** over random valid W, lift and extraSteps, checking that:

- loads strictly increase
- every load is below W
- every intermediate load is a multiple of 5 kg
- there are between 0 and 6 intermediate sets, and never more than `min(4 + extraSteps, 6)`
- reps are non-increasing and follow the R8 table for the surviving count
- every load of a plate-using lift is loadable with the fixed plates (R13)
- the output is identical when called twice with the same inputs

---

## 6. Implementation tasks

1. [x] Add `WarmUpJumpKg`, `WarmUpStartSets`, `UsesPlates` to `Lift` (§4.1)
2. [x] Add the fixed equipment constants and the greedy `PlatesPerSide` helper (§4.2, R12)
3. [x] Extend `WarmUpSet` with `Sets` and `PlatesPerSide`
4. [x] Implement `WarmUpCalculator.BuildLadder` (§4.3) and make `WorkWeight.CalculateWarmUpSets(extraSteps)` delegate to it
5. [x] Unit tests G1–G6, G8, G9, G11–G15, plate checks, loadability invariant
6. [x] Property-based tests (§5)
7. [x] `extraSteps` on `GetWarmUpSetsQuery`, handler, request, validator; update `WarmUpSetRecord` and the endpoint summary and examples
8. [x] Update the existing `GetWarmUpSets` handler and `WarmUpApiEndpoints` functional tests
9. [x] Update the `WarmUpSet` type and `WarmUpPanel.vue` (R18, R19)
10. [x] Add Warm-up and Warm-up ladder to `CONTEXT.md`; reword the Ramp entry's "Avoid: Warm-up" note

---

## 7. Resolved questions (from the original draft)

1. **Deadlift start load per user?** No. Fixed at 70 kg.
2. **n above 4 for very heavy lifts?** Default cap stays 4. The user can add up to 2 extra steps on Squat and Deadlift (R14, R19).
3. **Store warm-ups as performed sets?** No. Always recalculated.
4. **Power clean rep cap?** Moot: Power Clean is out of scope.

## 8. Assumptions to confirm during implementation

- Property tests are an exhaustive sweep (every lift, W from 0.5 to 400 kg in 0.5 kg steps, extraSteps 0-2) rather than FsCheck, to avoid a new package; swap in FsCheck later if random generation is wanted.
- Warm-up rounding is a fixed 5 kg.
- R17 drops the "multiple of 2.5 kg" Work Weight rule because deload floors to whole kg.
- `extraSteps` (0–2) is accepted by the API for every lift. Only the Squat and Deadlift UI offers it.
