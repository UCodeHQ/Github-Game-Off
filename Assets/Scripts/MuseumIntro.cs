using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class MuseumIntro : MonoBehaviour
{
    public const string ThiefName = "Silas Vane";
    public static bool IsPlaying { get; private set; }
    private static bool seen;

    public Texture2D illustrations;
    public Font headlineFont;
    public Font bodyFont;
    public AudioSource narration;
    [Tooltip("One recording per numbered paragraph in Docs/IntroVoiceover.md.")]
    public AudioClip[] voiceover = new AudioClip[4];

    private static readonly string[] Headlines = {
        "BREAKING NEWS",
        "WITNESSES BAFFLED",
        "FIFTEEN SECONDS?",
        "MUSEUM ON ALERT"
    };
    private static readonly string[] Reports = {
        "Silas Vane is wanted after a string of robberies across Ashford.",
        "Witnesses say Vane can take over other people. Police have not confirmed the claims.",
        "Reports suggest the strange episodes last just fifteen seconds.",
        "An anonymous tip suggests Vane may target the Meridian Museum. Extra security has been posted."
    };
    private static readonly float[] Durations = { 10f, 11f, 12f, 12f };
    private readonly Color paper = new Color(0.89f, 0.85f, 0.74f);
    private readonly Color ink = new Color(0.10f, 0.13f, 0.13f);
    private readonly Color accent = new Color(0.63f, 0.23f, 0.12f);
    private int beat;
    private float beatStart;
    private float endingAt = -1f;
    private float flipAt = -1f;
    private bool turned;
    private bool ownsIntro;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        seen = false;
        IsPlaying = false;
    }

    private void Awake()
    {
        if (seen)
        {
            enabled = false;
            return;
        }
        ownsIntro = true;
        IsPlaying = true;
    }

    private void Start()
    {
        if (ownsIntro) BeginBeat();
    }

    private void Update()
    {
        if (!ownsIntro) return;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        bool skip = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        if (endingAt < 0f && skip) Finish();
        if (endingAt >= 0f)
        {
            if (Time.unscaledTime - endingAt >= 1.2f) Complete();
            return;
        }
        if (flipAt >= 0f)
        {
            float elapsed = Time.unscaledTime - flipAt;
            if (!turned && elapsed >= 0.35f)
            {
                turned = true;
                beat++;
                BeginBeat();
            }
            if (elapsed >= 0.7f) flipAt = -1f;
            return;
        }
        bool enter = Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
        bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        if (enter || click || Time.unscaledTime - beatStart >= BeatDuration())
        {
            if (beat == Headlines.Length - 1) Finish();
            else
            {
                flipAt = Time.unscaledTime;
                turned = false;
                if (narration) narration.Stop();
            }
        }
    }

    private float BeatDuration()
    {
        var clip = voiceover != null && beat < voiceover.Length ? voiceover[beat] : null;
        return clip ? clip.length + 0.8f : Durations[beat];
    }

    private void BeginBeat()
    {
        beatStart = Time.unscaledTime;
        if (!narration) return;
        narration.Stop();
        narration.clip = voiceover != null && beat < voiceover.Length ? voiceover[beat] : null;
        if (narration.clip) narration.Play();
    }

    private void Finish()
    {
        endingAt = Time.unscaledTime;
        if (narration) narration.Stop();
    }

    private void Complete()
    {
        seen = true;
        ownsIntro = false;
        IsPlaying = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        enabled = false;
    }

    private void OnDestroy()
    {
        if (ownsIntro) IsPlaying = false;
    }

    private void OnGUI()
    {
        if (!ownsIntro) return;
        GUI.depth = -100;
        var matrix = GUI.matrix;
        var color = GUI.color;
        float end = endingAt < 0f ? 0f : Time.unscaledTime - endingAt;
        // The second half of the dissolve reveals the actual game camera.
        if (end < 0.6f)
        {
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.035f, 0.06f, 0.065f));
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1600f * scale) / 2f,
                (Screen.height - 900f * scale) / 2f, 0), Quaternion.identity, Vector3.one * scale);
            DrawDesk();
            float age = Time.unscaledTime - beatStart;
            float settle = Mathf.Clamp01(age / 1.1f);
            float ease = 1f - Mathf.Pow(1f - settle, 3f);
            float drift = Mathf.Clamp01(age / BeatDuration());
            var deskMatrix = GUI.matrix;
            bool landing = beat == 0 && flipAt < 0f;
            GUIUtility.RotateAroundPivot(landing ? Mathf.Lerp(-12f, -1f, ease) : -1f, new Vector2(800, 450));
            if (flipAt >= 0f)
            {
                float turn = Mathf.Clamp01((Time.unscaledTime - flipAt) / 0.7f);
                float width = Mathf.Max(0.025f, Mathf.Abs(Mathf.Cos(turn * Mathf.PI)));
                GUIUtility.ScaleAroundPivot(new Vector2(width, 1f), new Vector2(800, 450));
            }
            float y = landing ? Mathf.Lerp(-950f, 100f, ease) : 100f;
            DrawPaper(y, drift);
            GUI.matrix = deskMatrix;
            Label(new Rect(220, 830, 850, 30), "Click or Enter: next page", 18, paper);
            Label(new Rect(1100, 830, 280, 30), "Space: skip intro", 18, paper, false, TextAnchor.MiddleRight);
            GUI.matrix = matrix;
        }
        if (endingAt >= 0f)
        {
            float alpha = end < 0.6f ? end / 0.6f : 1f - (end - 0.6f) / 0.6f;
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, Mathf.Clamp01(alpha)));
        }
        GUI.matrix = matrix;
        GUI.color = color;
    }

    private void DrawDesk()
    {
        for (int i = 0; i < 13; i++)
            Fill(new Rect(0, i * 73, 1600, 2), new Color(0.055f, 0.085f, 0.085f));
    }

    private void DrawPaper(float y, float drift)
    {
        var page = new Rect(220, y, 1160, 690);
        Fill(new Rect(page.x + 18, y + 18, page.width, page.height), new Color(0, 0, 0, 0.4f));
        Fill(page, paper);
        Label(new Rect(260, y + 16, 1080, 64), "The Ashford Herald", 52, ink, true, TextAnchor.MiddleCenter);
        Fill(new Rect(260, y + 88, 1080, 3), ink);
        Label(new Rect(260, y + 98, 700, 24), "CITY NEWS", 16, ink);
        Label(new Rect(1100, y + 98, 240, 24), $"{beat + 1}", 16, ink, false, TextAnchor.MiddleRight);
        Fill(new Rect(260, y + 133, 1080, 2), ink);
        Label(new Rect(260, y + 164, 430, 180), Headlines[beat], 44, ink, true);
        Fill(new Rect(260, y + 355, 420, 3), accent);
        Label(new Rect(260, y + 381, 420, 230), Reports[beat], 28, ink);
        var photo = new Rect(735, y + 164, 605, 460);
        Fill(new Rect(photo.x - 4, photo.y - 4, photo.width + 8, photo.height + 8), ink);
        if (illustrations)
        {
            float inset = 0.008f + drift * 0.012f;
            float u = (beat % 2) * 0.5f;
            float v = beat < 2 ? 0.5f : 0f;
            GUI.DrawTextureWithTexCoords(photo, illustrations, new Rect(u + inset, v + inset, 0.5f - inset * 2f, 0.5f - inset * 2f));
        }
        Fill(new Rect(260, y + 655, 1080, 2), ink);
    }

    private void Label(Rect rect, string text, int size, Color tint, bool serif = false, TextAnchor alignment = TextAnchor.UpperLeft)
    {
        var style = new GUIStyle(GUI.skin.label) {
            font = serif ? headlineFont : bodyFont,
            fontSize = size, wordWrap = true, alignment = alignment,
            padding = new RectOffset(0, 0, 0, 0)
        };
        style.normal.textColor = tint;
        GUI.Label(rect, text, style);
    }

    private static void Fill(Rect rect, Color tint)
    {
        var old = GUI.color;
        GUI.color = tint;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
