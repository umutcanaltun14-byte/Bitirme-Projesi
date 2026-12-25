using UnityEngine;

public struct LevelInfo
{
    public int index;
    public int displayLevel;
    public string sceneName;
    public string title;
    public string theme;
    public string featureHint;
}

public static class SaveProgress
{
    private const string KeyMaxUnlocked = "Prog_MaxUnlockedIdx";
    private const string KeyUnlockAll = "Prog_UnlockAll";

    public static readonly LevelInfo[] Levels =
    {
        new LevelInfo { index = 0, displayLevel = 1,  sceneName = "OyunDeneme1",  title = "Cennet Şafak Tapınağı",          theme = "Cennet",   featureHint = "Parkur • Gizlilik • Lazerler" },
        new LevelInfo { index = 1, displayLevel = 2,  sceneName = "OyunDeneme2",  title = "Günbatımı Vadisi & Zipline",     theme = "Cennet",   featureHint = "Takla (C) • İlk Zipline • Diken & Bıçak" },
        new LevelInfo { index = 2, displayLevel = 3,  sceneName = "OyunDeneme3",  title = "Ay Işığı Orman Kulesi (20m)",    theme = "Doğa",     featureHint = "Çift Zıplama • 20m Spiral Tırmanış" },
        new LevelInfo { index = 3, displayLevel = 4,  sceneName = "OyunDeneme4",  title = "Yağmurlu Kanyon Adaları",        theme = "Doğa",     featureHint = "Yüzen Adalar • Kutu Parkuru • Zipline" },
        new LevelInfo { index = 4, displayLevel = 5,  sceneName = "OyunDeneme5",  title = "Gökyüzü Tapınağı (Çift Zipline)",theme = "Hava",     featureHint = "20m Kule • Çift Zipline • Keskin Nişancı" },
        new LevelInfo { index = 5, displayLevel = 6,  sceneName = "OyunDeneme6",  title = "Gece Fırtınası Kalesi (İniş)",   theme = "Hava",     featureHint = "18m İniş • Fırtına Zipline • Elit Tim" },
        new LevelInfo { index = 6, displayLevel = 7,  sceneName = "OyunDeneme7",  title = "Ay Işığı Liman İskelesi",        theme = "Su",       featureHint = "Deniz Feneri • 54m Liman Zipline" },
        new LevelInfo { index = 7, displayLevel = 8,  sceneName = "OyunDeneme8",  title = "Kristal Mağara [MİNİGUN BOSS]",  theme = "Su",       featureHint = "Yeraltı Mağarası • 750 HP Minigun Boss" },
        new LevelInfo { index = 8, displayLevel = 9,  sceneName = "OyunDeneme9",  title = "Lav Zindanı [SAMURAY BOSS]",     theme = "Cehennem", featureHint = "18m Lav Zirvesi • 1000 HP Samuray Boss" },
        new LevelInfo { index = 9, displayLevel = 10, sceneName = "OyunDeneme10", title = "Kızıl Tutulma [ŞEYTAN FINAL]",   theme = "Cehennem", featureHint = "Final Kalesi • 1350 HP Kızıl Şeytan Melek" }
    };

    public static bool UnlockAllForTesting
    {
        get => PlayerPrefs.GetInt(KeyUnlockAll, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(KeyUnlockAll, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static int MaxUnlockedIndex
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(KeyMaxUnlocked, 0), 0, Levels.Length - 1);
    }

    public static bool IsLevelUnlocked(int index)
    {
        if (UnlockAllForTesting) return true;
        return index <= MaxUnlockedIndex;
    }

    public static bool IsLevelCompleted(int index)
    {
        return PlayerPrefs.GetInt("Prog_Done_" + index, 0) == 1;
    }

    public static void MarkLevelCompleted(string sceneName)
    {
        int idx = FindIndexByScene(sceneName);
        if (idx < 0) return;

        PlayerPrefs.SetInt("Prog_Done_" + idx, 1);
        int nextUnlock = Mathf.Min(Levels.Length - 1, idx + 1);
        if (nextUnlock > MaxUnlockedIndex)
        {
            PlayerPrefs.SetInt(KeyMaxUnlocked, nextUnlock);
        }
        PlayerPrefs.Save();
    }

    public static int FindIndexByScene(string sceneName)
    {
        for (int i = 0; i < Levels.Length; i++)
        {
            if (Levels[i].sceneName == sceneName) return i;
        }
        return -1;
    }
}
