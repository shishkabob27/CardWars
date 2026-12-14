using System;
using System.Collections;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;
using UnityEngine.Networking;

// Anonymous accounts: on first launch the server hands out a username and a secret token.
// The token goes in an "Authorization: Bearer" header on every request to our server.
public static class GuestAuth
{
	private const string TokenKey = "authToken";

	private const string UserKey = "user";

	// Cached so web requests running on background threads never touch PlayerPrefs.
	private static string token;

	private static string serverUrl;

	private static Uri serverUri;

	public static bool HasToken
	{
		get
		{
			return !string.IsNullOrEmpty(token);
		}
	}

	// Header value for requests to our server, or null when there is no token yet.
	public static string AuthHeader
	{
		get
		{
			return HasToken ? "Bearer " + token : null;
		}
	}

	public static void Init()
	{
		token = PlayerPrefs.GetString(TokenKey, string.Empty);
		serverUrl = SQSettings.SERVER_URL;
		serverUri = new Uri(serverUrl);
	}

	// Like AuthHeader, but null for any host other than our server so the token never leaks elsewhere.
	public static string AuthHeaderFor(Uri address)
	{
		if (!HasToken || serverUri == null)
		{
			return null;
		}
		bool sameServer = Uri.Compare(address, serverUri, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0;
		return sameServer ? AuthHeader : null;
	}

	// Calls done(true) once signed in, or done(false) when the server can't be reached (play offline).
	public static IEnumerator SignIn(Action<bool> done)
	{
		// Give SQSettings' startup load a moment so SERVER_URL doesn't fall back to a blocking read.
		float waitUntil = Time.realtimeSinceStartup + 10f;
		while (!SQSettings.SettingsLoaded && Time.realtimeSinceStartup < waitUntil)
		{
			yield return null;
		}
		Init();
		if (HasToken)
		{
			using (UnityWebRequest req = UnityWebRequest.Get(serverUrl + "account/me"))
			{
				req.SetRequestHeader("Authorization", AuthHeader);
				yield return req.SendWebRequest();
				if (req.responseCode == 200)
				{
					done(true);
					yield break;
				}
				if (req.responseCode != 401)
				{
					done(false);
					yield break;
				}
				// The server doesn't know this token any more, so start over as a new guest.
				Store(null, null);
			}
		}
		using (UnityWebRequest req = UnityWebRequest.PostWwwForm(serverUrl + "account/guest", string.Empty))
		{
			yield return req.SendWebRequest();
			Dictionary<string, object> data = ParseSuccess(req);
			if (data == null)
			{
				done(false);
				yield break;
			}
			Store((string)data["username"], (string)data["token"]);
			done(true);
		}
	}

	// Asks the server for a one-time code that moves this account to another device.
	// Calls done(code), or done(null) when there is no account or the server can't be reached.
	public static IEnumerator GetTransferCode(Action<string> done)
	{
		if (!HasToken)
		{
			done(null);
			yield break;
		}
		using (UnityWebRequest req = UnityWebRequest.PostWwwForm(serverUrl + "account/transfer_code", string.Empty))
		{
			req.SetRequestHeader("Authorization", AuthHeader);
			yield return req.SendWebRequest();
			Dictionary<string, object> data = ParseSuccess(req);
			done((data == null || !data.ContainsKey("code")) ? null : (string)data["code"]);
		}
	}

	// Signs this device in to the account a transfer code belongs to, replacing the account it had.
	// Calls done(true, null) on success, or done(false, message) with the server's message.
	public static IEnumerator Redeem(string code, Action<bool, string> done)
	{
		WWWForm form = new WWWForm();
		form.AddField("code", code ?? string.Empty);
		using (UnityWebRequest req = UnityWebRequest.Post(serverUrl + "account/redeem", form))
		{
			yield return req.SendWebRequest();
			if (req.result != UnityWebRequest.Result.Success && req.responseCode == 0)
			{
				done(false, "Could not reach the server. Check your connection and try again.");
				yield break;
			}
			Dictionary<string, object> data = Json.Deserialize(req.downloadHandler.text) as Dictionary<string, object>;
			if (data != null && data.ContainsKey("success") && (bool)data["success"])
			{
				Store((string)data["username"], (string)data["token"]);
				done(true, null);
				yield break;
			}
			string message = (data != null && data.ContainsKey("message")) ? data["message"] as string : null;
			done(false, string.IsNullOrEmpty(message) ? "That code didn't work. Check it and try again." : message);
		}
	}

	// The response as JSON when the request worked and the server said "success": true, else null.
	private static Dictionary<string, object> ParseSuccess(UnityWebRequest req)
	{
		if (req.result != UnityWebRequest.Result.Success)
		{
			return null;
		}
		Dictionary<string, object> data = Json.Deserialize(req.downloadHandler.text) as Dictionary<string, object>;
		if (data == null || !data.ContainsKey("success") || !(bool)data["success"])
		{
			return null;
		}
		return data;
	}

	private static void Store(string username, string newToken)
	{
		token = newToken ?? string.Empty;
		if (string.IsNullOrEmpty(username))
		{
			PlayerPrefs.DeleteKey(UserKey);
			PlayerPrefs.DeleteKey(TokenKey);
		}
		else
		{
			PlayerPrefs.SetString(UserKey, username);
			PlayerPrefs.SetString(TokenKey, token);
		}
		PlayerPrefs.Save();
	}

	// PlayerPrefs.DeleteAll() without losing the account (a guest has no other way back in).
	public static void ClearPrefsKeepingAccount()
	{
		string user = PlayerPrefs.GetString(UserKey, string.Empty);
		string savedToken = PlayerPrefs.GetString(TokenKey, string.Empty);
		PlayerPrefs.DeleteAll();
		if (!string.IsNullOrEmpty(savedToken))
		{
			PlayerPrefs.SetString(UserKey, user);
			PlayerPrefs.SetString(TokenKey, savedToken);
		}
		PlayerPrefs.Save();
	}
}
