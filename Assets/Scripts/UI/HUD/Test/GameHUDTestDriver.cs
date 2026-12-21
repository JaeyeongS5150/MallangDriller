using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>KYH : 데이터 연결 전까지 쓰는 임시 데이터</summary>
public class GameHUDTestDriver : MiningDataSource
{
    [Header("연결 완료 데이터")]
    [SerializeField] private DepthController _depthController;
    [SerializeField] private StratumController _stratumController;

    [Header("임시 연료")]
    [SerializeField] private float _maxFuel = 60f;
    [SerializeField] private float _fuelPerSecond = 1f;
    [SerializeField] private float _coalFuelRecovery = 2f;

    [Header("임시 광물 · 창고")]
    [SerializeField] private bool _isAutoOre = true;
    [SerializeField] private float _oreInterval = 1.5f;
    [SerializeField] private int _storageCapacity = 20;

    [Header("획득 연출 위치 (없으면 비워 둬도 됨)")]
    [SerializeField] private Transform _droneTransform;

    private static readonly OreType[] OreTypes = (OreType[])Enum.GetValues(typeof(OreType));

    private readonly Dictionary<OreType, int> _oreCounts = new Dictionary<OreType, int>();

    private bool _isRunning;
    private string _runId;
    private int _runNumber;
    private double _playTime;
    private double _bestDepthAtStart;
    private double _fuel;
    private float _oreTimer;

    #region ==== 데이터 ====

    public override bool IsRunning => _isRunning;
    public override double CurrentDepth => _depthController.CurrentDepth;
    public override double HighestDepth => _depthController.HighestDepth;
    public override StratumData CurrentStratum => _stratumController.CurrentStratum;
    public override IReadOnlyList<StratumData> StratumDatas => _stratumController.StratumDatas;
    public override double CurrentFuel => _fuel;
    public override double MaxFuel => _maxFuel;
    public override IReadOnlyDictionary<OreType, int> OreCounts => _oreCounts;
    public override Transform DroneTransform => _droneTransform;

    #endregion ==== 데이터 ====

    private void OnEnable()
    {
        _depthController.OnExpeditionStarted += HandleExpeditionStarted;
        _depthController.OnDepthChanged += RaiseDepthChanged;
        _depthController.OnHighestDepthChanged += RaiseHighestDepthChanged;
        _depthController.OnMaxDepthReached += HandleMaxDepthReached;
        _stratumController.OnStratumChanged += RaiseStratumChanged;
    }

    private void OnDisable()
    {
        _depthController.OnExpeditionStarted -= HandleExpeditionStarted;
        _depthController.OnDepthChanged -= RaiseDepthChanged;
        _depthController.OnHighestDepthChanged -= RaiseHighestDepthChanged;
        _depthController.OnMaxDepthReached -= HandleMaxDepthReached;
        _stratumController.OnStratumChanged -= RaiseStratumChanged;
    }

    private void Update()
    {
        if (!_isRunning)
        {
            return;
        }

        _playTime += Time.deltaTime;

        UpdateFuel(Time.deltaTime);
        UpdateAutoOre(Time.deltaTime);
    }

    public override void RequestReturn()
    {
        EndRun(RunEndReason.ManualReturn);
    }

    public void AddOre(OreType oreType, int amount)
    {
        if (!_isRunning || amount <= 0)
        {
            return;
        }

        if (oreType == OreType.Coal)
        {
            SetFuel(Math.Min(_maxFuel, _fuel + _coalFuelRecovery * amount));
            RaiseOreGained(new OreGainResult(oreType, amount, amount, 0, 0));
            return;
        }

        _oreCounts.TryGetValue(oreType, out int count);

        int stored = Mathf.Clamp(_storageCapacity - count, 0, amount);
        int overflow = amount - stored;
        count += stored;
        _oreCounts[oreType] = count;

        if (stored > 0)
        {
            RaiseOreCountChanged(oreType, count);
        }

        RaiseOreGained(new OreGainResult(oreType, amount, stored, overflow, count));
    }

    #region ==== 출격 ====

    /// <summary>KYH : 출격 시작 시 임시 데이터 초기화</summary>
    private void HandleExpeditionStarted()
    {
        _runNumber++;
        _runId = $"TEST-{_runNumber:000}";
        _playTime = 0d;
        _bestDepthAtStart = _depthController.HighestDepth;
        _oreTimer = 0f;
        _oreCounts.Clear();
        _isRunning = true;

        RaiseRunStarted();
        SetFuel(_maxFuel);
    }

    private void HandleMaxDepthReached()
    {
        EndRun(RunEndReason.GoalReached);
    }

    /// <summary>KYH : 출격 종료 (먼저 들어온 종료 사유 하나만 처리)</summary>
    private void EndRun(RunEndReason reason)
    {
        if (!_isRunning)
        {
            return;
        }

        _isRunning = false;
        _depthController.StopDrilling();

        double highestDepth = _depthController.HighestDepth;
        RunResult result = new RunResult(_runId, reason, _playTime, _depthController.CurrentDepth, highestDepth, highestDepth > _bestDepthAtStart);

        RaiseRunEnded(result);
    }

    #endregion ==== 출격 ====

    #region ==== 임시 연료 · 광물 ====

    private void UpdateFuel(float deltaTime)
    {
        SetFuel(Math.Max(0d, _fuel - _fuelPerSecond * deltaTime));

        if (_fuel <= 0d)
        {
            EndRun(RunEndReason.FuelEmpty);
        }
    }

    private void UpdateAutoOre(float deltaTime)
    {
        if (!_isAutoOre)
        {
            return;
        }

        _oreTimer += deltaTime;

        if (_oreTimer < _oreInterval)
        {
            return;
        }

        _oreTimer = 0f;
        AddOre(OreTypes[UnityEngine.Random.Range(0, OreTypes.Length)], 1);
    }

    private void SetFuel(double fuel)
    {
        _fuel = fuel;
        RaiseFuelChanged(_fuel, _maxFuel);
    }

    #endregion ==== 임시 연료 · 광물 ====

    #region ==== 우클릭 테스트 메뉴 ====

    [ContextMenu("Test/Fuel 59 + Coal 1 (expect 60)")]
    private void TestCoalAtMax()
    {
        if (!Application.isPlaying || !_isRunning)
        {
            return;
        }

        SetFuel(Math.Min(59d, _maxFuel));
        AddOre(OreType.Coal, 1);
    }

    [ContextMenu("Test/Copper 19 + 3 (expect 20, +1, overflow 2)")]
    private void TestCopperOverflow()
    {
        if (!Application.isPlaying || !_isRunning)
        {
            return;
        }

        _oreCounts[OreType.Copper] = Mathf.Min(19, _storageCapacity);
        RaiseOreCountChanged(OreType.Copper, _oreCounts[OreType.Copper]);
        AddOre(OreType.Copper, 3);
    }

    [ContextMenu("Test/Add 10 Each Ore")]
    private void TestAddEachOre()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        foreach (OreType oreType in OreTypes)
        {
            AddOre(oreType, 10);
        }
    }

    [ContextMenu("Test/Empty Fuel")]
    private void TestEmptyFuel()
    {
        if (!Application.isPlaying || !_isRunning)
        {
            return;
        }

        SetFuel(0d);
        EndRun(RunEndReason.FuelEmpty);
    }

    [ContextMenu("Test/End Run - Goal Reached")]
    private void TestGoalReached()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        EndRun(RunEndReason.GoalReached);
    }

    #endregion ==== 우클릭 테스트 메뉴 ====
}
