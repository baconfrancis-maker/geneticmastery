using System;
using System.Linq;
using HarmonyLib;
using rjw;
using RimWorld;
using RJW_Onahole;
using RJW_Onahole.Comps;
using RJW_Onahole.Data;
using RJW_Onahole.Extensions;
using Verse;

namespace GeneticMastery.Onahole
{
	[StaticConstructorOnStartup]
	internal static class HarmonyInit
	{
		public const string CategoryPartnerBed = "GM.CumBalance.OnaholePartnerBed";
		public const string CategoryBedCap = "GM.CumBalance.OnaholeBedCap";

		static HarmonyInit()
		{
			var harmony = new Harmony("baconfrancis.geneticmastery.onahole");
			CumBalance.TryPatchCategory(harmony, typeof(HarmonyInit).Assembly, CategoryPartnerBed);
			CumBalance.TryPatchCategory(harmony, typeof(HarmonyInit).Assembly, CategoryBedCap);
			CumBalance.ExtraSinks.Add(OnaholeSink.Store);
		}
	}

	/// <summary>
	/// FIX 3 (part), the onahole bed's collector as a cum balance sink: takes fluid in fluid units and stores it
	/// in bed units, converted with the onahole extension's own factor (FluidBedUnits). Used for orgasms that
	/// are not inside anyone with no cum bucket in range, and for overflowing cumflation (CumBalance.cs).
	/// Uses only the extension's public API; no patch.
	/// </summary>
	internal static class OnaholeSink
	{
		public static float Store(Pawn pawn, Pawn? partner, SexFluidDef fluid, float fluidAmount)
		{
			if (fluid?.filth == null || fluidAmount <= 0f)
			{
				return fluidAmount;
			}
			Building_OnaholeBed? bed = BedFor(pawn, partner);
			float fluidPerUnit = fluid.FluidPerBedUnit();
			if (bed == null || fluidPerUnit <= 0f)
			{
				return fluidAmount;
			}
			// The collector converts only what is stored before its capacity runs out: a load bigger than the
			// headroom is stored, converted, and the overflow stored again but left unconverted (and anything past
			// that refused). Store again while it keeps taking fluid, then convert what is left once more.
			float units = fluidAmount / fluidPerUnit;
			for (int i = 0; i < 20 && units > 0.0001f; i++)
			{
				float remainder = bed.TryStoreCum(units, fluid.filth);
				bool progress = remainder < units - 0.0001f;
				units = remainder;
				if (!progress)
				{
					break;
				}
			}
			if (bed.FluidConsumer() is CompCumCollector collector && collector.IsEnabled)
			{
				FluidSetting setting = collector.GetFluidSetting(fluid);
				if (setting?.Disposition == FluidDisposition.AutoConvert)
				{
					collector.TryConvertFilth(setting);
				}
			}
			return units * fluidPerUnit;
		}

		/// <summary>The pawn's own bed, else the partner's (the bound onahole), else one the pawn is in or next to.</summary>
		public static Building_OnaholeBed? BedFor(Pawn pawn, Pawn? partner)
		{
			if (pawn == null)
			{
				return null;
			}
			Building_OnaholeBed? bed = pawn.OnaholeBed();
			if (HasCollector(bed))
			{
				return bed;
			}
			bed = partner?.OnaholeBed();
			if (HasCollector(bed))
			{
				return bed;
			}
			bed = pawn.OnaholeBedAdjacentOrInside();
			return HasCollector(bed) ? bed : null;
		}

		public static bool HasCollector(Building_OnaholeBed? bed) => bed != null && bed.FluidConsumer() != null;
	}

