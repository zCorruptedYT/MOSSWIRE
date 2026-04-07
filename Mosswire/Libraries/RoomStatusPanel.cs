using Mosswire.Stuff;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mosswire.Libraries;

/// <summary>
/// Room HUD: G toggles visibility; drag anywhere on the panel to move. Rounded corners via procedural mask textures.
/// Title + separator on the same dark fill (no separate gray header bar).
/// </summary>
public class RoomStatusPanel : MonoBehaviour
{
    /// <summary>When true, the room row shows HIDDEN instead of the real code (toggled by right stick click in Main).</summary>
    public static bool HideRoomCode { get; set; }

    private Texture2D? _pixel;
    private Texture2D? _maskOuter;
    private Texture2D? _maskInner;
    private int _ow, _oh, _orad;
    private int _iw, _ih, _irad;

    private GUIStyle? _titleStyle;
    private GUIStyle? _labelStyle;
    private GUIStyle? _valueStyle;
    private int _styleScreenH;

    private bool _visible = true;
    private float _panelX = -1f;
    private float _panelY = -1f;
    private bool _dragging;
    private Vector2 _dragGrabOffset;

    private static readonly Color ShadowTint = new(0f, 0f, 0f, 0.42f);
    private static readonly Color Rim = new(0.26f, 0.26f, 0.29f);
    private static readonly Color BodyFill = new(0.13f, 0.13f, 0.15f);
    private static readonly Color SeparatorLine = new(0.38f, 0.38f, 0.42f, 0.55f);
    private static readonly Color TitleText = new(0.96f, 0.96f, 0.98f);
    private static readonly Color LabelText = new(0.68f, 0.68f, 0.72f);
    private static readonly Color ValueText = new(0.94f, 0.94f, 0.96f);

    private const float RadiusFraction = 0.2f;
    private const float ShadowOffset = 3f;

    /// <summary>Horizontal inset from screen edges (stream / TikTok-style framing).</summary>
    private static float StreamSideInset =>
        Mathf.Max(20f, Screen.width * 0.075f);

    private void Awake()
    {
        _pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _pixel.SetPixel(0, 0, Color.white);
        _pixel.Apply();
    }

