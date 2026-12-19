using System.Collections.Generic;
using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 출격별 플레이 기록 관리</summary>
	internal sealed class DrillRunLog
	{
		private const int CheckDepth = 10000;
		private const int FirstTenMinutes = 600;

		private readonly Dictionary<StratumType, double> _firstEntries = new Dictionary<StratumType, double>();
		private double _totalPlayTime;
		private double _lastReturnTime;
		private double _speed;
		private double? _firstIron;
		private double? _firstTenThousand;
		private int _runCount;
		private int _manualReturns;

		public string ReturnReason { get; set; }
		public string Summary { get; private set; }

		/// <summary>LSH : 기지 체류 시간을 반영하고 새 출격 기록 준비</summary>
		public void StartRun(double speed)
		{
			if (_runCount > 0)
			{
				_totalPlayTime += Time.timeAsDouble - _lastReturnTime;
			}

			_runCount++;
			_speed = speed;
			ReturnReason = string.Empty;
		}

		/// <summary>LSH : 철이 처음 입고된 시각을 기록</summary>
		public void RecordIron(double elapsed)
		{
			if (!_firstIron.HasValue)
			{
				_firstIron = _totalPlayTime + elapsed;
			}
		}

		/// <summary>LSH : 10,000m와 각 지층에 처음 도달한 시각을 기록</summary>
		public void RecordDepth(double depth, StratumData[] strata)
		{
			if (!_firstTenThousand.HasValue && depth >= CheckDepth)
			{
				_firstTenThousand = _totalPlayTime + CheckDepth / _speed;
			}

			if (strata == null)
			{
				return;
			}

			foreach (StratumData layer in strata)
			{
				if (layer != null && depth >= layer.StartDepth && !_firstEntries.ContainsKey(layer.StratumType))
				{
					_firstEntries.Add(layer.StratumType, _totalPlayTime + layer.StartDepth / _speed);
				}
			}
		}

		/// <summary>LSH : 귀환 사유와 누적 기록 출력</summary>
		public void FinishRun(DrillRunResult result)
		{
			string reason = result.EndReason;
			if (reason == "수동 귀환")
			{
				_manualReturns++;
				reason += string.IsNullOrWhiteSpace(ReturnReason) ? " (사유 미입력)" : $" ({ReturnReason.Trim()})";
			}

			_totalPlayTime += result.Elapsed;
			_lastReturnTime = Time.timeAsDouble;
			Summary = $"출격 {_runCount}회 / 수동 귀환 {_manualReturns}회 / {reason}\n" +
				$"첫 철 입고 {FormatTime(_firstIron)} / 10,000m 도달 {FormatTime(_firstTenThousand)}";
			foreach (KeyValuePair<StratumType, double> entry in _firstEntries)
			{
				Summary += $"\n{(int)entry.Key}구역 첫 도달 {entry.Value:F2}초";
			}

			Debug.Log($"[출격 {result.RunId}] 누적 {_totalPlayTime:F2}초 / 속도 {_speed}m/s / 가동 {result.Elapsed:F2}초 / " +
				$"깊이 {result.Depth:F2}m / 채굴 {result.CompletedCount}건\n{Summary}");
		}

		/// <summary>LSH : 달성 시각과 10분 초과 여부 표시</summary>
		private static string FormatTime(double? time)
		{
			if (!time.HasValue)
			{
				return "미달성";
			}

			return time.Value <= FirstTenMinutes ? $"{time.Value:F2}초" : $"{time.Value:F2}초 (10분 이후)";
		}
	}
}
