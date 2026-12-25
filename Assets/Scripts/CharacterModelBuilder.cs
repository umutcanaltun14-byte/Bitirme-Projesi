using UnityEngine;
using UnityEngine.Rendering;

public static class CharacterModelBuilder
{
    public struct RigParts
    {
        public Transform visualRoot;
        public Transform head;
        public Transform torso;
        public Transform leftArm;
        public Transform rightArm;
        public Transform rightHandMount;
        public Transform leftLeg;
        public Transform rightLeg;
    }

    // ==================== ANA KARAKTER: BEYAZ SACLI, GOZLUKLU HAVALI KAHRAMAN ====================
    public static RigParts BuildHeroCharacter(Transform parent)
    {
        Material skin = MakeMat(new Color(0.95f, 0.80f, 0.69f), 0.05f, 0.28f);
        Material whiteHair = MakeMat(new Color(0.95f, 0.97f, 1.0f), 0.08f, 0.45f);
        Material glassesFrame = MakeMat(new Color(0.08f, 0.09f, 0.12f), 0.6f, 0.7f);
        Material glassesLens = MakeMat(new Color(0.22f, 0.72f, 0.98f), 0.85f, 0.95f);
        Material jacket = MakeMat(new Color(0.11f, 0.15f, 0.24f), 0.12f, 0.42f);
        Material accentCyan = MakeMat(new Color(0.18f, 0.74f, 0.98f), 0.25f, 0.72f);
        Material shirt = MakeMat(new Color(0.92f, 0.94f, 0.98f), 0.05f, 0.3f);
        Material pants = MakeMat(new Color(0.14f, 0.16f, 0.21f), 0.08f, 0.3f);
        Material shoes = MakeMat(new Color(0.92f, 0.94f, 0.97f), 0.15f, 0.55f);

        RigParts rig = BuildBaseHumanoid("KahramanModel", parent, skin, jacket, pants, shoes, false);

        // Ic beyaz tisort + parlak mavi yaka seridi
        AddPart("IcTisort", rig.torso, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.14f), Vector3.zero, new Vector3(0.22f, 0.56f, 0.05f), shirt);
        AddPart("YakaMavi", rig.torso, PrimitiveType.Cube, new Vector3(0f, 0.26f, 0.01f), Vector3.zero, new Vector3(0.48f, 0.10f, 0.30f), accentCyan);
        AddPart("Kemer", rig.torso, PrimitiveType.Cube, new Vector3(0f, -0.26f, 0f), Vector3.zero, new Vector3(0.50f, 0.07f, 0.30f), glassesFrame);
        AddPart("CeketEtekArka", rig.torso, PrimitiveType.Cube, new Vector3(0f, -0.44f, -0.11f), new Vector3(8f, 0f, 0f), new Vector3(0.46f, 0.34f, 0.07f), jacket);

        // Sekilli, orantili beyaz anime-stil sac (arkadan ve onden keskin, havali siluet)
        Material hairShadow = MakeMat(new Color(0.84f, 0.89f, 0.96f), 0.08f, 0.38f);

        // Ana kafatasi hacmi + ense katmani
        AddPart("SacTac", rig.head, PrimitiveType.Sphere, new Vector3(0f, 0.07f, -0.02f), Vector3.zero, new Vector3(0.40f, 0.30f, 0.41f), whiteHair);
        AddPart("SacEnse", rig.head, PrimitiveType.Cube, new Vector3(0f, -0.04f, -0.175f), new Vector3(14f, 0f, 0f), new Vector3(0.32f, 0.24f, 0.11f), hairShadow);

        // Arkadan guzel gorunen katmanli dikensi tutamlar (orantili, kafaya oturan)
        AddPart("ArkaTutamOrta", rig.head, PrimitiveType.Cube, new Vector3(0f, 0.08f, -0.21f), new Vector3(-28f, 0f, 0f), new Vector3(0.11f, 0.19f, 0.07f), whiteHair);
        AddPart("ArkaTutamSol", rig.head, PrimitiveType.Cube, new Vector3(-0.11f, 0.05f, -0.19f), new Vector3(-24f, 18f, 16f), new Vector3(0.10f, 0.18f, 0.07f), whiteHair);
        AddPart("ArkaTutamSag", rig.head, PrimitiveType.Cube, new Vector3(0.11f, 0.05f, -0.19f), new Vector3(-24f, -18f, -16f), new Vector3(0.10f, 0.18f, 0.07f), whiteHair);
        AddPart("EnseTutamSol", rig.head, PrimitiveType.Cube, new Vector3(-0.08f, -0.12f, -0.19f), new Vector3(-16f, 10f, 14f), new Vector3(0.08f, 0.14f, 0.06f), hairShadow);
        AddPart("EnseTutamSag", rig.head, PrimitiveType.Cube, new Vector3(0.08f, -0.12f, -0.19f), new Vector3(-16f, -10f, -14f), new Vector3(0.08f, 0.14f, 0.06f), hairShadow);

        // Ustte geriye taranmis havali hacimli tutamlar
        AddPart("UstTutam1", rig.head, PrimitiveType.Cube, new Vector3(-0.06f, 0.20f, 0.02f), new Vector3(-32f, -10f, 10f), new Vector3(0.12f, 0.09f, 0.24f), whiteHair);
        AddPart("UstTutam2", rig.head, PrimitiveType.Cube, new Vector3(0.06f, 0.21f, 0.0f), new Vector3(-35f, 12f, -10f), new Vector3(0.12f, 0.09f, 0.24f), whiteHair);
        AddPart("UstTutam3", rig.head, PrimitiveType.Cube, new Vector3(0f, 0.22f, -0.06f), new Vector3(-42f, 0f, 0f), new Vector3(0.11f, 0.08f, 0.22f), whiteHair);

