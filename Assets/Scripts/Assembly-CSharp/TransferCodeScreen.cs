using UnityEngine;

// "Transfer Account" screen: a runtime copy of the game's code-redemption screen
// (A_3_CodeRedemption), so it looks like the rest of the menus.
// Show mode puts this account's transfer code in the big code box; enter mode lets the
// player type a code from another device and switches this device to that account.
public class TransferCodeScreen : MonoBehaviour
{
	public const string ScreenName = "A_3_TransferCode";

	private const string TemplateName = "A_3_CodeRedemption";

	private static readonly Color ErrorColor = new Color(1f, 0.55f, 0.5f);

	private GameObject settingsScreen;

	private GameObject black;

	private UIInput input;

	private UILabel title;

	private UILabel desc;

	private Color descColor;

	private GameObject enterButton;

	private UILabel enterLabel;

	private bool enterMode;

	private bool busy;

	private bool closing;

	// The screen for this settings panel, created from the redemption screen the first time.
	public static TransferCodeScreen Get(OptionsScript settings)
	{
		Transform menu = settings.transform.parent;
		if (menu == null)
		{
			return null;
		}
		Transform existing = menu.Find(ScreenName);
		if (existing != null)
		{
			return existing.GetComponent<TransferCodeScreen>();
		}
		Transform template = menu.Find(TemplateName);
		if (template == null)
		{
			TFUtils.WarnLog("TransferCodeScreen: " + TemplateName + " not found");
			return null;
		}
		// Copy it while inactive so none of the copy's scripts start before it's set up.
		bool templateActive = template.gameObject.activeSelf;
		template.gameObject.SetActive(false);
		GameObject copy = Object.Instantiate(template.gameObject, menu);
		template.gameObject.SetActive(templateActive);
		copy.name = ScreenName;
		TransferCodeScreen screen = copy.AddComponent<TransferCodeScreen>();
		if (!screen.Setup(settings.gameObject))
		{
			Object.Destroy(copy);
			return null;
		}
		return screen;
	}

	private bool Setup(GameObject settings)
	{
		settingsScreen = settings;
		Transform frame = base.transform.Find("OptionsFrame");
		Transform blackT = base.transform.Find("Black");
		Transform inputT = (frame == null) ? null : frame.Find("Label_Input");
		Transform enterT = (frame == null) ? null : frame.Find("EnterButton");
		input = (inputT == null) ? null : inputT.GetComponent<UIInput>();
		title = FindLabel(frame, "Label_Title");
		desc = FindLabel(frame, "Label_Desc");
		enterLabel = FindLabel(enterT, "Label");
		if (blackT == null || input == null || title == null || desc == null || enterT == null || enterLabel == null)
		{
			TFUtils.WarnLog("TransferCodeScreen: " + TemplateName + " doesn't have the expected layout");
			return false;
		}
		black = blackT.gameObject;
		enterButton = enterT.gameObject;
		descColor = desc.color;

		// Drop the promo-code logic and the back buttons' links to the options menu; this screen handles both itself.
		foreach (CodeRedemptionScript redeem in GetComponentsInChildren<CodeRedemptionScript>(true))
		{
			Object.DestroyImmediate(redeem);
		}
		enterButton.AddComponent<NGUIClickRelay>().onClick = OnEnter;
		foreach (string backName in new string[] { "BackButton", "BackButton_BG" })
		{
			Transform back = base.transform.Find(backName);
			if (back == null)
			{
				continue;
			}
			foreach (UIButtonTween tween in back.GetComponents<UIButtonTween>())
			{
				Object.DestroyImmediate(tween);
			}
			foreach (UIButtonMessage message in back.GetComponents<UIButtonMessage>())
			{
				Object.DestroyImmediate(message);
			}
			back.gameObject.AddComponent<NGUIClickRelay>().onClick = Close;
		}

		// Let UIInput record its empty default text now, before this screen ever shows a code in its label.
		string unused = input.text;
		input.maxChars = 12;
		input.onSubmit = delegate
		{
			OnEnter();
		};
		return true;
	}