    private void OnDestroy()
    {
        if (_pixel != null)
            Destroy(_pixel);
        if (_maskOuter != null)
            Destroy(_maskOuter);
        if (_maskInner != null)
            Destroy(_maskInner);
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.gKey.wasPressedThisFrame)
            _visible = !_visible;
    }

    private static float RoundedRectAlpha(float px, float py, float w, float h, float r)
    {
        var half = new Vector2(w * 0.5f, h * 0.5f);
        var p = new Vector2(px, py) - half;
        float rClamped = Mathf.Min(r, Mathf.Min(half.x, half.y));
        var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (half - Vector2.one * rClamped);
        float qxm = Mathf.Max(q.x, 0f);
        float qym = Mathf.Max(q.y, 0f);
        float d = Mathf.Min(Mathf.Max(q.x, q.y), 0f) + Mathf.Sqrt(qxm * qxm + qym * qym) - rClamped;
        return Mathf.Clamp01(0.55f - d * 1.15f);
    }

    private static Texture2D BuildRoundedMask(int w, int h, int r)
    {
        w = Mathf.Max(w, 4);
        h = Mathf.Max(h, 4);
        r = Mathf.Clamp(r, 1, Mathf.Min(w, h) / 2);

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };

        var pixels = new Color32[w * h];
        int idx = 0;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float a = RoundedRectAlpha(x + 0.5f, y + 0.5f, w, h, r);
                pixels[idx++] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false);
        return tex;
    }

    private Texture2D EnsureMask(
        ref Texture2D? tex,
        ref int cw,
        ref int ch,
        ref int cr,
        int w,
        int h,
        int r)
    {
        w = Mathf.Max(w, 4);
        h = Mathf.Max(h, 4);
        r = Mathf.Clamp(r, 1, Mathf.Min(w, h) / 2);
        if (tex != null && cw == w && ch == h && cr == r)
            return tex;

        if (tex != null)
        {
            Destroy(tex);
            tex = null;
        }

        tex = BuildRoundedMask(w, h, r);
        cw = w;
        ch = h;
        cr = r;
        return tex;
    }

    private void DrawRounded(Rect r, Texture2D mask, Color c)
    {
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, mask, ScaleMode.StretchToFill, true);
        GUI.color = prev;
    }

    private void DrawRectSolid(Rect r, Color c)
    {
        if (_pixel == null)
            return;
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, _pixel);
        GUI.color = prev;
    }

    private void EnsureStyles()
    {
        if (_pixel == null)
            return;

        if (_styleScreenH == Screen.height && _labelStyle != null)
            return;

        _styleScreenH = Screen.height;

        int titleSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.0125f), 11, 15);
        int rowLabelSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.011f), 10, 12);
        int rowValueSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.0115f), 10, 13);

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = titleSize,
            padding = new RectOffset(4, 4, 4, 4)
        };
        _titleStyle.normal.textColor = TitleText;

        _labelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Bold,
            fontSize = rowLabelSize,
            padding = new RectOffset(0, 0, 3, 3)
        };
        _labelStyle.normal.textColor = LabelText;

        _valueStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleRight,
            fontStyle = FontStyle.Bold,
            fontSize = rowValueSize,
            padding = new RectOffset(0, 0, 3, 3)
        };
        _valueStyle.normal.textColor = ValueText;
    }

    private void HandleDrag(Rect dragArea, float panelW, float totalH, float sideInset)
    {
        float xMin = sideInset;
        float xMax = Mathf.Max(xMin, Screen.width - panelW - sideInset);
        var e = Event.current;
        if (e.type == EventType.MouseDown && e.button == 0 && dragArea.Contains(e.mousePosition))
        {
            _dragging = true;
            _dragGrabOffset = e.mousePosition - new Vector2(_panelX, _panelY);
            e.Use();
        }
        else if (e.type == EventType.MouseDrag && _dragging && e.button == 0)
        {
            _panelX = e.mousePosition.x - _dragGrabOffset.x;
            _panelY = e.mousePosition.y - _dragGrabOffset.y;
            _panelX = Mathf.Clamp(_panelX, xMin, xMax);
            _panelY = Mathf.Clamp(_panelY, 0f, Mathf.Max(0f, Screen.height - totalH));
            e.Use();
        }
        else if (e.type == EventType.MouseUp && e.button == 0)
            _dragging = false;
    }

    private void OnGUI()
    {
        if (!_visible)
            return;

        EnsureStyles();
        if (_pixel == null || _titleStyle == null || _labelStyle == null || _valueStyle == null)
            return;

        float inset = StreamSideInset;
        float maxW = Mathf.Max(120f, Screen.width - 2f * inset);
        float panelW = Mathf.Clamp(Screen.width * 0.62f, 160f, Mathf.Min(300f, maxW));
        float headerH = Mathf.Clamp(Screen.height * 0.03f, 24f, 32f);
        float rowsH = Mathf.Clamp(Screen.height * 0.062f, 44f, 58f);
        float pad = 12f;
        float totalH = headerH + rowsH + 18f;

        if (_panelX < 0f)
        {
            _panelX = (Screen.width - panelW) * 0.5f;
            _panelY = 12f;
        }

        float xMin = inset;
        float xMax = Mathf.Max(xMin, Screen.width - panelW - inset);
        _panelX = Mathf.Clamp(_panelX, xMin, xMax);

        var outer = new Rect(_panelX, _panelY, panelW, totalH);
        int ow = Mathf.Max(8, Mathf.RoundToInt(outer.width));
        int oh = Mathf.Max(8, Mathf.RoundToInt(outer.height));
        int radOuter = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(ow, oh) * RadiusFraction), 8, 36);
        const float border = 2.5f;
        int iw = Mathf.Max(4, ow - Mathf.RoundToInt(border * 2f));
        int ih = Mathf.Max(4, oh - Mathf.RoundToInt(border * 2f));
        int radInner = Mathf.Max(2, radOuter - Mathf.RoundToInt(border));

        var fill = new Rect(outer.x + border, outer.y + border, ow - border * 2f, oh - border * 2f);

        HandleDrag(fill, panelW, totalH, inset);

        Texture2D maskO = EnsureMask(ref _maskOuter, ref _ow, ref _oh, ref _orad, ow, oh, radOuter);
        Texture2D maskI = EnsureMask(ref _maskInner, ref _iw, ref _ih, ref _irad, iw, ih, radInner);

        var shadowRect = new Rect(outer.x + ShadowOffset, outer.y + ShadowOffset, outer.width, outer.height);
        DrawRounded(shadowRect, maskO, ShadowTint);

        DrawRounded(outer, maskO, Rim);
        DrawRounded(fill, maskI, BodyFill);

        var titleRect = new Rect(fill.x, fill.y + 2f, fill.width, headerH - 4f);
        GUI.Label(titleRect, Constantss.RoomHudTitle, _titleStyle);
        DrawRectSolid(new Rect(fill.x + pad * 0.5f, fill.y + headerH - 1f, fill.width - pad, 1f), SeparatorLine);

        string roomDisplay;
        string playersDisplay;
        if (HideRoomCode)
        {
            roomDisplay = "HIDDEN";
            playersDisplay = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null
                ? $"{PhotonNetwork.CurrentRoom.PlayerCount} / {(PhotonNetwork.CurrentRoom.MaxPlayers > 0 ? PhotonNetwork.CurrentRoom.MaxPlayers : 10)}"
                : "—";
        }
        else if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
        {
            var room = PhotonNetwork.CurrentRoom;
            roomDisplay = string.IsNullOrEmpty(room.Name) ? "—" : room.Name.ToUpperInvariant();
            int max = room.MaxPlayers > 0 ? room.MaxPlayers : 10;
            playersDisplay = $"{room.PlayerCount} / {max}";
        }
        else
        {
            roomDisplay = "—";
            playersDisplay = "—";
        }

        float rowsAreaH = Mathf.Max(36f, fill.height - headerH - 8f);
        GUILayout.BeginArea(new Rect(fill.x + pad, fill.y + headerH + 3f, fill.width - pad * 2f, rowsAreaH));
        GUILayout.BeginVertical();
        GUILayout.BeginHorizontal();
        GUILayout.Label("ROOM", _labelStyle);
        GUILayout.FlexibleSpace();
        GUILayout.Label(roomDisplay, _valueStyle);
        GUILayout.EndHorizontal();
        GUILayout.Space(4f);
        GUILayout.BeginHorizontal();
        GUILayout.Label("IN ROOM", _labelStyle);
        GUILayout.FlexibleSpace();
        GUILayout.Label(playersDisplay, _valueStyle);
        GUILayout.EndHorizontal();
        GUILayout.EndVertical();
        GUILayout.EndArea();
    }
}
