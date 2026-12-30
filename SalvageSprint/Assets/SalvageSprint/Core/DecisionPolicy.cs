namespace SalvageSprint.Core
{
    public static class DecisionPolicy
    {
        public const string Label = "Part 1: perception, memory, retention and route recovery";

        private static bool IsEligible(Candidate candidate)
        {
            // Stage 2: must be available and either currently visible or remembered.
            // Stage 4: must not be temporarily blocked by a failed route.
            return candidate.Available
                && !candidate.Blocked
                && (candidate.Visible || candidate.Remembered);
        }

        public static AgentFacts Infer(Observation observation)
        {
            // Delivery priority stays first.
            if (observation.Carrying)
                return new AgentFacts(true, -1, false);

            // Stage 3: retain the current target if it still exists and remains eligible.
            if (observation.CurrentTargetId >= 0)
            {
                foreach (Candidate candidate in observation.Candidates)
                {
                    if (candidate.Id == observation.CurrentTargetId)
                    {
                        if (IsEligible(candidate))
                            return new AgentFacts(false, candidate.Id, true);
                        break;
                    }
                }
            }

            // Stage 2 & 4: otherwise select the nearest eligible candidate.
            int nearest = -1;
            float distance = float.PositiveInfinity;
            foreach (Candidate candidate in observation.Candidates)
            {
                if (IsEligible(candidate) && candidate.DistanceSquared < distance)
                {
                    nearest = candidate.Id;
                    distance = candidate.DistanceSquared;
                }
            }

            return new AgentFacts(false, nearest, false);
        }

        public static Decision Choose(Observation observation) => Choose(Infer(observation));

        public static Decision Choose(AgentFacts facts)
        {
            if (facts.NeedsDelivery)
                return new Decision(TaskKind.Deliver, -1, "Cargo held: return to depot");

            if (facts.HasUsableTarget)
            {
                string reason = facts.RetainedTarget
                    ? "Retaining usable remembered target"
                    : "Selected nearest visible or remembered target";
                return new Decision(TaskKind.Collect, facts.SelectedTargetId, reason);
            }

            return new Decision(TaskKind.Explore, -1, "No eligible target: explore survey points");
        }
    }
}
