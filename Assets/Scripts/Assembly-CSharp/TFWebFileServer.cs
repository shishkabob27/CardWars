using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using Ionic.Zlib;
using JsonFx.Json;

public class TFWebFileServer
{
	public delegate void FileCallbackHandler(TFWebFileResponse response);

	protected CookieContainer cookies;

	public TFWebFileServer()
	{
	}

	public TFWebFileServer(CookieContainer cookies)
	{
		this.cookies = cookies;
	}

	public void GetFile(string uri, WebHeaderCollection headers, FileCallbackHandler callback, object userData = null)
	{
		TFUtils.DebugLog("Getting file " + uri);
		LogOutbound(headers, null);
		TFWebClient.Send("GET", uri, null, headers, cookies, delegate(TFWebResponse response)
		{
			OnCallComplete(response, true, callback, userData);
		});
	}

	private static void LogOutbound(WebHeaderCollection headers, string channel)
	{
		if (headers == null)
		{
			return;
		}
		foreach (string header in headers)
		{
			string value = (header == "Authorization") ? "<hidden>" : headers[header];
			if (channel == null)
			{
				TFUtils.DebugLog("Outbound:" + header + "-->" + value);
			}
			else
			{
				TFUtils.DebugLog("Outbound:" + header + "-->" + value, channel);
			}
		}
	}

	public void SaveFile(string uri, string contents, WebHeaderCollection headers, FileCallbackHandler callback, object userdata = null)
	{
		LogOutbound(headers, null);
		byte[] array;
		try
		{
			Dictionary<string, object> dictionary = JsonReader.Deserialize<Dictionary<string, object>>(contents);
			string text2 = string.Empty;
			if (dictionary.ContainsKey("PlayerName"))
			{
				text2 = text2 + "username=" + (string)dictionary["PlayerName"] + "&";
			}
			if (dictionary.ContainsKey("GP"))
			{
				text2 = text2 + "score=" + (int)dictionary["GP"] + "&";
			}
			if (dictionary.ContainsKey("Guild"))
			{
				text2 = text2 + "guild=" + (string)dictionary["Guild"] + "&";
			}
			text2 += "data=";
			byte[] bytes = Encoding.UTF8.GetBytes(text2);
			byte[] inArray = TFUtils.Zip(contents);
			byte[] bytes2 = Encoding.UTF8.GetBytes(Convert.ToBase64String(inArray));
			array = new byte[bytes.Length + bytes2.Length];
			bytes.CopyTo(array, 0);
			bytes2.CopyTo(array, bytes.Length);
		}
		catch (Exception ex)
		{
			TFUtils.ErrorLog("TFWebFileServer.SaveFile:  corrupt data " + ex.ToString());
			return;
		}
		TFWebClient.Send("PUT", uri, array, headers, cookies, delegate(TFWebResponse response)
		{
			OnCallComplete(response, false, callback, userdata);
		});
	}

	protected string DecodeZippedData(byte[] input)
	{
		byte[] array = null;
		string text = null;
		if (input == null || input.Length == 0)
		{
			return string.Empty;
		}
		if (input.Length >= 4 && (input[0] == 117 && input[1] == 115 && input[2] == 101 && input[3] == 114) || (input[0] == 72 && input[1] == 52 && input[2] == 115))
		{
			string @string = Encoding.UTF8.GetString(input);
			int num = @string.IndexOf("&data=");
			string s = @string.Remove(0, num + 6);
			array = Convert.FromBase64String(s);
		}
		else
		{
			array = input;
		}
		try
		{
			return TFUtils.Unzip(array);
		}
		catch (ZlibException)
		{
			TFUtils.DebugLog("Error uncompressing data. Returning result directly.");
			return Encoding.UTF8.GetString(array);
		}
	}

	// Same TFWebFileResponse as the old WebClient version: a 2xx is reported as OK with the (unzipped, for GET)
	// body, any other HTTP status is passed through with the raw body, and no response at all is NetworkDown.
	protected void OnCallComplete(TFWebResponse result, bool uncompress, FileCallbackHandler callback, object userData)
	{
		TFWebFileResponse tFWebFileResponse = new TFWebFileResponse();
		try
		{
			tFWebFileResponse.URI = result.Url;
			if (result.IsSuccess)
			{
				tFWebFileResponse.StatusCode = HttpStatusCode.OK;
				tFWebFileResponse.Data = uncompress ? DecodeZippedData(result.Data) : result.Text;
				tFWebFileResponse.headers = result.Headers;
				foreach (string header in tFWebFileResponse.headers)
				{
					TFUtils.DebugLog(header + "-->" + tFWebFileResponse.headers[header]);
				}
				UpdateServerTime(result.Headers["Date"]);
			}
			else if (!result.NetworkDown)
			{
				tFWebFileResponse.StatusCode = (HttpStatusCode)result.StatusCode;
				tFWebFileResponse.headers = result.Headers;
				tFWebFileResponse.Data = result.Text;
			}
			else
			{
				TFUtils.DebugLog("Server could not be reached: " + result.Error);
				tFWebFileResponse.StatusCode = HttpStatusCode.ServiceUnavailable;
				tFWebFileResponse.NetworkDown = true;
			}
		}
		catch (Exception message)
		{
			TFUtils.DebugLog(message);
			return;
		}
		tFWebFileResponse.UserData = userData;
		callback(tFWebFileResponse);
	}

	private static void UpdateServerTime(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return;
		}
		try
		{
			DateTime dateTime = (TFUtils.lastServerTimeUpdate = Convert.ToDateTime(value));
			TimeSpan timeSpan = dateTime.Subtract(DateTime.Now);
			double num = Math.Abs((timeSpan - TFUtils.serverTimeDiff).TotalSeconds);
			if (num > 10.0)
			{
				TFUtils.serverTimeDiff = timeSpan;
				TFUtils.DebugLog("Server time difference = " + timeSpan.TotalSeconds);
			}
		}
		catch (Exception)
		{
		}
	}

	// Like the old HttpWebRequest version this is fire-and-forget: the callback is not called.
	public void DeleteFile(string uri, WebHeaderCollection headers, FileCallbackHandler callback, object userData = null)
	{
		TFUtils.DebugLog("Deleting file " + uri, "saveload");
		LogOutbound(headers, "saveload");
		TFWebClient.Send("DELETE", uri, null, headers, cookies, delegate(TFWebResponse response)
		{
			if (!response.IsSuccess)
			{
				TFUtils.ErrorLog("Delete of " + uri + " failed: " + response.StatusCode + " " + response.Error, "saveload");
			}
		});
	}
}
