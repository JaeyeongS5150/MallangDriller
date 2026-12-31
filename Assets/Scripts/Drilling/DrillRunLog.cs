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
		internal SaveData Completed { get; private set; }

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

			// 같은 실행에서 씬만 전환할 때 기지에 머문 시간을 포함하고 게임 종료 시간은 제외
			private readonly double? _returnedAt;

			internal bool IsValid
			{
				get
				{
					if (_runCount <= 0 || _manualReturns < 0 || _manualReturns > _runCount
						|| !IsTime(_totalPlayTime) || (_firstIron != -1d && !IsTime(_firstIron))
						|| (_firstTenThousand != -1d && !IsTime(_firstTenThousand))
						|| _layers == null || _times == null || _layers.Count != _times.Count)
					{
						return false;
					}

					for (int i = 0; i < _layers.Count; i++)
					{
						if (!IsTime(_times[i]) || !System.Enum.IsDefined(typeof(StratumType), _layers[i])
							|| _layers.IndexOf(_layers[i]) != i)
						{
							return false;
						}
					}
					return true;
				}
			}

			private static bool IsTime(double value) => value >= 0d && value < double.PositiveInfinity;

			private SaveData() { }

			internal SaveData(DrillRunLog log)
			{
				_runCount = log._runCount;
				_manualReturns = log._manualReturns;
				_totalPlayTime = log._totalPlayTime;
				_returnedAt = log._lastReturnTime;
				_firstIron = log._firstIron ?? -1d;
				_firstTenThousand = log._firstTenThousand ?? -1d;
				_returnReason = log.ReturnReason;
				_summary = log.Summary;
				_layers = new List<StratumType>(log._firstEntries.Keys);
				_times = new List<double>(log._firstEntries.Values);
			}

			internal void Restore(DrillRunLog log)
			{
				log._runCount = _runCount;
				log._manualReturns = _manualReturns;
				log._totalPlayTime = _totalPlayTime;
				log._lastReturnTime = _returnedAt ?? Time.timeAsDouble;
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

		/// <summary>LSH : 새 씬에서만 누적 기록을 가져오고 이전 버전의 저장본은 기록 없이 시작</summary>
		internal void RestoreCompleted(SaveData data)
		{
			if (_runCount != 0 || data == null || !data.IsValid)
			{
				return;
			}

			data.Restore(this);
			Completed = data;
		}

		/// <summary>LSH : 결과 화면을 복원해도 같은 출격을 다시 정산하지 않고 기지 기록을 유지</summary>
		internal void RestoreRun(DrillRunSaveData data)
		{
			data.Log.Restore(this);
			_speed = data.Speed;
			_startDepth = data.StartDepth;
			Completed = data.State == DrillRunState.Result ? data.Log : data.Progress.CompletedLog;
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

			Completed = new SaveData(this);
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
