using UnityEngine;

public static class SoundEffects
{
    private static AudioClip[] shootClips;
    private static AudioClip[] hitCharacterClips;
    private static AudioClip[] hitBoxClips;
    private static AudioClip[] hitWallClips;
    private static AudioClip[] hitGroundClips;
    private static AudioClip headshotClip;
    private static AudioClip emptyClickClip;
    private static AudioClip pickupClip;
    private static AudioClip jumpClip;
    private static AudioClip rollClip;
    private static AudioClip punchSwingClip;
    private static AudioClip punchHitClip;
    private static AudioClip knifeSlashClip;
    private static AudioClip sniperShotClip;
    private static AudioClip bowReleaseClip;
    private static AudioClip weaponSwitchClip;
    private static AudioClip botDefeatClip;

    public static void PlayShoot(AudioSource source, float volume = 0.78f)
    {
        if (source == null) return;
        EnsureClips();
        AudioClip clip = shootClips[Random.Range(0, shootClips.Length)];
        source.pitch = Random.Range(0.95f, 1.06f);
        source.PlayOneShot(clip, volume);
    }

    public static void PlayHitCharacter(AudioSource source, float volume = 0.7f)
    {
        if (source == null) return;
        EnsureClips();
        AudioClip clip = hitCharacterClips[Random.Range(0, hitCharacterClips.Length)];
        source.pitch = Random.Range(0.97f, 1.05f);
        source.PlayOneShot(clip, volume);
    }

    public static void PlayHeadshot(AudioSource source, float volume = 0.85f)
    {
        if (source == null) return;
        EnsureClips();
        source.pitch = 1.0f;
        source.PlayOneShot(headshotClip, volume);
    }

    public static void PlayEmptyClick(AudioSource source, float volume = 0.55f)
    {
        if (source == null) return;
        EnsureClips();
        source.pitch = Random.Range(0.96f, 1.04f);
        source.PlayOneShot(emptyClickClip, volume);
    }

    public static void PlayPickup(AudioSource source, float volume = 0.65f)
    {
        if (source == null) return;
        EnsureClips();
        source.pitch = 1.0f;
        source.PlayOneShot(pickupClip, volume);
    }

    public static void PlayHitBox(AudioSource source, float volume = 0.55f)
    {
        if (source == null) return;
        EnsureClips();
        AudioClip clip = hitBoxClips[Random.Range(0, hitBoxClips.Length)];
        source.pitch = Random.Range(0.92f, 1.08f);
        source.PlayOneShot(clip, volume);
    }

    public static void PlayHitWall(AudioSource source, float volume = 0.5f)
    {
        if (source == null) return;
        EnsureClips();
        AudioClip clip = hitWallClips[Random.Range(0, hitWallClips.Length)];
        source.pitch = Random.Range(0.92f, 1.10f);
        source.PlayOneShot(clip, volume);
    }

    public static void PlayHitGround(AudioSource source, float volume = 0.52f)
    {
        if (source == null) return;
        EnsureClips();
        AudioClip clip = hitGroundClips[Random.Range(0, hitGroundClips.Length)];
        source.pitch = Random.Range(0.90f, 1.08f);
        source.PlayOneShot(clip, volume);
    }

    public static void PlayJump(AudioSource source, bool isDoubleJump, float volume = 0.32f)
    {
        if (source == null) return;
        EnsureClips();
        source.pitch = isDoubleJump ? Random.Range(1.28f, 1.38f) : Random.Range(0.94f, 1.04f);
        source.PlayOneShot(jumpClip, volume);
    }

    public static void PlayRoll(AudioSource source, float volume = 0.42f)
    {
        if (source == null) return;
        EnsureClips();
        source.pitch = Random.Range(0.94f, 1.06f);
        source.PlayOneShot(rollClip, volume);
    }

    public static void PlayPunchSwing(AudioSource source, float volume = 0.45f)
    {
        if (source == null) return;
        EnsureClips();
        source.pitch = Random.Range(0.92f, 1.12f);
        source.PlayOneShot(punchSwingClip, volume);
    }

