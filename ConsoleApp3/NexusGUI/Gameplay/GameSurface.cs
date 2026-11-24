using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using NexusGUI.Database;

namespace NexusGUI.Gameplay
{
    public sealed partial class GameSurface : Control
    {
        public event Action<bool>? MusicaMenuSolicitada;
        public event Action<int>? MusicaMapaSolicitada;
        public event Action? BaseDatosSolicitada;
        public event Action? GestionarPartidasSolicitada;

        private enum TipoEnemigo
        {
            Centinela,
            Anomalia
        }

        private enum MapaActivo
        {
            CiudadEnColapso,
            RealidadHostil
        }

        private enum EstadoInterfaz
        {
            MenuPrincipal,
            Controles,
            Introduccion,
            Jugando,
            Pausa
        }

        private sealed class Enemigo
        {
            private readonly float posicionInicialX;
            private readonly float posicionInicialY;

            public TipoEnemigo Tipo { get; }
            public float X { get; set; }
            public float Y { get; set; }
            public float PosicionInicialX => posicionInicialX;
            public float PosicionInicialY => posicionInicialY;
            public float Ancho { get; }
            public float Alto { get; }
            public float LimiteIzquierdo { get; }
            public float LimiteDerecho { get; }
            public float Direccion { get; set; } = 1f;
            public float Fase { get; set; }
            public int IntegridadMaxima { get; }
            public int Integridad { get; private set; }
            public bool Vivo { get; private set; } = true;
            public bool EnAlerta { get; set; }
            public float TiempoDestello { get; set; }
            public float TiempoDesintegracion { get; set; }
            public PointF[] Forma { get; } = new PointF[8];

            public RectangleF Limites => new(X, Y, Ancho, Alto);

            public Enemigo(TipoEnemigo tipo, float x, float y, float ancho, float alto,
                int integridadMaxima, float limiteIzquierdo, float limiteDerecho)
            {
                Tipo = tipo;
                posicionInicialX = x;
                posicionInicialY = y;
                X = x;
                Y = y;
                Ancho = ancho;
                Alto = alto;
                IntegridadMaxima = integridadMaxima;
                Integridad = integridadMaxima;
                LimiteIzquierdo = limiteIzquierdo;
                LimiteDerecho = limiteDerecho;
            }

            public void RecibirDano(int cantidad)
            {
                if (!Vivo || cantidad <= 0)
                    return;

                Integridad = Math.Max(0, Integridad - cantidad);
                TiempoDestello = 0.14f;
                if (Integridad == 0)
                {
                    Vivo = false;
                    EnAlerta = false;
                    TiempoDesintegracion = 0.52f;
                }
            }

            public void Reiniciar()
            {
                X = posicionInicialX;
                Y = posicionInicialY;
                Direccion = 1f;
                Fase = 0f;
                Integridad = IntegridadMaxima;
                Vivo = true;
                EnAlerta = false;
                TiempoDestello = 0f;
                TiempoDesintegracion = 0f;
            }
        }

        private enum EstadoTransicionGrieta
        {
            Inactiva,
            Activacion,
            Resonancia,
            Convergencia,
            Estabilizacion
        }

