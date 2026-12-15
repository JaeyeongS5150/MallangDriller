/// <summary>KYH : 출격 종료 사유</summary>
public enum RunEndReason
{
    ManualReturn,
    FuelEmpty,
    GoalReached
}

/// <summary>KYH : 출격 종료 결과 (정산 화면 표시용)</summary>
public readonly struct RunResult
{
    public readonly string RunId;
    public readonly RunEndReason EndReason;
    public readonly double PlayTimeSeconds;
    public readonly double ReachedDepth;
    public readonly double HighestDepth;
    public readonly bool IsNewRecord;

    public RunResult(string runId, RunEndReason endReason, double playTimeSeconds, double reachedDepth, double highestDepth, bool isNewRecord)
    {
        RunId = runId;
        EndReason = endReason;
        PlayTimeSeconds = playTimeSeconds;
        ReachedDepth = reachedDepth;
        HighestDepth = highestDepth;
        IsNewRecord = isNewRecord;
    }
}
