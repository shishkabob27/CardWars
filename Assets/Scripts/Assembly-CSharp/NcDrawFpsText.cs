using UnityEngine;

public class NcDrawFpsText : MonoBehaviour
{
	public float updateInterval = 0.5f;

	private float accum;

	private int frames;

	private float timeleft;

	private void Start()
	{
		if (!GetComponent<LegacyGUIText>())
		{
			base.enabled = false;
		}
		else
		{
			timeleft = updateInterval;
		}
	}

	private void Update()
	{
		timeleft -= Time.deltaTime;
		accum += Time.timeScale / Time.deltaTime;
		frames++;
		if ((double)timeleft <= 0.0)
		{
			float num = accum / (float)frames;
			string text = string.Format("{0:F2} FPS", num);
			GetComponent<LegacyGUIText>().text = text;
			if (num < 30f)
			{
				GetComponent<LegacyGUIText>().material.color = Color.yellow;
			}
			else if (num < 10f)
			{
				GetComponent<LegacyGUIText>().material.color = Color.red;
			}
			else
			{
				GetComponent<LegacyGUIText>().material.color = Color.green;
			}
			timeleft = updateInterval;
			accum = 0f;
			frames = 0;
		}
	}
}