        // Yan kesimler + favoriler
        AddPart("YanSol", rig.head, PrimitiveType.Cube, new Vector3(-0.185f, 0.03f, -0.02f), new Vector3(0f, 0f, 12f), new Vector3(0.07f, 0.22f, 0.26f), whiteHair);
        AddPart("YanSag", rig.head, PrimitiveType.Cube, new Vector3(0.185f, 0.03f, -0.02f), new Vector3(0f, 0f, -12f), new Vector3(0.07f, 0.22f, 0.26f), whiteHair);
        AddPart("FavoriSol", rig.head, PrimitiveType.Cube, new Vector3(-0.17f, -0.04f, 0.06f), new Vector3(12f, 0f, 6f), new Vector3(0.045f, 0.13f, 0.08f), hairShadow);
        AddPart("FavoriSag", rig.head, PrimitiveType.Cube, new Vector3(0.17f, -0.04f, 0.06f), new Vector3(12f, 0f, -6f), new Vector3(0.045f, 0.13f, 0.08f), hairShadow);

        // Gozlugun ustunden hafif asimetrik inen on kakuller
        AddPart("KakulSol", rig.head, PrimitiveType.Cube, new Vector3(-0.09f, 0.12f, 0.175f), new Vector3(-18f, -10f, 16f), new Vector3(0.08f, 0.13f, 0.05f), whiteHair);
        AddPart("KakulOrta", rig.head, PrimitiveType.Cube, new Vector3(0.01f, 0.13f, 0.182f), new Vector3(-22f, 4f, -8f), new Vector3(0.09f, 0.12f, 0.05f), whiteHair);
        AddPart("KakulSag", rig.head, PrimitiveType.Cube, new Vector3(0.10f, 0.115f, 0.172f), new Vector3(-18f, 12f, -18f), new Vector3(0.08f, 0.13f, 0.05f), whiteHair);

        // Havali gozluk (sol/sag cerceve + parlak mavi cam + burun koprusu + saplar)
        AddPart("GozlukSolCerceve", rig.head, PrimitiveType.Cube, new Vector3(-0.085f, 0.02f, 0.19f), Vector3.zero, new Vector3(0.12f, 0.075f, 0.025f), glassesFrame);
        AddPart("GozlukSagCerceve", rig.head, PrimitiveType.Cube, new Vector3(0.085f, 0.02f, 0.19f), Vector3.zero, new Vector3(0.12f, 0.075f, 0.025f), glassesFrame);
        AddPart("GozlukSolCam", rig.head, PrimitiveType.Cube, new Vector3(-0.085f, 0.02f, 0.20f), Vector3.zero, new Vector3(0.095f, 0.052f, 0.015f), glassesLens);
        AddPart("GozlukSagCam", rig.head, PrimitiveType.Cube, new Vector3(0.085f, 0.02f, 0.20f), Vector3.zero, new Vector3(0.095f, 0.052f, 0.015f), glassesLens);
        AddPart("GozlukKopru", rig.head, PrimitiveType.Cube, new Vector3(0f, 0.028f, 0.195f), Vector3.zero, new Vector3(0.055f, 0.02f, 0.02f), glassesFrame);
        AddPart("GozlukSapSol", rig.head, PrimitiveType.Cube, new Vector3(-0.155f, 0.025f, 0.09f), Vector3.zero, new Vector3(0.018f, 0.02f, 0.20f), glassesFrame);
        AddPart("GozlukSapSag", rig.head, PrimitiveType.Cube, new Vector3(0.155f, 0.025f, 0.09f), Vector3.zero, new Vector3(0.018f, 0.02f, 0.20f), glassesFrame);

