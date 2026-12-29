using UnityEngine;

namespace TheChain
{
    // The explorer the player walks around with. Built from primitives like the rest of the game.
    public class ExplorePlayer : MonoBehaviour
    {
        public Vector2 input;          // x = right, y = forward (world +Z)
        public float speed = 3.2f;
        public float backSpeed = 1f;   // share of the speed when walking backwards
        CharacterController cc;
        Transform model, armL, armR, legL, legR;
        float vy, walk;
        const float TurnSpeed = 110f;
        public float Yaw => model.eulerAngles.y;
        public void Turn(float degrees) => model.Rotate(0, degrees, 0, Space.World);
        public float Bob => Mathf.Abs(Mathf.Sin(walk)) * 0.04f;

        public Vector3 Forward => model.forward;

        public static ExplorePlayer Create(Transform parent, Vector3 pos, float facingYaw)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = 2; // Ignore Raycast: taps go past the explorer
            var p = go.AddComponent<ExplorePlayer>();
            p.cc = go.AddComponent<CharacterController>();
            p.cc.height = 1.7f; p.cc.radius = 0.3f; p.cc.center = new Vector3(0, 0.87f, 0);
            p.cc.stepOffset = 0.25f; p.cc.skinWidth = 0.03f;
            p.BuildModel();
            p.model.rotation = Quaternion.Euler(0, facingYaw, 0);
            return p;
        }

        void BuildModel()
        {
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            var cloak = Build.Mat(new Color(0.32f, 0.2f, 0.12f));
            var shirt = Build.Mat(new Color(0.62f, 0.52f, 0.36f));
            var skin = Build.Mat(new Color(0.85f, 0.66f, 0.5f));
            var dark = Build.Mat(new Color(0.12f, 0.1f, 0.09f));

            Part(PrimitiveType.Capsule, new Vector3(0, 1.0f, 0), new Vector3(0.5f, 0.42f, 0.34f), shirt);
            Part(PrimitiveType.Cylinder, new Vector3(0, 0.98f, -0.06f), new Vector3(0.56f, 0.3f, 0.38f), cloak);   // cloak over the back
            Part(PrimitiveType.Sphere, new Vector3(0, 1.55f, 0), new Vector3(0.36f, 0.38f, 0.36f), skin);
            Part(PrimitiveType.Sphere, new Vector3(0, 1.62f, -0.03f), new Vector3(0.4f, 0.3f, 0.4f), cloak);        // hood
            Part(PrimitiveType.Sphere, new Vector3(-0.08f, 1.57f, 0.16f), Vector3.one * 0.06f, dark);               // eyes show which way we face
            Part(PrimitiveType.Sphere, new Vector3(0.08f, 1.57f, 0.16f), Vector3.one * 0.06f, dark);
            Part(PrimitiveType.Cube, new Vector3(0.2f, 0.85f, -0.2f), new Vector3(0.18f, 0.22f, 0.12f), Look.Wood(new Color(0.5f, 0.35f, 0.2f))); // satchel

            armL = Limb(new Vector3(-0.3f, 1.25f, 0), 0.5f, shirt);
            armR = Limb(new Vector3(0.3f, 1.25f, 0), 0.5f, shirt);
            legL = Limb(new Vector3(-0.12f, 0.72f, 0), 0.7f, dark);
            legR = Limb(new Vector3(0.12f, 0.72f, 0), 0.7f, dark);
        }

        GameObject Part(PrimitiveType t, Vector3 pos, Vector3 scale, Material m, Transform parent = null)
        {
            var g = Build.Prim(t, parent ?? model, pos, scale, m);
            Object.Destroy(g.GetComponent<Collider>());
            return g;
        }

        // A limb that swings from its top (pivot).
        Transform Limb(Vector3 pivot, float length, Material m)
        {
            var t = new GameObject("Limb").transform;
            t.SetParent(model, false);
            t.localPosition = pivot;
            Part(PrimitiveType.Capsule, new Vector3(0, -length / 2, 0), new Vector3(0.14f, length / 2, 0.14f), m, t);
            return t;
        }

