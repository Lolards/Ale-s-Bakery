using UnityEngine;

// Vapor que sale del dispensador (las capas salen "recién horneadas").
// Busca el objeto "Dispenser" de la escena y le pone encima un ParticleSystem suave que no se detiene.
public class KitchenSteam : MonoBehaviour
{
    [SerializeField] string sourceName = "Dispenser";

    void Start()
    {
        GameObject source = GameObject.Find(sourceName);
        Texture puff = Resources.Load<Texture2D>("Reactions/puff");
        if (source == null || puff == null) return;

        Renderer[] rs = source.GetComponentsInChildren<Renderer>();
        Vector3 top = source.transform.position;
        if (rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            top = new Vector3(b.center.x, b.max.y, b.center.z);
        }

        GameObject go = new GameObject("Vapor");
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(top, Quaternion.Euler(-90f, 0f, 0f));   // hacia arriba
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(1f, 1f, 1f, 0.35f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;

        var emission = ps.emission;
        emission.rateOverTime = 4f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 0.15f;

        // Crece y se desvanece al subir
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        col.color = fade;
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Sprites/Default")) { mainTexture = puff };

        ps.Play();
    }
}
