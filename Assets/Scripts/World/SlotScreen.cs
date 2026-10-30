using System.Collections;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// Video slot machine screen (GDD 3.31): the machine's screen texture is the backdrop and the 5 x 3 symbol grid is drawn into a
    /// RenderTexture on top of it, so the columns can scroll and stop on a result that matches the host's roll.
    /// Symbols come from Resources/Hotel/SlotSymbols/&lt;name&gt;_symbols (3 x 3 sheet, transparent background): 0-6 normal, 7 WILD, 8 SCATTER.
    /// A win shows a line of matching symbols (WILD counts) from the left on one row and blinks it; a loss shows no line.
    /// </summary>
    public class SlotScreen : MonoBehaviour
    {
        public const int Cols = 5, Rows = 3, Wild = 7;
        const int Size = 1024;
        const float FillInset = 0.03f, SymInset = 0.07f, SpinSpeed = 16f, Ease = 0.45f;

        // Grid placement in screen-texture space (0..1, origin top-left), measured from the screen art: equal columns, the 4 row lines as
        // measured (the art is not perfectly even), and the flat colour of an empty cell.
        struct Layout { public string sheet; public float x0, px; public float[] y; public Color32 fill; }
        static Layout LayoutFor(SlotMachineId id)
        {
            switch (id)
            {
                case SlotMachineId.DoubleBarrel: return new Layout { sheet = "double_barrel", x0 = 0.1045f, px = 0.1575f, y = new[] { 0.2421f, 0.4350f, 0.6289f, 0.8248f }, fill = new Color32(2, 40, 9, 255) };
                case SlotMachineId.LuckyShot: return new Layout { sheet = "lucky_shot", x0 = 0.1110f, px = 0.1556f, y = new[] { 0.2352f, 0.4341f, 0.6368f, 0.8346f }, fill = new Color32(222, 170, 73, 255) };
                default: return new Layout { sheet = "parts", x0 = 0.1130f, px = 0.1557f, y = new[] { 0.2200f, 0.4301f, 0.6220f, 0.8169f }, fill = new Color32(119, 106, 99, 255) };
            }
        }

        static readonly Color Identity = new Color(0.5f, 0.5f, 0.5f, 0.5f);   // Graphics.DrawTexture: (0.5,0.5,0.5,0.5) leaves the texture unchanged

        Layout lay; Renderer target; Texture bg; Texture2D sheet, fillTex, hiTex; RenderTexture rt; MaterialPropertyBlock mpb;
        readonly int[,] grid = new int[Cols, Rows];
        public bool Ready { get; private set; }

        public void Init(SlotMachineId id, Renderer screen)
        {
            lay = LayoutFor(id); target = screen;
            var mat = screen != null ? screen.sharedMaterial : null;
            bg = mat != null && mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
            sheet = Resources.Load<Texture2D>("Hotel/SlotSymbols/" + lay.sheet + "_symbols");
            if (bg == null || sheet == null) { Debug.LogWarning("SlotScreen: missing screen or symbol texture for " + id + "; the screen keeps its painted look."); return; }
            rt = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "SlotScreen_" + id, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            rt.Create();
            fillTex = Solid(lay.fill); hiTex = Solid(new Color32(255, 225, 100, 255));
            MakeResult(grid, null, false, (int)id * 977 + 13);   // idle: a random grid without a winning line
            Frame(null, null, 0, null, 0f);
            mpb = new MaterialPropertyBlock(); target.GetPropertyBlock(mpb);
            mpb.SetTexture("_BaseMap", rt); mpb.SetTexture("_MainTex", rt); mpb.SetTexture("_EmissionMap", rt);
            target.SetPropertyBlock(mpb);
            Ready = true;
        }

        IEnumerator Start()
        {
            if (!Ready) yield break;
            yield return new WaitForEndOfFrame();
            Frame(null, null, 0, null, 0f);   // draw once more at a safe point of the frame
        }

        void OnDestroy()
        {
            if (rt != null) { rt.Release(); Destroy(rt); }
            if (fillTex != null) Destroy(fillTex);
            if (hiTex != null) Destroy(hiTex);
        }

        static Texture2D Solid(Color32 c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false, false) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c); t.Apply(); return t;
        }

