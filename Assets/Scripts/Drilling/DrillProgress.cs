using System;
using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 기지에서도 보존하는 최고 깊이와 퀘스트 해금 기록</summary>
	[Serializable]
	public sealed class DrillProgress
	{
		[SerializeField] private double _highestDepth;
		[SerializeField] private int _lastZone;
		[SerializeField] private bool _hologramUnlocked;

		public double HighestDepth => _highestDepth;
		public bool HasReachedEnding => _highestDepth >= DepthController.MaxDepth;
		public bool HologramUnlocked => _hologramUnlocked;
		public int LastZone => _lastZone;

		internal DrillProgress(double highestDepth, int lastZone, bool hologramUnlocked)
		{
			_highestDepth = highestDepth;
			_lastZone = lastZone;
			_hologramUnlocked = hologramUnlocked;
		}
	}
}