	/// <summary>
	/// PATCH ON RJW ONAHOLE EXTENSION (CompCumCollector.TryStoreFilth): the collector takes at most DeviceCap's items per
	/// ejaculation. It converts to items as it stores, so its own capacity never ran out and nothing flowed over.
	/// Patched here because every route into the bed ends here (our sink, the partner's bed, upstream's own filth).
	/// Returns what was stored; callers treat the rest as refused.
	/// </summary>
	[HarmonyPatchCategory(HarmonyInit.CategoryBedCap)]
	[HarmonyPatch(typeof(CompCumCollector), nameof(CompCumCollector.TryStoreFilth))]
	internal static class Patch_CompCumCollector_TryStoreFilth_Cap
	{
		private static void Prefix(CompCumCollector __instance, ref float amount, ThingDef filthDef, out float __state)
		{
			// Items per bed unit; 0 for a fluid that never becomes an item, which needs no cap.
			__state = __instance.TryMatchFluidSetting(filthDef)?.SexFluid.ConsumablesPerBedUnit() ?? 0f;
			if (__state > 0f)
			{
				amount = Math.Min(amount, DeviceCap.RoomIn(__instance.parent) / __state);
			}
		}

		private static void Postfix(CompCumCollector __instance, float __result, float __state) =>
			DeviceCap.Caught(__instance.parent, __result * __state);
	}

	/// <summary>
	/// FIX 3, PATCH ON RJW ONAHOLE EXTENSION (RJW_Onahole.Patches.SexUtility_Patch.CumFilthGenerator_Prefix, itself
	/// a prefix on rjw.SexUtility.CumFilthGenerator): upstream sends a pawn's orgasm filth into an onahole bed only
	/// if that pawn is bound to it or stands in or next to it, so the user's cum often spilled on the floor. When
	/// upstream finds no bed but the sex partner is bound to one, this does upstream's own work into the partner's
	/// bed (same amounts, same floor spill for what does not fit) and skips upstream. Otherwise upstream runs.
	/// Remove when the onahole extension also checks the partner's bed.
	/// </summary>
	[HarmonyPatchCategory(HarmonyInit.CategoryPartnerBed)]
	[HarmonyPatch(typeof(RJW_Onahole.Patches.SexUtility_Patch), nameof(RJW_Onahole.Patches.SexUtility_Patch.CumFilthGenerator_Prefix))]
	internal static class Patch_SexUtility_Patch_CumFilthGenerator_Prefix
	{
		private static bool Prefix(Pawn pawn, ref bool __result)
		{
			if (!GeneticMasteryMod.Settings.cbOnaholeBed || pawn == null || pawn.Dead || xxx.is_slime(pawn))
			{
				return true;
			}
			// Upstream's own lookup found a bed with a collector: leave it to upstream.
			if (OnaholeSink.HasCollector(pawn.OnaholeBed()) || OnaholeSink.HasCollector(pawn.OnaholeBedAdjacentOrInside()))
			{
				return true;
			}
			Pawn? partner = (pawn.jobs?.curDriver as JobDriver_Sex)?.Partner;
			Building_OnaholeBed? bed = partner?.OnaholeBed();
			if (bed == null || !OnaholeSink.HasCollector(bed))
			{
				return true;
			}

			// Upstream's loop, into the partner's bed.
			foreach (ISexPartHediff part in pawn.GetGenitalsList().OfType<ISexPartHediff>().Where(p => p.Def.produceFluidOnOrgasm))
			{
				HediffComp_SexPart comp = part.GetPartComp();
				SexFluidDef fluid = comp.Fluid;
				if (fluid?.filth == null)
				{
					continue;
				}
				float remainder = bed.TryStoreCum(SexUtility.GetPartFilthAmount(comp), fluid.filth);
				if (!RJWSettings.cum_filth)
				{
					continue;
				}
				remainder *= RJWSettings.cum_filth_multiplier;
				int count = Math.Min(45, (int)Math.Round(remainder));
				if (fluid.alwaysProduceFilth && count < 1)
				{
					count = 1;
				}
				if (count >= 1)
				{
					FilthMaker.TryMakeFilth(pawn.PositionHeld, pawn.MapHeld, fluid.filth, pawn.LabelIndefinite(), count, FilthSourceFlags.Pawn);
				}
			}
			__result = false; // skip RJW's own filth, as upstream does
			return false;
		}
	}
}
