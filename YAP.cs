using FrooxEngine;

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
	public override string Version => typeof(YAP).Assembly.GetName().Version?.ToString() ?? "0.0.0";
	public override string Link => "https://git.unix.dog/yosh/ResoniteYAP/";

	private static Harmony harmony = new Harmony("org.yosh.YAP");

	//// CONFIG ////

	internal static ModConfiguration? config;

	[AutoRegisterConfigKey]
	internal static readonly ModConfigurationKey<bool> KSingleClick = new(
		"SingleClick", "Use single click instead of double click for search results.",
		computeDefault: () => false
	);
	internal static bool SingleClick => config!.GetValue(KSingleClick);

	[AutoRegisterConfigKey]
	internal static readonly ModConfigurationKey<int> KSearchLimit = new(
		"SearchLimit", "Amount of search results to show (5-100)",
		computeDefault: () => 50,
		valueValidator: (v) => 5 <= v && v <= 100
	);
	internal static int SearchLimit => config!.GetValue(KSearchLimit);

	[AutoRegisterConfigKey]
	internal static readonly ModConfigurationKey<MatchAlgo> KAlgorithm = new(
		"Algorithm", "Search algorithm to use",
		computeDefault: () => MatchAlgo.Fzy,
		valueValidator: (a) => Enum.IsDefined(a)
	);
	internal static MatchAlgo Algorithm => config!.GetValue(KAlgorithm);

	//// INIT ////

	YAP()
	{
		KAlgorithm.OnChanged += (a) => Util.AlgorithmDelegate = (a) switch {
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
