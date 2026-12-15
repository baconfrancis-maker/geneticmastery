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
		public const int DefaultRushCumPerHour = 100;
		public const int DefaultImplantCumPerPoint = 10;
		public const float DefaultRemovalCostFactor = 1f;
		public const int DefaultTankCapacity = 5000;

		public int cumPerPoint = DefaultCumPerPoint;
		public int minCumCost = DefaultMinCumCost;
		public float architeMultiplier = DefaultArchiteMultiplier;
		public int fabricationWork = DefaultFabricationWork;
		public bool requireMeme = DefaultRequireMeme;
		public float cycleHours = DefaultCycleHours;
		public int rushCumPerHour = DefaultRushCumPerHour;
		public int implantCumPerPoint = DefaultImplantCumPerPoint;
		public float removalCostFactor = DefaultRemovalCostFactor;
		public int tankCapacity = DefaultTankCapacity;

		public void Reset()
		{
			cumPerPoint = DefaultCumPerPoint;
			minCumCost = DefaultMinCumCost;
			architeMultiplier = DefaultArchiteMultiplier;
			fabricationWork = DefaultFabricationWork;
			requireMeme = DefaultRequireMeme;
			cycleHours = DefaultCycleHours;
			rushCumPerHour = DefaultRushCumPerHour;
			implantCumPerPoint = DefaultImplantCumPerPoint;
			removalCostFactor = DefaultRemovalCostFactor;
			tankCapacity = DefaultTankCapacity;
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
			Scribe_Values.Look(ref rushCumPerHour, "rushCumPerHour", DefaultRushCumPerHour);
			Scribe_Values.Look(ref implantCumPerPoint, "implantCumPerPoint", DefaultImplantCumPerPoint);
			Scribe_Values.Look(ref removalCostFactor, "removalCostFactor", DefaultRemovalCostFactor);
			Scribe_Values.Look(ref tankCapacity, "tankCapacity", DefaultTankCapacity);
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
			ThingDef? pod = DefDatabase<ThingDef>.GetNamedSilentFail("BiosculpterPod");
			if (pod?.comps == null)
			{
				return;
			}
			foreach (CompProperties props in pod.comps)
			{
				if (props is CompProperties_BiosculpterPod_GeneCycle cycle)
				{
					cycle.durationDays = cycleHours / GenDate.HoursPerDay;
				}
				else if (props is CompProperties_Refuelable tank && tank.fuelFilter != null
					&& tank.fuelFilter.Allows(GMDefOf.Cumpilation_Cum))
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
			var view = new Rect(0f, 0f, inRect.width - 20f, 620f);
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
			s.rushCumPerHour = IntSlider(list, "GM_SettingRushCumPerHour", s.rushCumPerHour, 0, 1000, 10, GMSettings.DefaultRushCumPerHour);
			s.implantCumPerPoint = IntSlider(list, "GM_SettingImplantCumPerPoint", s.implantCumPerPoint, 0, 500, 5, GMSettings.DefaultImplantCumPerPoint);
			s.removalCostFactor = FloatSlider(list, "GM_SettingRemovalCostFactor", s.removalCostFactor, 0f, 5f, 0.25f,
				GMSettings.DefaultRemovalCostFactor, "{0:P0}");
			s.tankCapacity = IntSlider(list, "GM_SettingTankCapacity", s.tankCapacity, 500, 20000, 500, GMSettings.DefaultTankCapacity);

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