        private const float AnchoVista = 1280f;
        private const float AltoVista = 720f;
        private const float AnchoNivel = 3600f;
        private const float SueloY = 612f;
        private const float AnchoMapaRealidadHostil = 2800f;
        private const float AnchoJugador = 42f;
        private const float AltoJugador = 78f;
        private const int IntegridadMaximaJugador = 100;
        private const int DanioAtaqueJugador = 20;
        private const float DuracionInvulnerabilidad = 0.9f;
        private const float DuracionAtaque = 0.18f;
        private const float TiempoReutilizacionAtaque = 0.42f;
        private const float AlcanceAtaque = 62f;
        private const float RadioDeteccionCentinela = 180f;
        private const float PasoFijo = 1f / 60f;
        private const float Gravedad = 1750f;
        private const float ImpulsoSalto = -650f;
        private const float VelocidadHorizontal = 300f;
        private static readonly RectangleF puertaFinal = new(3420f, 444f, 76f, 168f);
        private static readonly RectangleF zonaInteraccionGrieta =
            new(680f, SueloY - 230f, 260f, 230f);
        private static readonly RectangleF zonaRegistroCiudad = new(470f, 430f, 140f, 90f);
        private static readonly RectangleF zonaRegistroRealidad = new(2470f, 470f, 140f, 142f);
        private static readonly RectangleF[] botonesMenuPrincipal =
        {
            new(500f, 340f, 280f, 54f), new(500f, 410f, 280f, 54f),
            new(500f, 480f, 280f, 54f), new(500f, 550f, 280f, 54f)
        };
        private static readonly RectangleF[] botonesPausa =
        {
            new(500f, 340f, 280f, 52f), new(500f, 410f, 280f, 52f),
            new(500f, 480f, 280f, 52f), new(500f, 550f, 280f, 52f)
        };
        private static readonly RectangleF[] botonesResultado =
        {
            new(500f, 420f, 280f, 48f), new(500f, 484f, 280f, 48f)
        };
        private static readonly RectangleF[] botonesVictoria =
        {
            new(500f, 490f, 280f, 48f), new(500f, 552f, 280f, 48f)
        };
        private static readonly RectangleF botonVolverControles = new(500f, 570f, 280f, 48f);
        private static readonly string[] textoIntroduccion =
        {
            "Integridad dimensional comprometida.",
            "Unidad ECHO-0 detectada.",
            "Memoria fragmentada. Origen desconocido.",
            "Las realidades están colapsando.",
            "Encuentra la fuente de la señal."
        };
        private const float DuracionIntroduccion = 8f;
        private const float DuracionLineaIntroduccion = 1.6f;
        private const float DuracionRegistro = 8f;
        private const string TextoRegistroCiudad =
            "El sistema registró una anomalía antes del colapso. Todas las rutas conducen a una misma señal. Identificación: ECHO-0.";
        private const string TextoRegistroRealidad =
            "Estos recuerdos no pertenecen a esta realidad. Ella existió aquí... o quizá en un mundo que ya no existe.";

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

