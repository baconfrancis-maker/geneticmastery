using System;
using System.Collections.Generic;
using System.Linq;
using Cumpilation.Common;
using Cumpilation.Oscillation;
using HarmonyLib;
using rjw;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// FIX 8, PATCH ON CUMPILATION (Cumpilation.Oscillation.Patch_OnOrgasm_SpawnHediffs_And_ChangeSeverityOfHediffs.Postfix,
	/// itself a postfix on rjw.SexUtility.SatisfyPersonal): an orgasm changes the severity of blue balls (x1 to x4 cum) and
	/// drained (x0.1 to x1), but their HediffComp_ChangeFluidfactorBasedOnSeverity only applies the new severity to the
	/// penis's fluid multiplier every 2000 ticks (about 33 s). Until then the card shows the old amount, and another
	/// orgasm in that window still gets the old multiplier (a full x4 right after blue balls were emptied). This applies
	/// it right after upstream's orgasm postfix, with upstream's own numbers (CalculateOutput, lastMultiplier), so its
	/// next timed update finds nothing to change. Remove when Cumpilation updates the multiplier on orgasm.
	/// Also undoes the old multiplier on every part (upstream's loop divides the second part by the new value).
	/// </summary>
	[HarmonyPatchCategory(CumBalance.CategoryFluidFactorRefresh)]
	[HarmonyPatch(typeof(Patch_OnOrgasm_SpawnHediffs_And_ChangeSeverityOfHediffs),
		nameof(Patch_OnOrgasm_SpawnHediffs_And_ChangeSeverityOfHediffs.Postfix))]
	internal static class Patch_Cumpilation_Oscillation_RefreshFluidFactor
	{
		private static readonly AccessTools.FieldRef<HediffComp_ChangeFluidfactorBasedOnSeverity, float> LastMultiplier =
			AccessTools.FieldRefAccess<HediffComp_ChangeFluidfactorBasedOnSeverity, float>("lastMultiplier");

		private static readonly Func<HediffComp_ChangeFluidfactorBasedOnSeverity, float> CalculateOutput =
			AccessTools.MethodDelegate<Func<HediffComp_ChangeFluidfactorBasedOnSeverity, float>>(
				AccessTools.Method(typeof(HediffComp_ChangeFluidfactorBasedOnSeverity), "CalculateOutput"));

		private static void Postfix(SexProps props)
		{
			Pawn? pawn = props?.pawn;
			if (!CumBalance.Settings.cbFluidFactorRefresh || pawn?.health?.hediffSet == null || props!.orgasms == 0)
			{
				return;
			}
			foreach (Hediff hediff in pawn.health.hediffSet.hediffs.ToList())
			{
				HediffComp_ChangeFluidfactorBasedOnSeverity? comp = hediff.TryGetComp<HediffComp_ChangeFluidfactorBasedOnSeverity>();
				if (comp != null)
				{
					Refresh(comp, pawn);
				}
			}
		}

		/// <summary>Upstream's CompPostTick body without the 2000-tick wait.</summary>
		private static void Refresh(HediffComp_ChangeFluidfactorBasedOnSeverity comp, Pawn pawn)
		{
			List<ISexPartHediff> parts = comp.Props.GetSexPartHediffs(pawn).ToList();
			if (parts.Count == 0)
			{
				return;
			}
			ref float last = ref LastMultiplier(comp);
			float output = CalculateOutput(comp);
			if (output == last)
			{
				return;
			}
			bool undo = last != float.MinValue && last > 0f;
			foreach (ISexPartHediff part in parts)
			{
				HediffComp_SexPart partComp = part.GetPartComp();
				if (undo)
				{
					partComp.partFluidMultiplier /= last;
				}
				partComp.partFluidMultiplier *= output;
			}
			last = output;
		}
	}
}
