using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using MiniJSON;
using UnityEngine;
using UnityEngine.Networking;

public class SQSettings
{
	private static string cdnUrl;

	private static string manifestUrl;

	private static string serverUrl;

	private static int saveInterval;

	private static int patchingFileLimit;

	private static bool debugDisplayControllers;

	private static string bundleIdentifier;

	private static string bundleVersion;

	private static string bundleShortVersion;

	public static string CDN_URL
	{
		get
		{
			return cdnUrl;
		}
	}

	public static string MANIFEST_URL
	{
		get
		{
			return manifestUrl;
		}
	}

	public static string SERVER_URL
	{
		get
		{
			EnsureServerSettings();
			return serverUrl;
		}
	}

	public static int SAVE_INTERVAL
	{
		get
		{
			return saveInterval;
		}
	}

	public static int PATCHING_FILE_LIMIT
	{
		get
		{
			return patchingFileLimit;
		}
	}

	public static string BundleIdentifier
	{
		get
		{
			return bundleIdentifier;
		}
	}

	public static string ServerURL
	{
		get
		{
			EnsureServerSettings();
			return serverUrl;
		}
	}

	public static string BundleVersion
	{
		get
		{
			return bundleVersion;
		}
	}

	public static string BundleShortVersion
	{
		get
		{
			return bundleShortVersion;
		}
	}

	public static bool DebugDisplayControllers
	{
		get
		{
			return debugDisplayControllers;
		}
	}

	private SQSettings()
	{
	}

	private static string serverSettingsJson;

	private static string globalSettingsJson;

	private static bool settingsLoaded;

	// True once the settings files have been read (or failed to read); see LoadAtStartup.
	public static bool SettingsLoaded
	{
		get
		{
			return settingsLoaded;
		}
	}

	// StreamingAssets is a URL in WebGL (and inside the APK on Android), where it can't be read synchronously,
	// so the settings files are fetched once with UnityWebRequest as soon as the game starts.
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void LoadAtStartup()
	{
		TFWebRequestRunner.Run(LoadSettingsFiles());
	}

	private static IEnumerator LoadSettingsFiles()
	{
		string[] texts = new string[2];
		string[] names = new string[2] { "server_settings.json", "global_settings.json" };
		for (int i = 0; i < names.Length; i++)
		{
			string path = TFUtils.GetStreamingAssetsFile(names[i]);
			if (!path.Contains("://"))
			{
				texts[i] = File.ReadAllText(path);
				continue;
			}
			using (UnityWebRequest req = UnityWebRequest.Get(path))
			{
				yield return req.SendWebRequest();
				if (req.result == UnityWebRequest.Result.Success)
				{
					texts[i] = req.downloadHandler.text;
				}
				else
				{
					TFUtils.ErrorLog("Could not load " + path + ": " + req.error);
				}
			}
		}
		if (!settingsLoaded)
		{
			serverSettingsJson = texts[0];
			globalSettingsJson = texts[1];
			ApplyServerSettings();
		}
	}

	// Settings are normally cached by LoadAtStartup; this is the fallback if something asks first.
	private static void EnsureServerSettings()
	{
		if (settingsLoaded)
		{
			return;
		}
		serverSettingsJson = TFUtils.GetJsonFileContent("server_settings.json");
		globalSettingsJson = TFUtils.GetJsonFileContent("global_settings.json");
		ApplyServerSettings();
	}

	private static void ApplyServerSettings()
	{
		settingsLoaded = true;
		Dictionary<string, object> dictionary = (serverSettingsJson == null) ? null : (Json.Deserialize(serverSettingsJson) as Dictionary<string, object>);
		if (dictionary == null)
		{
			TFUtils.ErrorLog("server_settings.json is missing or invalid");
			return;
		}
		serverUrl = (string)dictionary["server_url"];
		cdnUrl = serverUrl.TrimEnd('/') + "/static/";
		manifestUrl = serverUrl.TrimEnd('/') + "/static/manifest.json";
	}

	public static void Init()
	{
		TFUtils.DebugLog("Entering SQSettings Init()");
		bundleIdentifier = "com.turner.cardwars";
		EnsureServerSettings();
		Dictionary<string, object> dictionary = (Dictionary<string, object>)Json.Deserialize(globalSettingsJson);
		saveInterval = TFUtils.LoadInt(dictionary, "save_interval");
		object value;
		if (dictionary.TryGetValue("debugDisplayControllers", out value))
		{
			debugDisplayControllers = (bool)value;
		}
		int? num = TFUtils.TryLoadInt(dictionary, "patching_file_limit");
		if (num.HasValue)
		{
			patchingFileLimit = num.Value;
		}
		else
		{
			patchingFileLimit = 10;
		}
	}
}
