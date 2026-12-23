using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>KYH : 굴착 HUD · 정산이 받는 데이터 창구 (팀원 데이터 확정 후 이 클래스를 상속한 연결 스크립트 하나로 교체)</summary>
/// <remarks>
/// 받아야 할 데이터 (WBS 기준 담당)
/// - 깊이 · 최고 깊이 · 출격 시작/종료 · 종료 사유 · 가동 시간 · 연료 : 이수하
/// - 지층 이름 · 시작 깊이 : 석재영
/// - 지하 창고 광물 수량 : 백세웅
/// </remarks>
public abstract class MiningDataSource : MonoBehaviour
{
    #region ==== 데이터 ====

    public abstract bool IsRunning { get; }
    public abstract double CurrentDepth { get; }
    public abstract double HighestDepth { get; }
    public virtual double HighestDepthAtRunStart => HighestDepth;
    public abstract StratumData CurrentStratum { get; }
    public abstract IReadOnlyList<StratumData> StratumDatas { get; }
    public abstract double CurrentFuel { get; }
    public abstract double MaxFuel { get; }
    public abstract IReadOnlyDictionary<OreType, int> OreCounts { get; }

    /// <summary>KYH : 획득 연출 시작 위치 (없으면 null)</summary>
    public virtual Transform DroneTransform => null;

    #endregion ==== 데이터 ====

    #region ==== 이벤트 ====

    public event Action OnRunStarted;
    public event Action<double> OnDepthChanged;
    public event Action<double> OnHighestDepthChanged;
    public event Action<StratumData> OnStratumChanged;
    public event Action<double, double> OnFuelChanged;
    public event Action<OreType, int> OnOreCountChanged;
    public event Action<OreGainResult> OnOreGained;
    public event Action<RunResult> OnRunEnded;

    // LSH : 저장 복원과 대시 완료 시 화면만 갱신하고 출격 시작 / 정산 처리를 반복하지 않음
    public event Action OnRunRefreshed;
    public event Action<RunResult> OnResultRestored;

    #endregion ==== 이벤트 ====

    /// <summary>KYH : 수동 귀환 요청 (출격 중이 아니면 무시, 결과는 OnRunEnded로 전달)</summary>
    public abstract void RequestReturn();

    #region ==== 이벤트 발생 (상속 클래스 전용) ====

    protected void RaiseRunStarted()
    {
        OnRunStarted?.Invoke();
    }

    protected void RaiseDepthChanged(double depth)
    {
        OnDepthChanged?.Invoke(depth);
    }

    protected void RaiseHighestDepthChanged(double highestDepth)
    {
        OnHighestDepthChanged?.Invoke(highestDepth);
    }

    protected void RaiseStratumChanged(StratumData stratumData)
    {
        OnStratumChanged?.Invoke(stratumData);
    }

    protected void RaiseFuelChanged(double currentFuel, double maxFuel)
    {
        OnFuelChanged?.Invoke(currentFuel, maxFuel);
    }

    protected void RaiseOreCountChanged(OreType oreType, int count)
    {
        OnOreCountChanged?.Invoke(oreType, count);
    }

    protected void RaiseOreGained(OreGainResult gain)
    {
        OnOreGained?.Invoke(gain);
    }

    protected void RaiseRunRefreshed()
    {
        OnRunRefreshed?.Invoke();
    }

    protected void RaiseResultRestored(RunResult result)
    {
        OnResultRestored?.Invoke(result);
    }

    protected void RaiseRunEnded(RunResult result)
    {
        OnRunEnded?.Invoke(result);
    }

    #endregion ==== 이벤트 발생 (상속 클래스 전용) ====
}
