using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// The vanilla gene assembler, plus a bill stack so it can also fabricate genes from cum
	/// (Patches/GeneAssembler_GM_Fabrication.xml points the GeneAssembler def at this class).
	/// Everything vanilla (xenogerm assembly, gizmos, inspect string) is inherited unchanged.
	/// </summary>
	public class Building_GeneAssemblerWithBills : Building_GeneAssembler, IBillGiver
	{
		private BillStack billStack;
		private CompPowerTrader? powerComp;

		public Building_GeneAssemblerWithBills()
		{
			billStack = new BillStack(this);
		}

		public BillStack BillStack => billStack;

		public IEnumerable<IntVec3> IngredientStackCells => GenAdj.CellsOccupiedBy(this);

		// Same rules as a vanilla work table: needs power. (Fuel and breakdowns don't apply to the assembler.)
		public bool CurrentlyUsableForBills() => UsableForBillsAfterFueling();

		public bool UsableForBillsAfterFueling() => powerComp == null || powerComp.PowerOn;

		public void Notify_BillDeleted(Bill bill) { }

		public override void SpawnSetup(Map map, bool respawningAfterLoad)
		{
			base.SpawnSetup(map, respawningAfterLoad);
			powerComp = GetComp<CompPowerTrader>();
		}

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Deep.Look(ref billStack, "billStack", this);
			if (Scribe.mode == LoadSaveMode.PostLoadInit && billStack == null)
			{
				billStack = new BillStack(this);
			}
		}
	}

	/// <summary>
	/// Bills tab for the gene assembler. Vanilla's ITab_Bills only works on Building_WorkTable, so this draws the same
	/// bill list (BillStack.DoListing) for any bill giver.
	/// </summary>
	public class ITab_GeneFabricationBills : ITab
	{
		private Vector2 scroll;
		private float viewHeight = 1000f;

		public ITab_GeneFabricationBills()
		{
			size = new Vector2(420f, 480f);
			labelKey = "TabBills";
		}

		private IBillGiver? Giver => SelThing as IBillGiver;

		// Assemblers built before this mod (vanilla class) don't take bills: hide the tab for them.
		public override bool IsVisible => Giver != null;

		protected override void FillTab()
		{
			IBillGiver? giver = Giver;
			if (giver == null)
			{
				return;
			}
			Rect rect = new Rect(0f, 0f, size.x, size.y).ContractedBy(10f);
			giver.BillStack.DoListing(rect, () => RecipeOptions(giver), ref scroll, ref viewHeight);
		}

		private List<FloatMenuOption> RecipeOptions(IBillGiver giver)
		{
			Thing thing = (Thing)giver;
			List<FloatMenuOption> options = thing.def.AllRecipes
				.Where(r => r.AvailableNow && r.AvailableOnNow(thing))
				.Select(r => new FloatMenuOption(r.LabelCap, () => giver.BillStack.AddBill(BillUtility.MakeNewBill(r, null))))
				.ToList();
			if (options.Count == 0)
			{
				options.Add(new FloatMenuOption("NoneBrackets".Translate(), null));
			}
			return options;
		}
	}
}
