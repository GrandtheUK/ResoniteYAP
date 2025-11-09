using FrooxEngine;
using FrooxEngine.ProtoFlux;
using Elements.Core;
using System.Reflection;

namespace YAP;

public static class Util
{
	// have to set it here for compilers to be happy and not warn
	internal static Func<string, Util.MatchType, int, IEnumerable<Util.TypeInfo>> AlgorithmDelegate = FindMatchesFzy;

	public enum MatchType { Components, ProtoFlux }

	public struct TypeInfo {
		public Type type;
		public string nameLower;
		public string category;
	}

	// library mapping a type of thing to search for to types matching it
	// TODO: this is mapped globally across all worlds, when in the future you'll be able to join worlds
	// without plugin types than what you currently have loaded, so I'll /eventually/ need to make a structure
	// that allows lookup of what types exist in the world when joining a world
	public static Dictionary<MatchType, HashSet<TypeInfo>> Library = new Dictionary<MatchType, HashSet<TypeInfo>>();

	public static void InitLibrary()
	{
		var t0 = DateTime.UtcNow;
		var comps = GlobalTypeRegistry.CoreAssemblies
			.SelectMany(atr => atr.Types)
			.Where(t => t.IsSubclassOf(typeof(Component)) && !t.IsAbstract)
			.Select(t => new TypeInfo {
				type = t,
				nameLower = t.Name.ToLowerInvariant(),
				category = (t.GetCustomAttributes(typeof(CategoryAttribute), inherit: true).FirstOrDefault() as CategoryAttribute)?.Paths.First() ?? "Uncategorized"
			} )
			.ToLookup(t => t.type.IsSubclassOf(typeof(ProtoFluxNode)));
		Library[MatchType.Components] = comps[false].ToHashSet();
		// n.b.: binding version of nodes, not protoflux types. but this is what the browser uses anyway
		Library[MatchType.ProtoFlux] = comps[true].ToHashSet();
		ResoniteModLoader.ResoniteMod.Msg($"Time to enumerate types: {(DateTime.UtcNow - t0).TotalMilliseconds}ms");
	}

	public static Type? ParseGenericReal(Type t, string s1, World w)
	{
		var sg = t.FullName!.Substring(0, t.FullName.IndexOf('`')) + s1;
		Type mt = w.Types.ParseNiceType(sg, allowAmbigious: true);
		if (mt == null || !mt.IsConstructedGenericType) {
			return null;
		}

		// check if it's a Real Real Generic Type
		var property = mt.GetProperty("IsValidGenericType", BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy);
		if (property != null && !(bool)property.GetValue(null)!) {
			return null;
		}

		return mt;
	}

	// same algo as cherrypick
	public static float StringScoreCherry(string s, string[] q)
	{
		float score = 0;
		for (int i = 0; i < q.Length; i++) {
			if (!s.Contains(q[i], StringComparison.Ordinal)) {
				return 0;
			}
			score = score + q[i].Length / (s.Length + i + 1f);
		}
		return score;
	}

	public static IEnumerable<TypeInfo> FindMatchesCherryPick(string q, MatchType mt, int lim)
	{
		var q_s = q.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		return Library[mt]
			.Select(t => new { t = t, sc = StringScoreCherry(t.nameLower, q_s) })
			.Where(s => s.sc > 0)
			.OrderByDescending(s => s.sc)
			.Take(lim)
			.Select(s => s.t);
	}

	public static IEnumerable<TypeInfo> FindMatchesFzy(string q, MatchType mt, int lim)
	{
		var ql = q.ToLowerInvariant();
		return Library[mt]
			.Where(t => FzyMatcher.HasMatch(t.nameLower, ql))
			.Select(t => new { t = t, sc = FzyMatcher.Score(t.type.Name, t.nameLower, q, ql) })
			.OrderByDescending(s => s.sc)
			.Take(lim)
			.Select(s => s.t);
	}
}
