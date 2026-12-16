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

[StatusOptions(Key = "batfoxkid.simplemode.toggle")]
public sealed class SimpleToggleStatus : BodyStatus
{
	// What lack of multiplayer API does to a mf

	public bool Enabled;
	
	public SimpleToggleStatus()
	{
		Enabled = Plugin.SimpleEnabled;
		Plugin.Debug("SimpleToggleStatus status: " + Enabled);
	}

	public static void Register()
	{
		MultiplayerApi.RegisterServerHandler("simplemode.stupidsync", request =>
		{
			int changed = 0;
			bool enabled = (bool)request["enabled"];
			ushort id = (ushort)request["clientid"];

			//Plugin.Debug(MultiplayerApi.GetCustomPlayerData(id).ToString());

			var body = (JArray)MultiplayerApi.GetCustomPlayerData(id)["body"];

			foreach (var item in body)
			{
				var payload = item["payload"];
				if ((string)payload["type"] == "batfoxkid.simplemode.toggle")
				{
					var data = payload["data"];

					var clientEnabled = (bool)data["Enabled"];
					if (clientEnabled != enabled)
					{
						data["Enabled"] = enabled;
						changed = enabled ? 2 : 1;
					}
				}
			}

			return new JObject { ["changed"] = changed };
		});
	}

	public static void ToggleLive(bool toggle)
	{
		if (MultiplayerApi.IsRunning && MultiplayerApi.IsClient)
		{
			PlayerCamera.main.body.GetStatus<SimpleToggleStatus>().Enabled = toggle;
			BodyUpdate.TellServerAgainIn = 60f;
			PlayerCamera.main.DoAlert("Asking server about simple mode for you");

			MultiplayerApi.RequestServer("simplemode.stupidsync", new JObject { ["enabled"] = toggle, ["clientid"] = ScavPlayer.LocalPlayer.playerId.id }, response =>
			{
				int changed = (int)response["changed"];
				if (changed != 0)
				{
					PlayerCamera.main.body.GetStatus<SimpleToggleStatus>().Enabled = changed == 2;
					PlayerCamera.main.DoAlert(changed == 2 ? "Server ENABLED simple mode for you" : "Server DISABLED simple mode for you");
				}
			});
		}
		else if (PlayerCamera.main != null && PlayerCamera.main.body != null)
		{
			PlayerCamera.main.body.GetStatus<SimpleToggleStatus>().Enabled = toggle;
			PlayerCamera.main.DoAlert(toggle ? "Client ENABLED simple mode" : "Client DISABLED simple mode");
		}
	}
	/*
	public static bool GetPlayerToggle(uint clientId)
	{
		JObject data = MultiplayerApi.GetCustomPlayerData(clientId);
		var body = (JArray)data["body"];

		foreach (JObject item in body)
		{
			Plugin.Debug((string)item["type"]);
		}
	}
	*/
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
		bool enabled = __instance.GetStatus<SimpleToggleStatus>().Enabled;

		if (MultiplayerApi.IsRunning && MultiplayerApi.IsClient)
		{
			TellServerAgainIn -= Time.deltaTime;
			if(TellServerAgainIn < 0f)
			{
				TellServerAgainIn = 60f;

				MultiplayerApi.RequestServer("simplemode.stupidsync", new JObject { ["enabled"] = enabled, ["clientid"] = ScavPlayer.LocalPlayer.playerId.id }, response =>
				{
					int changed = (int)response["changed"];
					if(changed != 0)
					{
						__instance.GetStatus<SimpleToggleStatus>().Enabled = changed == 2;
						PlayerCamera.main.DoAlert(changed == 2 ? "Server ENABLED simple mode for you" : "Server DISABLED simple mode for you");
					}
				});
			}
		}

		if (!enabled)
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