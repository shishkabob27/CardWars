using System.Globalization;
using UnityEngine;

public static class GameCulture
{
	public static readonly CultureInfo Device = CultureInfo.CurrentCulture;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Init()
	{
		CultureInfo culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
		culture.DateTimeFormat = Device.DateTimeFormat;
		CultureInfo.DefaultThreadCurrentCulture = culture;
		CultureInfo.CurrentCulture = culture;
	}
}
