using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace SimpleMode;

[HarmonyPatch(typeof(Limb), "Update")]
static class LimbUpdate
{
	private const float BleedToVolume = 0.15f;  // 30s of bleeding as total loss

	[HarmonyPrefix]
	private static void Prefix(Limb __instance)
	{
		if (!__instance.body.GetStatus<SimpleToggleStatus>().Enabled)
			return;

		// Convert bleeding to instant blood loss
		if (__instance.bleedAmount > 0f)
		{
			__instance.body.bloodVolume -= __instance.bleedAmount * BleedToVolume * WorldGeneration.GetRunSettingFloat("bleedrate");
			//__instance.furBloodAmount += __instance.bleedAmount * 0.07f;
			__instance.bleedAmount = 0f;
		}

		// Convert infection into damage
		if (__instance.infectionAmount > 0f)
		{
			__instance.infectionAmount = 0f;
			__instance.infected = false;

			float infectionSpeed = WorldGeneration.GetRunSettingFloat("infectionspeed");

			if (__instance.body.temperature < 40.5f)
				__instance.body.temperature = Mathf.Min(__instance.body.temperature + (1f * infectionSpeed), 40.5f);

			if (!__instance.isHead)
				__instance.muscleHealth -= 5f * infectionSpeed;

			__instance.skinHealth -= 5f * infectionSpeed;
		}

		// Remove shrapnel
		if (__instance.shrapnel > 0)
		{
			if (MultiplayerApi.IsRunning && !MultiplayerApi.IsHost)
				__instance.shrapnel = 0;
		}

		// Faster skin healing
		if(__instance.skinHealAmount > 0f && __instance.disinfectionTime > 0f)
		{
			__instance.skinHealAmount = Mathf.Max(__instance.skinHealAmount - Time.deltaTime * 2f, 0f);
			__instance.skinHealth = Mathf.Clamp(__instance.skinHealth + ((__instance.skinHealAmount > 0f) ? (Time.deltaTime * 2f) : 0f), 0f, 100f);
		}
	}
}