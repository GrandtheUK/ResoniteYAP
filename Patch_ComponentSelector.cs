using System.Reflection;

using HarmonyLib;
using FrooxEngine;
using FrooxEngine.UIX;
using Elements.Core;

namespace YAP;

[HarmonyPatch(typeof(ComponentSelector), "SetupUI")]
public static class Patch_SetupUI
{
	public static bool Prefix(ComponentSelector __instance, LocaleString title, float2 size,
		SyncRef<Slot> ____uiRoot, Sync<string> ____rootPath, SyncType ____genericType
	) {
		// delegates
		var onAddPressed = __instance.GetType()
			.GetMethod("OnAddComponentPressed", BindingFlags.NonPublic | BindingFlags.Instance)?
			.CreateDelegate(typeof(ButtonEventHandler<string>), __instance) as ButtonEventHandler<string>;
		var onGenericPressed = __instance.GetType()
			.GetMethod("OpenGenericTypesPressed", BindingFlags.NonPublic | BindingFlags.Instance)?
			.CreateDelegate(typeof(ButtonEventHandler<string>), __instance) as ButtonEventHandler<string>;
		// sanity
		if (onAddPressed == null || onGenericPressed == null) {
			YAP.Error("Can't find methods for opening components/types!");
			return true;
		}

		// init
		var ui = RadiantUI_Panel.SetupPanel(__instance.Slot, title, size);
		RadiantUI_Constants.SetupEditorStyle(ui, extraPadding: true);
		ui.Style.TextAlignment = Alignment.MiddleLeft;
		ui.Style.ForceExpandHeight = false;

		// bar
		ui.VerticalLayout(8f, 8f);
		var hori = ui.HorizontalLayout(8f);
		ui.Style.MinHeight = 64f;
		ui.Style.FlexibleWidth = 1f;
		var searchbar = ui.TextField(defaultText: null, promptText: "<alpha=#77>Search...");
		searchbar.Editor.Target.FinishHandling.Value = TextEditor.FinishAction.NullOnWhitespace;
		ui.Style.FlexibleWidth = -1;
		ui.Style.MinWidth = 64f;
		var but_null = ui.Button("∅");
		ui.Style.MinWidth = -1;
		ui.Style.MinHeight = -1;

		ui.NestOut();
		ui.Style.FlexibleHeight = 1f;

		// overlap
		ui.OverlappingLayout();

		// search results
		ui.ScrollArea();
		var searchRoot = ui.Root;
		ui.VerticalLayout(8f);
		ui.FitContent(FrooxEngine.UIX.SizeFit.Disabled, FrooxEngine.UIX.SizeFit.MinSize);
		searchRoot.ActiveSelf = false;

		// normal browser
		ui.NestOut();
		ui.ScrollArea();
		ui.VerticalLayout(8f);
		ui.FitContent(FrooxEngine.UIX.SizeFit.Disabled, FrooxEngine.UIX.SizeFit.MinSize);
		____uiRoot.Target = ui.Root;

		__instance.BuildUI(null);

		// init picker class
		var uis = new UIBuilder(searchRoot);
		var picker = new Picker(____uiRoot, searchRoot, uis, Picker.MatchType.Components, searchbar, onAddPressed, onGenericPressed);
		____rootPath.OnValueChange += picker.RootPathValueChanged;

		RadiantUI_Constants.SetupEditorStyle(uis, extraPadding: true);
		uis.Style.TextAlignment = Alignment.MiddleLeft;
		uis.Style.ButtonTextAlignment = Alignment.MiddleLeft;
		uis.Style.MinHeight = 32;

		// use data model events so that others can use the picker too
		searchbar.Text.CaretPosition.OnValueChange += picker.CaretPositionChanged;
		searchbar.Text.Content.OnValueChange += picker.SearchTermChanged;
		var bvs = but_null.Slot.AttachComponent<ButtonValueSet<string>>();
		bvs.TargetValue.Target = searchbar.Text.Content;
		____genericType.OnValueChange += picker.GenericTypeChanged;

		return false;
	}

}
