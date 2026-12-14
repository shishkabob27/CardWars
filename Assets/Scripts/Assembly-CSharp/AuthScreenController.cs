using UnityEngine;

public class AuthScreenController : MonoBehaviour
{
	public UIButtonTween AgeGateShowTween;

	public string NextSceneName = "AssetLoader";

	public BusyIconController busyIconController;

	public static bool AuthStarted;

	private void OnEnable()
	{
		HowOldAreYou.AgeGateDone += OnAgeGateDone;
	}

	private void OnDisable()
	{
		HowOldAreYou.AgeGateDone -= OnAgeGateDone;
	}

	private void Start()
	{
		AuthStarted = true;
		if (busyIconController == null)
		{
			busyIconController = SLOTGame.GetInstance();
		}
		if (!PlayerPrefs.HasKey("PlayerAge") && SocialManager.Instance.IsAgeGateRequired() && AgeGateShowTween != null)
		{
			AgeGateShowTween.Play(true);
		}
		else
		{
			if (!PlayerPrefs.HasKey("PlayerAge"))
			{
				PlayerPrefs.SetInt("PlayerAge", 100);
			}
			SignIn();
		}
	}

	private void OnAgeGateDone(int playerAge)
	{
		PlayerPrefs.SetInt("PlayerAge", playerAge);
		SignIn();
	}

	// No login screen: a guest account is created (or reused) automatically.
	// If the server can't be reached the game starts in offline mode.
	private void SignIn()
	{
		busyIconController.ShowBusyIcon(true);
		StartCoroutine(GuestAuth.SignIn(OnSignInDone));
	}

	private void OnSignInDone(bool online)
	{
		SocialManager.Instance.SetSignedIn(online);
		PlayerInfoScript.GetInstance().Login();
		SLOTGameSingleton<SLOTSceneManager>.GetInstance().LoadLevelAsync(NextSceneName, LoadLevelDoneCallback);
	}

	private void LoadLevelDoneCallback()
	{
		busyIconController.ShowBusyIcon(false);
	}
}
