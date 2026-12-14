#define ASSERTS_ON
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using MiniJSON;
using UnityEngine;

public class TFServer
{
	public delegate void JsonStringHandler(string jsonResponse, HttpStatusCode status);

	public delegate void JsonResponseHandler(Dictionary<string, object> dict, HttpStatusCode status);

	public const string ERROR_KEY = "error";

	public const string NETWORK_ERROR = "Network error";

	private const bool LOG_FAILED_REQUESTS = true;

	public static readonly string NETWORK_ERROR_JSON = "{\"success\": false, \"error\": \"Network error\"}";

	private static readonly string LOG_LOCATION = Application.persistentDataPath + Path.DirectorySeparatorChar + "error";

	private static int errorCount = 0;

	private CookieContainer cookies = new CookieContainer();

	private bool shortCircuitRequests;

	public TFServer(CookieContainer cookies, int maxConnections)
	{
		this.cookies = cookies;
	}

	public void ShortCircuitAllRequests()
	{
		shortCircuitRequests = true;
	}

	public void PostToJSON(string url, Dictionary<string, object> postDict, JsonResponseHandler callback)
	{
		Post(url, postDict, JsCallback(callback), NETWORK_ERROR_JSON);
	}

	public void PostToString(string url, Dictionary<string, object> postDict, JsonStringHandler callback)
	{
		Post(url, postDict, callback, NETWORK_ERROR);
	}

	public void GetToJSON(string url, JsonResponseHandler callback)
	{
		JsonStringHandler handler = JsCallback(callback);
		if (shortCircuitRequests)
		{
			TFUtils.DebugLog("Shortcircuiting a request to " + url);
			handler(NETWORK_ERROR_JSON, HttpStatusCode.ServiceUnavailable);
			return;
		}
		TFUtils.DebugLog("Making request to " + url);
		TFWebClient.Send("GET", url, null, null, cookies, delegate(TFWebResponse response)
		{
			OnRequestComplete(response, handler);
		});
	}

	public Cookie GetCookie(Uri uri, string key)
	{
		return cookies.GetCookies(uri)[key];
	}

	private void Post(string url, Dictionary<string, object> postDict, JsonStringHandler handler, string shortCircuitResult)
	{
		string text = EncodePostData(postDict);
		if (shortCircuitRequests)
		{
			TFUtils.DebugLog("shortcircuiting a post to " + url);
			handler(shortCircuitResult, HttpStatusCode.ServiceUnavailable);
			return;
		}
		TFUtils.DebugLog("posting data to " + url);
		TFUtils.DebugLog("post data: " + text);
		WebHeaderCollection headers = new WebHeaderCollection();
		headers["Content-Type"] = "application/x-www-form-urlencoded";
		TFWebClient.Send("POST", url, Encoding.UTF8.GetBytes(text), headers, cookies, delegate(TFWebResponse response)
		{
			OnRequestComplete(response, handler);
		});
	}

	// Same results as the old WebClient version: the body on success, else NETWORK_ERROR_JSON with the
	// HTTP status, or RequestTimeout when the server could not be reached at all.
	private void OnRequestComplete(TFWebResponse response, JsonStringHandler handler)
	{
		if (response.IsSuccess)
		{
			TFUtils.DebugLog("web result: " + response.Text);
			handler(response.Text, HttpStatusCode.OK);
			return;
		}
		if (response.NetworkDown)
		{
			handler(NETWORK_ERROR_JSON, HttpStatusCode.RequestTimeout);
			return;
		}
		LogResponse(response.Text);
		handler(NETWORK_ERROR_JSON, (HttpStatusCode)response.StatusCode);
	}

	private string EncodePostData(Dictionary<string, object> d)
	{
		List<string> list = new List<string>();
		foreach (KeyValuePair<string, object> item in d)
		{
			string s = item.Value.ToString();
			list.Add(item.Key + "=" + WWW.EscapeURL(s));
		}
		return string.Join("&", list.ToArray());
	}

	private JsonStringHandler JsCallback(JsonResponseHandler cb)
	{
		return delegate(string jsonResponse, HttpStatusCode code)
		{
			Dictionary<string, object> dict = (Dictionary<string, object>)Json.Deserialize(jsonResponse);
			cb(dict, code);
		};
	}

	private void LogResponse(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		try
		{
			TFUtils.DebugLog("Writing out error: " + text);
			File.WriteAllText(string.Format("{0}{1}.html", LOG_LOCATION, ++errorCount), text);
		}
		catch (Exception ex)
		{
			TFUtils.WarnLog("Could not write error log: " + ex.Message);
		}
	}
}
