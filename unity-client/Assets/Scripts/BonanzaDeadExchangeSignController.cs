using System;
using System.Collections;
using UnityEngine;
using MyVirtualCommunity.Client.Api;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Renders the permanently unpowered, sun-weathered horizontal exchange-rate board
    /// hanging beneath Grupo Billemex's live LED sign at the closed "Cambios Bonanza" facade.
    ///
    /// Visual &amp; Narrative Invariants:
    /// 1. Strictly UNPOWERED (ZERO emission, ZERO PointLights): mimics frozen mechanical flip-vanes /
    ///    sun-faded dead 7-segment display under dusty smoked glass — blends silently into the street
    ///    and is legible only when a passerby steps close and looks up.
    /// 2. Displays the authoritative 6-digit code from World Core (`GET /api/world/bonanza-sign`)
    ///    disguised in Banxico FIX 4-decimal format (`USD 14.1347` by default), ready for future
    ///    automatic periodic rotation without touching the scene geometry.
    /// </summary>
    public class BonanzaDeadExchangeSignController : MonoBehaviour
    {
        public const string DefaultCode = "141347";
        public const string DefaultFormattedRate = "14.1347";

        [Header("Face Renderers (Double-Sided Unpowered Board)")]
        public Renderer[] faceRenderers = new Renderer[0];

        [Header("Base Material Template (Non-Emissive URP/Lit)")]
        public Material baseUnlitBoardMaterial;

        [Header("Synchronization")]
        [SerializeField] private float pollIntervalSeconds = 30.0f;

        private Texture2D _boardTexture;
        private Material _runtimeMaterial;
        private ApiClient _apiClient;
        private Coroutine _pollCoroutine;

        private string _currentCode = DefaultCode;
        private string _currentFormattedRate = DefaultFormattedRate;
        private string _currentCurrency = "USD";

        public string CurrentCode => _currentCode;
        public string CurrentFormattedRate => _currentFormattedRate;

        private const int TexWidth = 512;
        private const int TexHeight = 192;

        // Standard 7-segment bitmasks: bit0=top(A), bit1=TR(B), bit2=BR(C), bit3=bot(D), bit4=BL(E), bit5=TL(F), bit6=mid(G)
        private static readonly int[] DigitSegments =
        {
            0b0111111, // 0
            0b0000110, // 1
            0b1011011, // 2
            0b1001111, // 3
            0b1100110, // 4
            0b1101101, // 5
            0b1111101, // 6
            0b0000111, // 7
            0b1111111, // 8
            0b1101111  // 9
        };

        // Compact 5x7 pixel font for weathered matte header text ("USD" / "T.C. FIX")
        private static readonly string[] FontU = { "10001", "10001", "10001", "10001", "10001", "10001", "01110" };
        private static readonly string[] FontS = { "01111", "10000", "10000", "01110", "00001", "00001", "11110" };
        private static readonly string[] FontD = { "11110", "10001", "10001", "10001", "10001", "10001", "11110" };
        private static readonly string[] FontT = { "11111", "00100", "00100", "00100", "00100", "00100", "00100" };
        private static readonly string[] FontI = { "01110", "00100", "00100", "00100", "00100", "00100", "01110" };
        private static readonly string[] FontP = { "11110", "10001", "10001", "11110", "10000", "10000", "10000" };
        private static readonly string[] FontO = { "01110", "10001", "10001", "10001", "10001", "10001", "01110" };
        private static readonly string[] FontC = { "01111", "10000", "10000", "10000", "10000", "10000", "01111" };
        private static readonly string[] FontA = { "01110", "10001", "10001", "11111", "10001", "10001", "10001" };
        private static readonly string[] FontM = { "10001", "11011", "10101", "10101", "10001", "10001", "10001" };
        private static readonly string[] FontB = { "11110", "10001", "10001", "11110", "10001", "10001", "11110" };
        private static readonly string[] FontE = { "11111", "10000", "10000", "11110", "10000", "10000", "11111" };

        private void Awake()
        {
            if (Application.isPlaying)
            {
                EnsureDisplayInitialized();
                RedrawBoardTexture(_currentFormattedRate, _currentCurrency);
            }
        }

        private void OnEnable()
        {
            if (Application.isPlaying)
            {
                EnsureDisplayInitialized();
                RedrawBoardTexture(_currentFormattedRate, _currentCurrency);
                if (_pollCoroutine == null)
                {
                    _pollCoroutine = StartCoroutine(PollAuthoritativeSignRoutine());
                }
            }
        }

        private void OnDisable()
        {
            if (_pollCoroutine != null)
            {
                StopCoroutine(_pollCoroutine);
                _pollCoroutine = null;
            }
        }

        private void OnDestroy()
        {
            if (_boardTexture != null)
            {
                if (Application.isPlaying) Destroy(_boardTexture);
                else DestroyImmediate(_boardTexture);
                _boardTexture = null;
            }
            if (_runtimeMaterial != null)
            {
                if (Application.isPlaying) Destroy(_runtimeMaterial);
                else DestroyImmediate(_runtimeMaterial);
                _runtimeMaterial = null;
            }
        }

        /// <summary>
        /// Updates the unpowered board digits cleanly (called by backend sync or tests).
        /// </summary>
        public void ApplySignValue(string sixDigitCode, string formattedRate = null, string currency = "USD")
        {
            string cleanCode = (!string.IsNullOrEmpty(sixDigitCode) && sixDigitCode.Length == 6)
                ? sixDigitCode
                : DefaultCode;
            string rate = !string.IsNullOrEmpty(formattedRate)
                ? formattedRate
                : $"{cleanCode.Substring(0, 2)}.{cleanCode.Substring(2, 4)}";
            string curr = string.IsNullOrEmpty(currency) ? "USD" : currency.Trim().ToUpperInvariant();

            if (string.Equals(_currentFormattedRate, rate, StringComparison.Ordinal) &&
                string.Equals(_currentCurrency, curr, StringComparison.Ordinal) &&
                _boardTexture != null)
            {
                return;
            }

            _currentCode = cleanCode;
            _currentFormattedRate = rate;
            _currentCurrency = curr;

            EnsureDisplayInitialized();
            RedrawBoardTexture(_currentFormattedRate, _currentCurrency);
        }

        private IEnumerator PollAuthoritativeSignRoutine()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            while (enabled)
            {
                if (_apiClient == null)
                {
                    _apiClient = FindAnyObjectByType<ApiClient>();
                }
                if (_apiClient != null)
                {
                    bool done = false;
                    _apiClient.GetBonanzaSign(
                        res =>
                        {
                            if (res != null && res.success && res.sign != null && !string.IsNullOrEmpty(res.sign.code))
                            {
                                ApplySignValue(res.sign.code, res.sign.formattedExchangeRate, res.sign.currencyLabel);
                            }
                            done = true;
                        },
                        _ => { done = true; });

                    float waited = 0f;
                    while (!done && waited < 4.0f)
                    {
                        waited += Time.unscaledDeltaTime;
                        yield return null;
                    }
                }
                yield return new WaitForSecondsRealtime(Mathf.Max(5.0f, pollIntervalSeconds));
            }
        }

        private void EnsureDisplayInitialized()
        {
            if (_boardTexture == null)
            {
                _boardTexture = new Texture2D(TexWidth, TexHeight, TextureFormat.RGBA32, false)
                {
                    name = "Tex_Bonanza_DeadExchangeSign",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
            }

            if (_runtimeMaterial == null)
            {
                Material src = baseUnlitBoardMaterial ?? Resources.Load<Material>("Materials/URP_Lit_Template");
                if (src != null)
                {
                    _runtimeMaterial = new Material(src);
                }
                else
                {
                    Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    _runtimeMaterial = new Material(s);
                }
                _runtimeMaterial.name = "Mat_Bonanza_DeadExchangeSign_Runtime";
                if (_runtimeMaterial.HasProperty("_BaseColor")) _runtimeMaterial.SetColor("_BaseColor", Color.white);
                if (_runtimeMaterial.HasProperty("_Color")) _runtimeMaterial.SetColor("_Color", Color.white);
                if (_runtimeMaterial.HasProperty("_Smoothness")) _runtimeMaterial.SetFloat("_Smoothness", 0.36f);
                if (_runtimeMaterial.HasProperty("_Metallic")) _runtimeMaterial.SetFloat("_Metallic", 0.06f);
                // Strictly UNPOWERED: zero emission!
                _runtimeMaterial.DisableKeyword("_EMISSION");
                if (_runtimeMaterial.HasProperty("_EmissionColor"))
                {
                    _runtimeMaterial.SetColor("_EmissionColor", Color.black);
                }
                _runtimeMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            if (_runtimeMaterial.HasProperty("_BaseMap")) _runtimeMaterial.SetTexture("_BaseMap", _boardTexture);
            if (_runtimeMaterial.HasProperty("_MainTex")) _runtimeMaterial.SetTexture("_MainTex", _boardTexture);

            if (faceRenderers != null)
            {
                for (int i = 0; i < faceRenderers.Length; i++)
                {
                    if (faceRenderers[i] != null)
                    {
                        faceRenderers[i].sharedMaterial = _runtimeMaterial;
                    }
                }
            }
        }

        /// <summary>
        /// Generates the weathered, strictly unpowered 512x192 board texture for a given rate and currency.
        /// Used both at runtime when polling World Core and in Editor builders to bake the default static asset.
        /// </summary>
        public static Texture2D GenerateBoardTextureAsset(string formattedRate, string currency = "USD")
        {
            var tex = new Texture2D(TexWidth, TexHeight, TextureFormat.RGBA32, false)
            {
                name = "Tex_Bonanza_DeadExchangeSign",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color32[] pixels = BuildBoardPixels(formattedRate, currency);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private void RedrawBoardTexture(string formattedRate, string currency)
        {
            if (_boardTexture == null) return;
            Color32[] pixels = BuildBoardPixels(formattedRate, currency);
            _boardTexture.SetPixels32(pixels);
            _boardTexture.Apply(false, false);
        }

        private static Color32[] BuildBoardPixels(string formattedRate, string currency)
        {
            Color32[] pixels = new Color32[TexWidth * TexHeight];

            // 1. Weathered dark smoked-acrylic panel background with subtle dust & horizontal matrix lines (completely unlit)
            for (int y = 0; y < TexHeight; y++)
            {
                float vy = (float)y / TexHeight;
                float edgeVignette = 1.0f - 0.16f * Mathf.Pow((vy - 0.5f) * 2f, 2f);
                int rowMod = (y % 4 == 0) ? 2 : 0;
                for (int x = 0; x < TexWidth; x++)
                {
                    float vx = (float)x / TexWidth;
                    float hVig = 1.0f - 0.14f * Mathf.Pow((vx - 0.5f) * 2f, 2f);
                    // Deterministic fine dust grain
                    uint hash = (uint)(x * 374761393 + y * 668265263);
                    hash = (hash ^ (hash >> 13)) * 1274126177u;
                    int dust = (int)(hash & 7u) - 3;

                    float shade = edgeVignette * hVig;
                    byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(22 * shade) + rowMod + dust, 10, 38);
                    byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(21 * shade) + rowMod + dust, 10, 36);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(22 * shade) + rowMod + dust, 10, 38);
                    pixels[y * TexWidth + x] = new Color32(r, g, b, 255);
                }
            }

            // Inner worn dark bezel hairline
            Color32 innerFrameCol = new Color32(44, 42, 40, 255);
            FillRect(pixels, 8, 8, TexWidth - 16, 3, innerFrameCol);
            FillRect(pixels, 8, TexHeight - 11, TexWidth - 16, 3, innerFrameCol);
            FillRect(pixels, 8, 8, 3, TexHeight - 16, innerFrameCol);
            FillRect(pixels, TexWidth - 11, 8, 3, TexHeight - 16, innerFrameCol);

            // Subtle faded header strip ("TIPO DE CAMBIO" on left, "USD" on right — dusty matte off-white, zero glow)
            Color32 headerCol = new Color32(84, 80, 74, 255);
            DrawLabel(pixels, "TIPO DE CAMBIO", 24, TexHeight - 36, 3, headerCol);
            DrawLabel(pixels, string.IsNullOrEmpty(currency) ? "USD" : currency, TexWidth - 96, TexHeight - 36, 3, headerCol);

            // Subtle divider line below header
            FillRect(pixels, 20, TexHeight - 48, TexWidth - 40, 2, new Color32(38, 36, 35, 255));

            // 2. Draw frozen unpowered 7-segment digits ("14.1347"):
            //    - Dead/inactive segment slots in very faint dark-gray (29,28,30)
            //    - Active frozen reflective flip-segments in sun-faded dusty warm-amber/cream (120,112,96) — ZERO glow!
            Color32 inactiveSeg = new Color32(29, 28, 30, 255);
            Color32 frozenSeg = new Color32(120, 112, 96, 255);

            string cleanRate = string.IsNullOrEmpty(formattedRate) ? DefaultFormattedRate : formattedRate;
            int digitW = 54;
            int digitH = 98;
            int segThick = 10;
            int digitGap = 18;
            int dotW = 16;

            int cursorX = 34;
            int baseY = 24;

            for (int i = 0; i < cleanRate.Length; i++)
            {
                char ch = cleanRate[i];
                if (ch == '.')
                {
                    // Decimal point resting solidly at baseline
                    FillRect(pixels, cursorX + 2, baseY + 2, 11, 11, frozenSeg);
                    cursorX += dotW + 10;
                }
                else if (ch >= '0' && ch <= '9')
                {
                    int val = ch - '0';
                    DrawSevenSegmentDigit(pixels, cursorX, baseY, digitW, digitH, segThick, DigitSegments[val], frozenSeg, inactiveSeg);
                    cursorX += digitW + digitGap;
                }
            }

            return pixels;
        }

        private static void DrawSevenSegmentDigit(
            Color32[] pixels,
            int x,
            int y,
            int w,
            int h,
            int t,
            int mask,
            Color32 onCol,
            Color32 offCol)
        {
            int halfH = h / 2;
            int inset = 3;

            // A: top horizontal
            FillRect(pixels, x + t, y + h - t, w - 2 * t, t, (mask & (1 << 0)) != 0 ? onCol : offCol);
            // B: top-right vertical
            FillRect(pixels, x + w - t, y + halfH + inset, t, halfH - t - inset, (mask & (1 << 1)) != 0 ? onCol : offCol);
            // C: bottom-right vertical
            FillRect(pixels, x + w - t, y + t, t, halfH - t - inset, (mask & (1 << 2)) != 0 ? onCol : offCol);
            // D: bottom horizontal
            FillRect(pixels, x + t, y, w - 2 * t, t, (mask & (1 << 3)) != 0 ? onCol : offCol);
            // E: bottom-left vertical
            FillRect(pixels, x, y + t, t, halfH - t - inset, (mask & (1 << 4)) != 0 ? onCol : offCol);
            // F: top-left vertical
            FillRect(pixels, x, y + halfH + inset, t, halfH - t - inset, (mask & (1 << 5)) != 0 ? onCol : offCol);
            // G: middle horizontal
            FillRect(pixels, x + t, y + halfH - t / 2, w - 2 * t, t, (mask & (1 << 6)) != 0 ? onCol : offCol);
        }

        private static void DrawLabel(Color32[] pixels, string text, int startX, int startY, int scale, Color32 col)
        {
            int cx = startX;
            for (int i = 0; i < text.Length; i++)
            {
                char c = char.ToUpperInvariant(text[i]);
                if (c == ' ')
                {
                    cx += 4 * scale;
                    continue;
                }
                string[] glyph = GetGlyph(c);
                if (glyph != null)
                {
                    for (int row = 0; row < glyph.Length; row++)
                    {
                        string line = glyph[row];
                        for (int colIdx = 0; colIdx < line.Length; colIdx++)
                        {
                            if (line[colIdx] == '1')
                            {
                                FillRect(pixels, cx + colIdx * scale, startY + (glyph.Length - 1 - row) * scale, scale, scale, col);
                            }
                        }
                    }
                    cx += 6 * scale;
                }
            }
        }

        private static string[] GetGlyph(char c)
        {
            switch (c)
            {
                case 'U': return FontU;
                case 'S': return FontS;
                case 'D': return FontD;
                case 'T': return FontT;
                case 'I': return FontI;
                case 'P': return FontP;
                case 'O': return FontO;
                case 'C': return FontC;
                case 'A': return FontA;
                case 'M': return FontM;
                case 'B': return FontB;
                case 'E': return FontE;
                default: return null;
            }
        }

        private static void FillRect(Color32[] pixels, int x0, int y0, int w, int h, Color32 col)
        {
            int xMin = Mathf.Clamp(x0, 0, TexWidth);
            int xMax = Mathf.Clamp(x0 + w, 0, TexWidth);
            int yMin = Mathf.Clamp(y0, 0, TexHeight);
            int yMax = Mathf.Clamp(y0 + h, 0, TexHeight);
            for (int y = yMin; y < yMax; y++)
            {
                int rowOff = y * TexWidth;
                for (int x = xMin; x < xMax; x++)
                {
                    pixels[rowOff + x] = col;
                }
            }
        }
    }
}
