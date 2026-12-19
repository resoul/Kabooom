internal sealed class BattleQualityBudget
{
    const int MinimumSamples = 5;
    const int OverloadedWindows = 3;
    const int RecoveryWindows = 6;
    const int MaximumLevel = 2;

    int frames, slowFrames, recoveredFrames;
    int gpuFrames, slowGpuFrames, recoveredGpuFrames;
    int sustainedOverload, sustainedRecovery;
    bool? previousUsedGpu;

    internal int Level { get; private set; }
    internal int RenderLevel { get; private set; }

    internal void AddFrame(double frameMs, double gpuMs, double budgetMs)
    {
        if (frameMs > 0d)
        {
            frames++;
            if (frameMs > budgetMs * 1.2d) slowFrames++;
            if (frameMs <= budgetMs * 1.08d) recoveredFrames++;
        }
        if (gpuMs > 0d)
        {
            gpuFrames++;
            if (gpuMs > budgetMs * 1.05d) slowGpuFrames++;
            if (gpuMs <= budgetMs * 0.8d) recoveredGpuFrames++;
        }
    }

    internal bool FinishWindow()
    {
        bool useGpu = gpuFrames >= MinimumSamples && gpuFrames * 2 >= frames;
        if (previousUsedGpu != useGpu)
            sustainedOverload = sustainedRecovery = 0;
        previousUsedGpu = useGpu;

        int observed = useGpu ? gpuFrames : frames;
        int slow = useGpu ? slowGpuFrames : slowFrames;
        int recovered = useGpu ? recoveredGpuFrames : recoveredFrames;
        sustainedOverload = observed >= MinimumSamples && slow * 10 >= observed * 7
            ? sustainedOverload + 1 : 0;
        sustainedRecovery = observed >= MinimumSamples && recovered * 10 >= observed * 9
            ? sustainedRecovery + 1 : 0;
        ClearWindow();

        if (sustainedOverload >= OverloadedWindows && (Level < MaximumLevel || (useGpu && RenderLevel < MaximumLevel)))
        {
            Level = System.Math.Min(Level + 1, MaximumLevel);
            if (useGpu) RenderLevel++;
            Interrupt();
            return true;
        }

        if (sustainedRecovery >= RecoveryWindows && Level > 0)
        {
            Level--;
            RenderLevel = System.Math.Min(RenderLevel, Level);
            Interrupt();
            return true;
        }
        return false;
    }

    internal void Interrupt()
    {
        sustainedOverload = sustainedRecovery = 0;
        previousUsedGpu = null;
        ClearWindow();
    }

    internal void Reset()
    {
        Level = RenderLevel = 0;
        Interrupt();
    }

    void ClearWindow()
    {
        frames = slowFrames = recoveredFrames = 0;
        gpuFrames = slowGpuFrames = recoveredGpuFrames = 0;
    }
}
