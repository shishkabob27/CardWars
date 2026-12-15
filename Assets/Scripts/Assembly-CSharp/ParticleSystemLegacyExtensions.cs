using UnityEngine;

// Stand-ins for the removed legacy ParticleEmitter API, built on ParticleSystem.
public static class ParticleSystemLegacyExtensions
{
	// Legacy ParticleEmitter.Emit(): emits a random count between minEmission and maxEmission.
	public static void EmitLegacy(this ParticleSystem ps)
	{
		ParticleSystem.EmissionModule emission = ps.emission;
		int count = Mathf.RoundToInt(emission.rateOverTime.Evaluate(0f, Random.value));
		if (count <= 0 && emission.burstCount > 0)
		{
			count = Mathf.RoundToInt(emission.GetBurst(0).count.Evaluate(0f, Random.value));
		}
		ps.Emit(Mathf.Max(1, count));
	}

	// Legacy ParticleEmitter.emit
	public static void SetEmit(this ParticleSystem ps, bool emit)
	{
		ParticleSystem.EmissionModule emission = ps.emission;
		emission.enabled = emit;
		if (emit && !ps.isPlaying)
		{
			ps.Play();
		}
	}
}
