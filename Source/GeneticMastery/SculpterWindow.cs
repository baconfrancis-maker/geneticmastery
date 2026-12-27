using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// Meshes shaped like the window of vanilla's biosculpter pod, filled up to some height, for the fluid of the gene
	/// sculpter. The outlines are measured from the pod's textures (64 pixels per cell).
	/// </summary>
	internal static class SculpterWindow
	{
		/// <summary>Fill heights are rounded to this many steps, so the meshes can be kept.</summary>
		public const int Steps = 50;

		/// <summary>Left and right edge of the window at one height, in cells from the building's centre.</summary>
		private readonly struct Row
		{
			public readonly float z, left, right;

			public Row(float z, float left, float right)
			{
				this.z = z;
				this.left = left;
				this.right = right;
			}
		}

		// Texture pixels: row, left, right; top to bottom.
		private static readonly Row[] South = Outline(96, 64, (16, 90, 101), (17, 84, 107), (18, 81, 110), (19, 79, 112),
			(21, 76, 115), (23, 73, 118), (25, 71, 120), (62, 71, 120), (65, 76, 115), (69, 77, 114), (86, 77, 114));
		private static readonly Row[] North = Outline(96, 64, (17, 90, 101), (18, 84, 107), (19, 80, 111), (20, 78, 113),
			(58, 77, 114), (61, 76, 115), (64, 72, 119), (89, 72, 119));
		private static readonly Row[] East = Outline(64, 96, (60, 20, 60), (61, 20, 62), (63, 20, 64), (63, 20, 100),
			(93, 20, 100), (93, 20, 64), (95, 20, 60), (97, 20, 57), (98.5f, 20, 56));
		// Vanilla mirrors the east texture.
		private static readonly Row[] West = East.Select(r => new Row(r.z, -r.right, -r.left)).ToArray();

		private static readonly Dictionary<(int rot, int from, int to), Mesh> Meshes = new Dictionary<(int, int, int), Mesh>();

		private static Row[] Outline(float centreX, float centreY, params (float y, int left, int right)[] pixels) =>
			pixels.Select(p => new Row((centreY - p.y) / 64f, (p.left - centreX) / 64f, (p.right - centreX) / 64f)).ToArray();

		/// <summary>The part of the window between two fill heights, 0 (bottom) to <see cref="Steps"/> (top).</summary>
		public static Mesh Between(Rot4 rotation, int from, int to)
		{
			var key = (rotation.AsInt, from, to);
			if (!Meshes.TryGetValue(key, out Mesh? mesh))
			{
				Row[] rows = rotation == Rot4.South ? South : rotation == Rot4.North ? North : rotation == Rot4.East ? East : West;
				Meshes[key] = mesh = Build(rows, from / (float)Steps, to / (float)Steps);
			}
			return mesh;
		}

		private static Mesh Build(Row[] rows, float from, float to)
		{
			float bottom = rows[rows.Length - 1].z, height = rows[0].z - bottom;
			float low = bottom + height * from, high = bottom + height * to;
			var cut = new List<Row> { At(rows, high) };
			cut.AddRange(rows.Where(r => r.z < high && r.z > low));
			cut.Add(At(rows, low));

			var vertices = new Vector3[cut.Count * 2];
			var triangles = new List<int>();
			for (int i = 0; i < cut.Count; i++)
			{
				vertices[i * 2] = new Vector3(cut[i].left, 0f, cut[i].z);
				vertices[i * 2 + 1] = new Vector3(cut[i].right, 0f, cut[i].z);
				if (i > 0)
				{
					int a = i * 2 - 2;
					triangles.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 });
				}
			}
			var mesh = new Mesh { name = "GM_SculpterWindow" };
			mesh.vertices = vertices;
			mesh.uv = new Vector2[vertices.Length];
			mesh.triangles = triangles.ToArray();
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}

		private static Row At(Row[] rows, float z)
		{
			for (int i = 1; i < rows.Length; i++)
			{
				if (z >= rows[i].z)
				{
					float t = Mathf.InverseLerp(rows[i].z, rows[i - 1].z, z);
					return new Row(z, Mathf.Lerp(rows[i].left, rows[i - 1].left, t), Mathf.Lerp(rows[i].right, rows[i - 1].right, t));
				}
			}
			return rows[rows.Length - 1];
		}
	}
}