        private readonly System.Windows.Forms.Timer temporizador;
        private readonly Stopwatch reloj = new();
        private readonly Brush fondoBrush = new SolidBrush(Color.FromArgb(7, 10, 22));
        private readonly LinearGradientBrush atmosferaBrush = new(
            new Rectangle(0, 0, (int)AnchoVista, (int)AltoVista),
            Color.FromArgb(8, 13, 28), Color.FromArgb(18, 9, 31),
            LinearGradientMode.Vertical);
        private readonly LinearGradientBrush neblinaBrush = new(
            new Rectangle(0, 205, (int)AnchoVista, 350),
            Color.FromArgb(0, 48, 89, 128), Color.FromArgb(30, 48, 89, 128),
            LinearGradientMode.Vertical);
        private readonly Brush sombraBrush = new SolidBrush(Color.FromArgb(16, 23, 39));
        private readonly Brush panelBrush = new SolidBrush(Color.FromArgb(25, 34, 53));
        private readonly Brush metalBrush = new SolidBrush(Color.FromArgb(45, 57, 77));
        private readonly Brush detalleBrush = new SolidBrush(Color.FromArgb(64, 104, 135));
        private readonly Brush sueloBrush = new SolidBrush(Color.FromArgb(19, 27, 43));
        private readonly Brush pisoInteriorBrush = new SolidBrush(Color.FromArgb(22, 32, 49));
        private readonly Brush ruinaLejanaBrush = new SolidBrush(Color.FromArgb(17, 23, 42));
        private readonly Brush arquitecturaMediaBrush = new SolidBrush(Color.FromArgb(12, 18, 34));
        private readonly Brush edificioLejanoBrush = new SolidBrush(Color.FromArgb(20, 30, 48));
        private readonly Brush fachadaMediaBrush = new SolidBrush(Color.FromArgb(25, 37, 57));
        private readonly Brush fachadaOscuraBrush = new SolidBrush(Color.FromArgb(8, 14, 26));
        private readonly Brush residuoCianBrush = new SolidBrush(Color.FromArgb(65, 0, 210, 240));
        private readonly Brush residuoVioletaBrush = new SolidBrush(Color.FromArgb(55, 175, 75, 235));
        private readonly Brush residuoBlancoBrush = new SolidBrush(Color.FromArgb(82, 190, 220, 245));
        private readonly Brush residuoAzulBrush = new SolidBrush(Color.FromArgb(48, 67, 132, 255));
        private readonly LinearGradientBrush realidadBrumaBrush = new(
            new Rectangle(600, 0, 380, 520),
            Color.FromArgb(24, 24, 108, 166), Color.FromArgb(44, 105, 53, 163),
            LinearGradientMode.ForwardDiagonal);
        private readonly SolidBrush realidadFondoBrush = new(Color.FromArgb(72, 35, 68, 126));
        private readonly SolidBrush realidadEstructuraBrush = new(Color.FromArgb(116, 41, 98, 166));
        private readonly SolidBrush realidadFragmentoBrush = new(Color.FromArgb(104, 94, 74, 180));
        private readonly SolidBrush vacioRealidadBrush = new(Color.FromArgb(5, 6, 19));
        private readonly SolidBrush plataformaRealidadBrush = new(Color.FromArgb(30, 22, 42, 70));
        private readonly SolidBrush caraRealidadBrush = new(Color.FromArgb(95, 63, 78, 132));
        private readonly SolidBrush peligroRealidadBrush = new(Color.FromArgb(110, 126, 40, 204));
        private readonly SolidBrush overlayTransicionBrush = new(Color.FromArgb(0, 5, 6, 19));
        private readonly SolidBrush overlayMenuBrush = new(Color.FromArgb(206, 4, 7, 18));
        private readonly SolidBrush rellenoBotonBrush = new(Color.FromArgb(190, 13, 23, 43));
        private readonly SolidBrush rellenoBotonSeleccionadoBrush = new(Color.FromArgb(220, 25, 51, 77));
        private readonly Brush residuoCianTenueBrush = new SolidBrush(Color.FromArgb(28, 0, 210, 240));
        private readonly Brush residuoVioletaTenueBrush = new SolidBrush(Color.FromArgb(25, 175, 75, 235));
        private readonly SolidBrush filtracionCianBrush = new(Color.FromArgb(0, 0, 196, 242));
        private readonly SolidBrush filtracionVioletaBrush = new(Color.FromArgb(0, 157, 93, 241));
        private readonly Pen fragmentoCianPen = new(Color.FromArgb(82, 0, 183, 238), 1f);
        private readonly Pen fragmentoVioletaPen = new(Color.FromArgb(78, 132, 92, 224), 1f);
        private readonly Pen filtracionCianPen = new(Color.FromArgb(0, 88, 214, 255), 1.2f);
        private readonly Pen filtracionVioletaPen = new(Color.FromArgb(0, 180, 112, 255), 1.2f);
        private readonly Pen realidadCianPen = new(Color.FromArgb(150, 82, 211, 241), 1.2f);
        private readonly Pen realidadVioletaPen = new(Color.FromArgb(125, 158, 129, 242), 1f);
        private readonly Pen realidadBlancoPen = new(Color.FromArgb(120, 175, 216, 239), 0.8f);
        private readonly Pen distorsionTransicionPen = new(Color.FromArgb(0, 102, 220, 255), 1.4f);
        private readonly Pen bordePlataformaRealidadPen = new(Color.FromArgb(180, 104, 203, 255), 2f);
        private readonly Pen peligroRealidadPen = new(Color.FromArgb(180, 194, 112, 255), 1.5f);
        private readonly Pen haloGrietaMenuPen = new(Color.FromArgb(26, 0, 207, 255), 18f)
        {
            StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
        };
        private readonly Pen grietaMenuCianPen = new(Color.FromArgb(110, 0, 220, 255), 2.2f)
        {
            StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
        };
        private readonly Pen grietaMenuVioletaPen = new(Color.FromArgb(105, 183, 89, 255), 2.4f)
        {
            StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
        };
        private readonly PointF[] trazadoGrietaMenu = new PointF[8];
        private static readonly float[] particulasMenuX = { 92f, 278f, 398f, 832f, 932f, 1110f, 1190f, 860f, 330f };
        private static readonly float[] particulasMenuY = { 96f, 560f, 220f, 95f, 410f, 210f, 520f, 610f, 118f };
        private static readonly float[] particulasMenuFase = { 0.2f, 1.7f, 3.1f, 0.8f, 2.4f, 4.0f, 5.1f, 2.9f, 4.7f };
        private readonly Brush obsidianaBrush = new SolidBrush(Color.FromArgb(8, 12, 22));
        private readonly Brush armaduraBrush = new SolidBrush(Color.FromArgb(23, 31, 47));
        private readonly Brush placaBrush = new SolidBrush(Color.FromArgb(37, 48, 67));
        private readonly Brush cianBrush = new SolidBrush(Color.FromArgb(0, 225, 255));
        private readonly Brush cianLuzBrush = new SolidBrush(Color.FromArgb(135, 250, 255));
        private readonly Brush violetaBrush = new SolidBrush(Color.FromArgb(190, 85, 255));
        private readonly Brush blancoBrush = new SolidBrush(Color.FromArgb(225, 240, 250));
        private readonly Pen cianPen = new(Color.FromArgb(0, 225, 255), 2f);
        private readonly Pen violetaPen = new(Color.FromArgb(190, 85, 255), 2f);
        private readonly Pen tenuePen = new(Color.FromArgb(64, 104, 135), 1f);
        private readonly Pen grietaPen = new(Color.FromArgb(48, 77, 99), 1f);
        private readonly Pen fachadaPen = new(Color.FromArgb(54, 78, 102), 1f);
        private readonly Pen ataqueHaloPen = new(Color.FromArgb(105, 157, 93, 241), 8f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        private readonly Pen ataqueCianPen = new(Color.FromArgb(220, 102, 235, 255), 2.5f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        private readonly Pen destelloCombatePen = new(Color.FromArgb(210, 190, 245, 255), 2f);
        private readonly Pen haloVioletaGrietaPen = new(Color.FromArgb(24, 165, 70, 255), 40f)
        {
            StartCap = LineCap.Flat,
            EndCap = LineCap.Flat,
            LineJoin = LineJoin.Round
        };
        private readonly Pen haloCianGrietaPen = new(Color.FromArgb(30, 0, 195, 255), 18f)
        {
            StartCap = LineCap.Flat,
            EndCap = LineCap.Flat,
            LineJoin = LineJoin.Round
        };
        private readonly Pen bordeVioletaGrietaPen = new(Color.FromArgb(175, 178, 78, 255), 4f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        private readonly Pen bordeCianGrietaPen = new(Color.FromArgb(190, 0, 205, 255), 2.5f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        private readonly Pen nucleoGrietaPen = new(Color.FromArgb(105, 95, 175, 255), 1.25f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        private readonly Pen siluetaPen = new(Color.FromArgb(5, 8, 16), 8f)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round
        };
        private readonly Pen extremidadPen = new(Color.FromArgb(28, 38, 55), 5f)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round
        };
        private readonly Pen articulacionPen = new(Color.FromArgb(92, 73, 145), 2f)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round
        };
        private readonly Pen filoCianPen = new(Color.FromArgb(0, 225, 255), 2f)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round
        };
        private readonly Pen filoVioletaPen = new(Color.FromArgb(190, 85, 255), 2f)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round
        };
        private readonly Pen visorInteriorPen = new(Color.FromArgb(135, 250, 255), 1f)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round
        };
        private readonly Font tituloFont = new("Segoe UI", 14f, FontStyle.Bold);
        private readonly Font hudFont = new("Consolas", 9f, FontStyle.Bold);
        private readonly Font identificadorFont = new("Consolas", 9f, FontStyle.Bold);
        private readonly Font finalFont = new("Segoe UI", 28f, FontStyle.Bold);
        private readonly Font tituloMenuFont = new("Segoe UI", 48f, FontStyle.Bold);
        private readonly Font subtituloMenuFont = new("Consolas", 18f, FontStyle.Bold);
        private readonly Font opcionMenuFont = new("Consolas", 14f, FontStyle.Bold);
        private readonly Font controlesMenuFont = new("Consolas", 12f, FontStyle.Bold);

