using System.Globalization;
using TMPro;
using UnityEngine;

/// <summary>KYH : 좌측 상단 깊이 정보 표시 (현재 깊이, 현재 구간, 다음 구간까지 거리, 최고 깊이)</summary>
public class DepthInfoView : MonoBehaviour
{
    [Header("텍스트")]
    [SerializeField] private TMP_Text _depthText;
    [SerializeField] private TMP_Text _stratumText;
    [SerializeField] private TMP_Text _remainingText;
    [SerializeField] private TMP_Text _highestDepthText;

    [Header("포맷 ({0} = 값)")]
    [SerializeField] private string _depthFormat = "현재 깊이 {0} m";
    [SerializeField] private string _stratumFormat = "{0}";
    [SerializeField] private string _remainingFormat = "{0}까지 {1} m";
    [SerializeField] private string _highestDepthFormat = "최고 기록 {0} m";

    private long _shownDepth = -1;
    private long _shownRemaining = -1;
    private long _shownHighestDepth = -1;
    private string _shownRemainingTarget;

    /// <summary>KYH : 현재 깊이 표시</summary>
    public void SetCurrentDepth(double depth)
    {
        long meter = ToMeter(depth);

        if (meter == _shownDepth)
        {
            return;
        }

        _shownDepth = meter;
        _depthText.text = string.Format(_depthFormat, FormatNumber(meter));
    }

    /// <summary>KYH : 역대 최고 깊이 표시</summary>
    public void SetHighestDepth(double depth)
    {
        long meter = ToMeter(depth);

        if (meter == _shownHighestDepth)
        {
            return;
        }

        _shownHighestDepth = meter;
        _highestDepthText.text = string.Format(_highestDepthFormat, FormatNumber(meter));
    }

    /// <summary>KYH : 현재 구간 이름 표시</summary>
    public void SetStratumName(string stratumName)
    {
        _stratumText.text = string.Format(_stratumFormat, stratumName);
    }

    /// <summary>KYH : 다음 구간까지 남은 거리 표시 (숨겨져 있었으면 다시 표시)</summary>
    public void SetRemainingDistance(string targetName, double distance)
    {
        if (!_remainingText.gameObject.activeSelf)
        {
            _remainingText.gameObject.SetActive(true);
        }

        long meter = ToMeter(distance);

        if (meter == _shownRemaining && targetName == _shownRemainingTarget)
        {
            return;
        }

        _shownRemaining = meter;
        _shownRemainingTarget = targetName;
        _remainingText.text = string.Format(_remainingFormat, targetName, FormatNumber(meter));
    }

    /// <summary>KYH : 남은 거리 안내 숨김 (마지막 구간)</summary>
    public void HideRemainingDistance()
    {
        if (_remainingText.gameObject.activeSelf)
        {
            _remainingText.gameObject.SetActive(false);
        }
    }

    private static long ToMeter(double value)
    {
        return (long)System.Math.Max(0d, value);
    }

    private static string FormatNumber(long value)
    {
        return value.ToString("N0", CultureInfo.InvariantCulture);
    }
}