#if UNITY_EDITOR
        /// <summary>Editor test: write the current screen image to a PNG.</summary>
        public void DebugDump(string path)
        {
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(Size, Size, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Size, Size), 0, 0); t.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(path, t.EncodeToPNG()); Destroy(t);
        }
        public void DebugResult(bool win, byte seed) { MakeResult(grid, win ? new bool[Cols, Rows] : null, win, seed); Frame(null, null, 0, null, 0f); }
#endif

        // ---------------- drawing ----------------

        static int SymAt(int col, int m, int seed)
        {
            unchecked
            {
                uint h = (uint)(m * 73856093) ^ (uint)(col * 19349663) ^ (uint)(seed * 83492791 + 12345);
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
                return (int)(h % 9u);
            }
        }

        /// <summary>Vertical position (0..1 of the screen) of a row coordinate; rows outside the grid continue at the nearest row's height.</summary>
        float YPos(float row)
        {
            var y = lay.y;
            if (row < 0f) return y[0] + row * (y[1] - y[0]);
            if (row >= Rows) return y[Rows] + (row - Rows) * (y[Rows] - y[Rows - 1]);
            int i = Mathf.FloorToInt(row);
            return y[i] + (row - i) * (y[i + 1] - y[i]);
        }

        Rect CellRect(int c, float row, float inset)
        {
            float cw = lay.px * Size, gx = lay.x0 * Size;
            float y = YPos(row) * Size, h = (YPos(row + 1f) - YPos(row)) * Size;
            return new Rect(gx + c * cw + cw * inset, y + h * inset, cw * (1f - 2f * inset), h * (1f - 2f * inset));
        }

        void DrawSym(int c, float row, int sym)
        {
            var src = new Rect((sym % 3) / 3f, 1f - (sym / 3 + 1) / 3f, 1f / 3f, 1f / 3f);
            Graphics.DrawTexture(CellRect(c, row, SymInset), sheet, src, 0, 0, 0, 0, Identity);
        }

        /// <summary>One image: backdrop, flat cells, symbols (static, or scrolling when s is given), then the backdrop again above and below the grid.</summary>
        void Frame(float[] s, int[] K, int seed, bool[,] hi, float hiAlpha)
        {
            if (rt == null) return;
            var prev = RenderTexture.active; RenderTexture.active = rt;
            GL.PushMatrix(); GL.LoadPixelMatrix(0, Size, Size, 0);
            Graphics.DrawTexture(new Rect(0, 0, Size, Size), bg, new Rect(0, 0, 1, 1), 0, 0, 0, 0, Identity);
            for (int c = 0; c < Cols; c++)
                for (int r = 0; r < Rows; r++)
                    Graphics.DrawTexture(CellRect(c, r, FillInset), fillTex, new Rect(0, 0, 1, 1), 0, 0, 0, 0, Identity);
            for (int c = 0; c < Cols; c++)
            {
                if (s == null) { for (int r = 0; r < Rows; r++) DrawSym(c, r, grid[c, r]); continue; }
                int f = Mathf.FloorToInt(s[c]);
                for (int m = f - 3; m <= f + 1; m++)
                {
                    float row = s[c] - m;
                    if (row < -1f || row > 3f) continue;
                    int sym = m == K[c] ? grid[c, 0] : m == K[c] - 1 ? grid[c, 1] : m == K[c] - 2 ? grid[c, 2] : SymAt(c, m, seed);
                    DrawSym(c, row, sym);
                }
            }
            // the grid is a window: restore the art above and below it
            float topH = lay.y[0] * Size + 3f, botY = lay.y[Rows] * Size - 3f;
            Graphics.DrawTexture(new Rect(0, 0, Size, topH), bg, new Rect(0, 1f - topH / Size, 1, topH / Size), 0, 0, 0, 0, Identity);
            Graphics.DrawTexture(new Rect(0, botY, Size, Size - botY), bg, new Rect(0, 0, 1, 1f - botY / Size), 0, 0, 0, 0, Identity);
            if (hi != null && hiAlpha > 0f)
                for (int c = 0; c < Cols; c++)
                    for (int r = 0; r < Rows; r++)
                        if (hi[c, r]) Graphics.DrawTexture(CellRect(c, r, FillInset), hiTex, new Rect(0, 0, 1, 1), 0, 0, 0, 0, new Color(0.5f, 0.5f, 0.5f, 0.5f * 0.55f * hiAlpha));
            GL.PopMatrix(); RenderTexture.active = prev;
        }

        // ---------------- result grid ----------------

        static int LeadLen(int[,] g, int row)
        {
            int target = -1, n = 0;
            for (int c = 0; c < Cols; c++)
            {
                int s = g[c, row];
                if (s == Wild) { n++; continue; }
                if (target < 0) target = s;
                if (s == target) n++; else break;
            }
            return n;
        }

        /// <summary>Fill the grid so it agrees with the host's roll. A win: one row with 3-5 matching symbols from the left; a loss: no row has 3 in a row.</summary>
        static void MakeResult(int[,] g, bool[,] hi, bool win, int seed)
        {
            var rng = new System.Random(seed * 7919 + 17);
            for (int c = 0; c < Cols; c++) for (int r = 0; r < Rows; r++) { g[c, r] = rng.Next(0, 7); if (hi != null) hi[c, r] = false; }
            int winRow = win ? (rng.NextDouble() < 0.6 ? 1 : rng.Next(0, 3)) : -1;
            for (int r = 0; r < Rows; r++)
                if (r != winRow) { int guard = 0; while (LeadLen(g, r) >= 3 && guard++ < 20) g[2, r] = rng.Next(0, 7); }
            if (!win) return;
            int sym = rng.Next(0, 7);
            int len = 3 + (rng.NextDouble() < 0.28 ? 1 : 0) + (rng.NextDouble() < 0.08 ? 1 : 0);
            for (int c = 0; c < len; c++) { g[c, winRow] = sym; if (hi != null) hi[c, winRow] = true; }
            if (rng.NextDouble() < 0.5) g[rng.Next(1, len), winRow] = Wild;   // a wild inside the line
            if (len < Cols) { int guard = 0; while ((g[len, winRow] == sym || g[len, winRow] == Wild) && guard++ < 20) g[len, winRow] = rng.Next(0, 7); }
        }

        // ---------------- the pull ----------------

        public IEnumerator Spin(bool win, byte seed, float total, System.Action<int> columnStopped = null, System.Action reelsStopped = null)
        {
            var done = new bool[Cols];
            var hi = new bool[Cols, Rows];
            MakeResult(grid, hi, win, seed);          // the final grid replaces the idle one; the strip lands on it
            var stop = new float[Cols]; var tE = new float[Cols]; var K = new int[Cols]; var s = new float[Cols];
            for (int c = 0; c < Cols; c++)
            {
                stop[c] = total * (0.45f + 0.12f * c);
                tE[c] = Mathf.Max(0.05f, stop[c] - Ease);
                float e = stop[c] - tE[c];
                K[c] = Mathf.RoundToInt(SpinSpeed * tE[c] + SpinSpeed * e * 0.5f);
            }
            float t = 0f;
            while (t < stop[Cols - 1])
            {
                yield return new WaitForEndOfFrame();
                t += Time.deltaTime;
                for (int c = 0; c < Cols; c++)
                {
                    if (t >= stop[c]) s[c] = K[c];
                    else if (t <= tE[c]) s[c] = SpinSpeed * t;
                    else
                    {
                        float tau = t - tE[c], e = stop[c] - tE[c], d = K[c] - SpinSpeed * tE[c], v0 = 2f * d / e;
                        s[c] = SpinSpeed * tE[c] + v0 * tau - v0 / (2f * e) * tau * tau;
                    }
                }
                for (int c = 0; c < Cols; c++) if (!done[c] && t >= stop[c]) { done[c] = true; columnStopped?.Invoke(c); }
                Frame(s, K, seed, null, 0f);
            }
            for (int c = 0; c < Cols; c++) if (!done[c]) { done[c] = true; columnStopped?.Invoke(c); }
            reelsStopped?.Invoke();
            yield return new WaitForEndOfFrame();
            Frame(null, null, 0, hi, 0f);
            if (win)
                for (int b = 0; b < 6; b++)
                {
                    Frame(null, null, 0, hi, b % 2 == 0 ? 1f : 0f);
                    yield return new WaitForSeconds(0.14f);
                    yield return new WaitForEndOfFrame();
                }
            Frame(null, null, 0, null, 0f);
        }
    }
}
