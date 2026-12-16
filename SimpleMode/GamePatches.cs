using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using System.Reflection;
using UnityEngine;

namespace SimpleMode;

[HarmonyPatch(typeof(DislocationMinigame), "Start")]
static class DislocationMinigameStart
{
	private static readonly FieldInfo LimbValue = AccessTools.Field(typeof(DislocationMinigame), "limb");

	[HarmonyPostfix]
	private static void Postfix(DislocationMinigame __instance)
	{
		// Skip minigame, 2 hits to finish

		var limb = (Limb)LimbValue.GetValue(__instance);
		if (PlayerCamera.main.body != limb.body)
			return;

		if (!PlayerCamera.main.body.GetStatus<SimpleToggleStatus>().Enabled)
			return;

		if (!limb.prostheticInfo.hasProsthetic)
		{
			if (__instance.hasWrench)
			{
				MultiplayerApi.Apply(limb, "pain", UnityEngine.Random.Range(8f, 20f));
			}
			else
			{
				MultiplayerApi.Apply(limb, "pain", UnityEngine.Random.Range(30f, 48f));
			}

			MultiplayerApi.ApplyAbsolute(limb, "dislocationTimer", 0f);
			Minigame.game.EndMinigame();
		}
	}
}

[HarmonyPatch(typeof(ShrapnelMinigame), "Start")]
static class ShrapnelMinigameStart
{
	private static readonly FieldInfo LimbValue = AccessTools.Field(typeof(ShrapnelMinigame), "limb");

	[HarmonyPostfix]
	private static void Postfix(ShrapnelMinigame __instance)
	{
		if (MultiplayerApi.IsRunning && !MultiplayerApi.IsHost)
			return;

		// Skip minigame, 1 mispull

		var limb = (Limb)LimbValue.GetValue(__instance);

		if (PlayerCamera.main.body != limb.body)
			return;

		if (!PlayerCamera.main.body.GetStatus<SimpleToggleStatus>().Enabled)
			return;

		if (!__instance.hasTweezers)
		{
			limb.skinHealth -= Random.Range(4f, 6f);
			limb.bleedAmount += Random.Range(0.4f, 1f);

			limb.pain += Random.Range(9f, 16f);
			if (limb.isHead && Random.value < 0.8f)
			{
				limb.body.brainHealth -= Random.value;
			}
		}

		limb.shrapnel = 0;
		Minigame.game.EndMinigame();
	}
}

[HarmonyPatch(typeof(BandageMinigame), "Start")]
static class BandageMinigameStart
{
	[HarmonyPostfix]
	private static void Postfix(BandageMinigame __instance)
	{
		// Skip minigame, use all dressing

		if (MultiplayerApi.IsRunning && !MultiplayerApi.IsHost)
			return;

		if (PlayerCamera.main.body != __instance.limb.body)
			return;

		if (!PlayerCamera.main.body.GetStatus<SimpleToggleStatus>().Enabled)
			return;

		if (__instance.limb.prostheticInfo.hasProsthetic)
			return;

		for (int i = 0; i < 1800; i++)
		{
			if(Minigame.game.currentItem == null || Minigame.game.currentItem.condition <= 0f)
				break;
			
			__instance.OnUse(1f / 18f);
		}

		Minigame.game.EndMinigame();
	}
}

[HarmonyPatch(typeof(AmputationMinigame), "Start")]
static class AmputationMinigameStart
{
	private static readonly FieldInfo CutProgress = AccessTools.Field(typeof(AmputationMinigame), "cutProgress");

	[HarmonyPostfix]
	private static void Postfix(BandageMinigame __instance)
	{
		if (!PlayerCamera.main.body.GetStatus<SimpleToggleStatus>().Enabled)
			return;

		// Skip minigame
		CutProgress.SetValue(__instance, 2f);
	}
}