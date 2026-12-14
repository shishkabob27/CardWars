using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using UnityEngine;

public class SQWebFileServer : TFWebFileServer
{
	private const string PERSISTENCE_PATH = "persist";

	private const string STATIC_PATH = "static";

	private const string GAME_DATA_FIELD = "game";

	private string deviceId;

	private string deviceHash;

	private string eTagFile;

	private string playerGameUri;

	private string messageUri;

	private string messagesListUri;

	private string serverVersionUri;

	private string friendsAllRequestsSentUri;

	private string friendsAllRequestsRcvdUri;

	private string friendsListUri;

	private string friendsGetExplorersUri;

	private string friendsConfirmUserUri;

	private string friendsDenyUserUri;

	private string friendsRequestUri;

	private string friendsRemoveUri;

	private string friendsUserInfoUri;

	private string scoreUri;

	public DateTime LastSuccessfulSave;

	public SQWebFileServer(CookieContainer cookies, string deviceId = null)
		: base(cookies)
	{
		if (deviceId != null)
		{
			deviceId = deviceId.Trim();
			if (deviceId.Length <= 0)
			{
				deviceId = null;
			}
		}
		this.deviceId = deviceId;
		deviceHash = ((deviceId == null) ? null : KFFCSUtils.Md5Sum(this.deviceId));
	}

	public void SetPlayerInfo(Player player)
	{
		eTagFile = player.CacheFile("lastETag");
		string arg = string.Format("{0}/{1}", SQSettings.SERVER_URL.TrimEnd('/'), "persist");
		serverVersionUri = string.Format("{0}/{1}/version.txt", SQSettings.SERVER_URL.TrimEnd('/'), "persist");
		playerGameUri = string.Format("{0}/{1}/{2}", arg, player.playerId, "game");
		messageUri = string.Format("{0}/messages_get", arg);
		messagesListUri = string.Format("{0}/messages_received_ids", arg);
		friendsAllRequestsRcvdUri = string.Format("{0}/friends_all_requests_received_users", arg);
		friendsListUri = string.Format("{0}/friends_users", arg);
		friendsGetExplorersUri = string.Format("{0}/friends_get_explorers", arg);
		friendsConfirmUserUri = string.Format("{0}/friends_confirm_request", arg);
		friendsDenyUserUri = string.Format("{0}/friends_deny_request", arg);
		friendsRequestUri = string.Format("{0}/friends_request", arg);
		friendsRemoveUri = string.Format("{0}/friends_remove", arg);
		friendsUserInfoUri = string.Format("{0}/user_info", arg);
	}

	public void CheckGameData(FileCallbackHandler callback, object userData = null)
	{
		TFUtils.DebugLog("Checking game data from " + playerGameUri);
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		SetDefaultHeaders(webHeaderCollection);
		string text = ReadETag();
		if (text != null)
		{
			webHeaderCollection.Add(HttpRequestHeader.IfNoneMatch, text);
		}
		try
		{
			GetFile(playerGameUri, webHeaderCollection, GetCheckGameCallbackWrapper(callback, webHeaderCollection, userData), userData);
		}
		catch (Exception message)
		{
			TFUtils.DebugLog(message);
		}
	}

	public void GetGameData(FileCallbackHandler callback, object userData = null)
	{
		TFUtils.DebugLog("Getting game data from " + playerGameUri, "saveload");
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		SetDefaultHeaders(webHeaderCollection);
		string text = ReadETag();
		if (text != null)
		{
			webHeaderCollection.Add(HttpRequestHeader.IfNoneMatch, text);
		}
		try
		{
			GetFile(playerGameUri, webHeaderCollection, GetGameCallbackWrapper(callback, webHeaderCollection, userData), userData);
		}
		catch (Exception message)
		{
			TFUtils.DebugLog(message);
		}
	}

	public void DeleteGameData(FileCallbackHandler callback, object userData = null)
	{
		TFUtils.DebugLog("Deleting game data from " + playerGameUri, "saveload");
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		SetDefaultHeaders(webHeaderCollection);
		try
		{
			DeleteFile(playerGameUri, webHeaderCollection, DeleteGameCallbackWrapper(callback, webHeaderCollection, userData), userData);
		}
		catch (Exception message)
		{
			TFUtils.ErrorLog(message, "saveload");
		}
	}

