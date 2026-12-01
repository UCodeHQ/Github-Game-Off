using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.AI;

[DisallowMultipleComponent]
[DefaultExecutionOrder(10)]
[RequireComponent(typeof(Player), typeof(PlayerCarry), typeof(CharacterController))]
public sealed class FirstPersonCrew : MonoBehaviour
{
    private const float SwapDistance = 18f;
    private const float SwapCooldown = 5f;
    private const float PossessionDuration = 15f;
    private const float ZoomTime = 0.22f;

    private Player player;
    private PlayerCarry carry;
    private CharacterController controller;
    private Camera view;
    private Transform crewRoot;
    private Collider bench;
    private Crew[] crew;
    private Crew current;
    private Crew thief;
    private float returnAt;
    private Crew target;
    private Crew switchingTo;
    private InputAction swap;
    private GameObject arm;
    private Mesh armMesh;
    private Vector3 armPosition;
    private float normalFov;
    private float readyAt;
    private float stride;
    private float walking;
    private float raised;
    private float extended;
    private PlayerGun gun;
    private float hurtUntil;
    private bool defeated;
    private Texture2D fillTexture;

    private MuseumHeist heist;
    private Transform reserve;
    private CarryItem spareGun;
    private CarryItem spareCard;
    private int reinforcements;
    private Door[] doors;

    public Health CurrentHealth => current?.Health;

    private void Start()
    {
        player = GetComponent<Player>();
        carry = GetComponent<PlayerCarry>();
        controller = GetComponent<CharacterController>();
        gun = GetComponent<PlayerGun>();
        if (!gun)
            gun = gameObject.AddComponent<PlayerGun>();
        view = carry.view.GetComponent<Camera>();
        crewRoot = transform.parent;
        bench = crewRoot.Find("Prop Bench")?.GetComponent<Collider>();
        var body = transform.GetComponentInChildren<SkinnedMeshRenderer>();
        current = new Crew(body, transform.position, transform.rotation, crewRoot);
        thief = current;
        crew = crewRoot.Cast<Transform>()
            .Where(child => child != transform && child.GetComponentInChildren<SkinnedMeshRenderer>())
            .ToArray()
            .Select((child, index) =>
            {
                var skin = child.GetComponentInChildren<SkinnedMeshRenderer>();
                var feet = child.position;
                feet.y = skin.bounds.min.y + 0.05f;
                return new Crew(skin, feet, crewRoot.rotation, crewRoot, index);
            })
            .Append(current)
            .ToArray();
        normalFov = view.fieldOfView;
        view.nearClipPlane = 0.025f;
        player.FirstPerson = true;
        foreach (Crew member in crew)
            Watch(member);
        heist = GetComponent<MuseumHeist>();
        if (heist)
        {
            var officer = crew.First(member => member.Body.name == "Patrol Officer");
            reserve = Instantiate(officer.Body, crewRoot);
            reserve.name = "Police reserve";
            reserve.gameObject.SetActive(false);
            doors = FindObjectsByType<Door>(FindObjectsSortMode.None);
        }
        IssueGear();
        Activate(current);
        swap = new InputAction("Swap Character", InputActionType.Button, "<Keyboard>/q");
        swap.Enable();
    }

    private void Watch(Crew member)
    {
        member.Health.Damaged += (amount, source) =>
        {
            if (member == current)
            {
                hurtUntil = Time.unscaledTime + 0.35f;
                return;
            }
            if (source == transform)
                Alert(member);
        };
        member.Health.Died += () =>
        {
            if (member == current || member == thief)
                Defeat();
            else
                member.Die();
        };
    }

    public void Gunshot()
    {
        if (heist)
            heist.RaiseAlarm();
    }

    public void SendOfficer(Vector3 spawn)
    {
        if (!reserve)
            return;
        var body = Instantiate(reserve, crewRoot);
        body.name = "Response Officer " + (++reinforcements);
        body.gameObject.SetActive(true);
        var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
        body.position += spawn - new Vector3(body.position.x, skin.bounds.min.y - 0.05f, body.position.z);
        var member = new Crew(skin, spawn + Vector3.up * 0.05f, crewRoot.rotation, crewRoot, 0);
        member.Gun = Issue(member, spareGun);
        Issue(member, spareCard);
        Watch(member);
        member.Hostile = true;
        member.NextShot = Time.time + 1.2f;
        crew = crew.Append(member).ToArray();
    }

