using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class SpritesAnimation : MonoBehaviour
{

	[SerializeField] float    minStartDelay = 0.01f;
	[SerializeField] float    maxStartDelay = 0.03f;
	[SerializeField] float    animationTime = 0.8f;
	[SerializeField] bool     animationLoop;
	[SerializeField] Sprite[] allSprites;

	Image          SpriteImage;
	SpriteRenderer SpriteRenderer;
	int            Counter;

	void Awake()
	{
		SpriteImage    = GetComponent<Image>();
		SpriteRenderer = GetComponent<SpriteRenderer>();
	}

	void OnEnable()
	{
		Counter = 0;
		StartCoroutine(AnimationCo());
	}


	IEnumerator AnimationCo()
	{
		var randomStartDelay = Random.Range(minStartDelay, maxStartDelay);
		yield return new WaitForSeconds(randomStartDelay);
		while (animationLoop || (!animationLoop && Counter != allSprites.Length))
		{
			if (SpriteImage != null)
			{
				SpriteImage.sprite = allSprites[Counter];
			}

			if (SpriteRenderer != null)
			{
				SpriteRenderer.sprite = allSprites[Counter];
			}

			Counter++;
			if (animationLoop && Counter == allSprites.Length)
			{
				Counter = 0;
			}

			yield return new WaitForSeconds(animationTime / allSprites.Length);
		}
	}

}