	public void AssignFacebookIDToUser(FileCallbackHandler callback, string facebookID, object userData = null)
	{
		TFUtils.DebugLog("Assigning facebook ID to user from " + playerGameUri);
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		SetDefaultHeaders(webHeaderCollection);
		try
		{
			string arg = string.Format("{0}/{1}", SQSettings.SERVER_URL.TrimEnd('/'), "persist");
			string uri = string.Format("{0}/{1}/{2}", arg, "user_add_facebook", facebookID);
			GetFile(uri, webHeaderCollection, GetFileCallbackWrapper(callback, webHeaderCollection, userData), userData);
		}
		catch (Exception message)
		{
			TFUtils.DebugLog(message);
		}
	}

	public void GetServerVersion(FileCallbackHandler callback, object userData = null)
	{
		TFUtils.DebugLog("Getting Info from " + serverVersionUri);
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		SetDefaultHeaders(webHeaderCollection);
		try
		{
			GetFile(serverVersionUri, webHeaderCollection, GetFileCallbackWrapper(callback, webHeaderCollection, userData), userData);
		}
		catch (Exception message)
		{
			TFUtils.DebugLog(message);
		}
	}

	public void GetUserInfo(FileCallbackHandler callback, object userData = null)
	{
		TFUtils.DebugLog("Getting User Info from " + friendsUserInfoUri);
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		SetDefaultHeaders(webHeaderCollection);
		try
		{
			GetFile(friendsUserInfoUri, webHeaderCollection, GetFileCallbackWrapper(callback, webHeaderCollection, userData), userData);
		}
		catch (Exception message)
		{
			TFUtils.DebugLog(message);
		}
	}

	public void GetMessage(FileCallbackHandler callback, string id, object userData = null)
	{
		string text = string.Format("{0}/{1}", messageUri, id);
		TFUtils.DebugLog("Getting Message from " + text);
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		SetDefaultHeaders(webHeaderCollection);
		try
		{
			GetFile(text, webHeaderCollection, GetFileCallbackWrapper(callback, webHeaderCollection, userData), userData);
		}
		catch (Exception message)
		{
			TFUtils.DebugLog(message);
		}
	}

	public void GetMessageList(FileCallbackHandler callback, object userData = null)
	{
		TFUtils.DebugLog("Getting Messages List from " + messagesListUri);
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		SetDefaultHeaders(webHeaderCollection);
		try
		{
			GetFile(messagesListUri, webHeaderCollection, GetFileCallbackWrapper(callback, webHeaderCollection, userData), userData);
		}
		catch (Exception message)
		{
			TFUtils.DebugLog(message);
		}
	}

	public void GetFriendRequests(FileCallbackHandler callback, object userData = null)
	{
		TFUtils.DebugLog("Getting Friends Requests from " + friendsAllRequestsRcvdUri);
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		SetDefaultHeaders(webHeaderCollection);
		try
		{
			GetFile(friendsAllRequestsRcvdUri, webHeaderCollection, GetFileCallbackWrapper(callback, webHeaderCollection, userData), userData);
		}
		catch (Exception message)
		{
			TFUtils.DebugLog(message);
		}
	}

	public void GetFriends(FileCallbackHandler callback, object userData = null)
	{
		TFUtils.DebugLog("Getting Friends List from " + friendsListUri);
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		SetDefaultHeaders(webHeaderCollection);
		try
		{
			GetFile(friendsListUri, webHeaderCollection, GetFileCallbackWrapper(callback, webHeaderCollection, userData), userData);
		}
		catch (Exception message)
		{
			TFUtils.DebugLog(message);
		}
	}

	public void GetExplorers(FileCallbackHandler callback, object userData = null)
	{
		TFUtils.DebugLog("Getting Explorers List from " + friendsGetExplorersUri);
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		SetDefaultHeaders(webHeaderCollection);
		try
		{
			GetFile(friendsGetExplorersUri, webHeaderCollection, GetFileCallbackWrapper(callback, webHeaderCollection, userData), userData);
		}
		catch (Exception message)
		{
			TFUtils.DebugLog(message);
		}
	}

	private void FriendOp(string uri, FileCallbackHandler callback, string id, object userData = null)
	{
		string text = string.Format("{0}/{1}", uri, id);
		TFUtils.DebugLog("Friend opearation: " + text);
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		SetDefaultHeaders(webHeaderCollection);
		try
		{
			GetFile(text, webHeaderCollection, GetFileCallbackWrapper(callback, webHeaderCollection, userData), userData);
		}
		catch (Exception message)
		{
			TFUtils.DebugLog(message);
		}
	}

	public void ConfirmFriendRequest(FileCallbackHandler callback, string id, object userData = null)
	{
		FriendOp(friendsConfirmUserUri, callback, id, userData);
	}

