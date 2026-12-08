using System.Collections.Generic;
using RJWQuirks;
using Verse;

namespace GeneticMastery.Quirks
{
	/// <summary>
	/// Put on a GeneDef: pawns carrying the gene (while it is active) get these rjw-quirks quirks.
	/// The quirk's own requirements still apply, so an incompatible pawn simply doesn't get it.
	/// Quirks are kept if the gene is later removed, like quirks gained through sex.
	/// </summary>
	/// <example>
	/// &lt;li Class="GeneticMastery.Quirks.GrantQuirksExtension"&gt;
	///   &lt;quirks&gt;&lt;li&gt;Cumslut&lt;/li&gt;&lt;/quirks&gt;
	/// &lt;/li&gt;
	/// </example>
	public class GrantQuirksExtension : DefModExtension
	{
		public List<QuirkDef> quirks = new List<QuirkDef>();

		public override IEnumerable<string> ConfigErrors()
		{
			foreach (string error in base.ConfigErrors())
			{
				yield return error;
			}
			if (quirks.NullOrEmpty())
			{
				yield return "GrantQuirksExtension has no quirks";
			}
		}
	}
}
