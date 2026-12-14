using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Result of one TFWebClient request. StatusCode is 0 when no HTTP response arrived (offline, DNS, timeout, CORS).
public class TFWebResponse
{
	public string Url;

	public long StatusCode;

	public byte[] Data;

	public WebHeaderCollection Headers = new WebHeaderCollection();

	public string Error;

	public bool IsSuccess
	{
		get
		{
			return StatusCode >= 200 && StatusCode < 300;
		}
	}

	public bool NetworkDown
	{
		get
		{
			return StatusCode == 0;
		}
	}

	public string Text
	{
		get
		{
			return (Data == null) ? string.Empty : Encoding.UTF8.GetString(Data);
		}
	}
}

// HTTP requests on UnityWebRequest (System.Net does not work in WebGL builds).
// Requests run as coroutines and the callback always runs on the main thread.
public static class TFWebClient
{
	private const int TIMEOUT_SECONDS = 30;

	private const string USER_AGENT = "Innertube Explorer v0.1";

	public static void Send(string method, string url, byte[] body, WebHeaderCollection headers, CookieContainer cookies, Action<TFWebResponse> done)
	{
		TFWebRequestRunner.Run(SendRoutine(method, url, body, headers, cookies, done));
	}

	private static IEnumerator SendRoutine(string method, string url, byte[] body, WebHeaderCollection headers, CookieContainer cookies, Action<TFWebResponse> done)
	{
		TFWebResponse response = new TFWebResponse();
		response.Url = url;
		Uri uri = new Uri(url);
		using (UnityWebRequest req = new UnityWebRequest(url, method))
		{
			req.downloadHandler = new DownloadHandlerBuffer();
			if (body != null)
			{
				req.uploadHandler = new UploadHandlerRaw(body);
			}
			req.timeout = TIMEOUT_SECONDS;
			if (headers != null)
			{
				foreach (string key in headers.AllKeys)
				{
					SetHeader(req, key, headers[key]);
				}
			}
			string auth = GuestAuth.AuthHeaderFor(uri);
			if (auth != null)
			{
				SetHeader(req, "Authorization", auth);
			}
#if !UNITY_WEBGL || UNITY_EDITOR
			// The browser owns User-Agent and cookies in WebGL builds.
			SetHeader(req, "User-Agent", USER_AGENT);
			if (cookies != null)
			{
				string cookieHeader = cookies.GetCookieHeader(uri);
				if (!string.IsNullOrEmpty(cookieHeader))
				{
					SetHeader(req, "Cookie", cookieHeader);
				}
			}
#endif
			yield return req.SendWebRequest();
			response.StatusCode = req.responseCode;
			response.Error = req.error;
			response.Data = req.downloadHandler.data;
			Dictionary<string, string> responseHeaders = req.GetResponseHeaders();
			if (responseHeaders != null)
			{
				foreach (KeyValuePair<string, string> item in responseHeaders)
				{
					try
					{
						response.Headers[item.Key] = item.Value;
					}
					catch (ArgumentException)
					{
					}
				}
			}
#if !UNITY_WEBGL || UNITY_EDITOR
			string setCookie = req.GetResponseHeader("Set-Cookie");
			if (cookies != null && !string.IsNullOrEmpty(setCookie))
			{
				try
				{
					cookies.SetCookies(uri, setCookie);
				}
				catch (CookieException)
				{
				}
			}
#endif
		}
		if (!response.IsSuccess)
		{
			TFUtils.WarnLog(string.Concat(method, " ", url, " failed: ", response.StatusCode, " ", response.Error));
		}
		try
		{
			done(response);
		}
		catch (Exception ex)
		{
			TFUtils.ErrorLog(ex);
		}
	}

	private static void SetHeader(UnityWebRequest req, string name, string value)
	{
		try
		{
			req.SetRequestHeader(name, value);
		}
		catch (Exception ex)
		{
			TFUtils.WarnLog("Skipping request header " + name + ": " + ex.Message);
		}
	}
}

// Hidden object that runs request coroutines, so callers don't need a MonoBehaviour.
public class TFWebRequestRunner : MonoBehaviour
{
	private static TFWebRequestRunner instance;

	public static void Run(IEnumerator routine)
	{
		if (instance == null)
		{
			GameObject go = new GameObject("TFWebRequestRunner");
			go.hideFlags = HideFlags.HideAndDontSave;
			DontDestroyOnLoad(go);
			instance = go.AddComponent<TFWebRequestRunner>();
		}
		instance.StartCoroutine(routine);
	}
}
