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
		// Gene sculpter
		public const bool DefaultRequireMeme = true;
		public const float DefaultCycleHours = 8f;
		public const int DefaultRushCumPerStep = 100;
		public const int DefaultRushMaxSteps = 8;
		public const int DefaultImplantCumPerPoint = 10;
		public const float DefaultXenogermCostFactor = 3f;
		public const float DefaultRemovalCostFactor = 1f;
		public const int DefaultTankCapacity = 5000;
		public const int DefaultMinBodyCycleCost = 50;
		public const float DefaultGrowthDnaPerPoint = 10f;
		public const int DefaultExtractionBase = 100;
		public const int DefaultExtractionPerTrait = 25;
		public const int DefaultExtractionPerPoint = 10;

		// Huge balls gene (GM_RisingYield)
		public const float DefaultYieldPerDay = 0.5f;
		public const float DefaultYieldMax = 5f;
		public float yieldPerDay = DefaultYieldPerDay;
		public float yieldMax = DefaultYieldMax;

		public int cumPerPoint = DefaultCumPerPoint;
		public int minCumCost = DefaultMinCumCost;
		public float architeMultiplier = DefaultArchiteMultiplier;
		public int fabricationWork = DefaultFabricationWork;
		public bool requireMeme = DefaultRequireMeme;
		public float cycleHours = DefaultCycleHours;
		public int rushCumPerStep = DefaultRushCumPerStep;
		public int rushMaxSteps = DefaultRushMaxSteps;
		public int implantCumPerPoint = DefaultImplantCumPerPoint;
		public float xenogermCostFactor = DefaultXenogermCostFactor;
		public float removalCostFactor = DefaultRemovalCostFactor;
		public int tankCapacity = DefaultTankCapacity;
		public int minBodyCycleCost = DefaultMinBodyCycleCost;
		public float growthDnaPerPoint = DefaultGrowthDnaPerPoint;
		public int extractionBase = DefaultExtractionBase;
		public int extractionPerTrait = DefaultExtractionPerTrait;
		public int extractionPerPoint = DefaultExtractionPerPoint;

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
		public bool cbFluidReset = true;
		public bool cbFluidGenes = true;
		public const int DefaultMaxCumFilth = 300;
		public int maxCumFilth = DefaultMaxCumFilth;
		public const int DefaultMaxCumPerDevice = 250;
		public int maxCumPerDevice = DefaultMaxCumPerDevice;
		public const int DefaultMaxCumPerOrgasm = 1000;
		public int maxCumPerOrgasm = DefaultMaxCumPerOrgasm;
		public const float DefaultSpillEfficiency = 0.75f;
		public const float DefaultOverflowAllowance = 0.25f;
		public float spillEfficiency = DefaultSpillEfficiency;
		public float overflowAllowance = DefaultOverflowAllowance;

		public void Reset()
		{
			yieldPerDay = DefaultYieldPerDay;
			yieldMax = DefaultYieldMax;
			cumPerPoint = DefaultCumPerPoint;
			minCumCost = DefaultMinCumCost;
			architeMultiplier = DefaultArchiteMultiplier;
			fabricationWork = DefaultFabricationWork;
			requireMeme = DefaultRequireMeme;
			cycleHours = DefaultCycleHours;
			rushCumPerStep = DefaultRushCumPerStep;
			rushMaxSteps = DefaultRushMaxSteps;
			implantCumPerPoint = DefaultImplantCumPerPoint;
			xenogermCostFactor = DefaultXenogermCostFactor;
			removalCostFactor = DefaultRemovalCostFactor;
			tankCapacity = DefaultTankCapacity;
			minBodyCycleCost = DefaultMinBodyCycleCost;
			growthDnaPerPoint = DefaultGrowthDnaPerPoint;
			extractionBase = DefaultExtractionBase;
			extractionPerTrait = DefaultExtractionPerTrait;
			extractionPerPoint = DefaultExtractionPerPoint;
			cbBucketSplit = cbOverflowCapture = cbOnaholeBed = cbLivingCumbucket = cbMutualMasturbation = cbSpill = cbFilthCap = cbFluidFactorRefresh = cbFluidReset = cbFluidGenes = true;
			maxCumFilth = DefaultMaxCumFilth;
			maxCumPerDevice = DefaultMaxCumPerDevice;
			maxCumPerOrgasm = DefaultMaxCumPerOrgasm;
			spillEfficiency = DefaultSpillEfficiency;
			overflowAllowance = DefaultOverflowAllowance;
		}

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Values.Look(ref yieldPerDay, "yieldPerDay", DefaultYieldPerDay);
			Scribe_Values.Look(ref yieldMax, "yieldMax", DefaultYieldMax);
			Scribe_Values.Look(ref cumPerPoint, "cumPerPoint", DefaultCumPerPoint);
			Scribe_Values.Look(ref minCumCost, "minCumCost", DefaultMinCumCost);
			Scribe_Values.Look(ref architeMultiplier, "architeMultiplier", DefaultArchiteMultiplier);
			Scribe_Values.Look(ref fabricationWork, "fabricationWork", DefaultFabricationWork);
			Scribe_Values.Look(ref requireMeme, "requireMeme", DefaultRequireMeme);
			Scribe_Values.Look(ref cycleHours, "cycleHours", DefaultCycleHours);
			Scribe_Values.Look(ref rushCumPerStep, "rushCumPerStep", DefaultRushCumPerStep);
			Scribe_Values.Look(ref rushMaxSteps, "rushMaxSteps", DefaultRushMaxSteps);
			Scribe_Values.Look(ref implantCumPerPoint, "implantCumPerPoint", DefaultImplantCumPerPoint);
			Scribe_Values.Look(ref xenogermCostFactor, "xenogermCostFactor", DefaultXenogermCostFactor);
			Scribe_Values.Look(ref removalCostFactor, "removalCostFactor", DefaultRemovalCostFactor);
			Scribe_Values.Look(ref tankCapacity, "tankCapacity", DefaultTankCapacity);
			Scribe_Values.Look(ref minBodyCycleCost, "minBodyCycleCost", DefaultMinBodyCycleCost);
			Scribe_Values.Look(ref growthDnaPerPoint, "growthDnaPerPoint", DefaultGrowthDnaPerPoint);
			Scribe_Values.Look(ref extractionBase, "extractionBase", DefaultExtractionBase);
			Scribe_Values.Look(ref extractionPerTrait, "extractionPerTrait", DefaultExtractionPerTrait);
			Scribe_Values.Look(ref extractionPerPoint, "extractionPerPoint", DefaultExtractionPerPoint);
			Scribe_Values.Look(ref cbBucketSplit, "cbBucketSplit", true);
			Scribe_Values.Look(ref cbOverflowCapture, "cbOverflowCapture", true);
			Scribe_Values.Look(ref cbOnaholeBed, "cbOnaholeBed", true);
			Scribe_Values.Look(ref cbLivingCumbucket, "cbLivingCumbucket", true);
			Scribe_Values.Look(ref cbMutualMasturbation, "cbMutualMasturbation", true);
			Scribe_Values.Look(ref cbSpill, "cbSpill", true);
			Scribe_Values.Look(ref cbFilthCap, "cbFilthCap", true);
			Scribe_Values.Look(ref cbFluidFactorRefresh, "cbFluidFactorRefresh", true);
			Scribe_Values.Look(ref cbFluidReset, "cbFluidReset", true);
			Scribe_Values.Look(ref cbFluidGenes, "cbFluidGenes", true);
			Scribe_Values.Look(ref maxCumFilth, "maxCumFilth", DefaultMaxCumFilth);
			Scribe_Values.Look(ref maxCumPerDevice, "maxCumPerDevice", DefaultMaxCumPerDevice);
			Scribe_Values.Look(ref maxCumPerOrgasm, "maxCumPerOrgasm", DefaultMaxCumPerOrgasm);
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
			foreach (CompProperties props in GMDefOf.GM_GeneSculpter.comps)
			{
				if (props is CompProperties_BiosculpterPod_GeneCycle cycle)
				{
					cycle.durationDays = cycleHours * cycle.lengthFactor / GenDate.HoursPerDay;
				}
				else if (props is CompProperties_Refuelable tank)
				{
					tank.fuelCapacity = tankCapacity;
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
			var view = new Rect(0f, 0f, inRect.width - 20f, 1690f);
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
			s.rushCumPerStep = IntSlider(list, "GM_SettingRushCumPerStep", s.rushCumPerStep, 0, 1000, 10, GMSettings.DefaultRushCumPerStep);
			s.rushMaxSteps = IntSlider(list, "GM_SettingRushMaxSteps", s.rushMaxSteps, 1, 20, 1, GMSettings.DefaultRushMaxSteps);
			s.implantCumPerPoint = IntSlider(list, "GM_SettingImplantCumPerPoint", s.implantCumPerPoint, 0, 500, 5, GMSettings.DefaultImplantCumPerPoint);
			s.xenogermCostFactor = FloatSlider(list, "GM_SettingXenogermCostFactor", s.xenogermCostFactor, 0f, 10f, 0.5f,
				GMSettings.DefaultXenogermCostFactor, "x{0:0.#}");
			s.removalCostFactor = FloatSlider(list, "GM_SettingRemovalCostFactor", s.removalCostFactor, 0f, 5f, 0.25f,
				GMSettings.DefaultRemovalCostFactor, "{0:P0}");
			s.tankCapacity = IntSlider(list, "GM_SettingTankCapacity", s.tankCapacity, 500, 20000, 500, GMSettings.DefaultTankCapacity);
			s.minBodyCycleCost = IntSlider(list, "GM_SettingMinBodyCycleCost", s.minBodyCycleCost, 0, 1000, 10, GMSettings.DefaultMinBodyCycleCost);
			s.growthDnaPerPoint = FloatSlider(list, "GM_SettingGrowthDnaPerPoint", s.growthDnaPerPoint, 0f, 50f, 1f,
				GMSettings.DefaultGrowthDnaPerPoint, "{0:0.##}");
			s.extractionBase = IntSlider(list, "GM_SettingExtractionBase", s.extractionBase, 0, 1000, 10, GMSettings.DefaultExtractionBase);
			s.extractionPerTrait = IntSlider(list, "GM_SettingExtractionPerTrait", s.extractionPerTrait, 0, 200, 5, GMSettings.DefaultExtractionPerTrait);
			s.extractionPerPoint = IntSlider(list, "GM_SettingExtractionPerPoint", s.extractionPerPoint, 0, 100, 5, GMSettings.DefaultExtractionPerPoint);

			list.Gap(12f);
			Heading(list, "GM_SettingsYield");
			s.yieldPerDay = FloatSlider(list, "GM_SettingYieldPerDay", s.yieldPerDay, 0f, 10f, 0.25f, GMSettings.DefaultYieldPerDay, "+{0:0.##}");
			s.yieldMax = FloatSlider(list, "GM_SettingYieldMax", s.yieldMax, 1f, 100f, 1f, GMSettings.DefaultYieldMax, "x{0:0}");

			list.Gap(12f);
			Heading(list, "GM_SettingsCumBalance");
			list.Label("GM_SettingsCumBalanceDesc".Translate(), -1f, (string?)null);
			s.maxCumPerOrgasm = IntSlider(list, "GM_SettingMaxCumPerOrgasm", s.maxCumPerOrgasm, 0, 5000, 50, GMSettings.DefaultMaxCumPerOrgasm);
			s.maxCumPerDevice = IntSlider(list, "GM_SettingMaxCumPerDevice", s.maxCumPerDevice, 0, 2000, 50, GMSettings.DefaultMaxCumPerDevice);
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
			Check(list, "GM_SettingCbFluidReset", ref s.cbFluidReset);
			Check(list, "GM_SettingCbFluidGenes", ref s.cbFluidGenes);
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
