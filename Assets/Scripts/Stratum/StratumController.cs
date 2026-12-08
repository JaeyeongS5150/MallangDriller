using System;
using UnityEngine;

/// <summary>SJY : 굴착 깊이에 따른 현재 지층 및 지층 전환 관리</summary>
public class StratumController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DepthController _depthController;

    [Header("Stratum Data")]
    [SerializeField] private StratumData[] _stratumDatas;

    [Header("Current Stratum")]
    [SerializeField] private StratumData _currentStratum;

    public StratumData CurrentStratum => _currentStratum;
    public StratumData[] StratumDatas => _stratumDatas;

    public event Action<StratumData> OnStratumChanged;

    private void OnEnable()
    {
        SubscribeEvents();
        UpdateStratum(_depthController.CurrentDepth);
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    /// <summary>SJY : 굴착 깊이 변경 이벤트 구독</summary>
    private void SubscribeEvents()
    {
        _depthController.OnDepthChanged += UpdateStratum;
    }

    /// <summary>SJY : 굴착 깊이 변경 이벤트 해제</summary>
    private void UnsubscribeEvents()
    {
        _depthController.OnDepthChanged -= UpdateStratum;
    }

    #region ==== 지층 ====

    /// <summary>SJY : 지정한 깊이에 해당하는 지층 데이터 반환</summary>
    public StratumData GetStratumAtDepth(double depth)
    {
        StratumData targetStratum = null;

        foreach (StratumData stratumData in _stratumDatas)
        {
            if (stratumData == null || depth < stratumData.StartDepth)
            {
                continue;
            }

            if (targetStratum == null || stratumData.StartDepth > targetStratum.StartDepth)
            {
                targetStratum = stratumData;
            }
        }

        return targetStratum;
    }

    /// <summary>SJY : 현재 깊이에 따른 지층 변경 처리</summary>
    private void UpdateStratum(double depth)
    {
        StratumData nextStratum = GetStratumAtDepth(depth);

        if (nextStratum == null || _currentStratum == nextStratum)
        {
            return;
        }

        _currentStratum = nextStratum;

        OnStratumChanged?.Invoke(_currentStratum);
    }

    #endregion ==== 지층 ====
}
