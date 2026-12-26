using System;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// On a gene: its (vanilla) icon is shown with a milky tint. iconColor can't do this, a colour only darkens. The copy is
	/// made at startup, so no vanilla art is in this mod.
	/// </summary>
	public class WhitenedIcon : DefModExtension
	{
		/// <summary>0 = unchanged, 1 = all milk white (except the black outline).</summary>
		public float strength = 0.5f;

		/// <summary>Moves a colour towards milk white; the darker it is the less, so outlines stay black.</summary>
		public static Color Whiten(Color color, float strength)
		{
			float brightness = Math.Max(color.r, Math.Max(color.g, color.b));
			float t = strength * Math.Min(1f, brightness / 0.4f);
			return new Color(color.r + (0.98f - color.r) * t, color.g + (0.97f - color.g) * t, color.b + (0.94f - color.b) * t, color.a);
		}

		/// <summary>Game textures can't be read directly, so copy it through the graphics card first.</summary>
		internal static Texture2D Copy(Texture2D source, float strength)
		{
			RenderTexture target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
			RenderTexture previous = RenderTexture.active;
			try
			{
				Graphics.Blit(source, target);
				RenderTexture.active = target;
				var copy = new Texture2D(source.width, source.height, TextureFormat.ARGB32, true);
				copy.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
				Color[] pixels = copy.GetPixels();
				for (int i = 0; i < pixels.Length; i++)
				{
					pixels[i] = Whiten(pixels[i], strength);
				}
				copy.SetPixels(pixels);
				copy.name = source.name + "_GMWhitened";
				copy.filterMode = source.filterMode;
				copy.wrapMode = source.wrapMode;
				copy.Apply(true, true);
				return copy;
			}
			finally
			{
				RenderTexture.active = previous;
				RenderTexture.ReleaseTemporary(target);
			}
		}
	}

	[StaticConstructorOnStartup]
	internal static class WhitenIconsOnStartup
	{
		static WhitenIconsOnStartup()
		{
			foreach (GeneDef gene in DefDatabase<GeneDef>.AllDefsListForReading)
			{
				if (gene.GetModExtension<WhitenedIcon>() is not { } whitened)
				{
					continue;
				}
				try
				{
					AccessTools.Field(typeof(GeneDef), "cachedIcon").SetValue(gene, WhitenedIcon.Copy(gene.Icon, whitened.strength));
				}
				catch (Exception e)
				{
					Log.Warning($"[Genetic Mastery] could not tint the icon of {gene.defName}, it keeps the normal one. {e.GetType().Name}: {e.Message}");
				}
			}
		}
	}
}