        private EstadoInterfaz estadoInterfaz = EstadoInterfaz.MenuPrincipal;
        private int seleccionMenu;
        private int seleccionPausa;
        private int seleccionResultado;
        private int lineaIntroduccion;
        private float tiempoIntroduccion;
        private int registroNarrativoVisible;
        private float tiempoRegistroVisible;
        private bool registroCiudadLeido;
        private bool registroRealidadLeido;
        private bool teclaConfirmacionPulsada;
        private bool teclaEscapePulsada;
        private bool bloquearIzquierdaHastaSoltar;
        private bool bloquearDerechaHastaSoltar;
        private bool bloquearSaltoHastaSoltar;
        private bool bloquearAtaqueHastaSoltar;
        private bool bloquearInteraccionHastaSoltar;
        private bool izquierdaPulsada;
        private bool derechaPulsada;
        private bool mirandoDerecha = true;
        private float mezclaFrontal = 1f;
        private bool saltoPulsado;
        private bool teclaAtaquePulsada;
        private bool enSuelo = true;
        private bool derrotado;
        private int integridadJugador = IntegridadMaximaJugador;
        private float invulnerabilidadRestante;
        private float ataqueActivoRestante;
        private float reutilizacionAtaqueRestante;
        private bool ataqueMirandoDerecha = true;
        private bool ataqueImpactoResuelto;
        private float jugadorX = 150f;
        private float jugadorY = SueloY - AltoJugador;
        private float velocidadY;
        private float camaraX;
        private double acumulador;
        private double tiempoAnimacion;
        private bool demoCompletada;
        private MapaActivo mapaActual;
        private bool transicionMapaEnCurso;
        private bool transicionMapaRealizada;
        private float tiempoTransicionMapa;
        private bool ecoEnZonaGrieta;
        private bool ecoEnZonaObjetivo;
        private bool ecoEnZonaRegistro;
        private bool teclaInteraccionPulsada;
        private EstadoTransicionGrieta estadoTransicionGrieta;
        private float tiempoEtapaGrieta;
        private float factorProximidadGrieta;
        private float factorSecuenciaGrieta;
        private float respuestaVisualGrieta;

