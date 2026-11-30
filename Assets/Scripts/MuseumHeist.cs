using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class MuseumHeist : MonoBehaviour
{
    public Transform janitor;
    public Transform head;
    public Transform arm;
    public Texture2D portrait;
    public Transform bag;
    public Transform van;
    public Transform[] cargo;
    public Transform[] treasures;
    public Transform[] arrivals;
    public Door staffDoor;
    public Vector3 restrictedMin;
    public Vector3 restrictedMax;
    public NavMeshData routes;

    private const int Capacity = 2;
    private static readonly string[] Titles = {"Harbor at Dusk", "Meridian Peaks", "The Night Crossing", "Moon Dial", "Amber Figurine"};
    private PlayerCarry carry;
    private FirstPersonCrew crew;
    private NavMeshDataInstance navigation;
    private Quaternion headRest;
    private Quaternion armRest;
    private float sayingUntil;
    private float theftUntil;
    private float nextWave;
    private float finishedAt;
    private Vector3 parked;
    private string line;
    private Transform aimed;
    private int bagCount;
    private int delivered;
    private bool[] packed;
    public bool HasBag { get; private set; }
    public bool Alarm { get; private set; }
    public bool Finished { get; private set; }
    public int Wave { get; private set; }

    private void Awake()
    {
        if (routes)
            navigation = NavMesh.AddNavMeshData(routes);
        carry = GetComponent<PlayerCarry>();
        crew = GetComponent<FirstPersonCrew>();
        packed = new bool[treasures.Length];
        headRest = head.localRotation;
        armRest = arm.localRotation;
        parked = van.position;
        foreach (var crate in cargo)
            crate.gameObject.SetActive(false);
        Say("Over here, by the cart. Come talk to me before you head inside.");
    }

    private void OnDestroy()
    {
        if (navigation.valid)
            navigation.Remove();
    }

    public bool Suspicious(bool inUniform)
    {
        Vector3 pos = transform.position;
        bool inWing = pos.x > restrictedMin.x && pos.x < restrictedMax.x && pos.z > restrictedMin.z && pos.z < restrictedMax.z;
        return Time.time < theftUntil || (!inUniform && (inWing || GunStats.IsGun(carry.HeldItem)));
    }

    public void RaiseAlarm()
    {
        if (Alarm || Finished)
            return;
        Alarm = true;
        nextWave = Time.time + 7f;
        Say("They spotted you. The whole museum is on alert. The van is still waiting.");
    }

    private void Update()
    {
        if (Finished)
        {
            float t = Mathf.Clamp01((Time.time - finishedAt) / 4.5f);
            van.position = parked + Vector3.back * (18f * t * t);
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                GameManager.Gary.RestartRound();
            return;
        }
        if (!GameManager.Gary || GameManager.Gary.GetState() != GameState.Playing)
            return;

        float beat = Mathf.Sin(Time.time * 1.7f);
        head.localRotation = headRest * Quaternion.Euler(0f, 0f, beat * 5f);
        arm.localRotation = armRest * Quaternion.Euler(Time.time < sayingUntil ? -20f + beat * 12f : beat * 3f, 0f, 0f);
        aimed = null;
        if (Physics.Raycast(carry.view.position, carry.view.forward, out var hit, 3.35f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            aimed = Target(hit.transform);

        if (Alarm && Wave < 3 && Time.time >= nextWave)
        {
            Wave++;
            for (int i = 0; i < Wave + 1; i++)
            {
                var arrival = arrivals[(Wave + i) % arrivals.Length];
                crew.SendOfficer(arrival.position + Vector3.right * (i / 2 * 1.4f));
            }
            nextWave = Time.time + 24f;
            Say("Dispatch just sent wave " + Wave + ". Watch the parking lot.");
        }
    }

    private Transform Target(Transform hit)
    {
        if (hit.IsChildOf(janitor) || hit.IsChildOf(bag))
            return janitor;
        if (hit.IsChildOf(van))
            return van;
        foreach (var item in treasures)
            if (hit.IsChildOf(item))
                return item;
        return null;
    }

    public bool Use(Transform hit)
    {
        var target = Target(hit);
        if (!target || Finished)
            return false;
        if (target == janitor)
        {
            if (!HasBag)
            {
                HasBag = true;
                bag.gameObject.SetActive(false);
                Say("Take my two-slot duffel and staff pass. My pass opens the east staff door. The prints and small exhibits are in the north wing.");
            }
            else
                Say(Objective());
            return true;
        }
        if (!HasBag)
        {
            Say("Come see me at the cart first. I've got the duffel and the staff pass.");
            return true;
        }
        if (target == van)
        {
            if (bagCount == 0)
                Say("Bring a painting or a small exhibit to the van. Aim at the van and press E to unload.");
            else
            {
                for (int i = delivered; i < delivered + bagCount; i++)
                    cargo[i].gameObject.SetActive(true);
                delivered += bagCount;
                bagCount = 0;
                if (delivered == treasures.Length)
                {
                    Finished = true;
                    finishedAt = Time.time;
                    GameManager.Gary.ChangeState(GameState.PostRound);
                    Say(Alarm ? "Everything is aboard. We're pulling out!" : "Five pieces aboard. They never raised the alarm.");
                }
                else
                    Say("Loaded. The bag is empty. " + (treasures.Length - delivered) + " pieces are still inside.");
            }
            return true;
        }
        int index = System.Array.IndexOf(treasures, target);
        if (packed[index])
            return true;
        if (bagCount >= Capacity)
        {
            Say("That bag is full. Bring it back to our teal van in visitor parking.");
            return true;
        }
        packed[index] = true;
        target.gameObject.SetActive(false);
        bagCount++;
        theftUntil = Time.time + 2.5f;
        Say(Titles[index] + " is in the duffel. " + (bagCount == Capacity ? "Time to unload at the van." : "There's room for one more."));
        return true;
    }

    private string Objective()
    {
        if (Finished)
            return Alarm ? "All five pieces delivered. Press R to play again." : "Ghost run. All five delivered without an alarm. Press R to play again.";
        if (!HasBag)
            return "Meet Janitor at the cart in visitor parking. Aim at him and press E.";
        if (bagCount == Capacity || bagCount + delivered == treasures.Length)
            return "Return to the teal van in visitor parking. Aim at it and press E to unload.";
        for (int i = 0; i < packed.Length; i++)
            if (!packed[i])
                return "Find " + Titles[i] + " in " + (i switch {0 or 4 => "the Print Room", 1 => "Meridian Court", 2 => "the Conservation Studio", _ => "the Navigation Gallery"}) + ". Aim and press E.";
        return "Return to the van.";
    }

    private void Say(string message)
    {
        line = message;
        sayingUntil = Time.time + 7f;
    }

    private void OnGUI()
    {
        if (!crew || !crew.CurrentHealth || crew.CurrentHealth.Dead)
            return;
        float scale = Mathf.Clamp(Mathf.Min(Screen.height / 720f, Screen.width / 900f), 0.58f, 2f);
        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        float panelWidth = Mathf.Min(width - 36f, 540f);
        Rect panel = new Rect(18f, height - 195f, panelWidth, 79f);
        Panel(panel, new Color(0.035f, 0.11f, 0.12f, 0.96f));
        if (portrait)
            GUI.DrawTexture(new Rect(20f, panel.y + 3f, 73f, 73f), portrait, ScaleMode.ScaleToFit);
        var label = new GUIStyle(GUI.skin.label) {fontSize = 14, wordWrap = true};
        label.normal.textColor = Color.white;
        var title = new GUIStyle(label) {fontStyle = FontStyle.Bold, fontSize = 13};
        title.normal.textColor = new Color(0.95f, 0.80f, 0.49f);
        GUI.Label(new Rect(101f, panel.y + 5f, panelWidth - 90f, 20f), "JANITOR", title);
        GUI.Label(new Rect(101f, panel.y + 25f, panelWidth - 92f, 52f), Time.time < sayingUntil ? line : Objective(), label);
        string status = Finished ? (Alarm ? "GETAWAY" : "GHOST RUN") : Alarm ? "ALARM  /  WAVE " + Wave : "UNDETECTED";
        Panel(new Rect(18f, 16f, 237f, 54f), new Color(0.035f, 0.11f, 0.12f, 0.94f));
        GUI.Label(new Rect(30f, 19f, 216f, 21f), status, title);
        GUI.Label(new Rect(30f, 41f, 216f, 25f), $"Duffel  {bagCount}/{Capacity}     Van  {delivered}/{treasures.Length}", label);
        if (aimed && !Finished)
        {
            int index = System.Array.IndexOf(treasures, aimed);
            string verb = aimed == van ? "Unload duffel" : aimed == janitor ? "Talk to Janitor" : "Bag " + Titles[index];
            GUI.Box(new Rect(width / 2f - 110f, height / 2f + 46f, 220f, 26f), "E   " + verb);
        }
        GUI.matrix = previous;
    }

    private static void Panel(Rect rect, Color tint)
    {
        var original = GUI.color;
        GUI.color = tint;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = original;
    }
}
