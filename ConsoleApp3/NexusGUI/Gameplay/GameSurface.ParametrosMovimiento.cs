namespace NexusGUI.Gameplay;

public sealed partial class GameSurface
{
    private const float Gravedad = 1750f;
    private const float ImpulsoSalto = -650f;
    private const float VelocidadMaximaHorizontal = 300f;

    private const float AceleracionHorizontalSuelo = 2100f;
    private const float FrenadoHorizontalSuelo = 2800f;
    private const float CambioDireccionSuelo = 3600f;

    private const float AceleracionHorizontalAire = 3000f;
    private const float FrenadoHorizontalAire = 1400f;
    private const float CambioDireccionAire = 2300f;

    private const float DuracionCoyote = 0.10f;
    private const float DuracionBufferSalto = 0.12f;
}
