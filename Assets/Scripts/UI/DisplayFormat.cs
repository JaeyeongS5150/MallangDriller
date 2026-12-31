using System;
using System.Globalization;

/// <summary>KYH : 화면에 표시하는 숫자 형식 공통 (천 단위 쉼표 · 깊이 m · 시간)</summary>
public static class DisplayFormat
{
    /// <summary>KYH : 천 단위 쉼표 (예 : 12,345)</summary>
    public static string Count(long value)
    {
        return value.ToString("N0", CultureInfo.InvariantCulture);
    }

    /// <summary>SJY : 골드 수치 단위 축약 표기</summary>
	public static string Gold(long value)
    {
        if (value >= 1_000_000_000)
        {
            return $"{value / 1_000_000_000}BG";
        }

        if (value >= 1_000_000)
        {
            return $"{value / 1_000_000}MG";
        }

        if (value >= 1_000)
        {
            return $"{value / 1_000}KG";
        }

        return $"{Count(value)}G";
    }

    /// <summary>KYH : 깊이 · 거리를 소수점 없이 m 단위 숫자로 (음수는 0)</summary>
    public static string Meter(double value)
    {
        return Count(ToMeter(value));
    }

    /// <summary>KYH : 깊이 · 거리를 정수 m로 (음수는 0)</summary>
    public static long ToMeter(double value)
    {
        return (long)Math.Max(0d, value);
    }

    /// <summary>KYH : 가동 시간을 분:초 (1시간 이상이면 시:분:초) 형식으로</summary>
    public static string PlayTime(double seconds)
    {
        TimeSpan time = TimeSpan.FromSeconds(Math.Max(0d, seconds));

        return time.TotalHours >= 1d
            ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
    }
}