        private bool PuedeMoverse => estadoInterfaz == EstadoInterfaz.Jugando &&
            !derrotado && !demoCompletada && !transicionMapaEnCurso;
        private RectangleF[] PlataformasActivas => mapaActual == MapaActivo.CiudadEnColapso
            ? plataformasCiudad : plataformasRealidadHostil;
        private Enemigo[] EnemigosActivos => mapaActual == MapaActivo.CiudadEnColapso
            ? enemigosCiudad : enemigosRealidadHostil;
        private float AnchoMapaActual => mapaActual == MapaActivo.CiudadEnColapso
            ? AnchoNivel : AnchoMapaRealidadHostil;

        private readonly PointF[] mascaraForma = new PointF[13];
        private readonly PointF[] mascaraInteriorForma = new PointF[7];
        private readonly PointF[] torsoForma = new PointF[8];
        private readonly PointF[] torsoInteriorForma = new PointF[8];
        private readonly PointF[] estelaForma = new PointF[4];
        private readonly PointF[] contornoGrieta = new PointF[22];
        private readonly PointF[] bordeIzquierdoGrieta = new PointF[11];
        private readonly PointF[] bordeDerechoGrieta = new PointF[11];
        private readonly PointF[] cavidadProfundaGrieta = new PointF[22];
        private readonly PointF[] fragmentoGrietaUno = new PointF[4];
        private readonly PointF[] fragmentoGrietaDos = new PointF[4];
        private readonly PointF[] fragmentoGrietaTres = new PointF[4];
        private readonly PointF[] fragmentoGrietaCuatro = new PointF[4];
        private readonly PointF[] fragmentoGrietaCinco = new PointF[4];
        private readonly PointF[][] fragmentosDimensionales =
        {
            new PointF[5], new PointF[5], new PointF[5], new PointF[5], new PointF[5]
        };
        private readonly PointF[][] escombrosSuspendidos =
        {
            new PointF[6], new PointF[6], new PointF[6], new PointF[6]
        };
        private readonly PointF[][] formasFiltracion =
        {
            new PointF[4], new PointF[4], new PointF[4]
        };
        private readonly GraphicsPath recorteRealidadGrieta = new();
        private readonly PointF[][] formasRealidadAlternativa =
        {
            new PointF[5], new PointF[5], new PointF[5], new PointF[5], new PointF[5]
        };
        private readonly PointF[] reflejoGrietaEdificioIzquierdo = new PointF[4];
        private readonly PointF[] reflejoGrietaEdificioDerecho = new PointF[4];
        private readonly PointF[][] fragmentosHostiles =
        {
            new PointF[5], new PointF[5], new PointF[5], new PointF[5], new PointF[5], new PointF[5]
        };
        private readonly PointF[][] columnasHostiles =
        {
            new PointF[4], new PointF[4], new PointF[4], new PointF[4], new PointF[4]
        };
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