    private void Alert(Crew victim)
    {
        if (heist)
            heist.RaiseAlarm();
        foreach (Crew member in crew)
        {
            if (member == current || member == thief || member.Dead || !member.Gun || member.Hostile)
                continue;
            if (!heist && member != victim && Vector3.Distance(member.Feet, victim.Feet) > 16f)
                continue;
            member.Hostile = true;
            member.NextShot = Time.time + (member == victim ? 0.45f : 0.9f);
        }
    }

    private void Defeat()
    {
        if (defeated)
            return;
        defeated = true;
        if (GameManager.Gary)
            GameManager.Gary.ChangeState(GameState.PostRound);
    }

    private void IssueGear()
    {
        CarryItem[] stock = crewRoot.GetComponentsInChildren<CarryItem>(true);
        CarryItem keycard = System.Array.Find(stock, item => item.IsKeycard) ?? BuildKeycard();
        spareGun = System.Array.Find(stock, item => item.name == "Pistol");
        spareCard = keycard;
        foreach (Crew member in crew)
        {
            if (member == current)
                continue;
            string weapon = member.Body.name == "Tactical Officer" ? "AR Rifle" : "Pistol";
            member.Gun = Issue(member, System.Array.Find(stock, item => item.name == weapon));
            Issue(member, keycard);
        }
    }

    private CarryItem Issue(Crew member, CarryItem template)
    {
        if (!template || !member.Hand)
            return null;
        CarryItem copy = Instantiate(template, crewRoot);
        copy.name = template.name;
        copy.Owner = member.Body;
        copy.Stow(member.Hand);
        return copy;
    }

    private CarryItem BuildKeycard()
    {
        var card = new GameObject("Keycard");
        card.SetActive(false);
        card.transform.SetParent(crewRoot, false);
        var shape = card.AddComponent<BoxCollider>();
        shape.size = new Vector3(0.086f, 0.006f, 0.054f);
        card.AddComponent<Rigidbody>().mass = 0.05f;
        card.AddComponent<CarryItem>();
        card.AddComponent<Keycard>();
        AddPart(card.transform, new Vector3(0.086f, 0.004f, 0.054f), Vector3.zero, new Color(0.93f, 0.93f, 0.9f));
        AddPart(card.transform, new Vector3(0.086f, 0.0045f, 0.016f), new Vector3(0f, 0.0003f, 0.012f), new Color(0.12f, 0.35f, 0.75f));
        AddPart(card.transform, new Vector3(0.012f, 0.005f, 0.01f), new Vector3(-0.025f, 0.0005f, -0.01f), new Color(0.85f, 0.7f, 0.25f));
        return card.GetComponent<CarryItem>();
    }

