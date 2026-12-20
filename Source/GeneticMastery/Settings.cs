using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>Player-tunable numbers. Defaults are the author's balance (docs/DESIGN.md).</summary>
	public class GMSettings : ModSettings
	{
		// Gene fabrication
		public const int DefaultCumPerPoint = 100;
		public const int DefaultMinCumCost = 100;
		public const float DefaultArchiteMultiplier = 2f;
		public const int DefaultFabricationWork = 4000;
		// Biosculpter gene cycles
		public const bool DefaultRequireMeme = true;
		public const float DefaultCycleHours = 8f;
		public const float DefaultXenogermCycleDays = 2f;
		public const int DefaultRushCumPerStep = 100;
		public const int DefaultRushMaxSteps = 8;
		public const int DefaultImplantCumPerPoint = 10;
		public const float DefaultRemovalCostFactor = 1f;
		public const int DefaultTankCapacity = 5000;
		// Growth vat
		public const int DefaultVatTankCapacity = 1000;

		public int cumPerPoint = DefaultCumPerPoint;
		public int minCumCost = DefaultMinCumCost;
		public float architeMultiplier = DefaultArchiteMultiplier;
		public int fabricationWork = DefaultFabricationWork;
		public bool requireMeme = DefaultRequireMeme;
		public float cycleHours = DefaultCycleHours;
		public float xenogermCycleDays = DefaultXenogermCycleDays;
		public int rushCumPerStep = DefaultRushCumPerStep;
		public int rushMaxSteps = DefaultRushMaxSteps;
		public int implantCumPerPoint = DefaultImplantCumPerPoint;
		public float removalCostFactor = DefaultRemovalCostFactor;
		public int tankCapacity = DefaultTankCapacity;
		public int vatTankCapacity = DefaultVatTankCapacity;

		// Cum balance: fixes to other mods (CumBalance.cs). On by default; each can be turned off, e.g. once
		// upstream fixes it, without touching the others.
		public bool cbBucketSplit = true;
		public bool cbOverflowCapture = true;
		public bool cbOnaholeBed = true;
		public bool cbLivingCumbucket = true;
		public bool cbMutualMasturbation = true;
		public bool cbSpill = true;
		public bool cbFilthCap = true;
		public bool cbFluidFactorRefresh = true;
		public const int DefaultMaxCumFilth = 300;
		public int maxCumFilth = DefaultMaxCumFilth;
		public const float DefaultSpillEfficiency = 0.75f;
		public const float DefaultOverflowAllowance = 0.25f;
		public float spillEfficiency = DefaultSpillEfficiency;
		public float overflowAllowance = DefaultOverflowAllowance;

		public void Reset()
		{
			cumPerPoint = DefaultCumPerPoint;
			minCumCost = DefaultMinCumCost;
			architeMultiplier = DefaultArchiteMultiplier;
			fabricationWork = DefaultFabricationWork;
			requireMeme = DefaultRequireMeme;
			cycleHours = DefaultCycleHours;
			xenogermCycleDays = DefaultXenogermCycleDays;
			rushCumPerStep = DefaultRushCumPerStep;
			rushMaxSteps = DefaultRushMaxSteps;
			implantCumPerPoint = DefaultImplantCumPerPoint;
			removalCostFactor = DefaultRemovalCostFactor;
			tankCapacity = DefaultTankCapacity;
			vatTankCapacity = DefaultVatTankCapacity;
			cbBucketSplit = cbOverflowCapture = cbOnaholeBed = cbLivingCumbucket = cbMutualMasturbation = cbSpill = cbFilthCap = cbFluidFactorRefresh = true;
			maxCumFilth = DefaultMaxCumFilth;
			spillEfficiency = DefaultSpillEfficiency;
			overflowAllowance = DefaultOverflowAllowance;
		}

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Values.Look(ref cumPerPoint, "cumPerPoint", DefaultCumPerPoint);
			Scribe_Values.Look(ref minCumCost, "minCumCost", DefaultMinCumCost);
			Scribe_Values.Look(ref architeMultiplier, "architeMultiplier", DefaultArchiteMultiplier);
			Scribe_Values.Look(ref fabricationWork, "fabricationWork", DefaultFabricationWork);
			Scribe_Values.Look(ref requireMeme, "requireMeme", DefaultRequireMeme);
			Scribe_Values.Look(ref cycleHours, "cycleHours", DefaultCycleHours);
			Scribe_Values.Look(ref xenogermCycleDays, "xenogermCycleDays", DefaultXenogermCycleDays);
			Scribe_Values.Look(ref rushCumPerStep, "rushCumPerStep", DefaultRushCumPerStep);
			Scribe_Values.Look(ref rushMaxSteps, "rushMaxSteps", DefaultRushMaxSteps);
			Scribe_Values.Look(ref implantCumPerPoint, "implantCumPerPoint", DefaultImplantCumPerPoint);
			Scribe_Values.Look(ref removalCostFactor, "removalCostFactor", DefaultRemovalCostFactor);
			Scribe_Values.Look(ref tankCapacity, "tankCapacity", DefaultTankCapacity);
			Scribe_Values.Look(ref vatTankCapacity, "vatTankCapacity", DefaultVatTankCapacity);
			Scribe_Values.Look(ref cbBucketSplit, "cbBucketSplit", true);
			Scribe_Values.Look(ref cbOverflowCapture, "cbOverflowCapture", true);
			Scribe_Values.Look(ref cbOnaholeBed, "cbOnaholeBed", true);
			Scribe_Values.Look(ref cbLivingCumbucket, "cbLivingCumbucket", true);
			Scribe_Values.Look(ref cbMutualMasturbation, "cbMutualMasturbation", true);
			Scribe_Values.Look(ref cbSpill, "cbSpill", true);
			Scribe_Values.Look(ref cbFilthCap, "cbFilthCap", true);
			Scribe_Values.Look(ref cbFluidFactorRefresh, "cbFluidFactorRefresh", true);
			Scribe_Values.Look(ref maxCumFilth, "maxCumFilth", DefaultMaxCumFilth);
			Scribe_Values.Look(ref spillEfficiency, "spillEfficiency", DefaultSpillEfficiency);
			Scribe_Values.Look(ref overflowAllowance, "overflowAllowance", DefaultOverflowAllowance);
		}

		/// <summary>
		/// Pushes the settings that live in defs (work amount, cycle length, tank size) into the loaded defs.
		/// Called once defs are loaded and whenever the settings window closes. Cost settings are read live.
		/// </summary>
		public void ApplyToDefs()
		{
			foreach (string name in new[] { "GM_FabricateGene", "GM_FabricateArchiteGene" })
			{
				RecipeDef? recipe = DefDatabase<RecipeDef>.GetNamedSilentFail(name);
				if (recipe != null)
				{
					recipe.workAmount = fabricationWork;
				}
			}
			ApplyToBuilding("BiosculpterPod", tankCapacity);
			ApplyToBuilding("GrowthVat", vatTankCapacity);
		}

		private void ApplyToBuilding(string defName, int capacity)
		{
			ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
			if (def?.comps == null)
			{
				return;
			}
			foreach (CompProperties props in def.comps)
			{
				if (props is CompProperties_BiosculpterPod_XenogermCycle xenogermCycle)
				{
					xenogermCycle.durationDays = xenogermCycleDays;
				}
				else if (props is CompProperties_BiosculpterPod_GeneCycle cycle)
				{
					cycle.durationDays = cycleHours / GenDate.HoursPerDay;
				}
				else if (props is CompProperties_Refuelable tank && tank.fuelFilter != null
					&& tank.fuelFilter.Allows(GMDefOf.Cumpilation_Cum))
				{
					tank.fuelCapacity = capacity;
				}
			}
		}
	}

	public class GeneticMasteryMod : Mod
	{
		public static GMSettings Settings = new GMSettings();
		private Vector2 scroll;

		public GeneticMasteryMod(ModContentPack content) : base(content)
		{
			Settings = GetSettings<GMSettings>();
		}

		public override string SettingsCategory() => "Genetic Mastery";

		public override void WriteSettings()
		{
			base.WriteSettings();
			Settings.ApplyToDefs();
		}

		public override void DoSettingsWindowContents(Rect inRect)
		{
			GMSettings s = Settings;
			var view = new Rect(0f, 0f, inRect.width - 20f, 1300f);
			Widgets.BeginScrollView(inRect, ref scroll, view, true);
			var list = new Listing_Standard();
			list.Begin(view);

			Heading(list, "GM_SettingsFabrication");
			s.cumPerPoint = IntSlider(list, "GM_SettingCumPerPoint", s.cumPerPoint, 10, 500, 10, GMSettings.DefaultCumPerPoint);
			s.minCumCost = IntSlider(list, "GM_SettingMinCumCost", s.minCumCost, 0, 1000, 10, GMSettings.DefaultMinCumCost);
			s.architeMultiplier = FloatSlider(list, "GM_SettingArchiteMultiplier", s.architeMultiplier, 1f, 5f, 0.25f,
				GMSettings.DefaultArchiteMultiplier, "x{0}");
			s.fabricationWork = IntSlider(list, "GM_SettingFabricationWork", s.fabricationWork, 500, 20000, 500, GMSettings.DefaultFabricationWork);

			list.Gap(12f);
			Heading(list, "GM_SettingsCycles");
			list.CheckboxLabeled("GM_SettingRequireMeme".Translate(), ref s.requireMeme, "GM_SettingRequireMemeDesc".Translate(), 0f, 1f);
			s.cycleHours = FloatSlider(list, "GM_SettingCycleHours", s.cycleHours, 0.25f, 24f, 0.25f, GMSettings.DefaultCycleHours, "{0} h");
			s.xenogermCycleDays = FloatSlider(list, "GM_SettingXenogermCycleDays", s.xenogermCycleDays, 0.25f, 5f, 0.25f,
				GMSettings.DefaultXenogermCycleDays, "{0} d");
			s.rushCumPerStep = IntSlider(list, "GM_SettingRushCumPerStep", s.rushCumPerStep, 0, 1000, 10, GMSettings.DefaultRushCumPerStep);
			s.rushMaxSteps = IntSlider(list, "GM_SettingRushMaxSteps", s.rushMaxSteps, 1, 20, 1, GMSettings.DefaultRushMaxSteps);
			s.implantCumPerPoint = IntSlider(list, "GM_SettingImplantCumPerPoint", s.implantCumPerPoint, 0, 500, 5, GMSettings.DefaultImplantCumPerPoint);
			s.removalCostFactor = FloatSlider(list, "GM_SettingRemovalCostFactor", s.removalCostFactor, 0f, 5f, 0.25f,
				GMSettings.DefaultRemovalCostFactor, "{0:P0}");
			s.tankCapacity = IntSlider(list, "GM_SettingTankCapacity", s.tankCapacity, 500, 20000, 500, GMSettings.DefaultTankCapacity);
			s.vatTankCapacity = IntSlider(list, "GM_SettingVatTankCapacity", s.vatTankCapacity, 100, 10000, 100, GMSettings.DefaultVatTankCapacity);

			list.Gap(12f);
			Heading(list, "GM_SettingsCumBalance");
			list.Label("GM_SettingsCumBalanceDesc".Translate(), -1f, (string?)null);
			Check(list, "GM_SettingCbSpill", ref s.cbSpill);
			s.spillEfficiency = FloatSlider(list, "GM_SettingSpillEfficiency", s.spillEfficiency, 0f, 1f, 0.05f,
				GMSettings.DefaultSpillEfficiency, "{0:P0}");
			s.overflowAllowance = FloatSlider(list, "GM_SettingOverflowAllowance", s.overflowAllowance, 0f, 2f, 0.05f,
				GMSettings.DefaultOverflowAllowance, "{0:0.00}");
			Check(list, "GM_SettingCbFilthCap", ref s.cbFilthCap);
			s.maxCumFilth = IntSlider(list, "GM_SettingMaxCumFilth", s.maxCumFilth, 50, 3000, 50, GMSettings.DefaultMaxCumFilth);
			Check(list, "GM_SettingCbBucketSplit", ref s.cbBucketSplit);
			Check(list, "GM_SettingCbOverflow", ref s.cbOverflowCapture);
			Check(list, "GM_SettingCbMutualMasturbation", ref s.cbMutualMasturbation);
			Check(list, "GM_SettingCbFluidFactorRefresh", ref s.cbFluidFactorRefresh);
			Check(list, "GM_SettingCbOnaholeBed", ref s.cbOnaholeBed);
			Check(list, "GM_SettingCbLivingCumbucket", ref s.cbLivingCumbucket);

			list.Gap(18f);
			if (list.ButtonText("GM_SettingsReset".Translate(), null, 0.3f))
			{
				s.Reset();
			}
			list.End();
			Widgets.EndScrollView();
		}

		private static void Heading(Listing_Standard list, string key)
		{
			Text.Font = GameFont.Medium;
			list.Label(key.Translate(), -1f, (string?)null);
			Text.Font = GameFont.Small;
			list.GapLine(6f);
		}

		private static void Check(Listing_Standard list, string key, ref bool value)
		{
			list.CheckboxLabeled(key.Translate(), ref value, (key + "Desc").Translate(), 0f, 1f);
		}

		private static int IntSlider(Listing_Standard list, string key, int value, int min, int max, int step, int def)
		{
			string label = key.Translate(value) + "  " + "GM_SettingDefault".Translate(def);
			float v = list.SliderLabeled(label, value, min, max, 0.55f, (key + "Desc").Translate());
			return Mathf.Clamp(Mathf.RoundToInt(v / step) * step, min, max);
		}

		private static float FloatSlider(Listing_Standard list, string key, float value, float min, float max, float step,
			float def, string format)
		{
			string label = key.Translate(string.Format(format, value)) + "  "
				+ "GM_SettingDefault".Translate(string.Format(format, def));
			float v = list.SliderLabeled(label, value, min, max, 0.55f, (key + "Desc").Translate());
			return Mathf.Clamp(Mathf.Round(v / step) * step, min, max);
		}
	}

	[StaticConstructorOnStartup]
	internal static class ApplySettingsOnStartup
	{
		static ApplySettingsOnStartup()
		{
			GeneticMasteryMod.Settings.ApplyToDefs();
		}
	}
}