        void Update()
        {
            // First person: up/down walk forward/back, left/right turn.
            model.Rotate(0, input.x * TurnSpeed * Time.deltaTime, 0, Space.World);
            var move = model.forward * input.y * (input.y < 0 ? backSpeed : 1);
            bool moving = move.sqrMagnitude > 0.01f;
            if (moving) walk += Time.deltaTime * 9f * move.magnitude;
            else walk = Mathf.MoveTowards(walk, Mathf.Round(walk / Mathf.PI) * Mathf.PI, Time.deltaTime * 6f);

            float swing = Mathf.Sin(walk) * 35f;
            armL.localRotation = Quaternion.Euler(swing, 0, 0);
            armR.localRotation = Quaternion.Euler(-swing, 0, 0);
            legL.localRotation = Quaternion.Euler(-swing, 0, 0);
            legR.localRotation = Quaternion.Euler(swing, 0, 0);

            vy = cc.isGrounded ? -1f : vy - 20f * Time.deltaTime;
            cc.Move((move * speed + Vector3.up * vy) * Time.deltaTime);
        }
    }

    // First-person camera: sits at the explorer's eyes, tilted a little down so things on tables and floors stay in view.
    public class FollowCam : MonoBehaviour
    {
        public Transform target;
        const float EyeHeight = 1.6f;
        public float pitch = 14f;          // look up/down (drag on the screen)
        public bool inspecting;            // zoomed in on an object
        public Vector3 iPos, iLook;
        ExplorePlayer player;
        bool returning;

        public void Snap()
        {
            player = target.GetComponent<ExplorePlayer>();
            var cam = GetComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 62;
            foreach (var r in target.GetComponentsInChildren<Renderer>()) r.enabled = false; // the explorer's own body is hidden
            transform.position = EyePos;
            transform.rotation = EyeRot;
        }

        Vector3 EyePos => target.position + Vector3.up * (EyeHeight + player.Bob);
        Quaternion EyeRot => Quaternion.Euler(pitch, player.Yaw, 0);

        void LateUpdate()
        {
            if (target == null || player == null) return;
            if (inspecting) returning = true;
            if (inspecting)
            {
                // Glide in to the close-up view.
                float k = 1 - Mathf.Exp(-7f * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, iPos, k);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(iLook - iPos), k);
                return;
            }
            // Walking: sit at the eyes. Glide back if we were just zoomed in.
            if (returning && (transform.position - EyePos).magnitude < 0.03f) returning = false;
            if (returning)
            {
                float k = 1 - Mathf.Exp(-9f * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, EyePos, k);
                transform.rotation = Quaternion.Slerp(transform.rotation, EyeRot, k);
            }
            else
            {
                transform.position = EyePos;
                transform.rotation = EyeRot;
            }
        }

        void OnDisable()
        {
            var cam = GetComponent<Camera>();
            cam.nearClipPlane = 0.3f;
            cam.fieldOfView = 50;
        }
    }

    // Something the player can use when standing next to it.
    public class Interactable : MonoBehaviour
    {
        public string prompt;
        public System.Action use;
        public float range = 1.6f;
        public bool on = true;
        public float markerHeight = 1.2f;
    }

    // A gate in a doorway. Sinks into the floor when opened.
    public class Gate : MonoBehaviour
    {
        bool opening;
        public bool IsOpen { get; private set; }

        public void Open(bool instant = false)
        {
            if (IsOpen) return;
            IsOpen = true;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var i in GetComponentsInChildren<Interactable>()) i.on = false;
            if (instant) gameObject.SetActive(false);
            else { opening = true; Sfx.Play(Sfx.Turn); }
        }

        void Update()
        {
            if (!opening) return;
            transform.position += Vector3.down * Time.deltaTime * 1.4f;
            if (transform.localPosition.y < -3f) { opening = false; gameObject.SetActive(false); }
        }
    }

    public class Spin : MonoBehaviour
    {
        public Vector3 speed = new Vector3(0, 90, 0);
        void Update() => transform.Rotate(speed * Time.deltaTime, Space.World);
    }
}
