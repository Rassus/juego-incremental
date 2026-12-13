using System;
using Incremental.Backend.Definitions;

namespace Incremental.Backend.Planting
{
    public enum PlantStep
    {
        DigHole = 0,
        PlaceSeed = 1,
        CloseHole = 2,
        Water = 3,
        AllInOne = 4,
        Done = 5
    }

    [Serializable]
    public class PlantingJob
    {
        public string TreeDefId;
        public float WorldX;
        public float WorldZ;
        public ToolId ToolUsed;
        public PlantStep Step;
        public float StepElapsed;
        public float StepDuration;
        public bool IsActive;

        public static PlantingJob Start(
            string treeDefId,
            float x,
            float z,
            ToolDefinition tool)
        {
            var job = new PlantingJob
            {
                TreeDefId = treeDefId,
                WorldX = x,
                WorldZ = z,
                ToolUsed = tool.ToolId,
                IsActive = true,
                StepElapsed = 0f
            };

            if (tool.IsAllInOne)
            {
                job.Step = PlantStep.AllInOne;
                job.StepDuration = tool.AllInOneDurationSeconds;
            }
            else
            {
                job.Step = PlantStep.DigHole;
                job.StepDuration = tool.StepDurationSeconds;
            }

            return job;
        }

        /// <summary>Avanza el trabajo. Devuelve true si el árbol debe plantarse ya.</summary>
        public bool Tick(float dt, ToolDefinition tool)
        {
            if (!IsActive || tool == null) return false;

            StepElapsed += dt;
            if (StepElapsed < StepDuration) return false;

            StepElapsed = 0f;

            if (Step == PlantStep.AllInOne)
            {
                IsActive = false;
                Step = PlantStep.Done;
                return true;
            }

            Step = NextStep(Step, tool.SkipsSeparateSeedStep);
            if (Step == PlantStep.Done)
            {
                IsActive = false;
                return true;
            }

            StepDuration = tool.StepDurationSeconds;
            return false;
        }

        private static PlantStep NextStep(PlantStep current, bool skipSeed)
        {
            return current switch
            {
                PlantStep.DigHole => skipSeed ? PlantStep.CloseHole : PlantStep.PlaceSeed,
                PlantStep.PlaceSeed => PlantStep.CloseHole,
                PlantStep.CloseHole => PlantStep.Water,
                PlantStep.Water => PlantStep.Done,
                _ => PlantStep.Done
            };
        }
    }

    [Serializable]
    public class ScrapCleanJob
    {
        public string ScrapDefId;
        public float Elapsed;
        public float Duration;
        public bool IsActive;

        public static ScrapCleanJob Start(ScrapDefinition scrap)
        {
            return new ScrapCleanJob
            {
                ScrapDefId = scrap.Id,
                Elapsed = 0f,
                Duration = scrap.CleanDurationSeconds,
                IsActive = true
            };
        }

        public bool Tick(float dt)
        {
            if (!IsActive) return false;
            Elapsed += dt;
            if (Elapsed < Duration) return false;
            IsActive = false;
            return true;
        }
    }
}
