using CUCoreLib.Data;
using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace SimpleMode;

[StatusOptions(Key = "batfoxkid.simplemode.toggle")]
public sealed class SimpleToggleStatus : BodyStatus
{
	public bool Enabled;
	
	public SimpleToggleStatus()
	{
		Enabled = Plugin.SimpleEnabled;
		Plugin.Debug("SimpleToggleStatus status: " + Enabled);
	}

	public static void ToggleLive(bool toggle)
	{
		if(PlayerCamera.main != null && PlayerCamera.main.body != null)
		{
			PlayerCamera.main.body.GetStatus<SimpleToggleStatus>().Enabled = toggle;
			Plugin.Debug("Applying SimpleToggleStatus live: " + MultiplayerApi.Apply(PlayerCamera.main.body, "SimpleToggleStatus.Enabled", toggle));
		}
	}
}

[HarmonyPatch(typeof(Body), "Update")]
static class BodyUpdate
{
	private static readonly FieldInfo DidThump = AccessTools.Field(typeof(Body), "didThump");
	private const float BleedToVolume = 0.3f;  // 60s of bleeding as total loss

	[HarmonyPrefix]
	private static void Prefix(Body __instance)
	{
		if (!__instance.GetStatus<SimpleToggleStatus>().Enabled)
			return;

		Body.censorPain = true;

		// Convert bleeding to instant blood loss
		if (__instance.internalBleeding > 0f)
		{
			__instance.bloodVolume -= __instance.internalBleeding * BleedToVolume * WorldGeneration.GetRunSettingFloat("bleedrate");
			__instance.internalBleeding = 0f;
		}

		// No hemothorax
		if (__instance.hemothorax > 0f)
		{
			__instance.hemothorax = 0f;
		}

		// Stroke to instant brain damage
		if (__instance.strokeAmount > 0f)
		{
			__instance.bloodVolume -= 10f;
			__instance.brainHealth -= 2.5f;
			__instance.strokeAmount = 0f;
		}

		// No heartbeat sound
		DidThump.SetValue(__instance, true);
	}
}