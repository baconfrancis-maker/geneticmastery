using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace GeneticMastery
{
	/// <summary>
	/// The gene sculpter (docs/DESIGN.md section 3): a biosculpter pod and a growth vat in one machine that runs on DNA.
	/// The building is a vanilla growth vat (children and embryos); its <see cref="CompGeneSculpterPod"/> is a vanilla
	/// biosculpter pod (cycles). Only one of the two works at a time. Neither uses nutrition: both drain the
	/// <see cref="CompDnaTank"/>, faster for genetically complex occupants.
	/// </summary>
	[StaticConstructorOnStartup]
	public class Building_GeneSculpter : Building_GrowthVat, IThingHolderWithDrawnPawn
	{
		private const int RateInterval = 250;

		/// <summary>Vanilla's internal food store of the vat. We keep it topped up while the cum tank has DNA.</summary>
		private static readonly AccessTools.FieldRef<Building_GrowthVat, float> ContainedNutrition =
			AccessTools.FieldRefAccess<Building_GrowthVat, float>("containedNutrition");

		private static readonly Func<Building_GrowthVat, Color> EmbryoColor =
			AccessTools.MethodDelegate<Func<Building_GrowthVat, Color>>(AccessTools.Method(typeof(Building_GrowthVat), "EmbryoColor"));

		// The fluid in the window: a layer behind the pod's smoked glass and one in front of it, or the smoke would turn
		// it grey. While a cycle runs, a third one adds light.
		private static readonly Material ClearFront = Fluid(Color.white, 0.22f);
		private static readonly Material IdleBack = Fluid(GeneSculpting.MilkWhite, 0.8f);
		private static readonly Material IdleFront = Fluid(GeneSculpting.MilkWhite, 0.62f);
		private static readonly Material Surface = Fluid(Color.white, 0.7f);
		private static readonly Material MilkBack = Fluid(GeneSculpting.MilkWhite, 0.9f);
		private static readonly Material MilkFront = Fluid(GeneSculpting.MilkWhite, 0.5f);
		private static readonly Material MilkLight = Light(GeneSculpting.MilkWhite);
		private static readonly Material RedBack = Fluid(GeneSculpting.ExtractionRed, 0.8f);
		private static readonly Material RedFront = Fluid(GeneSculpting.ExtractionRed, 0.4f);
		private static readonly Material RedLight = Light(GeneSculpting.ExtractionRed);

		/// <summary>The back layer's height: behind the occupant, in front of the pod's dark background.</summary>
		private const float BehindOccupant = -0.05f;

		private static Material Light(Color color) =>
			MaterialPool.MatFrom(BaseContent.WhiteTex, ShaderDatabase.MoteGlow, new Color(color.r, color.g, color.b, 0.2f));

		private static Material Fluid(Color color, float alpha) =>
			SolidColorMaterials.SimpleSolidColorMaterial(new Color(color.r, color.g, color.b, alpha));

		/// <summary>The bottom third of the upright vat glass is a metal cap, which would hide the pod's handle.</summary>
		private const float GlassCapPart = 0.33f;
		private const float GlassTop = 1f;
		private const float GlassBottom = -0.42f;
		private static readonly Mesh GlassWithoutCap = MakeGlassMesh();

		private CompGeneSculpterPod? pod;
		private CompDnaTank? tank;
		private float growthDnaPerDay = -1f;
		private float growthDnaDue;
		private Graphic? glass;
		private Graphic? fetus;
		private HumanEmbryo? fetusOf;

		public CompGeneSculpterPod Pod => pod ??= GetComp<CompGeneSculpterPod>();
		public CompDnaTank Tank => tank ??= GetComp<CompDnaTank>();

		/// <summary>The growth side is in use, or waiting for its child or embryo.</summary>
		public bool GrowthBusy => Working || selectedPawn != null || selectedEmbryo != null;

		/// <summary>The pawn growing inside (not an embryo, not a cycle's occupant), if any.</summary>
		public Pawn? GrowingPawn => Working && selectedPawn != null && innerContainer.Contains(selectedPawn) ? selectedPawn : null;

		/// <summary>Taking DNA from the tank right now.</summary>
		public bool Draining => Working || PodBusy;

		private bool PodBusy => Pod.State == BiosculpterPodState.Occupied;

		// ===== Growth on DNA =====

		/// <summary>DNA per day for the child or embryo inside: per complexity point, doubled for embryos as in vanilla.</summary>
		private float CurrentGrowthRate()
		{
			if (selectedEmbryo != null)
			{
				return GeneSculpting.PricePerDay(selectedEmbryo.GeneSet?.ComplexityTotal ?? 0) * 2f;
			}
			return selectedPawn != null ? GeneSculpting.PricePerDay(GeneSculpting.Complexity(selectedPawn)) : 0f;
		}

		protected override void Tick()
		{
			if (Working)
			{
				if (growthDnaPerDay < 0f || this.IsHashIntervalTick(RateInterval))
				{
					growthDnaPerDay = CurrentGrowthRate();
				}
				// An empty store makes vanilla starve the occupant.
				ContainedNutrition(this) = Tank.Fuel > 0f || growthDnaPerDay == 0f ? 1f : 0f;
			}
			else
			{
				growthDnaPerDay = -1f;
			}
			base.Tick();
			if (!Spawned)
			{
				return;
			}
			if (Working && PowerOn)
			{
				// Paid in whole points: a single tick's share is too small for the tank's float.
				growthDnaDue += growthDnaPerDay / GenDate.TicksPerDay;
				if (growthDnaDue >= 1f)
				{
					Tank.ConsumeFuel(growthDnaDue);
					growthDnaDue = 0f;
				}
			}
			// The vat and the pod both set the power use, each knowing only about itself.
			PowerComp.PowerOutputSet(Working || PodBusy);
		}

		public override AcceptanceReport CanAcceptPawn(Pawn pawn) =>
			PodBusy || Pod.queuedEnterJob != null ? "Occupied".Translate() : base.CanAcceptPawn(pawn);

		// ===== Menus and texts: vanilla's, minus nutrition =====

		public override IEnumerable<Gizmo> GetGizmos()
		{
			string copy = "CommandCopyZoneSettingsLabel".Translate();
			string paste = "CommandPasteZoneSettingsLabel".Translate();
			foreach (Gizmo gizmo in base.GetGizmos())
			{
				if (gizmo is Command_Action command)
				{
					string? label = command.defaultLabel;
					if (label == copy || label == paste || label == "DEV: Fill nutrition" || label == "DEV: Empty nutrition")
					{
						continue;
					}
					if (command.icon == InsertEmbryoIcon.Texture && PodBusy)
					{
						command.Disable("Occupied".Translate().CapitalizeFirst());
					}
				}
				yield return gizmo;
			}
		}

		public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
		{
			// Adults can never grow in it: drop the vat's "cannot enter: too old" line, they have the cycles.
			string cannotEnter = "CannotEnterBuilding".Translate(this);
			bool tooOld = selPawn.ageTracker.AgeBiologicalYearsFloat >= 18f;
			foreach (FloatMenuOption option in base.GetFloatMenuOptions(selPawn))
			{
				if (!tooOld || option.action != null || !option.Label.StartsWith(cannotEnter))
				{
					yield return option;
				}
			}
		}

		public override string GetInspectString()
		{
			string nutrition = "Nutrition".Translate() + ":";
			var text = new StringBuilder();
			foreach (string line in base.GetInspectString().Split('\n'))
			{
				if (!line.StartsWith(nutrition) && !line.NullOrEmpty())
				{
					text.AppendInNewLine(line.TrimEnd('\r'));
				}
			}
			if (Working)
			{
				text.AppendInNewLine("GM_GrowthDnaUse".Translate(CurrentGrowthRate().ToString("0.#")));
			}
			return text.ToString();
		}

		// ===== Drawing: the biosculpter pod's body with the growth vat's glass tube over its window =====

		// The pod shows its occupant behind the window, the vat above its base: use the pod's way for both.
		public new float HeldPawnDrawPos_Y => DrawPos.y - 0.03658537f;
		public new float HeldPawnBodyAngle => Rotation.Opposite.AsAngle;

		/// <summary>Sideways, the pod's window sits a little above the middle.</summary>
		private Vector3 WindowOffset => Rotation.IsHorizontal ? new Vector3(0f, 0f, 0.2f) : Vector3.zero;

		public override Vector3 PawnDrawOffset => base.PawnDrawOffset + WindowOffset;

		protected override void DrawAt(Vector3 drawLoc, bool flip = false)
		{
			// Not base.DrawAt: the vat stretches its glass over the whole building.
			Graphic.Draw(drawLoc, flip ? Rotation.Opposite : Rotation, this);
			SilhouetteUtility.DrawGraphicSilhouette(this, drawLoc);
			Comps_DrawAt(drawLoc, flip);
			Comps_PostDraw();

			if (Working && selectedPawn == null && selectedEmbryo != null && innerContainer.Contains(selectedEmbryo))
			{
				DrawEmbryo(selectedEmbryo);
			}
			SculpterScreens.Draw(DrawPos, Rotation, PowerOn, Draining,
				PodBusy && Pod.CurrentCycle is CompBiosculpterPod_ExtractDnaCycle);
			DrawFluid();
			// The vat's glass is teal: thinned out so the window looks white.
			glass ??= GraphicDatabase.Get<Graphic_Multi>("Things/Building/Misc/GrowthVat/GrowthVatTop", ShaderDatabase.Transparent,
				new Vector2(1f, 2f), new Color(1f, 1f, 1f, 0.25f));
			Vector3 glassPos = DrawPos + WindowOffset + Altitudes.AltIncVect * 0.25f;
			if (Rotation.IsHorizontal)
			{
				glass.Draw(glassPos, Rotation, this);
			}
			else
			{
				Graphics.DrawMesh(GlassWithoutCap, glassPos, Quaternion.identity, glass.MatSouth, 0);
			}
		}

		/// <summary>
		/// Empty: the window shows how full the cum tank is, measured against its target level. Full to the top and lit for
		/// an adult in a cycle, red for a DNA extraction. Just clear glass over children and embryos.
		/// </summary>
		private void DrawFluid()
		{
			if (PodBusy && Pod.Occupant is { } occupant && occupant.ageTracker.Adult)
			{
				bool extracting = Pod.CurrentCycle is CompBiosculpterPod_ExtractDnaCycle;
				DrawWindow(extracting ? RedBack : MilkBack, 0, SculpterWindow.Steps, BehindOccupant);
				DrawWindow(extracting ? RedFront : MilkFront, 0, SculpterWindow.Steps, Altitudes.AltInc * 0.2f);
				DrawWindow(extracting ? RedLight : MilkLight, 0, SculpterWindow.Steps, Altitudes.AltInc * 0.3f);
				return;
			}
			if (PodBusy || Working)
			{
				DrawWindow(ClearFront, 0, SculpterWindow.Steps, Altitudes.AltInc * 0.2f);
				return;
			}
			float full = Tank.TargetFuelLevel > 0f ? Tank.TargetFuelLevel : Tank.Props.fuelCapacity;
			int level = Mathf.RoundToInt(Mathf.Clamp01(Tank.Fuel / full) * SculpterWindow.Steps);
			if (level > 0)
			{
				DrawWindow(IdleBack, 0, level, BehindOccupant);
				DrawWindow(IdleFront, 0, level, Altitudes.AltInc * 0.2f);
				if (level < SculpterWindow.Steps)
				{
					DrawWindow(Surface, level, level + 1, Altitudes.AltInc * 0.2f);
				}
			}
		}

		private void DrawWindow(Material material, int from, int to, float height)
		{
			Vector3 pos = DrawPos;
			pos.y += height;
			Graphics.DrawMesh(SculpterWindow.Between(Rotation, from, to), pos, Quaternion.identity, material, 0);
		}

		private static Mesh MakeGlassMesh()
		{
			var mesh = new Mesh { name = "GM_GlassWithoutCap" };
			mesh.vertices = new[]
			{
				new Vector3(-0.5f, 0f, GlassBottom), new Vector3(-0.5f, 0f, GlassTop),
				new Vector3(0.5f, 0f, GlassTop), new Vector3(0.5f, 0f, GlassBottom),
			};
			mesh.uv = new[] { new Vector2(0f, GlassCapPart), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, GlassCapPart) };
			mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}

		private void DrawEmbryo(HumanEmbryo embryo)
		{
			if (fetus == null || fetusOf != embryo)
			{
				Color color = EmbryoColor(this);
				fetus = GraphicDatabase.Get<Graphic_Single>("Other/VatGrownFetus_LateStage", ShaderDatabase.Cutout, Vector2.one, color);
				fetusOf = embryo;
			}
			float size = Mathf.Lerp(0.4f, 0.95f, EmbryoGestationPct);
			Vector3 pos = DrawPos + PawnDrawOffset;
			pos.y = HeldPawnDrawPos_Y;
			Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(size, 1f, size)), fetus.MatSingle, 0);
		}
	}

	/// <summary>
	/// The biosculpter half: a vanilla pod without nutrition or biotuning, whose cycles drain DNA over their length.
	/// Vanilla's methods here are not virtual, so the rest of the rules are in GeneSculpterPatches.cs.
	/// </summary>
	public class CompGeneSculpterPod : CompBiosculpterPod
	{
		private static readonly AccessTools.FieldRef<CompBiosculpterPod, float> Nutrition =
			AccessTools.FieldRefAccess<CompBiosculpterPod, float>("liquifiedNutrition");
		private static readonly AccessTools.FieldRef<CompBiosculpterPod, float> TicksRemaining =
			AccessTools.FieldRefAccess<CompBiosculpterPod, float>("currentCycleTicksRemaining");
		private static readonly AccessTools.FieldRef<CompBiosculpterPod, int> PowerCutTicks =
			AccessTools.FieldRefAccess<CompBiosculpterPod, int>("currentCyclePowerCutTicks");

		/// <summary>DNA the running cycle still has to take from the tank, its rushes included.</summary>
		private double dnaOwed;
		/// <summary>DNA used but not yet taken out (paid in whole points).</summary>
		private double dnaDue;
		/// <summary>The running cycle stands still until someone refills the tank.</summary>
		private bool dry;
		private int lastDryMessageTick = -GenDate.TicksPerDay;

		public Building_GeneSculpter Sculpter => (Building_GeneSculpter)parent;
		public CompDnaTank Tank => Sculpter.Tank;

		/// <summary>What the running cycle still needs. Can be more than the tank holds: it is refilled along the way.</summary>
		public float DnaStillNeeded => State == BiosculpterPodState.Occupied ? (float)(dnaOwed + dnaDue) : 0f;

		/// <summary>The running cycle's price without rushes, which are priced after it.</summary>
		public int CyclePrice { get; private set; }

		// ===== Costs and rules =====

		public int DnaCostFor(CompBiosculpterPod_Cycle cycle, Pawn pawn) =>
			cycle is CompBiosculpterPod_GeneCycle gene
				? gene.DnaCostFor(pawn)
				: GeneSculpting.Price(GeneSculpting.Complexity(pawn), cycle.Props.durationDays);

		/// <summary>Minors only get gene work and healing, not the pleasure, ageing or other mods' cycles.</summary>
		public static bool CycleAllowedFor(CompBiosculpterPod_Cycle cycle, Pawn pawn) =>
			pawn.ageTracker.Adult || cycle is CompBiosculpterPod_GeneCycle || cycle is CompBiosculpterPod_HealingCycle;

		public void BeginDrain(int cost)
		{
			CyclePrice = cost;
			dnaOwed = cost;
			dnaDue = 0.0;
			dry = false;
		}

		/// <summary>A rush: spread over what is left of the cycle, like the rest of its price.</summary>
		public void AddToPrice(int cost) => dnaOwed += cost;

		/// <summary>
		/// Vanilla's pod is ready when it is full of nutrition, so ours is always full, except while the growth side is
		/// in use: "loading" then keeps cycles from starting and lets vanilla's haul job bring in the embryo.
		/// </summary>
		public void UpdateReadiness() => Nutrition(this) = Sculpter.GrowthBusy ? 0f : 5f;

		public override void PostSpawnSetup(bool respawningAfterLoad)
		{
			base.PostSpawnSetup(respawningAfterLoad);
			autoLoadNutrition = false;
			UpdateReadiness();
		}

		public override void CompTick()
		{
			UpdateReadiness();
			if (State == BiosculpterPodState.Occupied && PowerOn)
			{
				float left = TicksRemaining(this);
				float speed = CycleSpeedFactor;
				float part = GeneSculpting.PayStep(dnaOwed, left, speed, (float)(Tank.Fuel - dnaDue), out double pay, out float progress);
				dnaOwed -= pay;
				dnaDue += pay;
				bool finishing = left <= speed && part >= 1f;
				if (dnaDue >= 1.0 || finishing || part < 1f)
				{
					Tank.ConsumeFuel((float)dnaDue);
					dnaDue = 0.0;
				}
				dry = part < 1f;
				if (dry)
				{
					// Vanilla takes a whole step off below.
					TicksRemaining(this) = left - progress + speed;
					WarnDry();
				}
				if (finishing && CurrentCycle is CompBiosculpterPod_ExtractDnaCycle extraction)
				{
					extraction.Extract(Occupant);
				}
			}
			base.CompTick();
		}

		private void WarnDry()
		{
			int now = Find.TickManager.TicksGame;
			if (now - lastDryMessageTick >= GenDate.TicksPerDay)
			{
				lastDryMessageTick = now;
				Messages.Message("GM_CycleDryMessage".Translate(Occupant.Named("PAWN")), parent, MessageTypeDefOf.NegativeEvent, false);
			}
		}

		// The growth vat saves its contents under the same names on the same thing: keep the pod's data in its own node.
		public override void PostExposeData()
		{
			if (Scribe.EnterNode("gmSculpterPod"))
			{
				try
				{
					base.PostExposeData();
				}
				finally
				{
					Scribe.ExitNode();
				}
			}
			Scribe_Values.Look(ref dnaOwed, "gmDnaOwed", 0.0);
			Scribe_Values.Look(ref dnaDue, "gmDnaDue", 0.0);
			int price = CyclePrice;
			Scribe_Values.Look(ref price, "gmCyclePrice", 0);
			CyclePrice = price;
		}

		// ===== Menus: every cycle, gene work first =====

		public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
		{
			if (!selPawn.IsColonistPlayerControlled || selPawn.IsQuestLodger())
			{
				yield break;
			}
			string? reason = CannotUseNowReason() ?? CannotUseNowPawnReason(selPawn);
			if (reason != null)
			{
				yield return new FloatMenuOption(parent.LabelCap + ": " + reason, null);
				yield break;
			}
			foreach (FloatMenuOption option in CycleOptions(selPawn))
			{
				yield return FloatMenuUtility.DecoratePrioritizedTask(option, selPawn, parent);
			}
		}

		private List<FloatMenuOption> CycleOptions(Pawn pawn)
		{
			var options = new List<FloatMenuOption>();
			foreach (CompBiosculpterPod_Cycle cycle in AvailableCycles.OrderBy(c => c is CompBiosculpterPod_GeneCycle ? 0 : 1))
			{
				if (!CycleAllowedFor(cycle, pawn))
				{
					continue;
				}
				if (cycle is CompBiosculpterPod_GeneCycle gene)
				{
					if (gene.MenuOption(pawn) is { } option)
					{
						// Above everything else in the right-click menu, such as "prioritize refueling".
						option.Priority = MenuOptionPriority.High;
						options.Add(option);
					}
					continue;
				}
				string label = cycle.Props.LabelCap;
				string? reason = CannotUseNowCycleReason(cycle) ?? CannotUseNowPawnCycleReason(pawn, cycle);
				if (reason != null)
				{
					options.Add(new FloatMenuOption(label + ": " + reason, null));
					continue;
				}
				CompBiosculpterPod_Cycle c = cycle;
				int ticks = Mathf.RoundToInt(cycle.Props.durationDays * GenDate.TicksPerDay / GetCycleSpeedFactorForPawn(pawn));
				options.Add(new FloatMenuOption(
					"GM_CycleOption".Translate(label, Tank.CostLabel(DnaCostFor(cycle, pawn)), ticks.ToStringTicksToPeriod()),
					() => PrepareCycleJob(pawn, pawn, c, EnterBiosculpterJob())));
			}
			return options;
		}

		public override IEnumerable<Gizmo> CompGetGizmosExtra()
		{
			if (parent.Faction != Faction.OfPlayer)
			{
				yield break;
			}
			if (State == BiosculpterPodState.Occupied)
			{
				yield return new Command_Action
				{
					defaultLabel = "BiosculpterInteruptCycle".Translate(),
					defaultDesc = "GM_InterruptCycleDesc".Translate(),
					icon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel"),
					action = () => EjectContents(true, true),
					activateSound = SoundDefOf.Designate_Cancel,
				};
				Gizmo? select = Building.SelectContainedItemGizmo(parent, Occupant);
				if (select != null)
				{
					yield return select;
				}
				if (DebugSettings.ShowDevGizmos)
				{
					yield return new Command_Action
					{
						defaultLabel = "DEV: complete cycle",
						action = () => TicksRemaining(this) = 10f,
					};
				}
				yield break;
			}
			if (Sculpter.GrowthBusy)
			{
				yield break;
			}
			var sculpt = new Command_Action
			{
				defaultLabel = "GM_SculptMenu".Translate(),
				defaultDesc = "GM_SculptMenuDesc".Translate(),
				icon = ThingDefOf.Genepack.uiIcon,
				action = OpenPawnMenu,
			};
			string? reason = CannotUseNowReason();
			if (reason != null)
			{
				sculpt.Disable(reason);
			}
			yield return sculpt;
		}

		private void OpenPawnMenu()
		{
			var options = new List<FloatMenuOption>();
			foreach (Pawn colonist in parent.Map.mapPawns.FreeColonistsSpawned)
			{
				if (!colonist.IsColonistPlayerControlled || colonist.IsQuestLodger() || colonist.Downed)
				{
					continue;
				}
				Pawn pawn = colonist;
				string? reason = CannotUseNowPawnReason(pawn);
				options.Add(reason != null
					? new FloatMenuOption(pawn.LabelShortCap + ": " + reason, null)
					: new FloatMenuOption(pawn.LabelShortCap, () => Find.WindowStack.Add(new FloatMenu(CycleOptions(pawn))), pawn, Color.white));
			}
			if (options.Count == 0)
			{
				options.Add(new FloatMenuOption("NoViablePawns".Translate(), null));
			}
			Find.WindowStack.Add(new FloatMenu(options));
		}

		public override string? CompInspectStringExtra()
		{
			if (!parent.Spawned)
			{
				return null;
			}
			if (State != BiosculpterPodState.Occupied)
			{
				string? key = queuedEnterJob?.biosculpterCycleKey;
				return key.NullOrEmpty() || queuedPawn == null ? null
					: "BiosculpterPodCycleStandby".Translate(GetCycle(key).Props.label.Named("CYCLE"), queuedPawn.Named("PAWN")).Resolve();
			}
			var text = new StringBuilder();
			text.Append("BiosculpterPodCycleLabel".Translate()).Append(": ").Append(CurrentCycle?.Props.LabelCap);
			text.AppendLine().Append("Contains".Translate()).Append(": ").Append(Occupant.NameShortColored.Resolve());
			if (!PowerOn)
			{
				text.AppendLine().Append("BiosculpterCycleNoPowerInterrupt"
					.Translate((GenDate.TicksPerDay - PowerCutTicks(this)).ToStringTicksToPeriod().Named("TIME"))
					.Colorize(ColorLibrary.RedReadable));
			}
			text.AppendLine().Append("BiosculpterCycleTimeRemaining".Translate()).Append(": ")
				.Append(((int)(TicksRemaining(this) / CycleSpeedFactor)).ToStringTicksToPeriod().Colorize(ColoredText.DateTimeColor));
			if (DnaStillNeeded >= 0.5f)
			{
				text.AppendLine().Append("GM_CycleDnaLeft".Translate(Mathf.RoundToInt(DnaStillNeeded)));
			}
			if (dry && PowerOn)
			{
				text.AppendLine().Append("GM_CycleDry".Translate().Resolve().Colorize(ColorLibrary.RedReadable));
			}
			return text.ToString();
		}
	}

	/// <summary>
	/// The cum tank: vanilla's refuel mechanic, filled by haulers with cum (1 cum = 1 DNA) or by DNA extraction. What is
	/// inside is DNA, not cum any more: it can't be taken out, and is lost with the building.
	/// </summary>
	public class CompDnaTank : CompRefuelable
	{
		/// <summary>
		/// Why a cycle with this price can't start yet, or null. The tank doesn't have to hold all of it: filled to its target
		/// level is enough, haulers bring the rest while the cycle runs. With no target, nobody does, so then it takes a full tank.
		/// </summary>
		public string? StartReason(int cost)
		{
			// Haulers stop when less than 1 is missing.
			float full = (TargetFuelLevel > 0f ? TargetFuelLevel : Props.fuelCapacity) - 1f;
			return TooLowReason(Mathf.CeilToInt(Mathf.Min(cost, full)));
		}

		/// <summary>Why the tank can't pay this at once, or null.</summary>
		public string? TooLowReason(int cost) =>
			Fuel + 0.01f < cost ? "GM_TankTooLow".Translate(cost, Mathf.FloorToInt(Fuel)) : null;

		/// <summary>"960 DNA", and how much of it is still to be brought while the cycle runs, if it can start now.</summary>
		public string CostLabel(int cost) =>
			Fuel + 0.01f < cost && StartReason(cost) == null
				? "GM_DnaCostTopUp".Translate(cost, Mathf.CeilToInt(cost - Fuel))
				: "GM_DnaCost".Translate(cost);

		public override void CompTick()
		{
			base.CompTick();
			// The tank got smaller (setting): haulers would go on filling towards a level it can't reach.
			if (parent.IsHashIntervalTick(250) && TargetFuelLevel > Props.fuelCapacity)
			{
				TargetFuelLevel = Props.fuelCapacity;
			}
		}

		// Vanilla drops the remaining fuel as items here.
		public override void PostDestroy(DestroyMode mode, Map previousMap)
		{
		}
	}

	/// <summary>Costs and shared numbers of the gene sculpter.</summary>
	public static class GeneSculpting
	{
		/// <summary>The glow of a running cycle.</summary>
		public static readonly Color MilkWhite = new Color(0.96f, 0.95f, 0.88f);

		/// <summary>The glow and fluid of a DNA extraction.</summary>
		public static readonly Color ExtractionRed = new Color(0.72f, 0.06f, 0.05f);

		private static GMSettings S => GeneticMasteryMod.Settings;

		/// <summary>Total complexity of the pawn's active genes (endogenes and xenogenes).</summary>
		public static int Complexity(Pawn pawn) => pawn.genes?.GenesListForReading.Where(g => !g.Overridden).Sum(g => g.def.biostatCpx) ?? 0;

		/// <summary>Total metabolism of the pawn's active genes.</summary>
		public static int Metabolism(Pawn pawn) => pawn.genes?.GenesListForReading.Where(g => !g.Overridden).Sum(g => g.def.biostatMet) ?? 0;

		/// <summary>DNA per day of work on someone of this complexity. Few genes still count as a few points.</summary>
		public static int PricePerDay(int complexity) => Math.Max(S.minComplexity, complexity) * S.dnaPerPoint;

		/// <summary>The one price rule: complexity x days. Uses a cycle's normal length, so speeding it up isn't cheaper.</summary>
		public static int Price(int complexity, float days) => Mathf.RoundToInt(PricePerDay(complexity) * days);

		/// <summary>
		/// One tick of a running cycle: its share of what is still owed. With less than that in the tank, it uses what there
		/// is and gets only that far. Returns the part of the share that was paid, 0 to 1.
		/// </summary>
		public static float PayStep(double owed, float left, float speed, float inTank, out double pay, out float progress)
		{
			float step = Mathf.Min(speed, left);
			double share = left > 0f ? owed * step / left : owed;
			// Rounding can leave a crumb unpaid at the end: don't wait for that.
			float part = owed > 0.05 ? Mathf.Clamp01((float)(inTank / share)) : 1f;
			pay = share * part;
			progress = step * part;
			return part;
		}

		/// <summary>DNA a prisoner yields: a base amount, plus some per trait and per point of complexity.</summary>
		public static int ExtractionYield(Pawn pawn) => S.extractionBase
			+ (pawn.story?.traits?.allTraits.Count ?? 0) * S.extractionPerTrait
			+ Math.Max(0, Complexity(pawn)) * S.extractionPerPoint;

		public static bool ColonyFollowsMeme()
		{
			if (!S.requireMeme)
			{
				return true;
			}
			Ideo? ideo = Faction.OfPlayer?.ideos?.PrimaryIdeo;
			return ideo != null && ideo.HasMeme(GMDefOf.GM_GeneticMastery);
		}

		public static void PowerOutputSet(this CompPower comp, bool working)
		{
			if (comp is CompPowerTrader trader)
			{
				trader.PowerOutput = -(working ? comp.Props.PowerConsumption : comp.Props.idlePowerDraw);
			}
		}
	}

	/// <summary>
	/// Shows the gene sculpter in the build menu only while the colony follows Genetic Mastery. Done here rather than with
	/// the meme's addDesignators so the "needs the meme" setting applies too.
	/// </summary>
	public class PlaceWorker_GeneSculpter : PlaceWorker
	{
		public override bool IsBuildDesignatorVisible(BuildableDef def) => GeneSculpting.ColonyFollowsMeme();
	}

	[StaticConstructorOnStartup]
	internal static class GeneSculpterSetup
	{
		static GeneSculpterSetup()
		{
			// Every cycle of the vanilla pod, other mods' included (Cumpilation's fluid cycles), without copying their XML.
			List<CompProperties> ours = GMDefOf.GM_GeneSculpter.comps;
			var keys = new HashSet<string>(ours.OfType<CompProperties_BiosculpterPod_BaseCycle>().Select(c => c.key));
			ThingDef vanilla = GMDefOf.BiosculpterPod;
			ours.AddRange(vanilla.comps.OfType<CompProperties_BiosculpterPod_BaseCycle>().Where(c => keys.Add(c.key)).ToList());

			// Vanilla looks up pods by comp for "Carry X to biosculpter pod". Ours takes nobody that way.
			AccessTools.Field(typeof(CompBiosculpterPod), "cachedPodDefs").SetValue(null, DefDatabase<ThingDef>.AllDefs
				.Where(d => d != GMDefOf.GM_GeneSculpter && d.GetCompProperties<CompProperties_BiosculpterPod>() != null).ToList());
		}
	}

	// ===== Vanilla looks for growth vats by def, so the gene sculpter needs its own work givers =====

	public class WorkGiver_EnterGeneSculpter : WorkGiver_EnterGrowthVat
	{
		public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForDef(GMDefOf.GM_GeneSculpter);
	}

	public class WorkGiver_CarryToGeneSculpter : WorkGiver_CarryToGrowthVat
	{
		public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForDef(GMDefOf.GM_GeneSculpter);
	}

	/// <summary>Brings the chosen embryo. (Vanilla's version would also haul food.)</summary>
	public class WorkGiver_HaulEmbryoToGeneSculpter : WorkGiver_Scanner
	{
		public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForDef(GMDefOf.GM_GeneSculpter);
		public override PathEndMode PathEndMode => PathEndMode.Touch;

		public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
			t is Building_GeneSculpter { selectedEmbryo: { Spawned: true } embryo } sculpter
			&& !sculpter.innerContainer.Contains(embryo)
			&& embryo.Map == pawn.Map
			&& !t.IsBurning()
			&& pawn.Map.designationManager.DesignationOn(t, DesignationDefOf.Deconstruct) == null
			&& pawn.CanReserve(t, 1, -1, null, forced)
			&& !embryo.IsForbidden(pawn)
			&& pawn.CanReserveAndReach(embryo, PathEndMode.OnCell, Danger.Deadly, 1, 1);

		public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
		{
			if (t is not Building_GeneSculpter { selectedEmbryo: { } embryo })
			{
				return null;
			}
			Job job = HaulAIUtility.HaulToContainerJob(pawn, embryo, t);
			job.count = 1;
			return job;
		}
	}
}
