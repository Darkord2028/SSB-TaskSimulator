namespace SSB
{
    public readonly struct LevelAddress
    {
        public readonly int World;
        public readonly int Level;

        public LevelAddress(int world, int level)
        {
            World = world;
            Level = level;
        }

        public string ToSceneName() => $"World{World}_Level{Level}";

        public bool IsValid => World >= 1 && World <= 4 && Level >= 1 && Level <= 30;

        public override string ToString() => $"W{World}L{Level}";
    }
}