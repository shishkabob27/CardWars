using System;
using UnityEngine;

// Calls a delegate when NGUI sends OnClick to this object.
public class NGUIClickRelay : MonoBehaviour
{
	public Action onClick;

	private void OnClick()
	{
		if (onClick != null)
		{
			onClick();
		}
	}
}