        public GameSurface()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true);

            TabStop = true;
            BackColor = Color.FromArgb(7, 10, 22);

            temporizador = new System.Windows.Forms.Timer { Interval = 16 };
            temporizador.Tick += Temporizador_Tick;
            reloj.Start();
            temporizador.Start();
        }

        private void Temporizador_Tick(object? sender, EventArgs e)
        {
            double delta = Math.Min(reloj.Elapsed.TotalSeconds, 0.05);
            reloj.Restart();

            if (estadoInterfaz == EstadoInterfaz.Pausa)
            {
                Invalidate();
                return;
            }

            tiempoAnimacion += delta;
            if (estadoInterfaz == EstadoInterfaz.MenuPrincipal ||
                estadoInterfaz == EstadoInterfaz.Controles)
            {
                Invalidate();
                return;
            }

            if (estadoInterfaz == EstadoInterfaz.Introduccion)
            {
                tiempoIntroduccion += (float)delta;
                lineaIntroduccion = Math.Min(textoIntroduccion.Length - 1,
                    (int)(tiempoIntroduccion / DuracionLineaIntroduccion));
                if (tiempoIntroduccion >= DuracionIntroduccion)
                    IniciarJuegoTrasIntroduccion();
                Invalidate();
                return;
            }

            ActualizarCombate((float)delta);
            if (!derrotado && !transicionMapaEnCurso)
            {
                RectangleF limitesJugador = new(jugadorX, jugadorY, AnchoJugador, AltoJugador);
                if (mapaActual == MapaActivo.CiudadEnColapso)
                {
                    ActualizarInteraccionGrieta((float)delta);
                    ecoEnZonaRegistro = limitesJugador.IntersectsWith(zonaRegistroCiudad);
                    ecoEnZonaObjetivo = false;
                }
                else
                {
                    ecoEnZonaObjetivo = limitesJugador.IntersectsWith(objetivoFinalRealidad);
                    ecoEnZonaRegistro = limitesJugador.IntersectsWith(zonaRegistroRealidad);
                }

                if (tiempoRegistroVisible > 0f)
                {
                    tiempoRegistroVisible = Math.Max(0f, tiempoRegistroVisible - (float)delta);
                    if (tiempoRegistroVisible == 0f)
                        registroNarrativoVisible = 0;
                }
            }

            ActualizarTransicionMapa((float)delta);

            float velocidadTransicion = Math.Min(1f, (float)delta * 9f);
            float objetivoFrontal = enSuelo && izquierdaPulsada == derechaPulsada ? 1f : 0f;
            mezclaFrontal += (objetivoFrontal - mezclaFrontal) * velocidadTransicion;

            acumulador += delta;

            while (acumulador >= PasoFijo)
            {
                ActualizarFisica(PasoFijo);
                acumulador -= PasoFijo;
            }

            ActualizarEnemigos((float)delta);

            Invalidate();
        }

    }
}
