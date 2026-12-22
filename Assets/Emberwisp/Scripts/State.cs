using System;
using System.Globalization;
using UnityEngine;

public static class Save
{
    const string Key = "Emberwisp.v2";
    static Profile data;

    public static Profile Data => data ??= JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key, "")) ?? new Profile();
    public static int Today => DateTime.Now.Year * 10000 + DateTime.Now.Month * 100 + DateTime.Now.Day;

    public static void Write()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(Key);
        data = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        data = null;
        AudioListener.volume = Options.Sfx;
    }
}

public static class Options
{
    const string K = "Emberwisp.";

    static bool B(string k, bool d) => PlayerPrefs.GetInt(K + k, d ? 1 : 0) == 1;
    static void Put(string k, bool v) => PlayerPrefs.SetInt(K + k, v ? 1 : 0);

    public static float Music { get => PlayerPrefs.GetFloat(K + "Music", 0.6f); set => PlayerPrefs.SetFloat(K + "Music", value); }
    public static float Sfx { get => PlayerPrefs.GetFloat(K + "Sfx", 0.8f); set => PlayerPrefs.SetFloat(K + "Sfx", value); }
    public static float Light { get => PlayerPrefs.GetFloat(K + "Light", 1f); set => PlayerPrefs.SetFloat(K + "Light", value); }
    public static bool Contrast { get => B("Contrast", false); set => Put("Contrast", value); }
    public static bool Calm { get => B("Calm", false); set => Put("Calm", value); }
    public static bool Rumble { get => B("Rumble", true); set => Put("Rumble", value); }
}
