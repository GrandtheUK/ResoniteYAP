using Elements.Assets;
using FrooxEngine;
using FrooxEngine.UIX;
using Elements.Core;

namespace YAP;

public class Picker
{
	Slot normRoot;
	Slot searchRoot;
	Util.MatchType matchType = Util.MatchType.Components;
	UIBuilder searchUI;
	TextField searchField;

	// proxied from component selector
	ButtonEventHandler<string> onAddPressed;
	ButtonEventHandler<string> onGenericPressed;

	public Picker(Slot normRoot, Slot searchRoot, TextField searchField,
		ButtonEventHandler<string> onAddPressed, ButtonEventHandler<string> onGenericPressed
	) {
		this.normRoot = normRoot;
		this.searchRoot = searchRoot;
		this.searchField = searchField;
		this.onAddPressed = onAddPressed;
		this.onGenericPressed = onGenericPressed;

		// setup ui style
		searchUI = new UIBuilder(searchRoot);
		RadiantUI_Constants.SetupEditorStyle(searchUI, extraPadding: true);
		searchUI.Style.TextAlignment = Alignment.MiddleLeft;
		searchUI.Style.ButtonTextAlignment = Alignment.MiddleLeft;
		searchUI.Style.MinHeight = 32;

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
		searchRoot.World.RunSynchronously(delegate {
			searchRoot.ActiveSelf = false;
		});
	}

	public void SwitchToSearch()
	{
		searchRoot.World.RunSynchronously(delegate {
			searchRoot.ActiveSelf = true;
		});
	}

	// data model event handlers (so others can use it too, but this code runs for picker owner)
	public void SearchTermChanged(SyncField<string> sf)
	{
		searchRoot.World.RunSynchronously(delegate {

		searchRoot.DestroyChildren();
		if (sf.Value == null) {
			SwitchToNorm();
			return;
		}

		// split "base" part from generic part, keeps <>. idk if there's a better way to do this :/
		string s_b = sf.Value;
		string? s_g = null;
		var i = sf.Value.IndexOf('<', StringComparison.Ordinal);
		if (i != -1) {
			s_b = sf.Value[..i];
			s_g = sf.Value[i..].TrimEnd();
			if (s_g == "<>") {
				s_g = "<dummy>";
			}
		}

		var doubleTime = YAP.SingleClick ? 0f : 0.35f;
		foreach (var ti in Util.AlgorithmDelegate(s_b, matchType, YAP.SearchLimit)) {
			var isGeneric = ti.type.IsGenericTypeDefinition;
			var col = isGeneric ? RadiantUI_Constants.Sub.GREEN : RadiantUI_Constants.Sub.CYAN;
			var pressed = isGeneric ? onGenericPressed : onAddPressed;
			var label = isGeneric ? ReflectionExtensions.GetNiceName(ti.type) : ti.type.Name;
			long order = 0;
			string arg;

			if (isGeneric) {
				try {
					// TODO (maybe): this isn't robust, needs to match ComponentSelector.BuildUI behavior.
					// works for all vanilla ones I think? unsure if plugins break it
					arg = Path.Combine(ti.category, ti.type.AssemblyQualifiedName!);
				} catch (ArgumentException) { continue; }

				// try parsing if there's a <> as part of search
				if (s_g != null) {
					Type? pt = Util.ParseGenericReal(ti.type, s_g, normRoot.World);
					if (pt != null) {
						col = RadiantUI_Constants.Sub.PURPLE;
						pressed = onAddPressed;
						arg = normRoot.World.Types.EncodeType(pt);
						label = ti.type.Name.Substring(0, ti.type.Name.IndexOf('`')) + s_g;
						order = -1024;
					}
				}
			} else {
				arg = normRoot.World.Types.EncodeType(ti.type);
			}
			label = "<noparse>" + label;
			Slot button = searchUI.Button(label, col, pressed, arg, doubleTime).Slot;
			button.AttachComponent<HorizontalLayout>(true, layout => layout.PaddingBottom.Value = layout.PaddingLeft.Value = layout.PaddingRight.Value = layout.PaddingTop.Value = 4 );
			button.OrderOffset = order;
			Slot cat = button.AddSlot("Category");
			cat.AttachComponent<Text>(true,text =>
			{
				text.Content.Value = "<align=right>" + ti.category.Replace("ProtoFlux/Runtimes/Execution/Nodes/", "");
				text.HorizontalAutoSize.Value = text.VerticalAutoSize.Value = true;
				text.Color.Value = button.Children.First(s => s.Name == "Text").Components.Where(c => c.GetType() == typeof(Text)).Cast<Text>().First().Color.Value;
				text.AutoSizeMax.Value = 40;
				text.VerticalAlign.Value = TextVerticalAlignment.Middle;
			});
			RectTransform transform = (RectTransform)cat.Components.First(c => c.GetType() == typeof(RectTransform));
			transform.OffsetMax.Value -= transform.OffsetMin.Value = float2.One * 4;
		}

		});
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
			? Util.MatchType.ProtoFlux
			: Util.MatchType.Components;
	}
}