    public static void PlayPunchHit(AudioSource source, float volume = 0.68f)
    {
        if (source == null) return;
        EnsureClips();
        source.pitch = Random.Range(0.92f, 1.08f);
        source.PlayOneShot(punchHitClip, volume);
    }

    public static void PlayKnifeSlash(AudioSource source, float volume = 0.55f)
    {
        if (source == null) return;
        EnsureClips();
        source.pitch = Random.Range(1.02f, 1.16f);
        source.PlayOneShot(knifeSlashClip, volume);
    }

    public static void PlaySniperShot(AudioSource source, float volume = 0.88f)
    {
        if (source == null) return;
        EnsureClips();
        source.pitch = Random.Range(0.94f, 1.02f);
        source.PlayOneShot(sniperShotClip, volume);
    }

    public static void PlayBowShot(AudioSource source, float volume = 0.62f)
    {
        if (source == null) return;
        EnsureClips();
        source.pitch = Random.Range(0.95f, 1.06f);
        source.PlayOneShot(bowReleaseClip, volume);
    }

    public static void PlayWeaponSwitch(AudioSource source, float volume = 0.35f)
    {
        if (source == null) return;
        EnsureClips();
        source.pitch = Random.Range(0.95f, 1.08f);
        source.PlayOneShot(weaponSwitchClip, volume);
    }

    public static void PlayBotDefeat(AudioSource source, float volume = 0.72f)
    {
        if (source == null) return;
        EnsureClips();
        source.pitch = Random.Range(0.94f, 1.04f);
        source.PlayOneShot(botDefeatClip, volume);
    }

    private static void EnsureClips()
    {
        if (shootClips == null)
        {
            shootClips = new[]
            {
                CreateGunshotPat(111, 0.42f, 0.08f),
                CreateGunshotPat(222, 0.48f, 0.09f),
                CreateGunshotPat(333, 0.38f, 0.075f)
            };
        }

        if (hitCharacterClips == null)
        {
            hitCharacterClips = new[]
            {
                CreateHitCharacterClip(401, 1480f),
                CreateHitCharacterClip(402, 1600f)
            };
        }

        if (hitBoxClips == null)
        {
            hitBoxClips = new[]
            {
                CreateHitBoxClip(501, 290f),
                CreateHitBoxClip(502, 330f)
            };
        }

        if (hitWallClips == null)
        {
            hitWallClips = new[]
            {
                CreateHitWallClip(601, 840f),
                CreateHitWallClip(602, 980f)
            };
        }

        if (hitGroundClips == null)
        {
            hitGroundClips = new[]
            {
                CreateHitGroundClip(801, 140f),
                CreateHitGroundClip(802, 165f)
            };
        }

        if (headshotClip == null) headshotClip = CreateHeadshotClip();
        if (emptyClickClip == null) emptyClickClip = CreateEmptyClickClip();
        if (pickupClip == null) pickupClip = CreatePickupClip();
        if (jumpClip == null) jumpClip = CreateJumpClip();
        if (rollClip == null) rollClip = CreateRollClip();
        if (punchSwingClip == null) punchSwingClip = CreatePunchSwingClip();
        if (punchHitClip == null) punchHitClip = CreatePunchHitClip();
        if (knifeSlashClip == null) knifeSlashClip = CreateKnifeSlashClip();
        if (sniperShotClip == null) sniperShotClip = CreateSniperShotClip();
        if (bowReleaseClip == null) bowReleaseClip = CreateBowReleaseClip();
        if (weaponSwitchClip == null) weaponSwitchClip = CreateWeaponSwitchClip();
        if (botDefeatClip == null) botDefeatClip = CreateBotDefeatClip();
    }

