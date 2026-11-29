using UnityEngine;

public static class ShotEffects
{
    private static Material tracerMaterial;
    private static AudioClip shotSound;

    public static void Fire(Vector3 muzzle, Vector3 end, bool impact, float volume)
    {
        var tracer = new GameObject("Tracer").AddComponent<LineRenderer>();
        tracer.sharedMaterial = TracerMaterial;
        tracer.positionCount = 2;
        tracer.SetPosition(0, muzzle);
        tracer.SetPosition(1, end);
        tracer.startWidth = 0.018f;
        tracer.endWidth = 0.008f;
        tracer.startColor = new Color(1f, 0.86f, 0.45f, 1f);
        tracer.endColor = new Color(1f, 0.7f, 0.3f, 0.35f);
        tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Object.Destroy(tracer.gameObject, 0.05f);

        var flash = new GameObject("Muzzle Flash").AddComponent<Light>();
        flash.transform.position = muzzle;
        flash.type = LightType.Point;
        flash.color = new Color(1f, 0.72f, 0.35f);
        flash.range = 3.5f;
        flash.intensity = 4f;
        Object.Destroy(flash.gameObject, 0.045f);

        if (impact)
        {
            var spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spark.name = "Impact";
            Object.Destroy(spark.GetComponent<Collider>());
            spark.transform.position = end;
            spark.transform.localScale = Vector3.one * 0.035f;
            var renderer = spark.GetComponent<Renderer>();
            renderer.sharedMaterial = TracerMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.Destroy(spark, 0.08f);
        }

        AudioSource.PlayClipAtPoint(ShotSound, muzzle, volume);
    }

    private static Material TracerMaterial
    {
        get
        {
            if (!tracerMaterial)
                tracerMaterial = new Material(Shader.Find("Sprites/Default")) { color = new Color(1f, 0.85f, 0.45f) };
            return tracerMaterial;
        }
    }

    private static AudioClip ShotSound
    {
        get
        {
            if (shotSound)
                return shotSound;
            const int rate = 44100;
            var samples = new float[rate / 4];
            var random = new System.Random(7);
            float low = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)rate;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                low += (noise - low) * 0.18f;
                float body = Mathf.Sin(time * 2f * Mathf.PI * 95f) * Mathf.Exp(-time * 30f);
                samples[i] = Mathf.Clamp((low * 1.6f + noise * 0.35f) * Mathf.Exp(-time * 22f) + body * 0.7f, -1f, 1f);
            }
            shotSound = AudioClip.Create("Gunshot", samples.Length, 1, rate, false);
            shotSound.SetData(samples, 0);
            return shotSound;
        }
    }
}
