namespace SSB
{
    public struct CountdownTimer
    {
        public float RemainingTime { get; private set; }
        public bool IsRunning => RemainingTime > 0f;
        public bool JustFinished { get; private set; }

        public void Start(float duration)
        {
            RemainingTime = duration;
            JustFinished = false;
        }

        public void Tick(float deltaTime)
        {
            JustFinished = false;
            if (RemainingTime <= 0f) return;

            RemainingTime -= deltaTime;
            if (RemainingTime <= 0f)
            {
                RemainingTime = 0f;
                JustFinished = true;
            }
        }

        public void Stop()
        {
            RemainingTime = 0f;
            JustFinished = false;
        }
    }
}