using BepInEx;
using BepInEx.Logging;
// Use the below namespaces if you want to use CUCoreLib features. You can remove them if you don't need them.
using CUCoreLib.ContentReload;
using CUCoreLib.Data;
using CUCoreLib.Helpers;
using CUCoreLib.Registries;
using CUCoreLib.Saving;
using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;
using Unity.VisualScripting;
using UnityEngine;

namespace SimpleMode;

[BepInPlugin(ModGUID, ModName, ModVersion)]
[BepInDependency("net.cucorelib", BepInDependency.DependencyFlags.HardDependency)] 
public class Plugin : BaseUnityPlugin
{

	public const string ModGUID = "batfoxkid.simplemode";
	public const string ModName = "Simple Mode";
	public const string ModVersion = "1.0.0";

	private static new ManualLogSource Logger;
	private readonly Harmony _harmony = new(ModGUID);
	public static Plugin Instance { get; private set; } = null!;

	public static bool SimpleEnabled;

	public void Awake()
	{
		Logger = base.Logger;
		Instance = this;

		_harmony.PatchAll();
		Logger.LogInfo($"Plugin {ModName} is loaded!");

		ContentReloadManager.EnableHotReload(ModGUID);

		SimpleToggleStatus.Register();

		ModOptionsRegistry.Register(ModOptionDefinition.Bool("simplemode.enabled", true)
			.WithCategory(Setting.SettingCategory.Game)
			.OnApply(value => SimpleToggleStatus.ToggleLive(SimpleEnabled = value)));

		CUCoreUtils.EditVanillaItem("wrench", (info) =>
		{
			info.description += " <color=\"yellow\">Simple Mode: Use this item to reduce pain when fixing dislocations</color>";
		});

		CUCoreUtils.EditVanillaItem("tweezers", (info) =>
		{
			info.description += " <color=\"yellow\">Simple Mode: Use this item to reduce damage when removing shrapnel</color>";
		});

		CUCoreUtils.EditVanillaItem("chestdrain", (info) =>
		{
			info.description += " <color=\"yellow\">Simple Mode: No usage in health panel</color>";
		});

		CUCoreUtils.EditVanillaItem("roselight", (info) =>
		{
			info.description += " <color=\"yellow\">Simple Mode: No usage in health panel</color>";
		});

		CUCoreUtils.EditVanillaItem("tourniquet", (info) =>
		{
			info.description += " <color=\"yellow\">Simple Mode: No usage in health panel</color>";
		});
	}

	public static void DebugProperties<T>(T rect)
	{
		var imagens = typeof(T).GetProperties()
			.Select(x => (x.Name + " " + x.GetValue(rect).ToSafeString()))
			.ToList();

		foreach (var imagen in imagens)
		{
			Debug(imagen);
		}
	}

	public static void Debug(string text)
	{
		ConsoleScript.print(text);
	}
}