        return rig;
    }

    // ==================== 6 FARKLI BOT ARKETIPI ====================
    public static RigParts BuildBotArchetype(Transform parent, BotWeaponType weaponType, HealthComponent botHealth)
    {
        switch (weaponType)
        {
            case BotWeaponType.Sniper:
                return BuildSniperHitman(parent, botHealth);
            case BotWeaponType.AK47:
                return BuildRiflerGuerrilla(parent, botHealth);
            case BotWeaponType.Bow:
                return BuildNativeArcher(parent, botHealth);
            case BotWeaponType.Knife:
                return BuildShadowAssassin(parent, botHealth);
            case BotWeaponType.Bat:
                return BuildStreetBrawler(parent, botHealth);
            case BotWeaponType.Minigun:
                return BuildMinigunBoss(parent, botHealth);
            case BotWeaponType.SamuraiBoss:
                return BuildSamuraiBoss(parent, botHealth);
            case BotWeaponType.HellDemon:
                return BuildHellDemonBoss(parent, botHealth);
            default:
                return BuildTempleGuard(parent, weaponType, botHealth);
        }
    }

    // 1) KESKIN NISANCI: Tek gozu bandli, siyah takim elbiseli, kirmizi kravatli Hitman!
    private static RigParts BuildSniperHitman(Transform parent, HealthComponent health)
    {
        Material skin = MakeMat(new Color(0.92f, 0.78f, 0.68f), 0.05f, 0.25f);
        Material suitBlack = MakeMat(new Color(0.09f, 0.09f, 0.11f), 0.15f, 0.45f);
        Material whiteShirt = MakeMat(new Color(0.95f, 0.95f, 0.97f), 0.05f, 0.3f);
        Material redTie = MakeMat(new Color(0.84f, 0.10f, 0.14f), 0.1f, 0.5f);
        Material hairDark = MakeMat(new Color(0.12f, 0.11f, 0.10f), 0.1f, 0.3f);

        RigParts rig = BuildBaseHumanoid("BotModel_Hitman", parent, skin, suitBlack, suitBlack, suitBlack, true, health);

        // Beyaz gomlek V yakasi + kirmizi kravat
        AddPart("Gomlek", rig.torso, PrimitiveType.Cube, new Vector3(0f, 0.08f, 0.14f), Vector3.zero, new Vector3(0.18f, 0.40f, 0.04f), whiteShirt);
        AddPart("KirmiziKravat", rig.torso, PrimitiveType.Cube, new Vector3(0f, 0.03f, 0.165f), Vector3.zero, new Vector3(0.065f, 0.38f, 0.025f), redTie);
        AddPart("TakimOmuzSol", rig.torso, PrimitiveType.Cube, new Vector3(-0.26f, 0.24f, 0f), Vector3.zero, new Vector3(0.14f, 0.10f, 0.30f), suitBlack);
        AddPart("TakimOmuzSag", rig.torso, PrimitiveType.Cube, new Vector3(0.26f, 0.24f, 0f), Vector3.zero, new Vector3(0.14f, 0.10f, 0.30f), suitBlack);

        // Kisa taranmis sac + TEK GOZ BANDI (Eyepatch) + bas bandi seridi
        AddPart("Sac", rig.head, PrimitiveType.Sphere, new Vector3(0f, 0.11f, -0.02f), Vector3.zero, new Vector3(0.37f, 0.20f, 0.38f), hairDark);
        AddPart("GozBandi", rig.head, PrimitiveType.Cube, new Vector3(0.075f, 0.02f, 0.185f), Vector3.zero, new Vector3(0.11f, 0.075f, 0.035f), suitBlack);
        AddPart("GozBandiSerit", rig.head, PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), new Vector3(0f, 0f, -14f), new Vector3(0.38f, 0.028f, 0.38f), suitBlack);

        return rig;
    }

    // 2) AK-47 RIFLER: Askeri pantolonlu, maskeli/bereli, taktik yelekli gerilla!
    private static RigParts BuildRiflerGuerrilla(Transform parent, HealthComponent health)
    {
        Material skin = MakeMat(new Color(0.86f, 0.68f, 0.55f), 0.05f, 0.25f);
        Material camoPants = MakeMat(new Color(0.31f, 0.36f, 0.22f), 0.05f, 0.22f);
        Material oliveVest = MakeMat(new Color(0.22f, 0.26f, 0.18f), 0.08f, 0.28f);
        Material darkShirt = MakeMat(new Color(0.16f, 0.15f, 0.14f), 0.05f, 0.25f);
        Material maskBlack = MakeMat(new Color(0.08f, 0.08f, 0.09f), 0.05f, 0.25f);
        Material bootBrown = MakeMat(new Color(0.24f, 0.17f, 0.11f), 0.1f, 0.3f);

        RigParts rig = BuildBaseHumanoid("BotModel_Rifler", parent, skin, darkShirt, camoPants, bootBrown, true, health);

        // Taktik yelek + sarjor cepleri + kamuflaj dizlikler
        AddPart("TaktikYelek", rig.torso, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.52f, 0.54f, 0.33f), oliveVest);
        AddPart("SarjorCep1", rig.torso, PrimitiveType.Cube, new Vector3(-0.12f, -0.06f, 0.18f), Vector3.zero, new Vector3(0.10f, 0.16f, 0.06f), bootBrown);
        AddPart("SarjorCep2", rig.torso, PrimitiveType.Cube, new Vector3(0.12f, -0.06f, 0.18f), Vector3.zero, new Vector3(0.10f, 0.16f, 0.06f), bootBrown);
        AddPart("KamuflajYamaL", rig.leftLeg, PrimitiveType.Cube, new Vector3(0f, -0.34f, 0.09f), Vector3.zero, new Vector3(0.16f, 0.16f, 0.06f), oliveVest);
        AddPart("KamuflajYamaR", rig.rightLeg, PrimitiveType.Cube, new Vector3(0f, -0.34f, 0.09f), Vector3.zero, new Vector3(0.16f, 0.16f, 0.06f), oliveVest);

        // Siyah yuz maskesi (balaclava) + kirmizi/siyah kafa bandi
        AddPart("MaskeAlt", rig.head, PrimitiveType.Cube, new Vector3(0f, -0.06f, 0.03f), Vector3.zero, new Vector3(0.37f, 0.21f, 0.35f), maskBlack);
        AddPart("Bere", rig.head, PrimitiveType.Sphere, new Vector3(0f, 0.13f, -0.01f), Vector3.zero, new Vector3(0.39f, 0.22f, 0.39f), maskBlack);

        return rig;
    }

    // 3) OKCU: Kizilderili savasci — tuylu bas bandi, deri kiyafet ve sirtinda ok dolu sadak (canta)!
    private static RigParts BuildNativeArcher(Transform parent, HealthComponent health)
    {
        Material bronzeSkin = MakeMat(new Color(0.76f, 0.52f, 0.36f), 0.05f, 0.25f);
        Material leather = MakeMat(new Color(0.58f, 0.36f, 0.18f), 0.08f, 0.30f);
        Material darkLeather = MakeMat(new Color(0.36f, 0.21f, 0.10f), 0.08f, 0.28f);
        Material redFeather = MakeMat(new Color(0.88f, 0.20f, 0.15f), 0.05f, 0.35f);
        Material whiteFeather = MakeMat(new Color(0.96f, 0.94f, 0.88f), 0.05f, 0.35f);
        Material turquoise = MakeMat(new Color(0.14f, 0.72f, 0.76f), 0.15f, 0.55f);
        Material hairBlack = MakeMat(new Color(0.08f, 0.07f, 0.07f), 0.05f, 0.3f);

        RigParts rig = BuildBaseHumanoid("BotModel_Archer", parent, bronzeSkin, leather, darkLeather, darkLeather, true, health);

        // Turkuaz kolye + capraz sadak kayisi
        AddPart("TurkuazSus", rig.torso, PrimitiveType.Cube, new Vector3(0f, 0.18f, 0.15f), Vector3.zero, new Vector3(0.28f, 0.08f, 0.04f), turquoise);
        AddPart("SadakKayisi", rig.torso, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.15f), new Vector3(0f, 0f, 38f), new Vector3(0.07f, 0.64f, 0.04f), darkLeather);

        // SIRT OK CANTASI (SADAK / QUIVER) + ICINDEN CIKAN 3 OK!
        AddPart("OkCantasi", rig.torso, PrimitiveType.Cylinder, new Vector3(-0.08f, 0.04f, -0.22f), new Vector3(0f, 0f, -20f), new Vector3(0.17f, 0.30f, 0.17f), darkLeather);
        AddPart("Ok1", rig.torso, PrimitiveType.Cylinder, new Vector3(-0.18f, 0.34f, -0.22f), new Vector3(0f, 0f, -20f), new Vector3(0.022f, 0.18f, 0.022f), leather);
        AddPart("Ok2", rig.torso, PrimitiveType.Cylinder, new Vector3(-0.12f, 0.36f, -0.24f), new Vector3(0f, 0f, -15f), new Vector3(0.022f, 0.18f, 0.022f), leather);
        AddPart("OkTuy1", rig.torso, PrimitiveType.Cube, new Vector3(-0.22f, 0.48f, -0.22f), new Vector3(0f, 0f, -20f), new Vector3(0.06f, 0.09f, 0.02f), redFeather);
        AddPart("OkTuy2", rig.torso, PrimitiveType.Cube, new Vector3(-0.15f, 0.50f, -0.24f), new Vector3(0f, 0f, -15f), new Vector3(0.06f, 0.09f, 0.02f), whiteFeather);

        // Uzun siyah sac + kizilderili bas bandi + renkli dik tuyler!
        AddPart("SacArka", rig.head, PrimitiveType.Cube, new Vector3(0f, -0.04f, -0.17f), Vector3.zero, new Vector3(0.36f, 0.36f, 0.10f), hairBlack);
        AddPart("BasBandi", rig.head, PrimitiveType.Cube, new Vector3(0f, 0.09f, 0f), Vector3.zero, new Vector3(0.39f, 0.07f, 0.39f), turquoise);
        AddPart("TuySol", rig.head, PrimitiveType.Cube, new Vector3(-0.14f, 0.28f, -0.10f), new Vector3(-16f, 0f, 22f), new Vector3(0.06f, 0.28f, 0.025f), redFeather);
        AddPart("TuyOrta", rig.head, PrimitiveType.Cube, new Vector3(0f, 0.31f, -0.12f), new Vector3(-18f, 0f, 0f), new Vector3(0.065f, 0.32f, 0.025f), whiteFeather);
        AddPart("TuySag", rig.head, PrimitiveType.Cube, new Vector3(0.14f, 0.28f, -0.10f), new Vector3(-16f, 0f, -22f), new Vector3(0.06f, 0.28f, 0.025f), redFeather);

        return rig;
    }

    // 4) BICAKCI: Golge Suikastci / Ninja (kapusonlu maske, kirmizi kusak ve sirtinda fular)
    private static RigParts BuildShadowAssassin(Transform parent, HealthComponent health)
    {
        Material skin = MakeMat(new Color(0.88f, 0.74f, 0.64f), 0.05f, 0.25f);
        Material ninjaBlue = MakeMat(new Color(0.10f, 0.12f, 0.20f), 0.15f, 0.42f);
        Material crimson = MakeMat(new Color(0.86f, 0.14f, 0.20f), 0.1f, 0.45f);

        RigParts rig = BuildBaseHumanoid("BotModel_Assassin", parent, skin, ninjaBlue, ninjaBlue, ninjaBlue, true, health);

        AddPart("KirmiziKusak", rig.torso, PrimitiveType.Cube, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.50f, 0.10f, 0.31f), crimson);
        AddPart("AtkiBoyun", rig.torso, PrimitiveType.Cube, new Vector3(0f, 0.27f, 0.02f), Vector3.zero, new Vector3(0.42f, 0.11f, 0.32f), crimson);
        AddPart("AtkiKuyruk", rig.torso, PrimitiveType.Cube, new Vector3(0.08f, 0.05f, -0.22f), new Vector3(24f, 0f, -10f), new Vector3(0.12f, 0.42f, 0.04f), crimson);
        AddPart("NinjaMaske", rig.head, PrimitiveType.Cube, new Vector3(0f, -0.05f, 0.03f), Vector3.zero, new Vector3(0.38f, 0.20f, 0.36f), ninjaBlue);
        AddPart("NinjaKapuson", rig.head, PrimitiveType.Sphere, new Vector3(0f, 0.11f, -0.03f), Vector3.zero, new Vector3(0.40f, 0.25f, 0.40f), ninjaBlue);
        AddPart("AlinSeridi", rig.head, PrimitiveType.Cube, new Vector3(0f, 0.09f, 0.01f), Vector3.zero, new Vector3(0.39f, 0.055f, 0.39f), crimson);

        return rig;
    }

    // 5) SOPALI: Sokak Kabadayisi / Agir Koruma (deri ceket, beyaz atlet, kot pantolon, kirmizi bandana)
    private static RigParts BuildStreetBrawler(Transform parent, HealthComponent health)
    {
        Material skin = MakeMat(new Color(0.90f, 0.72f, 0.58f), 0.05f, 0.25f);
        Material jacket = MakeMat(new Color(0.20f, 0.12f, 0.10f), 0.15f, 0.48f);
        Material whiteTank = MakeMat(new Color(0.94f, 0.94f, 0.92f), 0.05f, 0.25f);
        Material denim = MakeMat(new Color(0.18f, 0.30f, 0.48f), 0.05f, 0.25f);
        Material bandana = MakeMat(new Color(0.86f, 0.18f, 0.14f), 0.05f, 0.3f);

        RigParts rig = BuildBaseHumanoid("BotModel_Brawler", parent, skin, jacket, denim, jacket, true, health);

        AddPart("BeyazAtlet", rig.torso, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.145f), Vector3.zero, new Vector3(0.24f, 0.54f, 0.04f), whiteTank);
        AddPart("GenisOmuzSol", rig.torso, PrimitiveType.Sphere, new Vector3(-0.28f, 0.22f, 0f), Vector3.zero, new Vector3(0.22f, 0.20f, 0.22f), jacket);
        AddPart("GenisOmuzSag", rig.torso, PrimitiveType.Sphere, new Vector3(0.28f, 0.22f, 0f), Vector3.zero, new Vector3(0.22f, 0.20f, 0.22f), jacket);
        AddPart("KirmiziBandana", rig.head, PrimitiveType.Cube, new Vector3(0f, 0.10f, 0f), Vector3.zero, new Vector3(0.39f, 0.09f, 0.39f), bandana);

        return rig;
    }

    // 6) TABANCALI / YUMRUKCU: Tapinak Muhafizi (kirmizi-altin zirhli muhafiz)
    private static RigParts BuildTempleGuard(Transform parent, BotWeaponType wt, HealthComponent health)
    {
        Material skin = MakeMat(new Color(0.92f, 0.76f, 0.64f), 0.05f, 0.25f);
        Material guardRed = MakeMat(new Color(0.76f, 0.18f, 0.18f), 0.2f, 0.45f);
        Material gold = MakeMat(new Color(0.92f, 0.74f, 0.26f), 0.65f, 0.75f);
        Material darkPants = MakeMat(new Color(0.18f, 0.16f, 0.20f), 0.1f, 0.3f);

        RigParts rig = BuildBaseHumanoid("BotModel_Guard", parent, skin, guardRed, darkPants, darkPants, true, health);

        AddPart("AltinZirh", rig.torso, PrimitiveType.Cube, new Vector3(0f, 0.10f, 0.15f), Vector3.zero, new Vector3(0.34f, 0.26f, 0.05f), gold);
        AddPart("Migfer", rig.head, PrimitiveType.Sphere, new Vector3(0f, 0.12f, -0.01f), Vector3.zero, new Vector3(0.40f, 0.22f, 0.40f), gold);
        if (wt == BotWeaponType.Fists)
        {
            AddPart("SolBoksorEldiven", rig.leftArm, PrimitiveType.Sphere, new Vector3(0f, -0.58f, 0.06f), Vector3.zero, new Vector3(0.24f, 0.22f, 0.24f), guardRed);
            AddPart("SagBoksorEldiven", rig.rightArm, PrimitiveType.Sphere, new Vector3(0f, -0.58f, 0.06f), Vector3.zero, new Vector3(0.24f, 0.22f, 0.24f), guardRed);
        }

        return rig;
    }

    // 7) BOSS: Minigunlu Agir Zirhli Dev (1.30x boyut, parlayan kirmizi vizor, zirh omuzluklar, dev minigun!)
    private static RigParts BuildMinigunBoss(Transform parent, HealthComponent health)
    {
        Material skin = MakeMat(new Color(0.55f, 0.45f, 0.42f), 0.1f, 0.25f);
        Material heavyArmor = MakeMat(new Color(0.11f, 0.12f, 0.15f), 0.72f, 0.62f);
        Material crimson = MakeMat(new Color(0.95f, 0.14f, 0.12f), 0.25f, 0.7f);
        Material gunMetal = MakeMat(new Color(0.24f, 0.26f, 0.30f), 0.80f, 0.65f);

        RigParts rig = BuildBaseHumanoid("BotModel_MinigunBoss", parent, skin, heavyArmor, heavyArmor, heavyArmor, true, health);
        rig.visualRoot.localScale = Vector3.one * 1.30f;
        rig.visualRoot.localPosition = new Vector3(0f, 0.26f, 0f);

        AddPart("GogusZirhi", rig.torso, PrimitiveType.Cube, new Vector3(0f, 0.06f, 0.16f), Vector3.zero, new Vector3(0.54f, 0.44f, 0.10f), gunMetal);
        AddPart("KirmiziCekirdek", rig.torso, PrimitiveType.Sphere, new Vector3(0f, 0.10f, 0.21f), Vector3.zero, new Vector3(0.14f, 0.14f, 0.08f), crimson);
        AddPart("SirtMermiCantasi", rig.torso, PrimitiveType.Cube, new Vector3(0f, 0.06f, -0.24f), Vector3.zero, new Vector3(0.42f, 0.48f, 0.22f), gunMetal);
        AddPart("OmuzlukSol", rig.torso, PrimitiveType.Sphere, new Vector3(-0.34f, 0.24f, 0f), Vector3.zero, new Vector3(0.30f, 0.26f, 0.30f), heavyArmor);
        AddPart("OmuzlukSag", rig.torso, PrimitiveType.Sphere, new Vector3(0.34f, 0.24f, 0f), Vector3.zero, new Vector3(0.30f, 0.26f, 0.30f), heavyArmor);
        AddPart("BossKask", rig.head, PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(0.42f, 0.40f, 0.42f), heavyArmor);
        AddPart("KirmiziVizor", rig.head, PrimitiveType.Cube, new Vector3(0f, 0.05f, 0.21f), Vector3.zero, new Vector3(0.34f, 0.10f, 0.05f), crimson);

        if (rig.rightHandMount != null)
        {
            GameObject mg = new GameObject("BotWeapon_Minigun");
            mg.transform.SetParent(rig.rightHandMount, false);
            AddPart("MinigunGovde", mg.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.14f), new Vector3(90f, 0f, 0f), new Vector3(0.18f, 0.24f, 0.18f), heavyArmor);
            AddPart("MinigunTambur", mg.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.14f, 0.10f), Vector3.zero, new Vector3(0.22f, 0.14f, 0.22f), crimson);
            for (int b = 0; b < 4; b++)
            {
                float ang = b * 90f * Mathf.Deg2Rad;
                AddPart("Namlu_" + b, mg.transform, PrimitiveType.Cylinder,
                    new Vector3(Mathf.Cos(ang) * 0.055f, Mathf.Sin(ang) * 0.055f, 0.56f),
                    new Vector3(90f, 0f, 0f), new Vector3(0.036f, 0.30f, 0.036f), gunMetal);
            }
            AddPart("NamluHalka", mg.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.78f), new Vector3(90f, 0f, 0f), new Vector3(0.16f, 0.03f, 0.16f), crimson);
            GameObject mp = new GameObject("MuzzlePoint");
            mp.transform.SetParent(mg.transform, false);
            mp.transform.localPosition = new Vector3(0f, 0f, 0.90f);
        }

        return rig;
    }

    // 8B) SAMURAY BOSS: Zirhli Kabuto Migferli, Altin Hilalli, Parlayan Katanali Dash Boss!
    private static RigParts BuildSamuraiBoss(Transform parent, HealthComponent health)
    {
        Material skin = MakeMat(new Color(0.90f, 0.75f, 0.64f), 0.05f, 0.25f);
        Material samuraiRed = MakeMat(new Color(0.68f, 0.10f, 0.12f), 0.35f, 0.55f);
        Material blackArmor = MakeMat(new Color(0.08f, 0.08f, 0.11f), 0.65f, 0.55f);
        Material gold = MakeMat(new Color(0.96f, 0.78f, 0.22f), 0.75f, 0.80f);
        Material bladeCyan = MakeMat(new Color(0.78f, 0.94f, 1.0f), 0.85f, 0.92f);

        RigParts rig = BuildBaseHumanoid("BotModel_SamuraiBoss", parent, skin, blackArmor, blackArmor, blackArmor, true, health);
        rig.visualRoot.localScale = Vector3.one * 1.24f;
        rig.visualRoot.localPosition = new Vector3(0f, 0.20f, 0f);

        // Samuray gogus zirhi + genis omuz zırhlari (Sode)
        AddPart("SamurayZirh", rig.torso, PrimitiveType.Cube, new Vector3(0f, 0.04f, 0.16f), Vector3.zero, new Vector3(0.50f, 0.48f, 0.09f), samuraiRed);
        AddPart("AltinKusak", rig.torso, PrimitiveType.Cube, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.54f, 0.10f, 0.34f), gold);
        AddPart("OmuzZirhSol", rig.torso, PrimitiveType.Cube, new Vector3(-0.34f, 0.20f, 0f), new Vector3(0f, 0f, 18f), new Vector3(0.22f, 0.26f, 0.32f), samuraiRed);
        AddPart("OmuzZirhSag", rig.torso, PrimitiveType.Cube, new Vector3(0.34f, 0.20f, 0f), new Vector3(0f, 0f, -18f), new Vector3(0.22f, 0.26f, 0.32f), samuraiRed);

        // Kabuto Migfer + Altin Hilal Boynuz + Maske!
        AddPart("KabutoKask", rig.head, PrimitiveType.Sphere, new Vector3(0f, 0.12f, -0.02f), Vector3.zero, new Vector3(0.46f, 0.28f, 0.46f), blackArmor);
        AddPart("SamurayMaske", rig.head, PrimitiveType.Cube, new Vector3(0f, -0.06f, 0.08f), Vector3.zero, new Vector3(0.38f, 0.18f, 0.30f), samuraiRed);
        AddPart("HilalSol", rig.head, PrimitiveType.Cube, new Vector3(-0.14f, 0.30f, 0.16f), new Vector3(0f, 0f, 34f), new Vector3(0.05f, 0.28f, 0.03f), gold);
        AddPart("HilalSag", rig.head, PrimitiveType.Cube, new Vector3(0.14f, 0.30f, 0.16f), new Vector3(0f, 0f, -34f), new Vector3(0.05f, 0.28f, 0.03f), gold);

        // Uzun Parlayan Katana Kilici!
        if (rig.rightHandMount != null)
        {
            GameObject kat = new GameObject("BotWeapon_Katana");
            kat.transform.SetParent(rig.rightHandMount, false);
            AddPart("KatanaKabza", kat.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.08f), new Vector3(90f, 0f, 0f), new Vector3(0.045f, 0.16f, 0.045f), blackArmor);
            AddPart("KatanaKoruma", kat.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.08f), new Vector3(90f, 0f, 0f), new Vector3(0.14f, 0.02f, 0.14f), gold);
            AddPart("KatanaNamlu", kat.transform, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.68f), new Vector3(-4f, 0f, 0f), new Vector3(0.026f, 0.065f, 1.18f), bladeCyan);
        }

        return rig;
    }

    // 8) CEHENNEM ZEBANISI BOSS: 1.45x Dev Boynuzlu, Kanatli, Alev Gozlu Cehennem Zebanisi!
    private static RigParts BuildHellDemonBoss(Transform parent, HealthComponent health)
    {
        Material demonSkin = MakeMat(new Color(0.58f, 0.08f, 0.08f), 0.15f, 0.40f);
        Material obsidian = MakeMat(new Color(0.08f, 0.06f, 0.09f), 0.65f, 0.55f);
        Material hellfire = MakeMat(new Color(1.0f, 0.45f, 0.05f), 0.2f, 0.85f);
        Material eyeGlow = MakeMat(new Color(1.0f, 0.90f, 0.15f), 0.1f, 0.9f);

        RigParts rig = BuildBaseHumanoid("BotModel_HellDemon", parent, demonSkin, obsidian, obsidian, obsidian, true, health);
        rig.visualRoot.localScale = Vector3.one * 1.45f;
        rig.visualRoot.localPosition = new Vector3(0f, 0.42f, 0f);

        // Alevli gogus cekirdegi + dikenli zirh omuzluklar
        AddPart("ZebaniCekirdek", rig.torso, PrimitiveType.Sphere, new Vector3(0f, 0.08f, 0.17f), Vector3.zero, new Vector3(0.24f, 0.24f, 0.12f), hellfire);
        AddPart("OmuzDikeniSol", rig.torso, PrimitiveType.Cube, new Vector3(-0.34f, 0.28f, 0f), new Vector3(0f, 0f, 28f), new Vector3(0.24f, 0.34f, 0.26f), obsidian);
        AddPart("OmuzDikeniSag", rig.torso, PrimitiveType.Cube, new Vector3(0.34f, 0.28f, 0f), new Vector3(0f, 0f, -28f), new Vector3(0.24f, 0.34f, 0.26f), obsidian);

        // DEV SEYTAN KANATLARI (Sirtin iki yanina acilan cift parcali kanatlar!)
        AddPart("KanatSolIc", rig.torso, PrimitiveType.Cube, new Vector3(-0.46f, 0.26f, -0.22f), new Vector3(12f, -24f, 26f), new Vector3(0.62f, 0.48f, 0.05f), demonSkin);
        AddPart("KanatSolUc", rig.torso, PrimitiveType.Cube, new Vector3(-0.92f, 0.42f, -0.34f), new Vector3(16f, -34f, 44f), new Vector3(0.58f, 0.36f, 0.04f), obsidian);
        AddPart("KanatSagIc", rig.torso, PrimitiveType.Cube, new Vector3(0.46f, 0.26f, -0.22f), new Vector3(12f, 24f, -26f), new Vector3(0.62f, 0.48f, 0.05f), demonSkin);
        AddPart("KanatSagUc", rig.torso, PrimitiveType.Cube, new Vector3(0.92f, 0.42f, -0.34f), new Vector3(16f, 34f, -44f), new Vector3(0.58f, 0.36f, 0.04f), obsidian);

        // DEV KIVRIK BOYNUZLAR + PARLAYAN SARI ALEV GOZLER!
        AddPart("BoynuzSol1", rig.head, PrimitiveType.Cylinder, new Vector3(-0.18f, 0.24f, 0.02f), new Vector3(-18f, 0f, 36f), new Vector3(0.08f, 0.22f, 0.08f), obsidian);
        AddPart("BoynuzSol2", rig.head, PrimitiveType.Cylinder, new Vector3(-0.28f, 0.44f, 0.08f), new Vector3(-34f, 0f, 14f), new Vector3(0.05f, 0.20f, 0.05f), hellfire);
        AddPart("BoynuzSag1", rig.head, PrimitiveType.Cylinder, new Vector3(0.18f, 0.24f, 0.02f), new Vector3(-18f, 0f, -36f), new Vector3(0.08f, 0.22f, 0.08f), obsidian);
        AddPart("BoynuzSag2", rig.head, PrimitiveType.Cylinder, new Vector3(0.28f, 0.44f, 0.08f), new Vector3(-34f, 0f, -14f), new Vector3(0.05f, 0.20f, 0.05f), hellfire);
        AddPart("ZebaniGozSol", rig.head, PrimitiveType.Cube, new Vector3(-0.08f, 0.04f, 0.19f), new Vector3(0f, 0f, -14f), new Vector3(0.09f, 0.05f, 0.04f), eyeGlow);
        AddPart("ZebaniGozSag", rig.head, PrimitiveType.Cube, new Vector3(0.08f, 0.04f, 0.19f), new Vector3(0f, 0f, 14f), new Vector3(0.09f, 0.05f, 0.04f), eyeGlow);

        // Cehennem Alev Topu / Magma Minigun
        if (rig.rightHandMount != null)
        {
            GameObject mg = new GameObject("BotWeapon_Minigun");
            mg.transform.SetParent(rig.rightHandMount, false);
            AddPart("MagmaGovde", mg.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.16f), new Vector3(90f, 0f, 0f), new Vector3(0.20f, 0.28f, 0.20f), obsidian);
            AddPart("MagmaCekirdek", mg.transform, PrimitiveType.Sphere, new Vector3(0f, 0f, 0.22f), Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), hellfire);
            for (int b = 0; b < 4; b++)
            {
                float ang = b * 90f * Mathf.Deg2Rad;
                AddPart("AlevNamlu_" + b, mg.transform, PrimitiveType.Cylinder,
                    new Vector3(Mathf.Cos(ang) * 0.06f, Mathf.Sin(ang) * 0.06f, 0.62f),
                    new Vector3(90f, 0f, 0f), new Vector3(0.040f, 0.34f, 0.040f), hellfire);
            }
            GameObject mp = new GameObject("MuzzlePoint");
            mp.transform.SetParent(mg.transform, false);
            mp.transform.localPosition = new Vector3(0f, 0f, 0.98f);
        }

        return rig;
    }

    // ==================== ORTAK INSANSI 3D ISKELET ====================
    private static RigParts BuildBaseHumanoid(
        string rootName,
        Transform parent,
        Material skinMat,
        Material torsoMat,
        Material pantsMat,
        Material shoeMat,
        bool addBotHitboxes,
        HealthComponent botHealth = null)
    {
        GameObject root = new GameObject(rootName);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = Vector3.zero;
        root.transform.localRotation = Quaternion.identity;

        // Govde (CharacterController merkezi 0, ayak tabani -1.0, bas ustu +1.0)
        GameObject torsoObj = CreateBoxPart("Govde", root.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.48f, 0.62f, 0.28f), torsoMat, addBotHitboxes);
        if (addBotHitboxes && botHealth != null) AttachHitbox(torsoObj, HitZone.Body, 34, botHealth);

        // Boyun & Kafa
        AddPart("Boyun", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.51f, 0f), Vector3.zero, new Vector3(0.13f, 0.07f, 0.13f), skinMat);

        GameObject headObj = new GameObject("Kafa");
        headObj.transform.SetParent(root.transform, false);
        headObj.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        GameObject headMesh = CreateSpherePart("KafaMesh", headObj.transform, Vector3.zero, new Vector3(0.36f, 0.38f, 0.36f), skinMat, addBotHitboxes);
        if (addBotHitboxes && botHealth != null) AttachHitbox(headMesh, HitZone.Head, 100, botHealth);

        // Sol & Sag Kol (omuz pivotu)
        Transform leftArm = BuildLimb("SolKol", root.transform, new Vector3(-0.33f, 0.40f, 0f), new Vector3(0.15f, 0.52f, 0.15f), torsoMat, skinMat, false, false, null);
        Transform rightArm = BuildLimb("SagKol", root.transform, new Vector3(0.33f, 0.40f, 0f), new Vector3(0.15f, 0.52f, 0.15f), torsoMat, skinMat, false, false, null);

        GameObject rightMount = new GameObject("RightHandMount");
        rightMount.transform.SetParent(rightArm, false);
        rightMount.transform.localPosition = new Vector3(0f, -0.58f, 0.14f);
        rightMount.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // Sol & Sag Bacak (kalca pivotu)
        Transform leftLeg = BuildLimb("SolBacak", root.transform, new Vector3(-0.13f, -0.18f, 0f), new Vector3(0.18f, 0.72f, 0.19f), pantsMat, shoeMat, true, addBotHitboxes, botHealth);
        Transform rightLeg = BuildLimb("SagBacak", root.transform, new Vector3(0.13f, -0.18f, 0f), new Vector3(0.18f, 0.72f, 0.19f), pantsMat, shoeMat, true, addBotHitboxes, botHealth);

        return new RigParts
        {
            visualRoot = root.transform,
            head = headObj.transform,
            torso = torsoObj.transform,
            leftArm = leftArm,
            rightArm = rightArm,
            rightHandMount = rightMount.transform,
            leftLeg = leftLeg,
            rightLeg = rightLeg
        };
    }

    private static Transform BuildLimb(
        string pivotName,
        Transform parent,
        Vector3 pivotPos,
        Vector3 mainScale,
        Material mainMat,
        Material endMat,
        bool isLeg,
        bool addHitbox,
        HealthComponent botHealth)
    {
        GameObject pivot = new GameObject(pivotName);
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = pivotPos;

        GameObject shaft = CreateBoxPart(pivotName + "_Mesh", pivot.transform, new Vector3(0f, -mainScale.y * 0.5f, 0f), mainScale, mainMat, addHitbox);
        if (addHitbox && botHealth != null) AttachHitbox(shaft, HitZone.Legs, 16, botHealth);

        if (isLeg)
        {
            AddPart("Ayakkabi", pivot.transform, PrimitiveType.Cube, new Vector3(0f, -mainScale.y - 0.05f, 0.05f), Vector3.zero, new Vector3(0.19f, 0.12f, 0.29f), endMat);
        }
        else
        {
            AddPart("El", pivot.transform, PrimitiveType.Sphere, new Vector3(0f, -mainScale.y - 0.04f, 0.02f), Vector3.zero, new Vector3(0.14f, 0.14f, 0.14f), endMat);
        }

        return pivot.transform;
    }

    private static void AttachHitbox(GameObject go, HitZone zone, int dmg, HealthComponent health)
    {
        HitboxPart hb = go.AddComponent<HitboxPart>();
        hb.zone = zone;
        hb.damageAmount = dmg;
        hb.ownerHealth = health;
    }

    private static GameObject CreateBoxPart(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
        p.name = name;
        p.transform.SetParent(parent, false);
        p.transform.localPosition = localPos;
        p.transform.localScale = scale;
        if (!keepCollider) RemoveCollider(p);
        Renderer r = p.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        return p;
    }

    private static GameObject CreateSpherePart(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        p.name = name;
        p.transform.SetParent(parent, false);
        p.transform.localPosition = localPos;
        p.transform.localScale = scale;
        if (!keepCollider) RemoveCollider(p);
        Renderer r = p.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        return p;
    }

    private static void AddPart(string name, Transform parent, PrimitiveType prim, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
    {
        GameObject p = GameObject.CreatePrimitive(prim);
        p.name = name;
        p.transform.SetParent(parent, false);
        p.transform.localPosition = pos;
        p.transform.localRotation = Quaternion.Euler(euler);
        p.transform.localScale = scale;
        RemoveCollider(p);
        Renderer r = p.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
    }

    private static void RemoveCollider(GameObject go)
    {
        Collider c = go.GetComponent<Collider>();
        if (c == null) return;
        if (Application.isPlaying) Object.Destroy(c);
        else Object.DestroyImmediate(c);
    }

    private static Material MakeMat(Color color, float metallic, float smoothness)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) lit = Shader.Find("Standard");
        Material m = new Material(lit);
        m.color = color;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        return m;
    }
}