    private static AudioClip CreateGunshotPat(int seed, float midAlpha, float lowAlpha)
    {
        const int sampleRate = 44100;
        const float duration = 0.26f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] rawBuf = new float[sampleCount];
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(seed);
        float lpMid = 0f;
        float lpLow = 0f;
        float prevWhite = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);

            float highCrack = white - prevWhite * 0.75f;
            prevWhite = white;

            lpMid = Mathf.Lerp(lpMid, white, midAlpha);
            lpLow = Mathf.Lerp(lpLow, lpMid, lowAlpha);
            float midSnap = lpMid - lpLow;

            float transient = t < 0.006f
                ? (white * 1.4f + highCrack * 0.8f) * (1f - t / 0.006f * 0.35f)
                : 0f;

            float crackBody = (midSnap * 1.6f + highCrack * 0.65f) * Mathf.Exp(-t * 36f);
            float shockwave = lpLow * 2.4f * Mathf.Exp(-t * 28f);
            float dryTail = lpMid * 0.45f * Mathf.Exp(-t * 14f);

            float mixed = transient + crackBody + shockwave + dryTail;
            rawBuf[i] = (float)System.Math.Tanh(mixed * 1.6f);
        }

        int echoDelay = Mathf.RoundToInt(sampleRate * 0.055f);
        for (int i = 0; i < sampleCount; i++)
        {
            float s = rawBuf[i];
            if (i >= echoDelay)
            {
                s += rawBuf[i - echoDelay] * 0.16f;
            }
            samples[i] = Mathf.Clamp(s, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("GunshotPat_" + seed, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateHitCharacterClip(int seed, float mainFreq)
    {
        const int sampleRate = 44100;
        const float duration = 0.095f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(seed);

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float env1 = Mathf.Exp(-t * 55f);
            float tick1 = (Mathf.Sin(2f * Mathf.PI * mainFreq * t) * 0.6f
                         + Mathf.Sin(2f * Mathf.PI * (mainFreq * 1.48f) * t) * 0.35f) * env1;

            float tick2 = 0f;
            if (t > 0.02f)
            {
                float t2 = t - 0.02f;
                tick2 = Mathf.Sin(2f * Mathf.PI * (mainFreq * 1.25f) * t2) * Mathf.Exp(-t2 * 70f) * 0.45f;
            }

            float thump = Mathf.Sin(2f * Mathf.PI * 190f * t) * Mathf.Exp(-t * 45f) * 0.35f;
            float snap = t < 0.005f ? (float)(rng.NextDouble() * 2.0 - 1.0) * 0.3f : 0f;

            samples[i] = Mathf.Clamp(tick1 + tick2 + thump + snap, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("HitChar_" + seed, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // Headshot: keskin metalik "DING!"
    private static AudioClip CreateHeadshotClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.18f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float env = Mathf.Exp(-t * 20f);
            float ding = Mathf.Sin(2f * Mathf.PI * 1950f * t) * 0.55f
                       + Mathf.Sin(2f * Mathf.PI * 2920f * t) * 0.38f
                       + Mathf.Sin(2f * Mathf.PI * 3880f * t) * 0.18f;
            samples[i] = Mathf.Clamp(ding * env, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("HeadshotDing", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // Bos sarjor tetik sesi
    private static AudioClip CreateEmptyClickClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.055f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(9898);
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float env = Mathf.Exp(-t * 110f);
            float click = Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.5f
                        + (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f;
            samples[i] = Mathf.Clamp(click * env, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("EmptyClick", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // Silah alma / kusanma sesi
    private static AudioClip CreatePickupClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.22f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float s = 0f;
            if (t < 0.08f)
            {
                s += Mathf.Sin(2f * Mathf.PI * 520f * t) * Mathf.Exp(-t * 30f) * 0.6f;
            }
            if (t > 0.07f)
            {
                float t2 = t - 0.07f;
                s += Mathf.Sin(2f * Mathf.PI * 880f * t2) * Mathf.Exp(-t2 * 22f) * 0.65f;
            }
            samples[i] = Mathf.Clamp(s, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("WeaponPickup", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateHitBoxClip(int seed, float baseFreq)
    {
        const int sampleRate = 44100;
        const float duration = 0.11f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(seed);
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float norm = (float)i / sampleCount;
            float env = Mathf.Exp(-t * 32f);

            float freq = Mathf.Lerp(baseFreq, baseFreq * 0.45f, norm);
            phase += 2f * Mathf.PI * freq / sampleRate;

            float hollowWood = Mathf.Sin(phase) * 0.7f
                             + Mathf.Sin(phase * 2.35f) * 0.25f * Mathf.Exp(-t * 50f);
            float splinter = t < 0.01f ? (float)(rng.NextDouble() * 2.0 - 1.0) * (1f - t / 0.01f) * 0.45f : 0f;

            samples[i] = Mathf.Clamp((hollowWood + splinter) * env, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("HitBox_" + seed, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateHitWallClip(int seed, float ringFreq)
    {
        const int sampleRate = 44100;
        const float duration = 0.10f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(seed);
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float norm = (float)i / sampleCount;

            float freq = Mathf.Lerp(ringFreq, ringFreq * 0.38f, norm);
            phase += 2f * Mathf.PI * freq / sampleRate;

            float ping = Mathf.Sin(phase) * Mathf.Exp(-t * 38f) * 0.48f;
            float chip = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 75f) * 0.65f;

            samples[i] = Mathf.Clamp(ping + chip, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("HitWall_" + seed, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateHitGroundClip(int seed, float baseFreq)
    {
        const int sampleRate = 44100;
        const float duration = 0.13f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(seed);
        float phase = 0f;
        float lp = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float norm = (float)i / sampleCount;

            float freq = Mathf.Lerp(baseFreq, 42f, Mathf.Pow(norm, 0.5f));
            phase += 2f * Mathf.PI * freq / sampleRate;
            float dullThud = Mathf.Sin(phase) * Mathf.Exp(-t * 28f) * 0.85f;

            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp = Mathf.Lerp(lp, raw, 0.18f);
            float dirtScatter = lp * Mathf.Exp(-t * 34f) * 0.65f;

            samples[i] = Mathf.Clamp(dullThud + dirtScatter, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("HitGround_" + seed, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateJumpClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.11f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(5151);
        float phase = 0f;
        float lp = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float norm = (float)i / sampleCount;
            float env = Mathf.Sin(norm * Mathf.PI) * Mathf.Exp(-t * 14f);

            float freq = Mathf.Lerp(160f, 420f, norm);
            phase += 2f * Mathf.PI * freq / sampleRate;

            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp = Mathf.Lerp(lp, raw, 0.18f);

            samples[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.45f + lp * 0.6f) * env, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("ParkourJump", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // Yerde yuvarlanma / takla sesi
    private static AudioClip CreateRollClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.34f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(6262);
        float lp = 0f;
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float norm = (float)i / sampleCount;
            float env = Mathf.Sin(norm * Mathf.PI);

            float freq = Mathf.Lerp(130f, 65f, norm);
            phase += 2f * Mathf.PI * freq / sampleRate;

            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp = Mathf.Lerp(lp, raw, 0.16f);

            samples[i] = Mathf.Clamp((lp * 0.75f + Mathf.Sin(phase) * 0.35f) * env, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("DodgeRoll", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // Yumruk savurma (hava kesme) sesi
    private static AudioClip CreatePunchSwingClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.14f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(3131);
        float lp = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float norm = (float)i / sampleCount;
            float env = Mathf.Sin(norm * Mathf.PI);
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp = Mathf.Lerp(lp, raw, Mathf.Lerp(0.08f, 0.32f, norm));
            samples[i] = Mathf.Clamp(lp * env * 1.1f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("PunchSwing", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // Yumruk vurus (tok darbe) sesi
    private static AudioClip CreatePunchHitClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.13f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(4141);
        float phase = 0f;
        float lp = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float norm = (float)i / sampleCount;

            float freq = Mathf.Lerp(175f, 52f, Mathf.Pow(norm, 0.45f));
            phase += 2f * Mathf.PI * freq / sampleRate;
            float thud = Mathf.Sin(phase) * Mathf.Exp(-t * 28f) * 0.95f;

            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp = Mathf.Lerp(lp, raw, 0.25f);
            float slap = lp * Mathf.Exp(-t * 50f) * 0.55f;

            samples[i] = (float)System.Math.Tanh((thud + slap) * 1.3f);
        }

        AudioClip clip = AudioClip.Create("PunchHit", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateKnifeSlashClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.12f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        System.Random rng = new System.Random(7373);
        float prev = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float norm = (float)i / sampleCount;
            float env = Mathf.Sin(norm * Mathf.PI) * Mathf.Exp(-t * 14f);
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            float high = white - prev * 0.82f;
            prev = white;
            float sheen = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(3200f, 1800f, norm) * t) * 0.18f;
            samples[i] = Mathf.Clamp((high * 0.75f + sheen) * env, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("KnifeSlash", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateSniperShotClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.46f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] rawBuf = new float[sampleCount];
        float[] samples = new float[sampleCount];
        System.Random rng = new System.Random(8484);
        float lpMid = 0f;
        float lpLow = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lpMid = Mathf.Lerp(lpMid, white, 0.35f);
            lpLow = Mathf.Lerp(lpLow, lpMid, 0.06f);

            float crack = t < 0.010f ? white * 1.6f : 0f;
            float boom = lpLow * 3.1f * Mathf.Exp(-t * 14f);
            float body = (lpMid - lpLow) * 1.8f * Mathf.Exp(-t * 22f);
            float tail = lpMid * 0.55f * Mathf.Exp(-t * 7.5f);
            rawBuf[i] = (float)System.Math.Tanh((crack + boom + body + tail) * 1.65f);
        }

        int echoDelay = Mathf.RoundToInt(sampleRate * 0.085f);
        for (int i = 0; i < sampleCount; i++)
        {
            float s = rawBuf[i] + (i >= echoDelay ? rawBuf[i - echoDelay] * 0.24f : 0f);
            samples[i] = Mathf.Clamp(s, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("SniperBoom", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateBowReleaseClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.19f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        System.Random rng = new System.Random(9595);
        float phase = 0f;
        float lp = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float norm = (float)i / sampleCount;
            float freq = Mathf.Lerp(210f, 118f, norm);
            phase += 2f * Mathf.PI * freq / sampleRate;
            float twang = Mathf.Sin(phase) * Mathf.Exp(-t * 22f) * 0.65f;

            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp = Mathf.Lerp(lp, raw, 0.22f);
            float whoosh = lp * Mathf.Sin(norm * Mathf.PI) * Mathf.Exp(-t * 16f) * 0.75f;
            samples[i] = Mathf.Clamp(twang + whoosh, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("BowTwang", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateWeaponSwitchClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.08f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float env = Mathf.Exp(-t * 55f);
            float click = Mathf.Sin(2f * Mathf.PI * 1250f * t) * 0.45f
                        + Mathf.Sin(2f * Mathf.PI * 1900f * t) * 0.25f;
            samples[i] = Mathf.Clamp(click * env, -1f, 1f);
        }
        AudioClip clip = AudioClip.Create("WeaponSwitch", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateBotDefeatClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.34f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        float phase = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float norm = (float)i / sampleCount;
            float freq = Mathf.Lerp(420f, 85f, norm);
            phase += 2f * Mathf.PI * freq / sampleRate;
            float env = Mathf.Exp(-t * 8.5f);
            float tone = Mathf.Sin(phase) * 0.65f + Mathf.Sin(phase * 1.5f) * 0.25f;
            samples[i] = Mathf.Clamp(tone * env, -1f, 1f);
        }
        AudioClip clip = AudioClip.Create("BotDefeat", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