	private static UILabel FindLabel(Transform parent, string childName)
	{
		Transform child = (parent == null) ? null : parent.Find(childName);
		return (child == null) ? null : child.GetComponent<UILabel>();
	}

	public void OpenShowCode()
	{
		if (busy)
		{
			return;
		}
		enterMode = false;
		Show();
		title.text = "Your Transfer Code";
		SetInputEditable(false);
		input.label.text = "...";
		enterButton.SetActive(false);
		SetDesc("Getting your code...", false);
		busy = true;
		StartCoroutine(GuestAuth.GetTransferCode(delegate(string code)
		{
			busy = false;
			if (code == null)
			{
				input.label.text = string.Empty;
				SetDesc("Couldn't get a transfer code. Check your connection and try again.", true);
			}
			else
			{
				input.label.text = code;
				SetDesc("Enter this code on your other device within 15 minutes. It works once.", false);
			}
		}));
	}

	public void OpenEnterCode()
	{
		if (busy)
		{
			return;
		}
		enterMode = true;
		Show();
		title.text = "Transfer Account";
		SetInputEditable(true);
		input.text = string.Empty;
		enterButton.SetActive(true);
		enterLabel.text = "Move";
		SetDesc("Enter the code from your other device. This device will switch to that account.", false);
	}

	private void OnEnter()
	{
		if (!enterMode || busy)
		{
			return;
		}
		string code = input.text.Trim();
		if (code.Length == 0)
		{
			SetDesc("Type the code from your other device first.", true);
			return;
		}
		input.selected = false;
		busy = true;
		SetDesc("Checking code...", false);
		StartCoroutine(GuestAuth.Redeem(code, delegate(bool ok, string message)
		{
			busy = false;
			if (!ok)
			{
				SetDesc(message, true);
				return;
			}
			// This device now belongs to the other account: drop the local save and load that account's save from the server.
			SessionManager.GetInstance().ClearSaveStateLocal();
			PlayerInfoScript.GetInstance().ReloadGame();
		}));
	}

	private void Show()
	{
		closing = false;
		if (settingsScreen != null)
		{
			settingsScreen.SetActive(false);
		}
		NGUITools.SetActive(base.gameObject, true);
		PlayTweens(true);
	}

	private void Close()
	{
		if (busy || closing)
		{
			return;
		}
		closing = true;
		input.selected = false;

		TweenScale scale = GetComponent<TweenScale>();
		PlayTweens(false);
		if (scale == null)
		{
			FinishClose();
			return;
		}
		scale.onFinished = delegate
		{
			FinishClose();
		};
	}

	private void FinishClose()
	{
		if (closing)
		{
			closing = false;
			base.gameObject.SetActive(false);

			if (settingsScreen != null)
			{
				settingsScreen.SetActive(true);

				foreach (TweenScale tween in settingsScreen.GetComponents<TweenScale>())
				{
					tween.Reset();
					TweenScale.Begin(settingsScreen.transform.gameObject, 0.5f, Vector3.one);
				}
			}
		}
	}

	// The same open/close animation the redemption screen uses: scale the screen, fade the dimmer.
	private void PlayTweens(bool forward)
	{
		foreach (GameObject go in new GameObject[] { base.gameObject, black })
		{
			foreach (UITweener tween in go.GetComponents<UITweener>())
			{
				if (tween.tweenGroup != 0)
				{
					continue;
				}
				tween.onFinished = null;
				tween.Play(forward);
				if (forward)
				{
					tween.Reset();
				}
			}
		}
	}

	private void SetInputEditable(bool editable)
	{
		if (!editable)
		{
			input.selected = false;
		}
		input.enabled = editable;
		Collider inputCollider = input.GetComponent<Collider>();
		if (inputCollider != null)
		{
			inputCollider.enabled = editable;
		}
	}

	private void SetDesc(string text, bool error)
	{
		desc.text = text;
		desc.color = error ? ErrorColor : descColor;
	}
}
