using System;
using System.Collections.Generic;
using System.Linq;
using Cumpilation.Common;
using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using HarmonyLib;
using rjw;
using RimWorld;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// FIX 6, "fill to capacity, spill the rest" (cum balance, patches on RJW and Cumpilation).
	/// Upstream, a load that goes inside someone is all poured into each receiving system: RJW feeds the whole load
	/// as food (the food need clamps the excess away), Cumpilation's cumflation takes it all (clamped at 3.0, the
	/// rest vanishes, then the overflow job sprays down to 1.0) and its stuffing takes it all (clamped at 1.0, the
	/// rest vanishes). A huge load was mostly lost, and double penetration counted it twice.
	///
	/// Here one orgasm's load per genital goes into a ledger. In order, each system takes only what fits:
	/// swallowing (oral: only what the receiver's food need has room for, at its own cum nutrition), cumflation
	/// (up to 1.0 + the overflow allowance, so the overflow job only runs briefly) and stuffing (up to
	/// Cumpilation's combined maximum, 1.0). What is left spills at the spill efficiency: into the receiver's
	/// onahole bed, else cum buckets in range of the receiver, else onto the floor.
	/// Loads that fit (any normal pawn) behave exactly as before.
	/// Remove when Cumpilation spills excess instead of discarding it.
	/// </summary>
	public static class CumSpill
	{
		public const string Category = "GM.CumBalance.Spill";

		private static GMSettings Settings => GeneticMasteryMod.Settings;

		// The open ledger: fluid left per giving genital during one SexUtility.TransferFluids call.
		private static Dictionary<Hediff, float>? ledger;
		private static Pawn? ledgerGiver, ledgerReceiver;

		internal static bool Enabled => Settings.cbSpill;

		/// <summary>Same roles as Cumpilation's TransferFluids postfixes: props.pawn gives to props.partner.</summary>
		private static bool GivesToPartner(SexProps props)
			=> (!props.isReceiver && !props.isRevese) || (props.isReceiver && props.isRevese);

		internal static void Open(SexProps props)
		{
			ledger = null;
			if (!Enabled || props?.pawn == null || !props.hasPartner() || props.usedCondom || !GivesToPartner(props))
			{
				return;
			}
			bool cumflates = Cumpilation.Settings.EnableCumflation && CumflationUtility.IsSexTypeThatCanCumflate(props);
			bool stuffs = Cumpilation.Settings.EnableStuffing && StuffingUtility.IsSexTypeThatCanCumstuff(props);
			if (!cumflates && !stuffs)
			{
				return;
			}
			var open = new Dictionary<Hediff, float>();
			foreach (ISexPartHediff part in FluidUtility.GetGenitalsWithFluids(props.pawn))
			{
				if ((cumflates && CumflationUtility.CanCumflate(part)) || (stuffs && StuffingUtility.CanStuff(part)))
				{
					float amount = part.GetPartComp().FluidAmount;
					if (amount > 0f && part is Hediff hediff)
					{
						open[hediff] = amount;
					}
				}
			}
			if (open.Count > 0)
			{
				ledger = open;
				ledgerGiver = props.pawn;
				ledgerReceiver = props.partner;
			}
		}

		/// <summary>Spills what is left in the ledger and closes it.</summary>
		internal static void Close(bool spill)
		{
			Dictionary<Hediff, float>? open = ledger;
			Pawn? giver = ledgerGiver, receiver = ledgerReceiver;
			ledger = null;
			ledgerGiver = ledgerReceiver = null;
			if (!spill || open == null || giver == null || receiver == null)
			{
				return;
			}
			foreach (KeyValuePair<Hediff, float> entry in open)
			{
				if (entry.Value > 0.01f && entry.Key is ISexPartHediff part)
				{
					Spill(receiver, giver, part.GetPartComp().Fluid, entry.Value);
				}
			}
		}

		/// <summary>
		/// What a receiving system may take from this genital: the ledger's remainder while a ledger is open, else
		/// the whole load (a call from outside sex, e.g. another mod).
		/// </summary>
		internal static float Available(ISexPartHediff part, out bool fromLedger)
		{
			fromLedger = ledger != null && part is Hediff hediff && ledger.ContainsKey(hediff);
			return fromLedger ? ledger![(Hediff)part] : part.GetPartComp().FluidAmount;
		}

		/// <summary>Records what a system took. Without a ledger, the rest spills right away.</summary>
		internal static void Took(ISexPartHediff part, bool fromLedger, float available, float taken, Pawn receiver, Pawn giver)
		{
			float left = Math.Max(0f, available - taken);
			if (fromLedger)
			{
				ledger![(Hediff)part] = left;
			}
			else if (left > 0.01f)
			{
				Spill(receiver, giver, part.GetPartComp().Fluid, left);
			}
		}

		internal static bool HasLedgerEntry(ISexPartHediff part) => ledger != null && part is Hediff h && ledger.ContainsKey(h);

		/// <summary>
		/// Fluid units of this fluid the pawn's food need has room for, at the nutrition it gets from it
		/// (FoodUtility.NutritionForEater, so cum digestion genes count). Null when the fluid feeds nothing.
		/// </summary>
		internal static float? SwallowCapacity(Pawn receiver, SexFluidDef fluid)
		{
			Need_Food? food = receiver?.needs?.food;
			if (food == null || fluid == null)
			{
				return null;
			}
			float perFluid;
			if (fluid.consumable != null && fluid.consumableFluidRatio > 0f)
			{
				perFluid = FoodUtility.NutritionForEater(receiver, ThingMaker.MakeThing(fluid.consumable)) * fluid.consumableFluidRatio;
			}
			else
			{
				perFluid = fluid.baseNutrition;
			}
			if (perFluid <= 0f)
			{
				return null;
			}
			return Math.Max(0f, food.MaxLevel - food.CurLevel) / perFluid;
		}

		/// <summary>
		/// Spills <paramref name="fluidAmount"/> (fluid units) from the receiver at the spill efficiency: its onahole
		/// bed, then cum buckets in range of it, then floor filth: each takes what the one before had no room for (RJW's cap of 45, and only if RJW makes cum filth).
		/// </summary>
		public static void Spill(Pawn receiver, Pawn giver, SexFluidDef fluid, float fluidAmount)
		{
			float amount = fluidAmount * Settings.spillEfficiency;
			if (fluid == null || amount <= 0f || receiver?.MapHeld == null)
			{
				return;
			}
			amount = CumBalance.TryExtraSinks(receiver, giver, fluid, amount);
			if (amount <= 0f)
			{
				return;
			}
			amount = CumBalance.SpawnInGatherers(fluid, amount, CumBalance.GatherersFor(receiver, fluid), randomRound: true);
			if (amount <= 0f || fluid.filth == null || !RJWSettings.cum_filth)
			{
				return;
			}
			FluidGatheringDef? gatheringDef = GatheringUtility.LookupFluidGatheringDef(fluid);
			float fluidPerFilth = gatheringDef != null && gatheringDef.filthNecessaryForOneUnit > 0
				? gatheringDef.fluidRequiredForOneUnit / gatheringDef.filthNecessaryForOneUnit
				: 2.5f;
			int count = Math.Min(45, GenMath.RoundRandom(amount / Math.Max(0.01f, fluidPerFilth)));
			if (count > 0)
			{
				FilthMaker.TryMakeFilth(receiver.PositionHeld, receiver.MapHeld, fluid.filth, giver?.LabelIndefinite() ?? "", count, FilthSourceFlags.Pawn);
			}
		}
	}

	/// <summary>Opens the ledger before RJW transfers the load; spills the rest after every postfix (Cumpilation's).</summary>
	[HarmonyPatchCategory(CumSpill.Category)]
	[HarmonyPatch(typeof(SexUtility), nameof(SexUtility.TransferFluids))]
	internal static class Patch_SexUtility_TransferFluids_Spill
	{
		[HarmonyPriority(Priority.First)]
		private static void Prefix(SexProps props) => CumSpill.Open(props);

		// Finalizers run after all postfixes, so Cumpilation's cumflation and stuffing have taken their share.
		private static void Finalizer(Exception? __exception) => CumSpill.Close(spill: __exception == null);
	}

	/// <summary>
	/// PATCH ON RJW (SexUtility.IngestFluids), oral: feeds only what the receiver's food need has room for. RJW
	/// feeds the whole load and the food need clamps the rest away (a 3000 fluid load is 120 cum items, about 2.4
	/// nutrition). The swallowed share leaves the ledger; the rest goes on to stuffing and spill. Done by scaling the
	/// part's fluid multiplier for the duration of the call, so RJW's own code (nutrition, thirst, ingestion doers)
	/// runs unchanged on the smaller amount.
	/// Also: RJW limits what the receiver gets to what the GIVER can pay, at baseNutritionCost nutrition per fluid
	/// unit. Cum sets no cost, so it is RJW's default of 1 nutrition per mL: a giver with 0.8 food passes on 0.8 mL,
	/// one cum item (0.02 nutrition) whatever the load. The cost is lowered for the call to at most
	/// giver food / amount, which leaves the giver's payment exactly as before (min(amount x cost, food), at most
	/// 15% of max) but no longer shrinks the swallowed amount.
	/// </summary>
	[HarmonyPatchCategory(CumSpill.Category)]
	[HarmonyPatch(typeof(SexUtility), nameof(SexUtility.IngestFluids))]
	internal static class Patch_SexUtility_IngestFluids_Swallow
	{
		private static void Prefix(Pawn receiver, Pawn giver, ISexPartHediff fromPart, out (float multiplier, float cost) __state)
		{
			__state = (-1f, -1f);
			OutputCap.suspended = false;
			if (!CumSpill.Enabled || fromPart == null)
			{
				return;
			}
			HediffComp_SexPart comp = fromPart.GetPartComp();
			SexFluidDef? fluid = comp.Fluid;
			if (fluid == null)
			{
				return;
			}
			if (CumSpill.HasLedgerEntry(fromPart))
			{
				float? capacity = CumSpill.SwallowCapacity(receiver, fluid);
				if (capacity != null)
				{
					float available = CumSpill.Available(fromPart, out bool fromLedger);
					float swallowed = Math.Min(available, capacity.Value);
					CumSpill.Took(fromPart, fromLedger, available, swallowed, receiver, null!);
					float full = comp.FluidAmount;
					if (full > 0f && swallowed < full - 0.001f)
					{
						__state.multiplier = comp.partFluidMultiplier;
						// From the uncapped amount, with the output cap off for the call: it would cut the swallowed share again.
						comp.partFluidMultiplier *= swallowed / OutputCap.RawFluid(comp);
						OutputCap.suspended = true;
					}
				}
			}
			// The giver's payment must not cap what is swallowed (see above). Not for fluids with ingestion doers
			// (Cumpilation's slug): they get the amount too, and their effects were tuned on the small one.
			Need_Food? giverFood = giver?.needs?.food;
			float amount = comp.FluidAmount;
			if (giverFood != null && fluid.ingestionDoers.NullOrEmpty() && fluid.baseNutritionCost > 0f && amount > 0f && amount * fluid.baseNutritionCost > giverFood.CurLevel)
			{
				__state.cost = fluid.baseNutritionCost;
				fluid.baseNutritionCost = giverFood.CurLevel / amount;
			}
		}

		private static void Finalizer(ISexPartHediff fromPart, (float multiplier, float cost) __state)
		{
			OutputCap.suspended = false;
			if (__state.multiplier >= 0f)
			{
				fromPart.GetPartComp().partFluidMultiplier = __state.multiplier;
			}
			if (__state.cost >= 0f && fromPart.GetPartComp().Fluid is SexFluidDef fluid)
			{
				fluid.baseNutritionCost = __state.cost;
			}
		}
	}

	/// <summary>
	/// PATCH ON CUMPILATION (CumflationUtility.CumflatePawn), replaces: upstream's checks and hooks (condom, sex
	/// type, CanBeCumflated, CanCumflate, FluidAmountRequiredToCumflatePawn, thoughts at 0.6, source storage,
	/// overflow job over 1.01), but it fills only up to 1.0 + the overflow allowance; the rest stays in the ledger
	/// and spills.
	/// </summary>
	[HarmonyPatchCategory(CumSpill.Category)]
	[HarmonyPatch(typeof(CumflationUtility), nameof(CumflationUtility.CumflatePawn))]
	internal static class Patch_CumflationUtility_CumflatePawn_Spill
	{
		private static bool Prefix(Pawn inflator, Pawn inflated, SexProps props)
		{
			if (!CumSpill.Enabled)
			{
				return true;
			}
			if (inflated == null || inflator == null || props == null || props.usedCondom
				|| !CumflationUtility.IsSexTypeThatCanCumflate(props) || !CumflationUtility.CanBeCumflated(inflated))
			{
				return false; // upstream's early outs; an open ledger spills it all
			}
			float ceiling = 1f + GeneticMasteryMod.Settings.overflowAllowance;
			foreach (ISexPartHediff genital in FluidUtility.GetGenitalsWithFluids(inflator).Where(g => CumflationUtility.CanCumflate(g)).ToList())
			{
				SexFluidDef fluid = genital.GetPartComp().Fluid;
				float available = CumSpill.Available(genital, out bool fromLedger);
				float perSeverity = CumflationUtility.FluidAmountRequiredToCumflatePawn(inflated, fluid);
				if (available <= 0f || perSeverity <= 0f)
				{
					continue;
				}
				Hediff? existing = inflated.health.hediffSet.GetFirstHediffOfDef(Cumpilation.DefOfs.Cumpilation_Cumflation);
				float room = Math.Max(0f, ceiling - (existing?.Severity ?? 0f)) * perSeverity;
				float taken = Math.Min(available, room);
				if (taken > 0f)
				{
					Hediff hediff = CumflationUtility.GetOrCreateCumflationHediff(inflated);
					hediff.Severity += taken / perSeverity;
					if (hediff.Severity >= 0.6f)
					{
						CumflationUtility.GiveCumflationThoughts(inflated);
					}
					FluidUtility.StoreFluidSource(hediff, inflator, fluid, taken);
					if (hediff.Severity > 1.01f)
					{
						CumflationUtility.TryQueueOverflowingCumflation(inflated);
					}
				}
				CumSpill.Took(genital, fromLedger, available, taken, inflated, inflator);
			}
			return false;
		}
	}

	/// <summary>
	/// PATCH ON CUMPILATION (StuffingUtility.StuffPawn), replaces: upstream's checks and hooks (condom, sex type,
	/// CanBeStuffed, CanStuff, animals, FluidAmountRequiredToStuffPawn, GetMaximumCombinedStuffingSeverity, source
	/// storage), but it fills only the room left under the combined maximum; the rest stays in the ledger and
	/// spills. Upstream instead added up to 1.0 and shrank the other stuffing hediffs to make room.
	/// </summary>
	[HarmonyPatchCategory(CumSpill.Category)]
	[HarmonyPatch(typeof(StuffingUtility), nameof(StuffingUtility.StuffPawn))]
	internal static class Patch_StuffingUtility_StuffPawn_Spill
	{
		private static bool Prefix(Pawn inflator, Pawn inflated, SexProps props)
		{
			if (!CumSpill.Enabled)
			{
				return true;
			}
			if (inflated == null || inflator == null || props == null || props.usedCondom
				|| !StuffingUtility.IsSexTypeThatCanCumstuff(props) || !StuffingUtility.CanBeStuffed(inflated))
			{
				return false;
			}
			foreach (ISexPartHediff genital in FluidUtility.GetGenitalsWithFluids(inflator).Where(g => StuffingUtility.CanStuff(g)).ToList())
			{
				SexFluidDef fluid = genital.GetPartComp().Fluid;
				if (inflated.IsAnimal() && !StuffingUtility.CanStuffAnimals(fluid))
				{
					continue;
				}
				if (!DefDatabase<StuffingDef>.AllDefs.Any(d => d.fluid == fluid))
				{
					continue; // upstream would throw here
				}
				float available = CumSpill.Available(genital, out bool fromLedger);
				float perSeverity = StuffingUtility.FluidAmountRequiredToStuffPawn(inflated, fluid);
				if (available <= 0f || perSeverity <= 0f)
				{
					continue;
				}
				float room = Math.Max(0f, StuffingUtility.GetMaximumCombinedStuffingSeverity(inflated)
					- StuffingUtility.SumUpAllStuffingSeverities(inflated)) * perSeverity;
				float taken = Math.Min(available, room);
				if (taken > 0f)
				{
					Hediff hediff = StuffingUtility.GetOrCreateStuffHediff(inflated, fluid);
					hediff.Severity += taken / perSeverity;
					FluidUtility.StoreFluidSource(hediff, inflator, fluid, taken);
				}
				CumSpill.Took(genital, fromLedger, available, taken, inflated, inflator);
			}
			return false;
		}
	}
}
