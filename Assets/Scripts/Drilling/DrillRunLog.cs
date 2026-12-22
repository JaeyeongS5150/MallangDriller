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
		private double _startDepth;
		private double? _firstIron;
		private double? _firstTenThousand;
		private int _runCount;
		private int _manualReturns;

		public string ReturnReason { get; set; }
		public string Summary { get; private set; }

		#region ===== 출격 기록 복원 =====

		/// <summary>LSH : 이어하기 전의 출격 횟수와 최초 도달 기록을 유지</summary>
		[System.Serializable]
		internal sealed class SaveData
		{
			[SerializeField] private int _runCount;
			[SerializeField] private int _manualReturns;
			[SerializeField] private double _totalPlayTime;
			[SerializeField] private double _firstIron;
			[SerializeField] private double _firstTenThousand;
			[SerializeField] private string _returnReason;
			[SerializeField] private string _summary;
			[SerializeField] private List<StratumType> _layers;
			[SerializeField] private List<double> _times;

			internal bool IsValid => _runCount > 0 && _layers != null && _times != null && _layers.Count == _times.Count;

			internal SaveData(DrillRunLog log)
			{
				_runCount = log._runCount;
				_manualReturns = log._manualReturns;
				_totalPlayTime = log._totalPlayTime;
				_firstIron = log._firstIron ?? -1d;
				_firstTenThousand = log._firstTenThousand ?? -1d;
				_returnReason = log.ReturnReason;
				_summary = log.Summary;
				_layers = new List<StratumType>(log._firstEntries.Keys);
				_times = new List<double>(log._firstEntries.Values);
			}

			internal void Restore(DrillRunLog log, double speed, double startDepth)
			{
				log._speed = speed;
				log._startDepth = startDepth;
				log._runCount = _runCount;
				log._manualReturns = _manualReturns;
				log._totalPlayTime = _totalPlayTime;
				log._lastReturnTime = Time.timeAsDouble;
				log._firstIron = _firstIron < 0d ? null : _firstIron;
				log._firstTenThousand = _firstTenThousand < 0d ? null : _firstTenThousand;
				log.ReturnReason = _returnReason;
				log.Summary = _summary;
				log._firstEntries.Clear();
				for (int i = 0; i < _layers.Count; i++)
				{
					log._firstEntries[_layers[i]] = _times[i];
				}
			}
		}

		#endregion ===== 출격 기록 복원 =====

		/// <summary>LSH : 기지 체류 시간을 반영하고 새 출격 기록 준비</summary>
		public void StartRun(double speed, double startDepth)
		{
			if (_runCount > 0)
			{
				_totalPlayTime += Time.timeAsDouble - _lastReturnTime;
			}

			_runCount++;
			_startDepth = startDepth;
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
			if (!_firstTenThousand.HasValue && _startDepth == 0d && depth >= CheckDepth)
			{
				_firstTenThousand = _totalPlayTime + CheckDepth / _speed;
			}

			if (strata == null)
			{
				return;
			}

			foreach (StratumData layer in strata)
			{
				if (layer != null && layer.StartDepth >= _startDepth && depth >= layer.StartDepth && !_firstEntries.ContainsKey(layer.StratumType))
				{
					_firstEntries.Add(layer.StratumType, _totalPlayTime + (layer.StartDepth - _startDepth) / _speed);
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
