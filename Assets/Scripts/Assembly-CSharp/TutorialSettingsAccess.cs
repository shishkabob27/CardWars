using System.Collections.Generic;
using UnityEngine;

// just so that the tutorial doesn't block the settings
public class TutorialSettingsAccess : MonoBehaviour
{
	// Under the "Menu UI Panel" object in the AdventureTime scene.
	private static readonly string[] AllowedPaths = new string[]
	{
		"9_MainMenuButtons/A_OptionsButton",
		"A_0_OptionsMenu/AudioSettings",
		"A_0_OptionsMenu_BottomInfo/BackButton",
		"I_9_ConfirmPopup",
		TransferCodeScreen.ScreenName
	};

	private static readonly string[] SettingsScreenPaths = new string[] { "A_0_OptionsMenu", "A_1_SettingsAudio", TransferCodeScreen.ScreenName };

	private static readonly string[] TutorialObjectPrefixes = new string[] { "Tutorial_Popup(Clone)", "Tutorial_Arrow(Clone)" };

	private const float SearchInterval = 1f;

	private OptionsScript options;

	private float nextSearch;

	private bool settingsOpen;

	private readonly List<GameObject> hiddenTutorialObjects = new List<GameObject>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Init()
	{
		UICamera.inputEnablerExemption = IsAllowed;
		GameObject runner = new GameObject("TutorialSettingsAccess");
		runner.hideFlags = HideFlags.HideInHierarchy;
		Object.DontDestroyOnLoad(runner);
		runner.AddComponent<TutorialSettingsAccess>();
	}

	private static OptionsScript FindOptions()
	{
		return Object.FindFirstObjectByType<OptionsScript>(FindObjectsInactive.Include);
	}

	private static bool IsAllowed(GameObject go)
	{
		OptionsScript found = FindOptions();
		if (found == null)
		{
			return false;
		}
		Transform target = go.transform;
		if (target.IsChildOf(found.transform))
		{
			return true;
		}
		Transform menu = found.transform.parent;
		if (menu == null)
		{
			return false;
		}
		foreach (string path in AllowedPaths)
		{
			Transform allowed = menu.Find(path);
			if (allowed != null && target.IsChildOf(allowed))
			{
				return true;
			}
		}
		return false;
	}

	private void LateUpdate()
	{
		if (options == null)
		{
			if (Time.unscaledTime < nextSearch)
			{
				SetSettingsOpen(false);
				return;
			}
			nextSearch = Time.unscaledTime + SearchInterval;
			options = FindOptions();
		}
		SetSettingsOpen(options != null && AnySettingsScreenActive());
	}

	private bool AnySettingsScreenActive()
	{
		Transform menu = options.transform.parent;
		if (menu == null)
		{
			return false;
		}
		foreach (string path in SettingsScreenPaths)
		{
			Transform screen = menu.Find(path);
			if (screen != null && screen.gameObject.activeInHierarchy)
			{
				return true;
			}
		}
		return false;
	}

	private void SetSettingsOpen(bool open)
	{
		if (open == settingsOpen)
		{
			return;
		}
		settingsOpen = open;
		if (open)
		{
			foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
			{
				if (IsTutorialObject(t.name) && t.gameObject.activeSelf)
				{
					t.gameObject.SetActive(false);
					hiddenTutorialObjects.Add(t.gameObject);
				}
			}
		}
		else
		{
			foreach (GameObject go in hiddenTutorialObjects)
			{
				if (go != null)
				{
					go.SetActive(true);
				}
			}
			hiddenTutorialObjects.Clear();
		}
	}

	private static bool IsTutorialObject(string objectName)
	{
		foreach (string prefix in TutorialObjectPrefixes)
		{
			if (objectName.StartsWith(prefix))
			{
				return true;
			}
		}
		return false;
	}
}