    private static void AddPart(Transform parent, Vector3 size, Vector3 position, Color color)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().material.color = color;
    }

    private void Update()
    {
        foreach (Crew member in crew)
            if (member.Dead && member != current)
                member.Fall(Time.deltaTime);

        if (defeated)
        {
            target = null;
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && GameManager.Gary)
                GameManager.Gary.RestartRound();
            return;
        }

        if (swap == null || !GameManager.Gary || GameManager.Gary.GetState() != GameState.Playing)
        {
            target = null;
            return;
        }

        Bounds benchBounds = bench ? bench.bounds : new Bounds(Vector3.down * 1000f, Vector3.zero);
        float chest = current.Height * 0.62f;
        foreach (Crew member in crew)
        {
            if (member == current || member == thief || member == switchingTo || member.Dead)
                continue;
            if (heist && member.Gun)
            {
                if (!heist.Alarm)
                {
                    bool seen = heist.Suspicious(current.Gun) && member.Sees(transform, transform.position + Vector3.up * chest);
                    member.Suspicion = Mathf.Clamp01(member.Suspicion + Time.deltaTime * (seen ? 0.85f : -0.65f));
                    if (member.Suspicion >= 1f)
                        heist.RaiseAlarm();
                }
                if (heist.Alarm && !member.Hostile)
                {
                    member.Hostile = true;
                    member.NextShot = Time.time + 0.75f;
                }
            }
            if (member.Hostile)
            {
                Vector3 next = heist ? member.Pursue(transform.position) : transform.position;
                if (heist)
                    foreach (var door in doors)
                        if (Vector3.SqrMagnitude(door.hinge.position - member.Feet) < 3.4f)
                            door.Open(member.Feet);
                member.Fight(transform.position, next, Time.deltaTime);
                Shoot(member, transform.position + Vector3.up * chest);
            }
            else
                member.Patrol(benchBounds, Time.deltaTime);
        }

        if (player.ChangingCharacter)
            return;

        if (current != thief && Time.time >= returnAt)
        {
            StartCoroutine(ChangeCharacter(thief));
            return;
        }

        target = LookAtCrew();
        if (current != thief && target == null)
            target = thief;
        if (target != null && (target == thief || Time.unscaledTime >= readyAt) && swap.WasPressedThisFrame())
            StartCoroutine(ChangeCharacter(target));
    }

    private void LateUpdate()
    {
        if (current == null)
            return;
        Vector3 motion = controller.velocity;
        float speed = new Vector2(motion.x, motion.z).magnitude;
        float pace = controller.isGrounded && !player.ChangingCharacter ? Mathf.Clamp01(speed / player.playerSpeed) : 0f;
        walking = Mathf.MoveTowards(walking, pace, Time.deltaTime * 7f);
        stride += Time.deltaTime * 11f * walking;
        float swing = Mathf.Sin(stride) * walking;
        float pitch = Mathf.DeltaAngle(0f, view.transform.localEulerAngles.x);
        current.Pose(swing, Mathf.Cos(stride) * walking, pitch);
        CarryItem item = carry.HeldItem;
        raised = Mathf.MoveTowards(raised, item ? 0.055f : 0f, Time.deltaTime * 0.55f);
        float reach = item ? item.name switch
        {
            "AR Rifle" => 0.24f,
            "Broom" => 0.27f,
            _ => 0f
        } : 0f;
        extended = Mathf.MoveTowards(extended, reach, Time.deltaTime * 2.4f);
        float lowered = item && item.name == "AR Rifle" ? extended * 0.13f : 0f;
        float kick = gun ? gun.Kick : 0f;
        arm.transform.localPosition = armPosition + new Vector3(swing * 0.018f,
            raised - Mathf.Abs(swing) * 0.026f - lowered + kick * 0.012f, extended - kick * 0.045f);
    }

    private void Shoot(Crew guard, Vector3 chest)
    {
        if (!guard.Gun || Time.time < guard.NextShot)
            return;
        GunStats stats = GunStats.For(guard.Gun);
        guard.NextShot = Time.time + stats.GuardInterval * Random.Range(0.8f, 1.35f);

        Vector3 eye = guard.Eye;
        Vector3 aim = chest - eye;
        float distance = aim.magnitude;
        if (!Physics.Raycast(eye, aim / distance, out var sight, distance + 0.6f, Physics.AllLayers,
                QueryTriggerInteraction.Ignore) || !sight.transform.IsChildOf(transform))
        {
            guard.NextShot = Time.time + 0.25f;
            return;
        }

        Vector3 muzzle = GunStats.Muzzle(guard.Gun, aim / distance);
        float chance = Mathf.Clamp(0.65f - distance * 0.035f, 0.15f, 0.55f);
        Vector3 end;
        bool impact = true;
        if (Random.value < chance)
        {
            end = chest + Random.insideUnitSphere * 0.12f;
            current.Health.Damage(stats.GuardDamage, guard.Body);
        }
        else
        {
            Vector3 stray = (aim / distance + Random.insideUnitSphere * 0.09f).normalized;
            end = eye + stray * 60f;
            impact = false;
            foreach (RaycastHit hit in Physics.RaycastAll(eye, stray, 60f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform) || hit.collider == guard.Target)
                    continue;
                if (!impact || hit.distance < Vector3.Distance(eye, end))
                {
                    end = hit.point;
                    impact = true;
                }
            }
        }
        ShotEffects.Fire(muzzle, end, impact, 0.8f);
    }

    private Crew LookAtCrew()
    {
        if (!Physics.Raycast(view.transform.position, view.transform.forward, out var hit, SwapDistance,
                Physics.AllLayers, QueryTriggerInteraction.Ignore))
            return null;
        return System.Array.Find(crew, member => !member.Dead && member != current && member.Target == hit.collider);
    }

    private IEnumerator ChangeCharacter(Crew next)
    {
        if (defeated || player.ChangingCharacter || next == null || next.Dead ||
            next == current)
            yield break;
        bool leavingThief = current == thief;
        player.ChangingCharacter = true;
        switchingTo = next;
        target = null;
        yield return Zoom(normalFov, normalFov * 0.58f);

        // A hop can't extend the possession, even during the zoom.
        if (!leavingThief && Time.time >= returnAt)
            next = thief;
        if (defeated || next.Dead)
        {
            switchingTo = null;
            view.fieldOfView = normalFov;
            player.ChangingCharacter = false;
            yield break;
        }

        Vector3 from = transform.position;
        Quaternion heading = transform.rotation;
        if (Physics.Raycast(from + Vector3.up * 0.1f, Vector3.down, out var floor, 20f,
                Physics.AllLayers, QueryTriggerInteraction.Ignore))
            from.y = floor.point.y + 0.05f;
        current.Park(from, heading, crewRoot);
        Vector3 toward = Vector3.ProjectOnPlane(from - next.Feet, Vector3.up);
        Quaternion facing = toward.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toward) : heading;
        player.MoveToCharacter(next.Feet, facing);
        Activate(next);
        switchingTo = null;
        Physics.SyncTransforms();
        readyAt = Time.unscaledTime + SwapCooldown;

        yield return Zoom(normalFov * 0.58f, normalFov);
        if (current == thief)
            returnAt = 0f;
        else if (leavingThief)
            returnAt = Time.time + PossessionDuration;
        player.ChangingCharacter = false;
        if (!defeated && current != thief && Time.time >= returnAt)
            yield return ChangeCharacter(thief);
    }

    private IEnumerator Zoom(float from, float to)
    {
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < ZoomTime)
        {
            view.fieldOfView = Mathf.SmoothStep(from, to, (Time.unscaledTime - start) / ZoomTime);
            yield return null;
        }
        view.fieldOfView = to;
    }

    private void Activate(Crew member)
    {
        var oldArm = arm;
        var oldMesh = armMesh;
        Crew previous = current != member ? current : null;
        current = member;
        member.Hostile = false;
        member.Control(transform);
        view.transform.localPosition = new Vector3(0f, member.EyeHeight, 0.12f);
        controller.height = member.Height;
        controller.center = Vector3.up * (member.Height * 0.5f);
        walking = 0f;
        stride = 0f;
        carry.ChangeBody(previous?.Body, previous?.Hand, member.Body, CreateArm(member));
        if (oldArm)
            Destroy(oldArm);
        if (oldMesh)
            Destroy(oldMesh);
    }

    private Transform CreateArm(Crew member)
    {
        Transform camera = view.transform;
        arm = Instantiate(member.Body.gameObject, camera);
        arm.name = member.Body.name + " First Person Arm";
        foreach (CarryItem copy in arm.GetComponentsInChildren<CarryItem>(true))
            DestroyImmediate(copy.gameObject);
        arm.transform.SetLocalPositionAndRotation(Vector3.zero, member.ModelRotation);
        var skin = arm.GetComponentInChildren<SkinnedMeshRenderer>();
        skin.shadowCastingMode = ShadowCastingMode.Off;
        skin.updateWhenOffscreen = true;

        Transform upper = skin.bones.First(bone => bone.name == "UpperArm.R");
        Transform elbow = skin.bones.First(bone => bone.name == "Forearm.R");
        Transform wrist = skin.bones.First(bone => bone.name == "Hand.R");
        Transform socket = wrist.Find("Right Hand Socket");

        armMesh = Instantiate(skin.sharedMesh);
        bool[] rightArm = skin.bones.Select(bone => bone == upper || bone == elbow || bone == wrist).ToArray();
        BoneWeight[] weights = armMesh.boneWeights;
        for (int submesh = 0; submesh < armMesh.subMeshCount; submesh++)
        {
            int[] triangles = armMesh.GetTriangles(submesh);
            var kept = new System.Collections.Generic.List<int>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                if (!OnArm(weights[triangles[i]], rightArm) || !OnArm(weights[triangles[i + 1]], rightArm) ||
                    !OnArm(weights[triangles[i + 2]], rightArm))
                    continue;
                kept.Add(triangles[i]);
                kept.Add(triangles[i + 1]);
                kept.Add(triangles[i + 2]);
            }
            armMesh.SetTriangles(kept, submesh, false);
        }
        skin.sharedMesh = armMesh;

        upper.rotation = Quaternion.FromToRotation(elbow.position - upper.position,
            camera.TransformDirection(new Vector3(0.10f, -0.25f, 1f))) * upper.rotation;
        elbow.rotation = Quaternion.FromToRotation(wrist.position - elbow.position,
            camera.TransformDirection(new Vector3(-0.09f, 0.40f, 1f))) * elbow.rotation;
        socket.rotation = camera.rotation;
        arm.transform.localPosition += new Vector3(0.24f, -0.215f, 0.53f) - camera.InverseTransformPoint(socket.position);
        armPosition = arm.transform.localPosition;
        return socket;
    }

    private static bool OnArm(BoneWeight weight, bool[] arm)
    {
        float amount = (arm[weight.boneIndex0] ? weight.weight0 : 0f)
                     + (arm[weight.boneIndex1] ? weight.weight1 : 0f)
                     + (arm[weight.boneIndex2] ? weight.weight2 : 0f)
                     + (arm[weight.boneIndex3] ? weight.weight3 : 0f);
        return amount >= 0.5f;
    }

    private void OnGUI()
    {
        if (MuseumIntro.IsPlaying) return;
        DrawHealth();
        if (heist && crew != null && !defeated && !heist.Finished)
            DrawAlerts();
        if (current != null && current != thief && !defeated && !player.ChangingCharacter &&
            GameManager.Gary && GameManager.Gary.GetState() == GameState.Playing)
        {
            float seconds = Mathf.Max(0f, returnAt - Time.time);
            GUI.Box(new Rect((Screen.width - 300f) * 0.5f, Screen.height * 0.5f + 46f, 300f, 26f),
                $"Possession: {seconds:F1}s  |  Look away + Q to return");
        }
        if (target == null || player.ChangingCharacter)
            return;
        float remaining = readyAt - Time.unscaledTime;
        string hint = target == thief ? $"Q  Return to {MuseumIntro.ThiefName}"
            : remaining > 0f ? $"Swap ready in {remaining:F1}s" : $"Q  Take over {target.Body.name}";
        var rect = new Rect((Screen.width - 220f) * 0.5f, Screen.height * 0.5f + 16f, 220f, 26f);
        GUI.Box(rect, hint);
    }

    private void DrawAlerts()
    {
        var style = new GUIStyle(GUI.skin.box) {alignment = TextAnchor.MiddleCenter, fontSize = 20, fontStyle = FontStyle.Bold};
        foreach (var guard in crew)
        {
            if (guard == current || guard.Dead || (!guard.Hostile && guard.Suspicion <= 0f))
                continue;
            if ((guard.Feet - transform.position).sqrMagnitude > 32f * 32f ||
                !guard.Sees(transform, view.transform.position, false))
                continue;
            var point = view.WorldToScreenPoint(guard.Eye + Vector3.up * 0.42f);
            if (point.z <= 0f)
                continue;
            bool alert = guard.Hostile;
            style.normal.textColor = alert ? new Color(1f, 0.45f, 0.30f) : new Color(1f, 0.82f, 0.32f);
            GUI.Box(new Rect(point.x - 17f, Screen.height - point.y - 27f, 34f, 33f), alert ? "!" : "?", style);
        }
    }

    private void DrawHealth()
    {
        if (current == null)
            return;
        if (!fillTexture)
        {
            fillTexture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            fillTexture.SetPixel(0, 0, Color.white);
            fillTexture.Apply();
        }

        float scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 2f);
        Color previous = GUI.color;
        float hurt = Mathf.Clamp01((hurtUntil - Time.unscaledTime) / 0.35f);
        if (hurt > 0f || defeated)
        {
            GUI.color = new Color(0.8f, 0f, 0f, defeated ? 0.45f : hurt * 0.3f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), fillTexture);
        }

        var frame = new Rect(20f * scale, Screen.height - 46f * scale, 220f * scale, 22f * scale);
        GUI.color = new Color(0.05f, 0.05f, 0.06f, 0.9f);
        GUI.DrawTexture(frame, fillTexture);
        float fraction = current.Health.Fraction;
        GUI.color = Color.Lerp(new Color(0.85f, 0.15f, 0.12f), new Color(0.25f, 0.85f, 0.35f), fraction);
        GUI.DrawTexture(new Rect(frame.x + 3f * scale, frame.y + 3f * scale, (frame.width - 6f * scale) * fraction,
            frame.height - 6f * scale), fillTexture);
        GUI.color = previous;
        var label = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(13 * scale),
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold
        };
        label.normal.textColor = Color.white;
        GUI.Label(frame, $"{(current == thief ? MuseumIntro.ThiefName : current.Body.name)}  {Mathf.CeilToInt(current.Health.Current)}", label);

        if (!defeated)
            return;
        var title = new GUIStyle(label) { fontSize = Mathf.RoundToInt(38 * scale) };
        GUI.Label(new Rect(0f, Screen.height * 0.36f, Screen.width, 60f * scale), "BUSTED", title);
        GUI.Label(new Rect(0f, Screen.height * 0.36f + 60f * scale, Screen.width, 30f * scale), "Press R to restart", label);
    }

    private void OnDestroy()
    {
        swap?.Dispose();
        if (fillTexture)
            Destroy(fillTexture);
        if (armMesh)
            Destroy(armMesh);
    }

    private sealed class Crew
    {
        public Transform Body { get; }
        public Quaternion ModelRotation { get; }
        public CharacterController Target { get; }
        public Vector3 Feet { get; private set; }
        public float Height { get; }
        public float EyeHeight { get; }
        public Health Health { get; }
        public Transform Hand { get; }
        public CarryItem Gun { get; set; }
        public bool Hostile { get; set; }
        public float NextShot { get; set; }
        public float Suspicion { get; set; }
        private readonly NavMeshPath path = new();
        private Vector3[] corners;
        private int corner;
        private float nextPath;
        private Vector3 lastGoal;
        public bool Dead => Health.Dead;
        public Vector3 Eye => Feet + Vector3.up * (EyeHeight - 0.12f);
        private float fallen;

        private readonly SkinnedMeshRenderer skin;
        private readonly Vector3 offset;
        private readonly Transform[] joints;
        private readonly Quaternion[] rest;
        private readonly Vector3[] axes;
        private readonly Vector3[] route;
        private readonly float speed;
        private Quaternion heading;
        private int nextStop;
        private float stride;
        private float walking;

        public Crew(SkinnedMeshRenderer skin, Vector3 feet, Quaternion heading, Transform crewRoot, int patrolIndex = -1)
        {
            this.skin = skin;
            this.heading = heading;
            Body = skin.transform.parent;
            Feet = feet;
            Height = skin.bounds.size.y;
            EyeHeight = Mathf.Max(1.4f, skin.bones.First(bone => bone.name == "Head").position.y - feet.y + 0.19f);
            offset = Quaternion.Inverse(heading) * (Body.position - feet);
            ModelRotation = Quaternion.Inverse(heading) * Body.rotation;

            string[] names = { "Thigh.R", "Thigh.L", "Shin.R", "Shin.L", "UpperArm.R", "UpperArm.L", "Head" };
            joints = names.Select(name => System.Array.Find(skin.bones, bone => bone.name == name)).ToArray();
            rest = joints.Select(joint => joint ? joint.localRotation : Quaternion.identity).ToArray();
            axes = joints.Select(joint => joint ? joint.parent.InverseTransformDirection(heading * Vector3.right) : Vector3.right).ToArray();

            var marker = new GameObject(Body.name + " Swap Target");
            marker.transform.SetParent(crewRoot);
            marker.transform.position = Feet;
            Target = marker.AddComponent<CharacterController>();
            Target.height = Height;
            Target.radius = 0.37f;
            Target.center = Vector3.up * (Height * 0.5f);
            Target.stepOffset = 0.2f;
            Health = marker.AddComponent<Health>();
            Hand = Body.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == "Right Hand Socket");

            if (patrolIndex < 0)
                return;

            var plan = Body.GetComponentInParent<PatrolRoute>();
            if (plan && plan.points.Length > 1)
            {
                speed = plan.speed;
                route = plan.points;
                return;
            }

            float side = patrolIndex == 1 ? -1f : 1f;
            speed = 1.3f + patrolIndex * 0.12f;
            route = new[]
            {
                feet + heading * new Vector3(side * 0.68f, 0f, 1.15f + patrolIndex * 0.35f),
                feet + heading * new Vector3(-side * 0.68f, 0f, 2.65f),
                feet + heading * new Vector3(-side * 0.68f, 0f, -0.75f),
                feet + heading * new Vector3(side * 0.68f, 0f, -1.25f)
            };
        }

        public void Control(Transform player)
        {
            Pose(0f, 0f, 0f);
            Target.enabled = false;
            Body.SetParent(player, true);
            Body.SetLocalPositionAndRotation(offset, ModelRotation);
            skin.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        public void Park(Vector3 feet, Quaternion heading, Transform crewRoot)
        {
            Pose(0f, 0f, 0f);
            walking = 0f;
            this.heading = heading;
            Feet = feet;
            Body.SetParent(crewRoot, true);
            Body.SetPositionAndRotation(feet + heading * offset, heading * ModelRotation);
            Target.transform.position = feet;
            Target.enabled = true;
            skin.shadowCastingMode = ShadowCastingMode.On;
        }

        public void Patrol(Bounds bench, float elapsed)
        {
            if (route == null || elapsed <= 0f)
                return;

            Vector3 stop = route[nextStop];
            stop.y = Feet.y;
            if ((stop - Feet).sqrMagnitude < 0.035f)
            {
                nextStop = (nextStop + 1) % route.Length;
                stop = route[nextStop];
                stop.y = Feet.y;
            }

            Vector3 next = AroundBench(stop, bench);
            Vector3 step = Vector3.ClampMagnitude(next - Feet, speed * elapsed);
            Target.Move(step + Vector3.down * (2f * elapsed));
            Vector3 feet = Target.transform.position;
            Vector3 motion = Vector3.ProjectOnPlane(feet - Feet, Vector3.up);
            if (motion.sqrMagnitude > 0.000001f)
                heading = Quaternion.RotateTowards(heading, Quaternion.LookRotation(motion), 430f * elapsed);

            Feet = feet;
            Body.SetPositionAndRotation(Feet + heading * offset, heading * ModelRotation);
            float pace = Mathf.Clamp01(motion.magnitude / (speed * elapsed));
            walking = Mathf.MoveTowards(walking, pace, elapsed * 6f);
            stride += motion.magnitude * 6f;
            Pose(Mathf.Sin(stride) * walking, Mathf.Cos(stride) * walking, 0f);
        }

        public bool Sees(Transform player, Vector3 point, bool cone = true)
        {
            Vector3 sight = point - Eye;
            if (cone && (sight.sqrMagnitude > 18f * 18f || Vector3.Angle(heading * Vector3.forward, sight) > 54f))
                return false;
            return Physics.Raycast(Eye, sight.normalized, out var hit, sight.magnitude + 0.4f, Physics.AllLayers,
                QueryTriggerInteraction.Ignore) && hit.transform.IsChildOf(player);
        }

        public Vector3 Pursue(Vector3 goal)
        {
            if (Time.time >= nextPath || (goal - lastGoal).sqrMagnitude > 4f)
            {
                nextPath = Time.time + 0.7f;
                lastGoal = goal;
                corners = null;
                if (NavMesh.SamplePosition(Feet, out var start, 1.4f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(goal, out var end, 1.8f, NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path))
                {
                    corners = path.corners;
                    corner = 1;
                }
            }
            while (corners != null && corner < corners.Length &&
                   Vector3.ProjectOnPlane(corners[corner] - Feet, Vector3.up).sqrMagnitude < 0.16f)
                corner++;
            return corners != null && corner < corners.Length ? corners[corner] : goal;
        }

        public void Fight(Vector3 enemy, Vector3 next, float elapsed)
        {
            if (elapsed <= 0f)
                return;
            Vector3 flat = Vector3.ProjectOnPlane(enemy - Feet, Vector3.up);
            float distance = flat.magnitude;
            Vector3 step = Vector3.zero;
            if (distance > 0.01f)
            {
                heading = Quaternion.RotateTowards(heading, Quaternion.LookRotation(flat), 360f * elapsed);
                if (distance > 9f || Vector3.ProjectOnPlane(next - enemy, Vector3.up).sqrMagnitude > 0.5f)
                    step = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(next - Feet, Vector3.up), speed * 1.65f * elapsed);
                else if (distance < 2.4f)
                    step = -flat / distance * (speed * 0.8f * elapsed);
            }

            Target.Move(step + Vector3.down * (2f * elapsed));
            Vector3 feet = Target.transform.position;
            float moved = Vector3.ProjectOnPlane(feet - Feet, Vector3.up).magnitude;
            Feet = feet;
            Body.SetPositionAndRotation(Feet + heading * offset, heading * ModelRotation);
            walking = Mathf.MoveTowards(walking, Mathf.Clamp01(moved / Mathf.Max(0.0001f, speed * elapsed)), elapsed * 6f);
            stride += moved * 6f;
            Pose(Mathf.Sin(stride) * walking * 0.4f, Mathf.Cos(stride) * walking, 0f, true);

            if (Gun && Gun.transform.parent == Hand)
            {
                Vector3 aim = enemy + Vector3.up * 1.1f - Gun.transform.position;
                if (aim.sqrMagnitude > 0.01f)
                    Gun.transform.rotation = Quaternion.LookRotation(aim) * Quaternion.Euler(GunStats.For(Gun).AimPitch, 0f, 0f);
            }
        }

        public void Die()
        {
            Hostile = false;
            Target.enabled = false;
            foreach (CarryItem item in Object.FindObjectsByType<CarryItem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (item.Owner != Body)
                    continue;
                Vector3 drop = Feet + heading * new Vector3(Random.Range(-0.5f, 0.5f), 0.35f, Random.Range(0.4f, 0.9f));
                item.Scatter(drop);
            }
            Gun = null;
            Pose(0f, 0f, 0f);
        }

        public void Fall(float elapsed)
        {
            if (fallen >= 1f)
                return;
            fallen = Mathf.MoveTowards(fallen, 1f, elapsed * 2.4f);
            float tip = Mathf.SmoothStep(0f, 1f, fallen);
            Quaternion lying = heading * Quaternion.Euler(-88f * tip, 0f, 0f);
            Body.SetPositionAndRotation(Feet + Vector3.up * (0.16f * tip) + lying * offset, lying * ModelRotation);
        }

        private Vector3 AroundBench(Vector3 stop, Bounds bench)
        {
            if (Feet.y >= bench.max.y - 0.05f)
                return stop;

            bench.Expand(new Vector3(1.05f, 0f, 1.05f));
            if (bench.Contains(new Vector3(Feet.x, bench.center.y, Feet.z)))
            {
                float x = Feet.x < bench.center.x ? bench.min.x - 0.18f : bench.max.x + 0.18f;
                float z = Feet.z < bench.center.z ? bench.min.z - 0.18f : bench.max.z + 0.18f;
                return Mathf.Abs(x - Feet.x) < Mathf.Abs(z - Feet.z)
                    ? new Vector3(x, Feet.y, Feet.z)
                    : new Vector3(Feet.x, Feet.y, z);
            }

            if (!CrossesBench(Feet, stop, bench))
                return stop;

            Vector3 next = stop;
            float best = float.PositiveInfinity;
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = BenchCorner(bench, i);
                float toCorner = Vector3.Distance(Feet, corner);
                if (toCorner < 0.13f || CrossesBench(Feet, corner, bench))
                    continue;

                float remaining = Vector3.Distance(corner, stop);
                if (CrossesBench(corner, stop, bench))
                {
                    remaining = float.PositiveInfinity;
                    for (int j = 0; j < 4; j++)
                    {
                        Vector3 exit = BenchCorner(bench, j);
                        if (j != i && !CrossesBench(corner, exit, bench) && !CrossesBench(exit, stop, bench))
                            remaining = Mathf.Min(remaining, Vector3.Distance(corner, exit) + Vector3.Distance(exit, stop));
                    }
                }

                if (toCorner + remaining >= best)
                    continue;
                best = toCorner + remaining;
                next = corner;
            }
            return next;
        }

        private Vector3 BenchCorner(Bounds bench, int index)
        {
            float x = index < 2 ? bench.min.x - 0.18f : bench.max.x + 0.18f;
            float z = index % 2 == 0 ? bench.min.z - 0.18f : bench.max.z + 0.18f;
            return new Vector3(x, Feet.y, z);
        }

        private static bool CrossesBench(Vector3 start, Vector3 end, Bounds bench)
        {
            start.y = bench.center.y;
            end.y = start.y;
            Vector3 path = end - start;
            float length = path.magnitude;
            return length > 0.001f && bench.IntersectRay(new Ray(start, path / length), out float hit) && hit < length;
        }

        public void Pose(float swing, float bend, float pitch, bool aiming = false)
        {
            SetJoint(0, swing * 26f);
            SetJoint(1, -swing * 26f);
            SetJoint(2, Mathf.Max(0f, bend) * 28f);
            SetJoint(3, Mathf.Max(0f, -bend) * 28f);
            SetJoint(4, aiming ? -80f : -swing * 18f);
            SetJoint(5, swing * 18f);
            SetJoint(6, pitch * 0.65f);
        }

        private void SetJoint(int index, float angle)
        {
            if (joints[index])
                joints[index].localRotation = Quaternion.AngleAxis(angle, axes[index]) * rest[index];
        }
    }
}
