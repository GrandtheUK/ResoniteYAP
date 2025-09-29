using FrooxEngine;
using FrooxEngine.UIX;
using FrooxEngine.ProtoFlux;

namespace YAP;

public class Picker
{
	public enum MatchType { Components, ProtoFlux }

	public struct TypeInfo {
		public Type type;
		public string category;
	}

	// library mapping a type of thing to search for to types matching it
	public static Dictionary<MatchType, HashSet<TypeInfo>> Library = new Dictionary<MatchType, HashSet<TypeInfo>>();

	public static void InitLibrary()
	{
		var t0 = DateTime.UtcNow;
		var comps = GlobalTypeRegistry.CoreAssemblies
			.SelectMany(atr => atr.Types)
			.Where(t => t.IsSubclassOf(typeof(Component)) && !t.IsAbstract)
			.Select(t => new TypeInfo {
				type = t,
				category = (t.GetCustomAttributes(typeof(CategoryAttribute), inherit: true).FirstOrDefault() as CategoryAttribute)?.Paths.First() ?? "Uncategorized"
			} )
			.ToLookup(t => t.type.IsSubclassOf(typeof(ProtoFluxNode)));
		Library[MatchType.Components] = comps[false].ToHashSet();
		// n.b.: binding version of nodes, not protoflux types. but this is what the browser uses anyway
		Library[MatchType.ProtoFlux] = comps[true].ToHashSet();
		ResoniteModLoader.ResoniteMod.Msg($"Time to enumerate types: {(DateTime.UtcNow - t0).TotalMilliseconds}ms");
	}

	// same algo as cherrypick since I like that algo
	public static float StringScore(string s, string[] q)
	{
		float score = 0;
		for (int i = 0; i < q.Length; i++) {
			if (!s.Contains(q[i], StringComparison.OrdinalIgnoreCase)) {
				return 0;
			}
			score = score + q[i].Length / (s.Length + i + 1f);
		}
		return score;
	}

	// find all matches of the query across the match type
	public static IEnumerable<TypeInfo> FindMatches(string q, MatchType mt, int lim = 50)
	{
		var q_s = q.Split(' ');
		return Library[mt]
			.Select(t => new { t = t, sc = StringScore(t.type.Name, q_s) })
			.Where(s => s.sc > 0)
			.OrderByDescending(s => s.sc)
			.Select(s => s.t)
			.Take(lim);
	}

	Slot normRoot;
	Slot searchRoot;
	MatchType matchType;
	UIBuilder searchUI;
	TextField searchField;

	// proxied from component selector
	ButtonEventHandler<string> onAddPressed;
	ButtonEventHandler<string> onGenericPressed;

	public Picker(Slot normRoot, Slot searchRoot, UIBuilder searchUI, MatchType matchType, TextField searchField,
		ButtonEventHandler<string> onAddPressed, ButtonEventHandler<string> onGenericPressed
	) {
		this.normRoot = normRoot;
		this.searchRoot = searchRoot;
		this.matchType = matchType;
		this.searchUI = searchUI;
		this.searchField = searchField;
		this.onAddPressed = onAddPressed;
		this.onGenericPressed = onGenericPressed;

		// only want the search xor normal selectors to be active
		var bvd = searchRoot.Parent.Parent.AttachComponent<BooleanValueDriver<bool>>();
		var vc = searchRoot.Parent.Parent.AttachComponent<ValueCopy<bool>>();
		vc.Source.Target = searchRoot.ActiveSelf_Field;
		vc.Target.Target = bvd.State;
		bvd.TargetField.Target = normRoot.ActiveSelf_Field;
		bvd.FalseValue.Value = true;
	}

	public void SwitchToNorm()
	{
		searchRoot.ActiveSelf = false;
	}

	public void SwitchToSearch()
	{
		searchRoot.ActiveSelf = true;
	}

	// data model event handlers (so others can use it too, but this code runs for picker owner)
	public void SearchTermChanged(SyncField<string> sf)
	{
		var txt = sf.Value;
		searchRoot.DestroyChildren();
		if (string.IsNullOrWhiteSpace(txt)) {
			if (searchField.Text.CaretPosition.Value == -1) {
				SwitchToNorm();
			}
			return;
		}
		foreach (TypeInfo t in FindMatches(txt, matchType)) {
			var isGeneric = t.type.IsGenericTypeDefinition;
			var pressed = isGeneric ? onGenericPressed : onAddPressed;
			string arg;

			// TODO: this isn't robust, needs to match ComponentSelector.BuildUI behavior.
			// works for all vanilla ones I think? unsure if plugins break it
			try {
				arg = isGeneric
					? Path.Combine(t.category, t.type.AssemblyQualifiedName)
					: normRoot.World.Types.EncodeType(t.type);
			} catch (ArgumentException) {
				continue;
			}

			var col = isGeneric ? RadiantUI_Constants.Sub.GREEN : RadiantUI_Constants.Sub.CYAN;
			var b = searchUI.Button(t.type.Name, col, pressed, arg, 0.35f);
		}
	}

	// changes from -1 to >=0 when text field focused
	public void CaretPositionChanged(SyncField<int> sf)
	{
		if (sf.Value == -1 && string.IsNullOrWhiteSpace(searchField.Text.Content)) {
			SwitchToNorm();
		} else if (!searchRoot.ActiveSelf) {
			SwitchToSearch();
		}
	}

	// I don't know of a better way to make the generic have proper switching
	// between the search and normal views without making my own timing thing.
	// I don't want to do that. this achieves the desired result.
	// I tried using a buttonrelay on a buttonvalueset, but the button delegates
	// for valueset are not exposed as sync delegates, so the game doesn't allow that
	public void GenericTypeChanged(SyncField<Type> st)
	{
		if (st.Value != null) {
			SwitchToNorm();
		}
	}

	// with the node browser, RootPath isn't initialized to ProtoFlux/Runtimes
	// until after SetupUI, so I can't patch it in SetupUI
	public void RootPathValueChanged(SyncField<string> sf)
	{
		matchType = (sf.Value?.StartsWith("ProtoFlux/Runtimes/") ?? false)
			? Picker.MatchType.ProtoFlux
			: Picker.MatchType.Components;
	}
}
