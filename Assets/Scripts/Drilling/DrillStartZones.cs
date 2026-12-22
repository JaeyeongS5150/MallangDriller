using System.Collections.Generic;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 지층 에셋을 기준으로 출발 깊이와 스타트 대시 해금 순서를 관리</summary>
	internal sealed class DrillStartZones
	{
		private const int MaxZone = (int)StratumType.Layer4;
		private readonly StratumController _strata;
		private readonly List<int> _available = new List<int> { 1 };

		internal IReadOnlyList<int> Available { get; }
		internal int ThirdZoneDepth => GetDepth((int)StratumType.Layer3);

		internal DrillStartZones(StratumController strata)
		{
			_strata = strata;
			Available = _available.AsReadOnly();
		}

		#region ===== 출발 구역 =====

		internal int GetDepth(int zone)
		{
			if (zone == 1)
			{
				return 0;
			}
			if (zone < 1 || zone > MaxZone || _strata == null || _strata.StratumDatas == null)
			{
				return -1;
			}

			foreach (StratumData layer in _strata.StratumDatas)
			{
				if (layer != null && layer.StratumType == (StratumType)zone
					&& layer.StartDepth > 0 && layer.StartDepth < DepthController.MaxDepth)
				{
					return layer.StartDepth;
				}
			}
			return -1;
		}

		/// <summary>LSH : 저장된 출발 깊이가 지층 경계와 일치할 때만 해당 구역으로 복원</summary>
		internal int FindZone(double depth)
		{
			if (depth == 0d)
			{
				return 1;
			}
			for (int zone = 2; zone <= MaxZone; zone++)
			{
				if (GetDepth(zone) == depth)
				{
					return zone;
				}
			}
			return 0;
		}

		internal bool CanSelect(int zone)
		{
			return _available.Contains(zone) && GetDepth(zone) >= 0;
		}

		#endregion ===== 출발 구역 =====

		#region ===== 퀘스트 해금 / 복원 =====

		internal string GetNextQuest(double highestDepth)
		{
			int threshold = ThirdZoneDepth;
			if (threshold <= 0 || highestDepth < threshold || _available.Count >= MaxZone)
			{
				return null;
			}
			return $"SD{_available.Count:00}";
		}

		internal bool TryUnlock(string questId, double highestDepth)
		{
			if (string.IsNullOrEmpty(questId) || questId != GetNextQuest(highestDepth))
			{
				return false;
			}

			int nextZone = _available.Count + 1;
			if (GetDepth(nextZone) < 0)
			{
				return false;
			}
			_available.Add(nextZone);
			return true;
		}

		internal bool CanRestore(DrillProgress progress)
		{
			if (progress == null || !(progress.HighestDepth >= 0d && progress.HighestDepth <= DepthController.MaxDepth)
				|| progress.LastZone < 1 || progress.LastZone > MaxZone)
			{
				return false;
			}
			if (progress.LastZone == 1)
			{
				return true;
			}

			int threshold = ThirdZoneDepth;
			if (threshold <= 0 || progress.HighestDepth < threshold)
			{
				return false;
			}
			for (int zone = 2; zone <= progress.LastZone; zone++)
			{
				if (GetDepth(zone) < 0)
				{
					return false;
				}
			}
			return true;
		}

		/// <summary>LSH : 이전 저장본을 열어도 이미 해금한 구역은 유지</summary>
		internal void Restore(int lastZone)
		{
			while (_available.Count < lastZone)
			{
				_available.Add(_available.Count + 1);
			}
		}

		#endregion ===== 퀘스트 해금 / 복원 =====
	}
}
