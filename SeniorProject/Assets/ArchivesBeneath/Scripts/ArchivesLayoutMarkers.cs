// ArchivesLayoutMarkers.cs
// Lightweight, gameplay-free marker components used by the generated "Archives Beneath" scene.
//
// They only LABEL the architecture (rooms, connection points, spawn points, interaction points,
// door mounts). They contain no gameplay rules, so you can replace them with your own
// Room / RoomConnection / DoorController / DungeonManager scripts later.
// Namespaced and prefixed "Layout" so they never collide with your real systems.
//
// Place this file anywhere under Assets/ (e.g. Assets/ArchivesBeneath/Scripts/).

using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ArchivesBeneath.Layout
{
    public enum SubjectArea { None, Mathematics, Science, History, English }

    public enum RoomKind
    {
        Surface, Hub, Corridor, SubjectRoom, RestrictedArchive,
        DungeonChamber, ForgottenArchive, VaultChamber
    }

    public enum ConnectionKind
    {
        OpenArch, KeyDoor, KnowledgeDoor, KeyAndKnowledgeDoor,
        SealedStairwell, DungeonPortal, DungeonReturn
    }

    public enum SpawnKind { Player, Enemy, EliteEnemy, Guardian, DungeonReturn }

    public enum InteractionKind
    {
        KnowledgeRepository, UpgradeStation, ObjectiveBoard, SubjectStation, ResearchNotes,
        PuzzleSwitch, PressurePlate, MovablePuzzleBlock, QuestionStation, Collectible, Reward,
        Objective, SynthesisCore, Hazard, MovingPlatform, CollapsingPlatform,
        GuardianArenaCenter, ReturnLift, DisplayPedestal, ReadableTablet
    }

    /// <summary>Identifies one room/chamber. Put on the room's root object.</summary>
    public class LayoutRoom : MonoBehaviour
    {
        public string roomId;
        public string displayName;
        public RoomKind kind;
        public SubjectArea subject;
        public int level;                       // 0, -1, -2, -3
        public Vector3 size = new Vector3(14, 7, 14);
        public Vector3 localCenter;
        public List<LayoutConnection> connections = new List<LayoutConnection>();

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.7f);
            Gizmos.DrawWireCube(localCenter, size);
        }
    }

    /// <summary>Links two rooms (roomB is null for dungeon portals until a dungeon is chosen).</summary>
    public class LayoutConnection : MonoBehaviour
    {
        public string connectionId;
        public ConnectionKind kind;
        public SubjectArea subject;             // subject of a knowledge door / portal
        public LayoutRoom roomA;
        public LayoutRoom roomB;
        public Transform pointA;                // stand position on A's side
        public Transform pointB;                // stand position on B's side
        public LayoutDoorMount doorMount;       // may be null for open passages

        void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            if (pointA && pointB) Gizmos.DrawLine(pointA.position, pointB.position);
            Gizmos.DrawWireSphere(transform.position, 0.3f);
        }
    }

    /// <summary>Sits on every door prefab. A shared DoorController can use these references.</summary>
    public class LayoutDoorMount : MonoBehaviour
    {
        public ConnectionKind kind;
        public SubjectArea subject;
        public Renderer lockIndicator;          // swap its material: red = locked, green = open
        public Transform promptPoint;           // where to show "Press E" / missing requirements
        public Transform symbolSlot;            // subject symbol sits here (knowledge doors)
        public Transform[] leaves;              // hinge transforms to rotate/slide when opening
    }

    public class LayoutSpawn : MonoBehaviour
    {
        public SpawnKind kind;
        [Tooltip("1-9: the debug walker teleports here when that number key is pressed")]
        public int debugHotkey;
        void OnDrawGizmos()
        {
            Gizmos.color = kind == SpawnKind.Player ? Color.green : kind == SpawnKind.DungeonReturn ? Color.cyan : Color.red;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 0.4f);
            Gizmos.DrawRay(transform.position + Vector3.up * 0.5f, transform.forward);
        }
    }

    public class LayoutInteraction : MonoBehaviour
    {
        public InteractionKind kind;
        public SubjectArea subject;
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.1f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.5f, new Vector3(0.6f, 1f, 0.6f));
        }
    }

    /// <summary>Decorative rotation (rings, gears, orbits).</summary>
    public class LayoutSpinner : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float degreesPerSecond = 20f;
        void Update() { transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self); }
    }

    /// <summary>Ping-pongs a transform by an offset (moving platforms).</summary>
    public class LayoutMover : MonoBehaviour
    {
        public Vector3 localOffset = new Vector3(0, 0, 7);
        public float speed = 0.3f;
        Vector3 start;
        void Awake() { start = transform.localPosition; }
        void Update()
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(Time.time * speed, 1f));
            transform.localPosition = start + localOffset * t;
        }
    }

    /// <summary>
    /// Throw-away test controller so the scene is walkable immediately.
    /// WASD move, mouse look, Shift sprint, Space jump, Esc unlock cursor,
    /// keys 1-9 teleport to spawns that have the same debugHotkey.
    /// Delete it when you add your real player.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class LayoutDebugWalker : MonoBehaviour
    {
        public Transform cam;
        public float speed = 6f, sprintSpeed = 11f, jump = 6.5f, gravity = -20f;
        CharacterController cc;
        float pitch, vy;

        void Start()
        {
            cc = GetComponent<CharacterController>();
            Cursor.lockState = CursorLockMode.Locked;
        }

        void Update()
        {
            Vector2 look = LookInput();
            transform.Rotate(0, look.x, 0);
            pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
            if (cam) cam.localRotation = Quaternion.Euler(pitch, 0, 0);

            Vector2 m = MoveInput();
            Vector3 move = (transform.right * m.x + transform.forward * m.y) * (SprintHeld() ? sprintSpeed : speed);
            if (cc.isGrounded) { vy = -1f; if (JumpPressed()) vy = jump; }
            vy += gravity * Time.deltaTime;
            move.y = vy;
            cc.Move(move * Time.deltaTime);

            for (int n = 1; n <= 9; n++)
                if (HotkeyPressed(n)) TeleportTo(n);

            if (EscPressed()) Cursor.lockState = CursorLockMode.None;
        }

        void TeleportTo(int n)
        {
            foreach (var s in FindObjectsByType<LayoutSpawn>(FindObjectsSortMode.None))
            {
                if (s.debugHotkey != n) continue;
                cc.enabled = false;
                transform.SetPositionAndRotation(s.transform.position + Vector3.up * 0.1f, Quaternion.Euler(0, s.transform.eulerAngles.y, 0));
                cc.enabled = true;
                vy = 0;
                return;
            }
        }

#if ENABLE_INPUT_SYSTEM
        static Vector2 MoveInput()
        {
            var k = Keyboard.current; if (k == null) return Vector2.zero;
            return new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0),
                               (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
        }
        static Vector2 LookInput() { var m = Mouse.current; return m == null ? Vector2.zero : m.delta.ReadValue() * 0.1f; }
        static bool SprintHeld() { var k = Keyboard.current; return k != null && k.leftShiftKey.isPressed; }
        static bool JumpPressed() { var k = Keyboard.current; return k != null && k.spaceKey.wasPressedThisFrame; }
        static bool EscPressed() { var k = Keyboard.current; return k != null && k.escapeKey.wasPressedThisFrame; }
        static bool HotkeyPressed(int n) { var k = Keyboard.current; return k != null && k[(Key)((int)Key.Digit1 + n - 1)].wasPressedThisFrame; }
#else
        static Vector2 MoveInput() { return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")); }
        static Vector2 LookInput() { return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2f; }
        static bool SprintHeld() { return Input.GetKey(KeyCode.LeftShift); }
        static bool JumpPressed() { return Input.GetKeyDown(KeyCode.Space); }
        static bool EscPressed() { return Input.GetKeyDown(KeyCode.Escape); }
        static bool HotkeyPressed(int n) { return Input.GetKeyDown(KeyCode.Alpha1 + n - 1); }
#endif
    }
}
