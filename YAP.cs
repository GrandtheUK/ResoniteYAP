using Elements.Assets;
using Elements.Core;
using FrooxEngine;
using Renderite.Shared;

using ResoniteModLoader;
using HarmonyLib;

#if DEBUG
using ResoniteHotReloadLib;
#endif

namespace YAP;

public class YAP : ResoniteMod
{
	public override string Name => "YAP";
	public override string Author => "yosh";
	public override string Version => "1.0.0";
	public override string Link => "https://git.unix.dog/yosh/ResoniteYAP/";

	private static Harmony harmony = new Harmony("org.yosh.YAP");

	//// CONFIG ////

	internal static ModConfiguration? config;

	[AutoRegisterConfigKey]
	internal static readonly ModConfigurationKey<bool> SingleClick = new(
		"SingleClick", "Use single click instead of double click for search results."
	);

	//// INIT ////

	public override void OnEngineInit()
	{
#if DEBUG
		HotReloader.RegisterForHotReload(this);
#endif
		config = GetConfiguration();
		InitMod();
	}

	public static void InitMod()
	{
		harmony.PatchAll();
		Engine.Current.RunPostInit(Util.InitLibrary);
	}

	/*
	public static void LibInit()
	{
		Util.InitLibrary();
		Msg("=== Components:");
		foreach (var t in Util.Library[Util.MatchType.Components]) {
			Msg(t);
		}
		Msg("=== ProtoFlux:");
		foreach (var t in Util.Library[Util.MatchType.ProtoFlux]) {
			Msg(t);
		}
	}
	*/

	//// RELOAD ////

#if DEBUG
	static void BeforeHotReload()
	{
		harmony.UnpatchAll(harmony.Id);
	}

	static void OnHotReload(ResoniteMod modInstance)
	{
		config = modInstance.GetConfiguration();
		harmony.PatchAll();
		Util.InitLibrary();
	}
#endif

}
