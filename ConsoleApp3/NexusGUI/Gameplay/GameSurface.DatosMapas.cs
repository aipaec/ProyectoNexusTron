using System.Drawing;

namespace NexusGUI.Gameplay;

public sealed partial class GameSurface
{
    private const float AnchoNivel = 3600f;

    private const float SueloY = 612f;

    private const float AnchoMapaRealidadHostil = 2800f;

    private static readonly RectangleF puertaFinal = new(3420f, 444f, 76f, 168f);

    private static readonly RectangleF zonaInteraccionGrieta =
        new(680f, SueloY - 230f, 260f, 230f);

    private static readonly RectangleF zonaRegistroCiudad = new(470f, 430f, 140f, 90f);

    private static readonly RectangleF zonaRegistroRealidad = new(2470f, 470f, 140f, 142f);

    private readonly RectangleF[] plataformasCiudad =
    {
        new(0f, 612f, 740f, 108f),
        new(900f, 612f, 620f, 108f),
        new(1660f, 612f, 740f, 108f),
        new(2580f, 612f, 1020f, 108f),
        new(440f, 520f, 220f, 22f),
        new(730f, 445f, 200f, 22f),
        new(1060f, 520f, 190f, 22f),
        new(1280f, 450f, 190f, 22f),
        new(1430f, 520f, 200f, 22f),
        new(1610f, 510f, 190f, 22f),
        new(1800f, 440f, 200f, 22f),
        new(2070f, 520f, 190f, 22f),
        new(2320f, 520f, 280f, 22f),
        new(2630f, 520f, 200f, 22f),
        new(2860f, 450f, 190f, 22f),
        new(3090f, 520f, 200f, 22f)
    };

    private readonly Enemigo[] enemigosCiudad =
    {
        new(TipoEnemigo.Centinela, 1110f, SueloY - 50f, 46f, 50f,
            60, 930f, 1490f),
        new(TipoEnemigo.Centinela, 3070f, SueloY - 50f, 46f, 50f,
            60, 2800f, 3310f),
        new(TipoEnemigo.Anomalia, 1840f, 398f, 42f, 42f,
            40, 0f, AnchoNivel)
    };

    private readonly RectangleF[] plataformasRealidadHostil =
    {
        new(0f, 612f, 390f, 108f),
        new(430f, 535f, 150f, 22f),
        new(625f, 470f, 145f, 22f),
        new(815f, 535f, 155f, 22f),
        new(1010f, 465f, 150f, 22f),
        new(1200f, 530f, 165f, 22f),
        new(1405f, 462f, 155f, 22f),
        new(1600f, 525f, 165f, 22f),
        new(1810f, 450f, 155f, 22f),
        new(2010f, 520f, 165f, 22f),
        new(2220f, 455f, 155f, 22f),
        new(2425f, 612f, 375f, 108f)
    };

    private readonly RectangleF[] peligrosRealidadHostil =
    {
        new(850f, 517f, 54f, 18f),
        new(1642f, 507f, 58f, 18f),
        new(2254f, 437f, 52f, 18f)
    };

    private readonly Enemigo[] enemigosRealidadHostil =
    {
        new(TipoEnemigo.Centinela, 470f, 485f, 46f, 50f, 60, 438f, 580f),
        new(TipoEnemigo.Anomalia, 1245f, 390f, 42f, 42f, 40, 0f, AnchoMapaRealidadHostil),
        new(TipoEnemigo.Centinela, 2070f, 470f, 46f, 50f, 60, 2010f, 2175f)
    };

    private readonly RectangleF objetivoFinalRealidad = new(2625f, 462f, 76f, 150f);

    private static readonly float[] fragmentoHostilX = { 325f, 688f, 938f, 1475f, 1902f, 2362f };

    private static readonly float[] fragmentoHostilY = { 196f, 118f, 274f, 154f, 235f, 104f };

    private static readonly float[] luciernagaX =
        { 556f, 612f, 681f, 744f, 824f, 889f, 954f, 1022f, 579f, 657f,
          724f, 858f, 918f, 995f, 638f, 790f, 872f, 966f, 704f, 1036f };

    private static readonly float[] luciernagaY =
        { 83f, 132f, 96f, 167f, 118f, 188f, 79f, 159f, 236f, 286f,
          332f, 261f, 319f, 359f, 365f, 46f, 51f, 224f, 202f, 284f };

    private static readonly float[] luciernagaDeriva =
        { 5f, 7f, 4f, 8f, 5f, 6f, 7f, 5f, 8f, 5f,
          6f, 7f, 4f, 8f, 5f, 4f, 6f, 7f, 5f, 6f };

