using UnityEngine;

public static class Difficulty
{
    public const float StartSpeed = 3.3f, MaxSpeed = 5.8f, SpeedPerPoint = 0.06f;
    public const float StartGap = 3.4f, MinGap = 2.55f, GapPerPoint = 0.02f;

    public static float Speed(int score) => Mathf.Min(MaxSpeed, StartSpeed + Mathf.Max(0, score) * SpeedPerPoint);

    public static float Gap(int score) => Mathf.Max(MinGap, StartGap - Mathf.Max(0, score) * GapPerPoint);
}
