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
	public override string Version => "1.1.0";
	public override string Link => "https://git.unix.dog/yosh/ResoniteYAP/";

	private static Harmony harmony = new Harmony("org.yosh.YAP");

	//// CONFIG ////

	internal static ModConfiguration? config;

	[AutoRegisterConfigKey]
	internal static readonly ModConfigurationKey<bool> SingleClick = new(
		"SingleClick", "Use single click instead of double click for search results.",
		computeDefault: () => false
	);

	[AutoRegisterConfigKey]
	internal static readonly ModConfigurationKey<int> SearchLimit = new(
		"SearchLimit", "Amount of search results to show (5-100)",
		computeDefault: () => 50,
		valueValidator: (v) => 5 <= v && v <= 100
	);

	[AutoRegisterConfigKey]
	internal static readonly ModConfigurationKey<MatchAlgo> Algorithm = new(
		"Algorithm", "Search algorithm to use",
		computeDefault: () => MatchAlgo.Fzy,
		valueValidator: (a) => Enum.IsDefined(a)
	);

	//// INIT ////

	YAP()
	{
		Algorithm.OnChanged += (a) => Util.AlgorithmDelegate = (a) switch {
			MatchAlgo.CherryPick => Util.FindMatchesCherryPick,
			_ => Util.FindMatchesFzy,
		};
	}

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
