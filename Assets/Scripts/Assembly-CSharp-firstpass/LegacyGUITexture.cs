using UnityEngine;

public class LegacyGUITexture : MonoBehaviour
{
	public Texture texture;

	public Color color = new Color(0.5f, 0.5f, 0.5f, 0.5f);

	private void OnGUI()
	{
		// GUITextures rendered beneath all OnGUI content.
		GUI.depth = 1000000;
		if (texture == null || Event.current.type != EventType.Repaint)
		{
			return;
		}
		Vector3 position = base.transform.position;
		Vector3 scale = base.transform.lossyScale;
		float width = scale.x * (float)Screen.width;
		float height = scale.y * (float)Screen.height;
		float x = position.x * (float)Screen.width - width * 0.5f;
		float y = position.y * (float)Screen.height - height * 0.5f;
		Graphics.DrawTexture(new Rect(x, (float)Screen.height - y - height, width, height), texture, new Rect(0f, 0f, 1f, 1f), 0, 0, 0, 0, color);
	}
}
