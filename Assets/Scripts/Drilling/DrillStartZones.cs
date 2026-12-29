using System.Collections.Generic;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 퀘스트의 도달 깊이 기준으로 출발 지점과 스타트 대시 해금 순서를 관리</summary>
	internal sealed class DrillStartZones
	{
		internal const int DashQuestDepth = 50_000;

		// CGameSessionData.RecordRunDepth의 1~4구역 기준과 동일하며 500,000m는 출발 지점에서 제외
		private static readonly int[] StartDepths = { 0, 10_000, DashQuestDepth, 200_000 };
		private readonly List<int> _available = new List<int> { 1 };

		internal IReadOnlyList<int> Available { get; }

		internal DrillStartZones()
		{
			Available = _available.AsReadOnly();
		}

		#region ===== 출발 구역 =====

		internal static int GetDepth(int zone)
		{
			return zone >= 1 && zone <= StartDepths.Length ? StartDepths[zone - 1] : -1;
		}

		/// <summary>LSH : 저장된 출발 깊이가 지정된 출발 지점과 일치할 때만 복원</summary>
		internal static int FindZone(double depth)
		{
			for (int zone = 1; zone <= StartDepths.Length; zone++)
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
			return _available.Contains(zone);
		}

		#endregion ===== 출발 구역 =====

		#region ===== 퀘스트 해금 / 복원 =====

		internal string GetNextQuest(double highestDepth)
		{
			if (highestDepth < DashQuestDepth || _available.Count >= StartDepths.Length)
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

			_available.Add(_available.Count + 1);
			return true;
		}

		internal static bool CanRestore(DrillProgress progress)
		{
			return progress != null && progress.HighestDepth >= 0d && progress.HighestDepth <= DepthController.MaxDepth
				&& progress.LastZone >= 1 && progress.LastZone <= StartDepths.Length
				&& (progress.LastZone == 1 || progress.HighestDepth >= DashQuestDepth);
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
