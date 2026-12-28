using System;
using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 기지에서도 보존하는 최고 깊이와 해금 상태 / 마지막 정산까지의 플레이 기록</summary>
	[Serializable]
	public sealed class DrillProgress
	{
		[SerializeField] private double _highestDepth;
		[SerializeField] private int _lastZone;
		[SerializeField] private bool _hologramUnlocked;
		[SerializeField] private DrillRunLog.SaveData _completedLog;

		public double HighestDepth => _highestDepth;
		public bool HasReachedEnding => _highestDepth >= DepthController.MaxDepth;
		public bool HologramUnlocked => _hologramUnlocked;
		public int LastZone => _lastZone;
		internal DrillRunLog.SaveData CompletedLog => _completedLog;

		internal DrillProgress(double highestDepth, int lastZone, bool hologramUnlocked, DrillRunLog.SaveData completedLog = null)
		{
			_highestDepth = highestDepth;
			_lastZone = lastZone;
			_hologramUnlocked = hologramUnlocked;
			_completedLog = completedLog;
		}
	}
}
