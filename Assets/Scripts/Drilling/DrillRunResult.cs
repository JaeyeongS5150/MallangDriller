using System;
using System.Collections.Generic;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 출격 종료 시점의 굴착 기록</summary>
	public sealed class DrillRunResult
	{
		private readonly Dictionary<EOre, int> _stored;
		private readonly Dictionary<EOre, int> _overflow;

		public Guid RunId { get; }
		public string EndReason { get; }
		public bool IsEnding { get; }
		public double Elapsed { get; }
		public double Depth { get; }
		public double HighestDepth { get; }
		public int CoalCount { get; }
		public int CompletedCount { get; }

		/// <summary>LSH : 결과 화면에 전달할 종료 사유와 굴착 수치를 보관</summary>
		public DrillRunResult(Guid runId, string endReason, double elapsed, double depth, double highestDepth)
		{
			RunId = runId;
			EndReason = endReason;
			IsEnding = depth >= DepthController.MaxDepth;
			Elapsed = elapsed;
			Depth = depth;
			HighestDepth = highestDepth;
		}

		/// <summary>LSH : 다음 출격과 분리해 종료 시점의 기록과 광물별 수량을 보관</summary>
		internal DrillRunResult(DrillRun run, double highestDepth,
			Dictionary<EOre, int> stored, Dictionary<EOre, int> overflow)
			: this(run.RunId, run.EndReason, run.Elapsed, run.Depth, highestDepth)
		{
			CoalCount = run.FuelHistory.Count;
			CompletedCount = run.CompletedCount;
			_stored = new Dictionary<EOre, int>(stored);
			_overflow = new Dictionary<EOre, int>(overflow);
		}

		/// <summary>LSH : 출격 종료 시 확정한 광물별 획득량 조회</summary>
		public int GetStoredAmount(EOre ore)
		{
			return _stored != null && _stored.TryGetValue(ore, out int amount) ? amount : 0;
		}

		/// <summary>LSH : 해당 출격에서 창고 한도를 초과한 수량 조회</summary>
		public int GetOverflowAmount(EOre ore)
		{
			return _overflow != null && _overflow.TryGetValue(ore, out int amount) ? amount : 0;
		}
	}
}
