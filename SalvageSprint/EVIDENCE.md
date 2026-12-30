# Week 1 evidence

Name: Avdel| Exact Unity version: 6000.3.26f1 LTS | Repository: https://github.com | Current stage: Stages 0–5 complete (17/17 EditMode tests passing)

## Initial prediction

Three observations the rival needs, including one it might not have:
- Distance/position of scrap, whether it is currently carrying cargo, and clear line of sight (which it may not have if a wall blocks the pickup).

Seeing a pickup across a gap proves / does not prove reachability because:
- It does **not** prove reachability because line-of-sight raycasts can cross gaps or ledges that have no valid connected NavMesh path for the agent to drive across.

One question about NPC behaviour:
- How should an AI decide when to abandon a distant remembered goal if a much closer opportunity appears along the way?

## One complete trace

- **Observation (`PickupSensor.Capture`):** `Carrying = false`, `CurrentTargetId = -1`; visible scrap detected with `Available = true`, `Visible = true`, `Blocked = false`, while a nearer scrap behind a wall has `Visible = false, Remembered = false`.
- **Derived Facts (`DecisionPolicy.Infer`):** Rejects the hidden unknown scrap, selects the nearest visible scrap, and returns `AgentFacts(NeedsDelivery: false, SelectedTargetId: <id>, RetainedTarget: false)`.
- **Decision & Reason (`DecisionPolicy.Choose`):** Returns `TaskKind.Collect` with reason `"Selected nearest visible or remembered target"`.
- **Action & Feedback (`RivalBrain.Update` / `Navigator.Poll`):** Requests NavMesh destination; `Navigator` reports `Moving` until within stopping distance (`0.6`), `MatchController` awards cargo (`Carrying = true`), and the next tick transitions `Collect -> Deliver`.

## Scenario record

| Scenario | Predicted result | Observed result and short evidence / remaining issue |
|---|---|---|
| Normal loop and restart (`F2`) | Collect visible scrap, deliver to depot, reach 5 points, and restart cleanly | Passed: Rival collected and delivered scrap reliably, winning 5–0; `R` restarts cleanly. |
| Cargo already held (`F3`) | Immediately prioritize returning to depot before pursuing more scrap | Passed: `NeedsDelivery` triggered `Deliver` immediately with reason `"Cargo held: return to depot"`. |
| Occluded pickup (`F4`) | Ignore nearer unknown scrap behind walls; pursue only visible/remembered targets | Passed: Rival ignored hidden scrap behind walls until gaining line of sight. |
| Target taken (`F5`) | Release target once taken by player and return to Explore | Passed: When helper transferred scrap to player, Rival invalidated the target and resumed `Explore`. |
| Unreachable target (`F6`) | Fail route to isolated scrap, mark blocked, and stop retrying endlessly | Passed: Failed path triggered 6s `Blocked` cooldown and Rival returned to `Explore`. |
| No salvage (`F7`) | Patrol survey points in Explore without errors or fake targets | Passed: Rival patrolled cleanly in `Explore` with zero errors. |

## Explained correction

- **Problem:** Starter `DecisionPolicy.Infer` only checked `candidate.Available && candidate.DistanceSquared < distance`, causing the Rival to cheat through walls and constantly switch targets whenever a slightly closer pickup appeared.
- **Fix:** Added `IsEligible` requiring `Available && !Blocked && (Visible || Remembered)` and checked `observation.CurrentTargetId` first so valid targets are retained (`RetainedTarget = true`).

## Small independent check (Blocked remembered target)

- **Prediction:** If a remembered target becomes blocked after a failed path (`F6`), retention must reject it (`!candidate.Blocked`) so the Rival falls back to `Explore`.
- **Observed result:** Confirmed in `F6` and `Stage4` tests—setting `Blocked = true` prevents retention and transitions the Rival to `Explore`.
- **Limitation:** The 6-second cooldown temporarily avoids the target, but does not prove whether geometry changed once the timer expires.

## Sources & assistance

- Course starter repository (`gp26-ai-salvage-sprint-starter`) and Unity `NavMeshAgent` documentation.
- Used an AI assistant for help understanding C# syntax, structuring the Stage 2–4 rules in `DecisionPolicy.cs`, and organizing checkpoint notes.
