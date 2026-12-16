using CUCoreLib.Data;
using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Together;
using UnityEngine;

namespace SimpleMode;

public static class SimpleToggleStatus
{
	public const string CustomKey = "simplemodenabled";
	public const string CustomKeyTime = "simplemodenabledtime";

	// What lack of multiplayer API does to a mf

	public static bool EnabledFor(Body body)
	{
		if (MultiplayerApi.IsRunning)
		{
			ScavPlayer.BodyToPlayerDict.TryGetValue(body, out ScavPlayer player);

			if(!MultiplayerApi.IsHost && !player.IsHost)
			{
				if (!MultiplayerApi.IsHost)
				{
					if (player.CUSTOM_LOCAL_DATA.TryGetValue(CustomKeyTime, out var timevalue))
					{
						if ((float)timevalue < Time.timeSinceLevelLoad)
						{
							AskAboutFor(player);
							player.CUSTOM_LOCAL_DATA[CustomKeyTime] = Time.timeSinceLevelLoad + 60f;
						}
					}
					else
					{
						player.CUSTOM_LOCAL_DATA.Add(CustomKeyTime, Time.timeSinceLevelLoad + 60f);
						AskAboutFor(player);
					}
				}

				if (player.CUSTOM_LOCAL_DATA.TryGetValue(CustomKey, out var value))
				{
					return (bool)value;
				}

				return true;
			}
		}

		return Plugin.SimpleEnabled;
	}

	public static void AskAboutFor(ScavPlayer player)
	{
		byte wants = 0;
		if (player == ScavPlayer.LocalPlayer)
			wants = Plugin.SimpleEnabled ? (byte)2: (byte)1;

		Plugin.Debug("Asking server about " + player.playerId + " settings");
		MultiplayerApi.RequestServer("simplemode.stupidsync", new JObject { ["wants"] = wants, ["clientid"] = player.playerId.id }, response =>
		{
			var changed = (byte)response["changed"];
			if (changed != 0)
			{
				if(player.CUSTOM_LOCAL_DATA.ContainsKey(CustomKey))
				{
					player.CUSTOM_LOCAL_DATA[CustomKey] = changed == 2;
				}
				else
				{
					player.CUSTOM_LOCAL_DATA.Add(CustomKey, changed == 2);
				}

				if (player == ScavPlayer.LocalPlayer)
				{
					PlayerCamera.main.DoAlert(changed == 2 ? "Server ENABLED simple mode for you" : "Server DISABLED simple mode for you");
				}
			}
		});
	}

	public static void Register()
	{
		MultiplayerApi.RegisterServerHandler("simplemode.stupidsync", request =>
		{
			int changed = 0;
			byte wants = (byte)request["wants"];
			ushort id = (ushort)request["clientid"];

			var player = ScavPlayer.GetPlayerFromClientId(id);
			if (player != null)
			{
				if (player == ScavPlayer.LocalPlayer)
				{
					changed = Plugin.SimpleEnabled ? 2 : 1;
				}
				else if (player.CUSTOM_LOCAL_DATA.ContainsKey(CustomKey))
				{
					changed = (bool)player.CUSTOM_LOCAL_DATA[CustomKey] ? 2 : 1;

					if (wants == 0)
					{

					}
					else if (changed != wants)
					{
						Plugin.Debug("Updated to " + (wants == 2));
						player.CUSTOM_LOCAL_DATA[CustomKey] = wants == 2;
						changed = wants;
					}
					else
					{
						changed = 0;
					}
				}
				else if(wants != 0)
				{
					Plugin.Debug("Started to " + (wants == 2));
					player.CUSTOM_LOCAL_DATA.Add(CustomKey, wants == 2);
					changed = wants;
				}
			}

			Plugin.Debug("Response for " + id + " of " + player + " is " + changed);

			return new JObject { ["changed"] = changed };
		});
	}

	public static void ToggleLive(bool toggle)
	{
		if (MultiplayerApi.IsRunning && MultiplayerApi.IsClient)
		{
			BodyUpdate.TellServerAgainIn = 60f;

			if(PlayerCamera.main != null)
				PlayerCamera.main.DoAlert("Asking server about simple mode for you");

			AskAboutFor(ScavPlayer.LocalPlayer);
		}
	}
}

[HarmonyPatch(typeof(Body), "Update")]
static class BodyUpdate
{
	private static readonly FieldInfo DidThump = AccessTools.Field(typeof(Body), "didThump");
	private const float BleedToVolume = 0.6f;  // 120s of bleeding as total loss
	public static float TellServerAgainIn;

	[HarmonyPrefix]
	private static void Prefix(Body __instance)
	{
		if(Plugin.SimpleEnabled)
			Body.censorPain = true;

		if (!SimpleToggleStatus.EnabledFor(__instance))
			return;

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