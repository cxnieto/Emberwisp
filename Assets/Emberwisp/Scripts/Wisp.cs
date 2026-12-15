using UnityEngine;

public class Wisp : MonoBehaviour
{
    public float flapVelocity = 6.4f;
    public float gravity = 18f;
    public float maxFall = -9f;
    public float radius = 0.34f;

    public float Velocity { get; private set; }
    public bool Alive { get; private set; } = true;

    SpriteRenderer body, halo;
    ParticleSystem trail;
    float bobTime;

    public static Wisp Create(Transform parent)
    {
        var go = new GameObject("Wisp");
        go.transform.SetParent(parent, false);
        var wisp = go.AddComponent<Wisp>();
        wisp.halo = Art.Place("Halo", go.transform, Art.Get("soft", 64f), Vector3.zero, 9);
        wisp.halo.color = new Color(1f, 0.7f, 0.35f, 0.35f);
        wisp.body = Art.Place("Body", go.transform, Art.Get("lantern", 200f), Vector3.zero, 10);
        wisp.trail = wisp.MakeTrail();
        return wisp;
    }

    ParticleSystem MakeTrail()
    {
        var go = new GameObject("Embers");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, -0.45f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f), new Color(1f, 0.45f, 0.15f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = -0.15f;
        var emission = ps.emission;
        emission.rateOverTime = 28f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.12f;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Art.Glow;
        r.sortingOrder = 9;
        ps.Play();
        return ps;
    }

    public void Flap()
    {
        if (!Alive) return;
        Velocity = flapVelocity;
        Sfx.Flap();
        trail.Emit(6);
    }

    public void Idle(float dt)
    {
        bobTime += dt;
        transform.localPosition = new Vector3(transform.localPosition.x, Mathf.Sin(bobTime * 2.2f) * 0.35f + 0.5f, 0f);
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(bobTime * 1.6f) * 6f);
        Pulse();
    }

    public void Step(float dt)
    {
        Velocity = Mathf.Max(maxFall, Velocity - gravity * dt);
        transform.localPosition += Vector3.up * (Velocity * dt);
        float tilt = Alive ? Mathf.Clamp(Velocity * 3f, -35f, 20f) : transform.localEulerAngles.z + 360f * dt;
        transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.Euler(0f, 0f, tilt), Alive ? dt * 10f : 1f);
        Pulse();
    }

    void Pulse()
    {
        float k = 0.85f + Mathf.Sin(Time.time * 9f) * 0.08f + Mathf.Sin(Time.time * 23f) * 0.04f;
        halo.transform.localScale = Vector3.one * (2.6f * k);
    }

    public bool Hits() =>
        Physics2D.OverlapCircle(transform.position, radius) != null;

    public void Die()
    {
        if (!Alive) return;
        Alive = false;
        Velocity = 4f;
        trail.Stop();
        Sfx.Hit();
        body.color = new Color(0.75f, 0.6f, 0.6f);
    }

    public void Revive()
    {
        Alive = true;
        Velocity = 0f;
        body.color = Color.white;
        transform.localRotation = Quaternion.identity;
        trail.Play();
    }
}