	public void DenyFriendRequest(FileCallbackHandler callback, string id, object userData = null)
	{
		FriendOp(friendsDenyUserUri, callback, id, userData);
	}

	public void RequestFriend(FileCallbackHandler callback, string id, object userData = null)
	{
		FriendOp(friendsRequestUri, callback, id, userData);
	}

	public void RemoveFriend(FileCallbackHandler callback, string id, object userData = null)
	{
		FriendOp(friendsRemoveUri, callback, id, userData);
	}

	public void SetDefaultHeaders(WebHeaderCollection wc)
	{
		string auth = GuestAuth.AuthHeader;
		if (auth != null)
		{
			wc[HttpRequestHeader.Authorization] = auth;
		}
	}

	public void SaveGameData(string gameData, FileCallbackHandler callback, object userData = null)
	{
		TFUtils.DebugLog("Getting game data from " + playerGameUri, "saveload");
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		SetDefaultHeaders(webHeaderCollection);
		webHeaderCollection.Add(HttpRequestHeader.ContentType, "application/octet-stream");
		webHeaderCollection.Add("x-nick-description", WWW.EscapeURL(TFUtils.DeviceName).Replace("+", "%20"));
		if (deviceId != null)
		{
			webHeaderCollection.Add("X-UDID", deviceId);
		}
		string text = ReadETag();
		if (text != null)
		{
			webHeaderCollection.Add(HttpRequestHeader.IfMatch, text);
		}
		try
		{
			SaveFile(playerGameUri, gameData, webHeaderCollection, SaveGameCallbackWrapper(callback, gameData, webHeaderCollection, userData), userData);
		}
		catch (Exception message)
		{
			TFUtils.DebugLog(message, "saveload");
		}
	}

	public FileCallbackHandler SaveGameCallbackWrapper(FileCallbackHandler callback, string gameData, WebHeaderCollection headers, object userData = null)
	{
		return delegate(TFWebFileResponse response)
		{
			LastSuccessfulSave = DateTime.Now;
			TFUtils.DebugLog(string.Concat("Server returned with ", response.StatusCode, " save at :", LastSuccessfulSave), "saveload");
			if (response.headers != null)
			{
				string text = response.headers[HttpResponseHeader.ETag];
				if (text != null)
				{
					SaveETag(text);
				}
			}
			handleResponse(response, callback);
		};
	}

	public FileCallbackHandler GetGameCallbackWrapper(FileCallbackHandler callback, WebHeaderCollection headers, object userData = null)
	{
		return delegate(TFWebFileResponse response)
		{
			if (response.headers != null)
			{
				string text = response.headers[HttpResponseHeader.ETag];
				if (text != null)
				{
					SaveETag(text);
				}
			}
			handleResponse(response, callback);
		};
	}

	public FileCallbackHandler GetCheckGameCallbackWrapper(FileCallbackHandler callback, WebHeaderCollection headers, object userData = null)
	{
		return delegate(TFWebFileResponse response)
		{
			handleResponse(response, callback);
		};
	}

	public FileCallbackHandler GetFileCallbackWrapper(FileCallbackHandler callback, WebHeaderCollection headers, object userData = null)
	{
		return delegate(TFWebFileResponse response)
		{
			handleResponse(response, callback);
		};
	}

	public FileCallbackHandler DeleteGameCallbackWrapper(FileCallbackHandler callback, WebHeaderCollection headers, object userData = null)
	{
		return delegate(TFWebFileResponse response)
		{
			TFUtils.DebugLog(string.Concat("Server returned with ", response.StatusCode, " for delete"));
			handleResponse(response, callback);
		};
	}

	private void handleResponse(TFWebFileResponse response, FileCallbackHandler callback)
	{
		callback(response);
	}

	public bool HasLocalDeviceTag(TFWebFileResponse response = null)
	{
		string text = ((response == null) ? ReadETag() : response.headers[HttpResponseHeader.ETag]);
		if (text == null)
		{
			return false;
		}
		string[] array = text.Split('-');
		if (deviceHash != null)
		{
			return array.Length > 1 && string.Equals(array[1], deviceHash);
		}
		return array.Length < 2;
	}

	public string ReadETag()
	{
		lock (eTagFile)
		{
			if (File.Exists(eTagFile))
			{
				return File.ReadAllText(eTagFile);
			}
			return null;
		}
	}

	public void SaveETag(string newETag)
	{
		lock (eTagFile)
		{
			File.WriteAllText(eTagFile, newETag);
		}
	}

	public void DeleteETagFile()
	{
		File.Delete(eTagFile);
	}
}
