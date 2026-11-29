using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[DefaultExecutionOrder(10)]
[RequireComponent(typeof(Player), typeof(PlayerCarry), typeof(CharacterController))]
public sealed class FirstPersonCrew : MonoBehaviour
{
    private const float SwapDistance = 18f;
    private const float SwapCooldown = 5f;
    private const float ZoomTime = 0.22f;

    private Player player;
    private PlayerCarry carry;
    private CharacterController controller;
    private Camera view;
    private Transform crewRoot;
    private Collider bench;
    private Crew[] crew;
    private Crew current;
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

    private void Start()
    {
        player = GetComponent<Player>();
        carry = GetComponent<PlayerCarry>();
        controller = GetComponent<CharacterController>();
        view = carry.view.GetComponent<Camera>();
        crewRoot = transform.parent;
        bench = crewRoot.Find("Prop Bench").GetComponent<Collider>();
        var body = transform.GetComponentInChildren<SkinnedMeshRenderer>();
        current = new Crew(body, transform.position, transform.rotation, crewRoot);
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
        Activate(current);
        swap = new InputAction("Swap Character", InputActionType.Button, "<Keyboard>/q");
        swap.Enable();
    }

    private void Update()
    {
        if (swap == null || !GameManager.Gary || GameManager.Gary.GetState() != GameState.Playing)
        {
            target = null;
            return;
        }

        Bounds benchBounds = bench.bounds;
        foreach (Crew member in crew)
        {
            if (member != current && member != switchingTo)
                member.Patrol(benchBounds, Time.deltaTime);
        }

        if (player.ChangingCharacter)
            return;

        target = LookAtCrew();
        if (target != null && Time.unscaledTime >= readyAt && swap.WasPressedThisFrame())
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
        arm.transform.localPosition = armPosition + new Vector3(swing * 0.018f,
            raised - Mathf.Abs(swing) * 0.026f - lowered, extended);
    }

    private Crew LookAtCrew()
    {
        if (!Physics.Raycast(view.transform.position, view.transform.forward, out var hit, SwapDistance,
                Physics.AllLayers, QueryTriggerInteraction.Ignore))
            return null;
        return System.Array.Find(crew, member => member.Target == hit.collider);
    }

    private IEnumerator ChangeCharacter(Crew next)
    {
        player.ChangingCharacter = true;
        switchingTo = next;
        target = null;
        yield return Zoom(normalFov, normalFov * 0.58f);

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
        player.ChangingCharacter = false;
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
        current = member;
        member.Control(transform);
        view.transform.localPosition = new Vector3(0f, member.EyeHeight, 0.12f);
        controller.height = member.Height;
        controller.center = Vector3.up * (member.Height * 0.5f);
        walking = 0f;
        stride = 0f;
        carry.SetHand(CreateArm(member));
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
        if (target == null || player.ChangingCharacter)
            return;
        float remaining = readyAt - Time.unscaledTime;
        string hint = remaining > 0f ? $"Swap ready in {remaining:F1}s" : $"Q  Take over {target.Body.name}";
        var rect = new Rect((Screen.width - 220f) * 0.5f, Screen.height * 0.5f + 16f, 220f, 26f);
        GUI.Box(rect, hint);
    }

    private void OnDestroy()
    {
        swap?.Dispose();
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

            if (patrolIndex < 0)
                return;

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

        public void Pose(float swing, float bend, float pitch)
        {
            SetJoint(0, swing * 26f);
            SetJoint(1, -swing * 26f);
            SetJoint(2, Mathf.Max(0f, bend) * 28f);
            SetJoint(3, Mathf.Max(0f, -bend) * 28f);
            SetJoint(4, -swing * 18f);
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
