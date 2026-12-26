using System;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// The two screens on the gene sculpter's white panels: a static terminal and a pulse monitor. Our own textures
	/// (Tools/IconTool/make_sculpter_screens.py), all of one size and drawn over each other.
	/// The pulse runs on real time, so it stays calm at high game speed.
	/// </summary>
	[StaticConstructorOnStartup]
	internal static class SculpterScreens
	{
		private const string Folder = "GeneticMastery/GeneSculpter/";
		private const float Width = 0.64f;
		private const float Height = 0.48f;

		/// <summary>The line is swept in this many steps from left to right.</summary>
		private const int Steps = 48;
		/// <summary>The lit part of the line: pieces of this many steps, each dimmer than the one ahead of it.</summary>
		private const int PieceSteps = 4;
		private static readonly float[] PieceLight = { 1f, 0.65f, 0.4f, 0.2f };

		/// <summary>Seconds per sweep, two heartbeats: empty and with someone inside.</summary>
		private const float CalmSweep = 3.6f;
		private const float BusySweep = 2.2f;

		// Where the beats sit on the line, and how long after one the light stays on (shares of a sweep).
		private const float FirstBeat = 0.31f;
		private const float SecondBeat = 0.71f;
		private const float BlinkLength = 0.12f;

		private static readonly Color Cyan = new Color(0.25f, 0.84f, 0.91f);
		private static readonly Color Red = new Color(1f, 0.22f, 0.18f);

		private static readonly Material Off = MaterialPool.MatFrom(Folder + "ScreenOff", ShaderDatabase.Transparent);
		private static readonly Material Terminal = MaterialPool.MatFrom(Folder + "Terminal", ShaderDatabase.Transparent);
		private static readonly Material Monitor = MaterialPool.MatFrom(Folder + "Monitor", ShaderDatabase.Transparent);
		private static readonly Material[] CyanLine = Line(Cyan);
		private static readonly Material[] RedLine = Line(Red);
		private static readonly Material CyanLight = SolidColorMaterials.SimpleSolidColorMaterial(Cyan);
		private static readonly Material RedLight = SolidColorMaterials.SimpleSolidColorMaterial(Red);

		private static readonly Mesh Whole = Part(0f, 1f);
		private static readonly Mesh?[] Pieces = new Mesh?[Steps];

		private static Material[] Line(Color color) => Array.ConvertAll(PieceLight, light =>
			MaterialPool.MatFrom(Folder + "Pulse", ShaderDatabase.MoteGlow, new Color(color.r, color.g, color.b, light)));

		public static void Draw(Vector3 centre, Rot4 rotation, bool powered, bool busy, bool red)
		{
			// The centres of the two panels, measured from the pod's textures.
			Vector3 terminal, monitor;
			if (rotation.IsHorizontal)
			{
				float x = rotation == Rot4.East ? 0.406f : -0.406f;
				terminal = new Vector3(x, 0f, 1.07f);
				monitor = new Vector3(x, 0f, -0.672f);
			}
			else
			{
				float z = rotation == Rot4.South ? -0.211f : 0.5625f;
				terminal = new Vector3(-1.047f, 0f, z);
				monitor = new Vector3(1.047f, 0f, z);
			}
			centre.y += Altitudes.AltInc * 0.1f;
			terminal += centre;
			monitor += centre;
			Graphics.DrawMesh(Whole, terminal, Quaternion.identity, powered ? Terminal : Off, 0);
			Graphics.DrawMesh(Whole, monitor, Quaternion.identity, powered ? Monitor : Off, 0);
			if (!powered)
			{
				return;
			}

			float sweep = Mathf.Repeat(RealTime.LastRealTime / (busy ? BusySweep : CalmSweep), 1f);
			int head = Mathf.FloorToInt(sweep * Steps);
			Material[] line = red ? RedLine : CyanLine;
			monitor.y += Altitudes.AltInc * 0.02f;
			for (int i = 0; i < line.Length; i++)
			{
				// Wraps round, so the tail fades out on the right while the head starts again on the left.
				int from = (head - (i + 1) * PieceSteps + 1 + Steps) % Steps;
				Graphics.DrawMesh(Pieces[from] ??= Part(from / (float)Steps, Mathf.Min(1f, (from + PieceSteps) / (float)Steps)),
					monitor, Quaternion.identity, line[i], 0);
			}
			if (sweep - FirstBeat is >= 0f and < BlinkLength || sweep - SecondBeat is >= 0f and < BlinkLength)
			{
				Vector3 light = monitor + new Vector3(Width * 0.34f, 0f, Height * 0.3f);
				Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(light, Quaternion.identity, new Vector3(0.05f, 1f, 0.05f)),
					red ? RedLight : CyanLight, 0);
			}
		}

		/// <summary>The part of a screen's texture between two shares of its width, in its own place.</summary>
		private static Mesh Part(float from, float to)
		{
			float left = (from - 0.5f) * Width, right = (to - 0.5f) * Width;
			var mesh = new Mesh { name = "GM_SculpterScreen" };
			mesh.vertices = new[]
			{
				new Vector3(left, 0f, -Height / 2f), new Vector3(left, 0f, Height / 2f),
				new Vector3(right, 0f, Height / 2f), new Vector3(right, 0f, -Height / 2f),
			};
			mesh.uv = new[] { new Vector2(from, 0f), new Vector2(from, 1f), new Vector2(to, 1f), new Vector2(to, 0f) };
			mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}
	}
}
