using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SimpleMode;

[HarmonyPatch(typeof(PlayerCamera), "Update")]
static class CameraUpdate
{
	[HarmonyPrefix]
	private static void Prefix(PlayerCamera __instance)
	{
		if (!Body.censorPain)
			return;

		// Reduce pain overlay
		if (__instance.painSmooth > 30f)
			__instance.painSmooth = 30f;
	}
}