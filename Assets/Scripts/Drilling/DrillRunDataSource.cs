using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 실제 굴착 상태와 출격 결과를 HUD와 정산 화면에 전달</summary>
	[DisallowMultipleComponent]
	public sealed class DrillRunDataSource : MiningDataSource
	{
		#region ===== 굴착 정보 =====

		[SerializeField] private DrillRunController _controller;
		[SerializeField] private DepthController _depth;
		[SerializeField] private StratumController _strata;
		[SerializeField] private DroneFlightView _droneView;

		private readonly Dictionary<OreType, int> _oreCounts = new Dictionary<OreType, int>();
		private Transform _rewardDrone;

		public override Transform DroneTransform => _rewardDrone;
		public override bool IsRunning => _controller.Run.State == DrillRunState.Drilling;
		public override double CurrentDepth => _controller.Run.Depth;
		public override double HighestDepth => _controller.HighestDepth;
		public override double HighestDepthAtRunStart => _controller.HighestDepthAtStart;
		public override double CurrentFuel => _controller.Run.Fuel;
		public override double MaxFuel => _controller.Run.MaxFuel;
		public override StratumData CurrentStratum => _strata.CurrentStratum;
		public override IReadOnlyList<StratumData> StratumDatas => _strata.StratumDatas;
		public override IReadOnlyDictionary<OreType, int> OreCounts => _oreCounts;

		#endregion ===== 굴착 정보 =====

		#region ===== 홀로그램 드론 =====

		public bool CanActivateHologram => _controller.Run.CanActivateHologram(_controller.HologramUnlocked);
		public double HologramRemaining => _controller.Run.HologramRemaining;
		public double HologramCooldownRemaining => _controller.Run.HologramCooldownRemaining;

		/// <summary>LSH : AS02 퀘스트 완료 여부를 받아 홀로그램 드론 사용을 허용</summary>
		public void SetHologramUnlocked(bool unlocked)
		{
			_controller.SetHologramUnlocked(unlocked);
		}

		/// <summary>LSH : HUD에서 홀로그램 드론 발동을 요청</summary>
		public bool TryActivateHologram()
		{
			return _controller.Run.TryActivateHologram(_controller.HologramUnlocked);
		}

		#endregion ===== 홀로그램 드론 =====

		#region ===== 이벤트 연결 =====

		/// <summary>LSH : 프리팹에 드론 위치 참조가 없으면 같은 출격의 드론 연출을 연결</summary>
		internal void ConnectDroneView(DroneFlightView view)
		{
			if (_droneView == null || !_droneView.isActiveAndEnabled)
			{
				_droneView = view;
			}
		}

		/// <summary>LSH : 굴착과 지층 변경 이벤트 등록</summary>
		private void OnEnable()
		{
			SubscribeEvents();
		}

		/// <summary>LSH : 굴착과 지층 변경 이벤트 해제</summary>
		private void OnDisable()
		{
			UnsubscribeEvents();
		}

		/// <summary>LSH : 출격부터 정산까지 화면에 표시할 정보 연결</summary>
		private void SubscribeEvents()
		{
			_depth.OnExpeditionStarted += HandleRunStarted;
			_depth.OnDepthChanged += HandleDepthChanged;
			_depth.OnHighestDepthChanged += RaiseHighestDepthChanged;
			_strata.OnStratumChanged += RaiseStratumChanged;
			_controller.Run.FuelSpent += RaiseFuelChanged;
			_controller.RewardProcessed += HandleReward;
			_controller.RunEnded += HandleRunEnded;
			_controller.RunRestored += HandleRunRestored;
			_controller.DashFinished += RaiseRunRefreshed;
		}

		/// <summary>LSH : 재활성화 시 같은 보상과 결과가 중복 전달되지 않도록 구독 해제</summary>
		private void UnsubscribeEvents()
		{
			_depth.OnExpeditionStarted -= HandleRunStarted;
			_depth.OnDepthChanged -= HandleDepthChanged;
			_depth.OnHighestDepthChanged -= RaiseHighestDepthChanged;
			_strata.OnStratumChanged -= RaiseStratumChanged;
			_controller.Run.FuelSpent -= RaiseFuelChanged;
			_controller.RewardProcessed -= HandleReward;
			_controller.RunEnded -= HandleRunEnded;
			_controller.RunRestored -= HandleRunRestored;
			_controller.DashFinished -= RaiseRunRefreshed;
		}

		#endregion ===== 이벤트 연결 =====

		#region ===== 출격 / 정산 =====

		/// <summary>LSH : 이번 출격의 광물 표시와 최고 기록 비교 기준 초기화</summary>
		private void HandleRunStarted()
		{
			RefreshOreCounts();
			RaiseRunStarted();
		}

		private void HandleRunRestored()
		{
			RefreshOreCounts();
			RaiseRunRefreshed();
			if (_controller.Run.State == DrillRunState.Result)
			{
				RaiseResultRestored(ToRunResult(_controller.LastResult));
			}
		}

		private void RefreshOreCounts()
		{
			_oreCounts.Clear();
			_rewardDrone = null;

			// 이어하기에서는 저장된 수량만 표시하고 획득 연출은 재생하지 않음
			foreach (EOre ore in Enum.GetValues(typeof(EOre)))
			{
				int count = _controller.GetStoredAmount(ore);
				if (count > 0)
				{
					_oreCounts[GetOreType(ore)] = count;
				}
			}
		}

		/// <summary>LSH : 같은 가동 시점의 깊이와 잔여 연료 전달</summary>
		private void HandleDepthChanged(double depth)
		{
			RaiseDepthChanged(depth);
			RaiseFuelChanged(CurrentFuel, MaxFuel);
		}

		/// <summary>LSH : 실제 입고량만 정산에 반영하고 석탄과 초과 광물은 획득 연출로 구분</summary>
		private void HandleReward(Guid runId, Guid rewardId, EOre ore, bool overflow)
		{
			_rewardDrone = _droneView != null ? _droneView.GetRewardTransform(rewardId) : null;
			if (ore == EOre.Coal)
			{
				RaiseFuelChanged(CurrentFuel, MaxFuel);
				RaiseOreGained(new OreGainResult(OreType.Coal, 1, 1, 0, 0));
				return;
			}

			OreType type = GetOreType(ore);
			int count = _controller.GetStoredAmount(ore);
			if (!overflow)
			{
				_oreCounts[type] = count;
				RaiseOreCountChanged(type, count);
			}

			RaiseOreGained(new OreGainResult(type, 1, overflow ? 0 : 1, overflow ? 1 : 0, count));
		}

		/// <summary>LSH : 창고 광물을 HUD 슬롯에 해당하는 종류로 변환</summary>
		private static OreType GetOreType(EOre ore)
		{
			return ore switch
			{
				EOre.Copper => OreType.Copper,
				EOre.Iron => OreType.Iron,
				EOre.Gold => OreType.Gold,
				EOre.Diamond => OreType.Diamond,
				EOre.Abyssite => OreType.AbyssStone,
				_ => throw new ArgumentOutOfRangeException(nameof(ore))
			};
		}

		/// <summary>LSH : 현재 굴착 중인 출격에만 수동 귀환 요청</summary>
		public override void RequestReturn()
		{
			if (IsRunning)
			{
				_controller.TryReturn(_controller.Run.RunId);
			}
		}

		/// <summary>LSH : 확정된 출격 기록을 정산 화면의 결과 형식으로 전달</summary>
		private void HandleRunEnded(DrillRunResult result)
		{
			RaiseRunEnded(ToRunResult(result));
		}

		private RunResult ToRunResult(DrillRunResult result)
		{
			_rewardDrone = null;
			RunEndReason reason = result.EndReason switch
			{
				"연료 소진" => RunEndReason.FuelEmpty,
				"수동 귀환" => RunEndReason.ManualReturn,
				"엔딩" => RunEndReason.GoalReached,
				_ => throw new ArgumentOutOfRangeException(nameof(result.EndReason))
			};

			return new RunResult(result.RunId.ToString(), reason, result.Elapsed,
				result.Depth, result.HighestDepth, result.HighestDepth > HighestDepthAtRunStart);
		}

		#endregion ===== 출격 / 정산 =====
	}
}
