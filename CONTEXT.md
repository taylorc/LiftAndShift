# LiftAndShift

A family-hosted Starting Strength progression tracker. Each family member follows the same fixed novice barbell programme, logging sets and letting the app derive progression and deloads automatically.

## Language

**Family Member**:
A person who uses the app, identified by a PIN rather than a full account. Owns their own Programme, workout history, body metrics, and personal records.
_Avoid_: User, account, member (bare)

**PIN**:
A short code a Family Member enters to select their own identity on a shared device. Not authentication — it exists to prevent accidentally acting as someone else, not to secure data. Once entered, the selected identity persists on that device until someone switches to a different Family Member.
_Avoid_: Password, login, credentials

**Programme**:
The single, fixed Starting Strength progression a Family Member follows. There is no choice of programme template or variant — every Family Member follows the same structure, differentiated only by their own weights and current Training Phase.
_Avoid_: Programme template, plan

**Training Phase**:
One of three sequential stages of the Programme (Phase 1, 2, 3), distinguished by which lift occupies the third slot of Workout B (Deadlift, then Row, then Lat Pulldown). Workout A and the first two lifts of Workout B never change across phases. A Family Member advances to the next Training Phase manually, by their own judgment about recovery from deadlifting — the app never infers or automates this.
_Avoid_: Phase (bare, ambiguous with Programme Session sequencing), level

**Ramp**:
A one-time procedure, performed only the first time a Family Member ever does a given lift, to discover their initial Work Weight. Starts at a fixed opening weight, adds weight in configurable increments across sets of 5 reps until the lifter judges the bar has slowed, then transitions straight into that lift's work sets. Never recurs for that lift afterward.
_Avoid_: Warm-up (the Ramp is a distinct, one-time concept; the **Warm-up** ladder that precedes every later session's work sets is a separate, unrelated calculation)

**Warm-up**:
The sets a Family Member does before a lift's work sets in every session after its Ramp. Always derived from the current Work Weight and never stored, logged or counted as work.
_Avoid_: Ramp (a one-time procedure that discovers the Work Weight), warm-up sets (bare, when you mean the whole ladder)

**Warm-up ladder**:
The ordered Warm-up sets for one lift, leading up to but not including the Work Weight: a start set (the empty bar, or 70kg for Deadlift), then a few evenly spaced intermediate sets up to about 90% of the Work Weight, with falling reps as the load rises. Each set includes the plates to load per side. A Family Member can add up to two extra steps for Squat and Deadlift on a single view; extra steps are never saved.
_Avoid_: Warm-up percentages (the ladder is jump-based, not a fixed percentage of the Work Weight)

**Work Weight**:
The load a Family Member lifts for a given lift's work sets in a session. Established once by that lift's Ramp, then adjusted session-to-session by the existing progression/deload rules. Always a multiple of 2.5kg (a pair of the lightest 1.25kg plates), so it can always be put on the bar: a deload takes 10% off and rounds *down* to the next multiple of 2.5kg, never below the lift's opening weight. A Workout Session can only be logged at each lift's current Work Weight — progression and deload trust the logged weight, so a session at any other weight is rejected rather than recorded.
_Avoid_: Working weight, target weight

**Body Metric**:
A single bodyweight entry (in kg) a Family Member records for a given date. A history that only grows — entries are never deleted, and several entries on the same date are all kept. An entry can be corrected (date and weight) to fix a data entry mistake, but never moved to another Family Member. Currently bodyweight only; nothing in the app reads or reacts to it yet.
_Avoid_: Weigh-in, measurement (Body Metric does not cover height, body-fat, or tape measurements)

## Branding
**Colours**
#CC5500, #E2725B, #FFFFF0
