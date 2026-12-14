using System.Collections.Generic;
using UnityEngine;

public class LegacyGUIText : MonoBehaviour
{
	public string text = "";

	public Font font;

	public Color color = Color.white;

	public TextAnchor anchor = TextAnchor.UpperLeft;

	public TextAlignment alignment = TextAlignment.Left;

	public Vector2 pixelOffset;

	public float lineSpacing = 1f;

	public int fontSize;

	public FontStyle fontStyle;

	public bool richText = true;

	[SerializeField]
	private Material m_Material;

	private TextGenerator generator;

	private static Font builtinFont;

	public Material material
	{
		get
		{
			// Like GUIText, falls back to the font's shared material, so changes to it affect every user of the font.
			return (m_Material != null) ? m_Material : GetFont().material;
		}
		set
		{
			m_Material = value;
		}
	}

	private Font GetFont()
	{
		if (font != null)
		{
			return font;
		}
		if (builtinFont == null)
		{
			builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		}
		return builtinFont;
	}

	private void OnGUI()
	{
		// GUITexts rendered beneath all OnGUI content.
		GUI.depth = 1000000;
		if (string.IsNullOrEmpty(text) || Event.current.type != EventType.Repaint)
		{
			return;
		}
		if (generator == null)
		{
			generator = new TextGenerator();
		}
		Font currentFont = GetFont();
		TextGenerationSettings settings = default(TextGenerationSettings);
		settings.font = currentFont;
		settings.fontSize = (fontSize > 0 || !currentFont.dynamic) ? fontSize : currentFont.fontSize;
		settings.fontStyle = currentFont.dynamic ? fontStyle : FontStyle.Normal;
		settings.lineSpacing = lineSpacing;
		settings.richText = richText;
		settings.color = color;
		settings.scaleFactor = 1f;
		settings.horizontalOverflow = HorizontalWrapMode.Overflow;
		settings.verticalOverflow = VerticalWrapMode.Overflow;
		settings.generateOutOfBounds = true;
		settings.textAnchor = (TextAnchor)alignment;
		settings.pivot = new Vector2((float)((int)anchor % 3) * 0.5f, 1f - (float)((int)anchor / 3) * 0.5f);
		settings.generationExtents = new Vector2(generator.GetPreferredWidth(text, settings), generator.GetPreferredHeight(text, settings));
		generator.Populate(text, settings);
		IList<UIVertex> verts = generator.verts;
		Vector3 position = base.transform.position;
		float x = Mathf.Round(position.x * (float)Screen.width + pixelOffset.x);
		float y = Mathf.Round(position.y * (float)Screen.height + pixelOffset.y);
		Material currentMaterial = material;
		GL.PushMatrix();
		GL.LoadPixelMatrix(0f, Screen.width, 0f, Screen.height);
		for (int i = 0; i < currentMaterial.passCount; i++)
		{
			currentMaterial.SetPass(i);
			GL.Begin(GL.QUADS);
			for (int j = 0; j < verts.Count; j++)
			{
				UIVertex vert = verts[j];
				GL.Color(vert.color);
				GL.TexCoord2(vert.uv0.x, vert.uv0.y);
				GL.Vertex3(x + vert.position.x, y + vert.position.y, 0f);
			}
			GL.End();
		}
		GL.PopMatrix();
	}
}