    private static readonly float[] fragmentoResiduoX = { 646f, 737f, 892f, 970f, 812f };

    private static readonly float[] fragmentoResiduoY = { 170f, 278f, 103f, 347f, 371f };

    private static readonly float[] fragmentoResiduoTamano = { 9f, 13f, 6f, 11f, 7f };

    private static readonly float[] escombroX = { 652f, 911f, 705f, 965f };

    private static readonly float[] escombroY = { 116f, 174f, 256f, 319f };

    private static readonly float[] escombroTamano = { 13f, 8f, 17f, 10f };

    private static readonly float[][] formaEscombro =
    {
        new float[] { -0.68f, -0.25f, -0.20f, -0.62f, 0.48f, -0.49f, 0.70f, 0.13f, 0.11f, 0.46f, -0.52f, 0.31f },
        new float[] { -0.53f, -0.39f, 0.12f, -0.66f, 0.61f, -0.18f, 0.43f, 0.42f, -0.20f, 0.32f, -0.62f, 0.17f },
        new float[] { -0.71f, -0.14f, -0.31f, -0.57f, 0.35f, -0.51f, 0.67f, -0.02f, 0.42f, 0.43f, -0.38f, 0.55f },
        new float[] { -0.56f, -0.42f, 0.06f, -0.58f, 0.58f, -0.22f, 0.35f, 0.49f, -0.26f, 0.39f, -0.65f, 0.12f }
    };

    private static readonly float[] filtracionX = { 724f, 858f, 944f };

    private static readonly float[] filtracionY = { 154f, 236f, 322f };

    private static readonly float[] filtracionTamano = { 6f, 9f, 5f };

    private static readonly float[][] realidadFormaX =
    {
        new float[] { -0.42f, -0.38f, 0f, 0.34f, 0.50f },
        new float[] { -1f, -0.70f, 0.40f, 1f, 0.10f },
        new float[] { -0.70f, -0.10f, 0.65f, 0.20f, -0.40f },
        new float[] { -0.80f, -0.25f, 0.45f, 1f, 0.10f },
        new float[] { -0.35f, -0.90f, 0.30f, 0.75f, -0.10f }
    };

    private static readonly float[][] realidadFormaY =
    {
        new float[] { 0.95f, 0.25f, -1f, -0.60f, 0.45f },
        new float[] { 0f, -0.35f, -0.50f, 0f, 0.40f },
        new float[] { -0.80f, -0.90f, 0.10f, 0.65f, 0.30f },
        new float[] { 0.70f, -0.20f, -0.75f, 0.05f, 0.48f },
        new float[] { -0.65f, -0.10f, -0.90f, 0.48f, 0.72f }
    };

    private static readonly float[] realidadX = { 781f, 800f, 759f, 837f, 799f };

    private static readonly float[] realidadY = { 72f, 121f, 157f, 101f, 181f };

    private static readonly float[] realidadAncho = { 32f, 58f, 34f, 45f, 50f };

    private static readonly float[] realidadAlto = { 78f, 18f, 56f, 35f, 22f };

    private static readonly float[][] formaFragmentoResiduo =
    {
        new float[] { -0.62f, -0.18f, -0.08f, -0.68f, 0.34f, -0.32f, 0.58f, 0.24f, -0.22f, 0.54f },
        new float[] { -0.48f, -0.52f, 0.27f, -0.45f, 0.56f, -0.04f, 0.12f, 0.38f, -0.45f, 0.27f },
        new float[] { -0.36f, -0.32f, 0.02f, -0.62f, 0.38f, -0.18f, 0.55f, 0.35f, -0.18f, 0.24f },
        new float[] { -0.54f, -0.08f, -0.19f, -0.54f, 0.43f, -0.40f, 0.29f, 0.10f, -0.12f, 0.53f },
        new float[] { -0.49f, -0.43f, 0.34f, -0.52f, 0.28f, 0.02f, 0.59f, 0.24f, -0.17f, 0.55f }
    };

    private static readonly float[] grietaIzquierdaX = { -5f, -76f, -29f, -138f, -67f, -112f, -34f, -123f, -58f, -151f, -21f };

    private static readonly float[] grietaDerechaX = { 6f, 28f, 101f, 43f, 149f, 57f, 117f, 31f, 172f, 66f, 19f };

    private static readonly float[] grietaAlturas = { 0f, 38f, 77f, 119f, 164f, 215f, 272f, 330f, 388f, 446f, 500f };
}
