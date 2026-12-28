using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FlyingColors
{
    [BepInPlugin(Guid, "Flying Colors", Version)]
    [BepInDependency(DeftHands.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "DogEggz.FlyingColors";
        public const string Version = "1.0.2";

        internal static ManualLogSource Log;
        internal static string Folder;
        internal static ConfigEntry<float> HaulSpeed;

        private void Awake()
        {
            Log = Logger;
            Folder = Path.GetDirectoryName(Info.Location);
            var parts = AccessTools.GetTypesFromAssembly(typeof(Plugin).Assembly);
            try
            {
                foreach (var part in parts)
                {
                    RuntimeHelpers.RunClassConstructor(part.TypeHandle);
                }
            }
            catch (Exception problem)
            {
                Log.LogError("Flying Colors is off: a part of it could not be set up, most likely because this version of the game lacks something it looks up. " + (problem.InnerException ?? problem).Message);
                return;
            }
            HaulSpeed = Config.Bind("Flag", "Raise and lower speed", 1f, new ConfigDescription("How fast a flag goes up and down. 1 is normal. Shift doubles it.", new TenthsRange(0.5f, 3f)));
            KeyPanel.Bind(Config);
            Pictures.Prepare();
            gameObject.AddComponent<Hands>();
            var harmony = new Harmony(Guid);
            foreach (var part in parts)
            {
                try
                {
                    harmony.CreateClassProcessor(part).Patch();
                }
                catch (Exception problem)
                {
                    Log.LogError("A part of Flying Colors is off (" + part.Name + "): this version of the game has nothing for it to hook. " + problem.Message);
                }
            }
            BepInEx.PluginInfo other;
            if (Chainloader.PluginInfos.TryGetValue(DeftHands.Guid, out other) && other.Instance)
            {
                DeftHands.Ask(other.Instance.GetType().Assembly);
            }
        }
    }

    internal delegate void KeyDrawer(ConfigEntryBase entry, ref bool typing);

    internal sealed class ConfigurationManagerAttributes
    {
        public KeyDrawer CustomHotkeyDrawer;
        public bool? HideDefaultButton;
        public bool? HideSettingName;
        public bool? Browsable;
    }

    internal sealed class TenthsRange : AcceptableValueRange<float>
    {
        internal TenthsRange(float least, float most) : base(least, most)
        {
        }

        public override object Clamp(object value)
        {
            return Mathf.Round((float)base.Clamp(value) * 10f) / 10f;
        }
    }

    internal sealed class SetKey
    {
        private readonly ConfigEntry<KeyboardShortcut> entry;
        private readonly InputName? game;

        internal readonly GUIContent Label;

        internal SetKey(ConfigFile file, string section, string key, KeyCode first, InputName? game, string shown, string tip)
        {
            entry = file.Bind(section, key, new KeyboardShortcut(first), new ConfigDescription(tip, null, new ConfigurationManagerAttributes { Browsable = false }));
            entry.SettingChanged += (sender, change) => Hints.Renew();
            this.game = game;
            Label = new GUIContent(shown, tip);
        }

        private KeyCode Own => entry.Value.MainKey;

        internal string Section => entry.Definition.Section;
        internal bool Down => Own != KeyCode.None ? Input.GetKeyDown(Own) : game.HasValue && GameInput.GetKeyDown(game.Value);
        internal bool Held => Own != KeyCode.None ? Input.GetKey(Own) : game.HasValue && GameInput.GetKey(game.Value);

        internal string Name
        {
            get
            {
                var key = Own == KeyCode.None && game.HasValue ? GameInput.GetKeyCode(game.Value, false, false) : Own;
                return key == KeyCode.None ? "-" : key.ToString();
            }
        }

        internal void Set(KeyCode key)
        {
            entry.Value = new KeyboardShortcut(key);
        }

        internal void Reset()
        {
            entry.Value = (KeyboardShortcut)entry.DefaultValue;
        }
    }

    internal static class KeyPanel
    {
        private const string Title = "Key bindings";
        private const float Column = 160f;

        internal static SetKey Longer;
        internal static SetKey Shorter;
        internal static SetKey Thicker;
        internal static SetKey Thinner;
        internal static SetKey Bigger;
        internal static SetKey Smaller;
        internal static SetKey[] All;

        private static SetKey waiting;
        private static KeyCode[] codes;
        private static bool open;

        internal static void Bind(ConfigFile file)
        {
            Longer = new SetKey(file, "Flagstaff", "Longer key", KeyCode.None, InputName.RotateH, "Increase length", "Makes a flagstaff longer. With the mouse wheel: leans it.");
            Shorter = new SetKey(file, "Flagstaff", "Shorter key", KeyCode.None, InputName.RotateV, "Decrease length", "Makes a flagstaff shorter.");
            Thicker = new SetKey(file, "Flagstaff", "Thicker key", KeyCode.O, null, "Increase diameter", "Makes a flagstaff thicker.");
            Thinner = new SetKey(file, "Flagstaff", "Thinner key", KeyCode.L, null, "Decrease diameter", "Makes a flagstaff thinner.");
            Bigger = new SetKey(file, "Flag", "Bigger key", KeyCode.None, InputName.RotateH, "Increase size", "Makes a hung flag bigger.");
            Smaller = new SetKey(file, "Flag", "Smaller key", KeyCode.None, InputName.RotateV, "Decrease size", "Makes a hung flag smaller.");
            All = new[] { Longer, Shorter, Thicker, Thinner, Bigger, Smaller };
            file.Bind(Title, Title, "", new ConfigDescription("Show or hide the mod's keys.", null, new ConfigurationManagerAttributes { CustomHotkeyDrawer = Draw, HideDefaultButton = true, HideSettingName = true }));
        }

        private static void Draw(ConfigEntryBase entry, ref bool typing)
        {
            bool shown = open;
            GUILayout.BeginVertical();
            if (GUILayout.Button((shown ? "[-] " : "[+] ") + Title, GUILayout.ExpandWidth(true)))
            {
                open = !shown;
                waiting = null;
            }
            for (int i = 0; shown && i < All.Length; i++)
            {
                if (i == 0 || All[i].Section != All[i - 1].Section)
                {
                    GUILayout.Label(All[i].Section);
                }
                Row(All[i]);
            }
            GUILayout.EndVertical();
            typing = waiting != null;
        }

        private static void Row(SetKey key)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(key.Label, GUILayout.Width(Column));
            if (waiting == key)
            {
                GUILayout.Label("Press a key", GUILayout.ExpandWidth(true));
                GUIUtility.keyboardControl = -1;
                if (GUILayout.Button("Cancel", GUILayout.ExpandWidth(false)))
                {
                    waiting = null;
                }
                else if (Event.current.type == EventType.KeyUp)
                {
                    Take(Event.current.keyCode);
                }
                else if (Event.current.type == EventType.Repaint)
                {
                    Read();
                }
            }
            else
            {
                if (GUILayout.Button(key.Name, GUILayout.ExpandWidth(true)))
                {
                    waiting = key;
                }
                if (GUILayout.Button("Reset", GUILayout.ExpandWidth(false)))
                {
                    key.Reset();
                }
            }
            GUILayout.EndHorizontal();
        }

        private static void Read()
        {
            var input = UnityInput.Current;
            if (codes == null)
            {
                codes = input.SupportedKeyCodes.Where(code => code != KeyCode.None && code != KeyCode.Mouse0).ToArray();
            }
            foreach (var code in codes)
            {
                if (input.GetKeyUp(code))
                {
                    Take(code);
                    return;
                }
            }
        }

        private static void Take(KeyCode code)
        {
            if (code == KeyCode.None)
            {
                return;
            }
            if (code != KeyCode.Escape)
            {
                waiting.Set(code);
            }
            waiting = null;
        }
    }

    internal static class DeftHands
    {
        internal const string Guid = "com.keevi.defthands";

        internal static void Ask(Assembly types)
        {
            try
            {
                var rules = Activator.CreateInstance(types.GetType("DeftHands.Api.ItemRules", true));
                Func<PickupableItem, bool> staffs = item => item is Flagstaff;
                Func<PickupableItem, bool> always = item => true;
                rules.GetType().GetField("IsPaused").SetValue(rules, always);
                types.GetType("DeftHands.Api.DeftHandsApi", true).GetMethod("AddRules").Invoke(null, new[] { staffs, rules });
            }
            catch (Exception problem)
            {
                Plugin.Log.LogWarning("Deft Hands could not be told to leave a held flagstaff alone: " + problem.Message);
            }
        }
    }

    [HarmonyPatch(typeof(SceneManager), "Internal_SceneLoaded")]
    internal static class SceneThere
    {
        private static void Finalizer(Scene scene)
        {
            try
            {
                Sellers.OnSceneLoaded(scene);
            }
            catch (Exception problem)
            {
                Plugin.Log.LogError("The flag seller could not be set up in " + scene.name + ". " + problem);
            }
        }
    }

    [HarmonyPatch(typeof(PrefabsDirectory), "Start")]
    internal static class DirectoryPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Prefix(PrefabsDirectory __instance)
        {
            try
            {
                FlagPack.Register(__instance);
            }
            catch (Exception problem)
            {
                Plugin.Log.LogError("Flag packs are off: they could not be added to the game's items. " + problem);
            }
            try
            {
                Flagstaff.Register(__instance);
            }
            catch (Exception problem)
            {
                Plugin.Log.LogError("Flagstaffs are off: they could not be added to the game's items. " + problem);
            }
        }
    }

    internal static class RegionItems
    {
        private const int Step = 2;

        private static Transform shelf;

        internal static int Number(int first, int region)
        {
            return first + Step * region;
        }

        internal static GameObject New(int number, string name)
        {
            if (!shelf)
            {
                var holder = new GameObject("FlyingColors templates");
                holder.SetActive(false);
                Object.DontDestroyOnLoad(holder);
                shelf = holder.transform;
            }
            var made = new GameObject(number + " " + name);
            made.transform.SetParent(shelf, false);
            return made;
        }

        internal static bool Free(PrefabsDirectory directory, int first, string what)
        {
            for (int region = 0; region < FlagCatalog.Folders.Length; region++)
            {
                int number = Number(first, region);
                if (number < directory.directory.Length && directory.directory[number])
                {
                    Plugin.Log.LogError("Item number " + number + " is used by another mod; " + what + " are off.");
                    return false;
                }
            }
            return true;
        }

        internal static void Add(PrefabsDirectory directory, int first, GameObject[] templates)
        {
            int last = Number(first, templates.Length - 1);
            if (directory.directory.Length <= last)
            {
                Array.Resize(ref directory.directory, last + 1);
            }
            for (int region = 0; region < templates.Length; region++)
            {
                directory.directory[Number(first, region)] = templates[region];
            }
        }
    }

    public sealed class Hands : MonoBehaviour
    {
        private const float RepeatAfter = 0.4f;
        private const float RepeatEvery = 0.08f;
        private const float WheelShare = 25f;

        internal static readonly AccessTools.FieldRef<GoPointer, GoPointerButton> PointedAt = AccessTools.FieldRefAccess<GoPointer, GoPointerButton>("pointedAtButton");
        private static Hands instance;

        private int pushed = -1;
        private bool waits;
        private float again;

        internal static GoPointer Pointer;

        internal static MonoBehaviour Host => instance;

        private void Awake()
        {
            instance = this;
            enabled = false;
        }

        internal static void Watch()
        {
            if (instance)
            {
                instance.enabled = Hoist.All.Count > 0 || Flagstaff.All.Count > 0;
            }
        }

        private void Update()
        {
            if (!Pointer || FlagPage.Busy || GameState.inCursorMenu || GameState.sleeping || BoatCamera.on)
            {
                return;
            }
            var item = Pointer.GetHeldItem();
            var button = PointedAt(Pointer);
            var staff = (item ? item : button) as Flagstaff;
            if (staff && staff.Sizable)
            {
                float wheel = item && KeyPanel.Longer.Held ? GameInput.GetScrollAxis() * WheelShare : 0f;
                if (wheel != 0f)
                {
                    staff.Turn(0f, wheel);
                    pushed = -1;
                }
                int key = Pushed(item);
                if (key >= 0 && staff.Resize(key == 0 ? 1 : key == 1 ? -1 : 0, key == 2 ? 1 : key == 3 ? -1 : 0))
                {
                    UISoundPlayer.instance.PlaySmallItemDropSound();
                }
                return;
            }
            pushed = -1;
            var flag = button as HungFlag;
            if (item || !flag)
            {
                return;
            }
            int step = KeyPanel.Bigger.Down ? 1 : KeyPanel.Smaller.Down ? -1 : 0;
            if (step != 0)
            {
                if (flag.Step(step))
                {
                    UISoundPlayer.instance.PlaySmallItemDropSound();
                }
            }
            else if (GameInput.GetKeyDown(InputName.Activate))
            {
                FlagPage.Open(flag);
            }
        }

        private int Pushed(bool inHand)
        {
            for (int i = 0; i < 4; i++)
            {
                if (KeyPanel.All[i].Down)
                {
                    pushed = i;
                    again = Time.unscaledTime + RepeatAfter;
                    waits = inHand && i == 0;
                    return waits ? -1 : i;
                }
            }
            if (pushed < 0)
            {
                return -1;
            }
            if (!KeyPanel.All[pushed].Held)
            {
                int late = waits ? pushed : -1;
                pushed = -1;
                return late;
            }
            if (Time.unscaledTime < again)
            {
                return -1;
            }
            again = Time.unscaledTime + RepeatEvery;
            waits = false;
            return pushed;
        }
    }

    [HarmonyPatch(typeof(GoPointer), "DoRaycast")]
    internal static class LookThrough
    {
        private static bool OnMast(Transform met)
        {
            return met.GetComponent<Mast>() || met.parent && met.parent.GetComponent<Mast>();
        }

        private static void Postfix(GoPointer __instance, Ray ___raycastRay, RaycastHit ___hit, PickupableItem ___heldItem, ref GoPointerButton ___pointedAtButton)
        {
            if (Hoist.All.Count == 0 && Flagstaff.All.Count == 0 || GameState.inCursorMenu || GameState.sleeping || GameState.inBed || BoatCamera.on)
            {
                return;
            }
            if (!___pointedAtButton && !___heldItem && ___hit.collider && Flagstaff.All.Count > 0)
            {
                var nailed = ___hit.collider.GetComponent<Flagstaff>();
                if (nailed && nailed.nailed && nailed.sold && nailed.HasLantern)
                {
                    ___pointedAtButton = nailed;
                    nailed.Look(__instance);
                    return;
                }
            }
            if (Hoist.All.Count == 0)
            {
                return;
            }
            GoPointerButton behind;
            if (___pointedAtButton is HungFlag)
            {
                behind = Hoist.RopeOn(___raycastRay);
            }
            else
            {
                bool through = ___pointedAtButton ? ___pointedAtButton is GPButtonRatlines : ___hit.collider && OnMast(___hit.transform);
                if (___pointedAtButton && !through)
                {
                    return;
                }
                behind = through ? Hoist.Behind(___raycastRay) : null;
                if (!behind)
                {
                    behind = Hoist.Around(___raycastRay);
                }
            }
            if (behind && behind != ___pointedAtButton)
            {
                if (___pointedAtButton)
                {
                    ___pointedAtButton.ForceUnlook();
                }
                ___pointedAtButton = behind;
                behind.Look(__instance);
            }
        }
    }

    [HarmonyPatch(typeof(LookUI))]
    internal static class LookWords
    {
        private static readonly Action<LookUI> ShowLeft = AccessTools.MethodDelegate<Action<LookUI>>(AccessTools.Method(typeof(LookUI), "ShowLicon"));
        private static readonly Action<LookUI> ShowRight = AccessTools.MethodDelegate<Action<LookUI>>(AccessTools.Method(typeof(LookUI), "ShowRicon"));
        private static readonly Action<LookUI> ShowNone = AccessTools.MethodDelegate<Action<LookUI>>(AccessTools.Method(typeof(LookUI), "HideIcons"));

        [HarmonyPatch("RegisterPointer")]
        [HarmonyPostfix]
        private static void Register(GoPointer goPointer)
        {
            Hands.Pointer = goPointer;
        }

        [HarmonyPatch("ShowHoldText")]
        [HarmonyPostfix]
        private static void Hold(LookUI __instance, PickupableItem item, TextMesh ___controlsText)
        {
            if (FlagPage.Shown)
            {
                __instance.ClearText();
                return;
            }
            var staff = item as Flagstaff;
            if (staff && staff.sold && Settings.controlsTextEnabled)
            {
                if (staff.HasLantern)
                {
                    ShowRight(__instance);
                }
                ___controlsText.text = staff.HasLantern ? "length\ndiameter\nuse" : "length\ndiameter";
                Hints.StaffKeys(__instance, staff.HasLantern ? 3 : 2);
            }
            var pack = item as FlagPack;
            if (!pack || !pack.sold || !Settings.controlsTextEnabled)
            {
                return;
            }
            if (pack.Aimed == null)
            {
                ShowRight(__instance);
                ___controlsText.text = "choose flag";
            }
            else if (Hoist.Room(pack.Aimed, pack.Size))
            {
                ShowRight(__instance);
                ___controlsText.text = "hang flag";
            }
            else
            {
                ___controlsText.text = Hoist.On(pack.Aimed) ? "haul the flags up first" : "too short for a flag";
            }
        }

        [HarmonyPatch("ShowLookText")]
        [HarmonyPostfix]
        private static void Look(LookUI __instance, GoPointerButton button, GoPointer ___pointer, TextMesh ___controlsText)
        {
            var staff = button as Flagstaff;
            if (staff)
            {
                __instance.transform.position = ___pointer.pointer.position;
                __instance.transform.LookAt(Camera.main.transform);
            }
            if (!Settings.controlsTextEnabled)
            {
                return;
            }
            var inHand = ___pointer.GetHeldItem();
            if (staff && staff.sold)
            {
                if (!inHand && staff.nailed)
                {
                    ShowNone(__instance);
                    ShowRight(__instance);
                    ___controlsText.text = "\nuse";
                }
                else if (!inHand)
                {
                    if (staff.HasLantern)
                    {
                        ShowRight(__instance);
                    }
                    if (staff.Sizable)
                    {
                        ___controlsText.text = staff.HasLantern ? "length\ndiameter\npick up\nuse" : "length\ndiameter\npick up\n";
                        Hints.StaffKeys(__instance, 4);
                    }
                    else if (staff.HasLantern)
                    {
                        ___controlsText.text = "pick up\nuse";
                    }
                }
                else if (staff.HasLantern && inHand is ShipItemLanternFuel)
                {
                    ShowLeft(__instance);
                    ___controlsText.text = "replace candle\n";
                }
            }
            var hoist = button as Hoist;
            if (hoist && hoist.IsStickyClicked())
            {
                ___controlsText.text = hoist.HaulWords;
                return;
            }
            var lying = button as FlagPack;
            if (lying && lying.sold && !inHand)
            {
                ShowRight(__instance);
                ___controlsText.text = "pick up\nchoose flag";
                return;
            }
            var flag = button as HungFlag;
            var pack = inHand as FlagPack;
            bool aimed = pack && pack.Aimed != null;
            bool room = aimed && Hoist.Room(pack.Aimed, pack.Size);
            if (hoist)
            {
                ShowLeft(__instance);
                ___controlsText.text = aimed && !room ? "haul the flags up first\n" : "haul\n";
            }
            else if (flag)
            {
                if (flag.Takeable)
                {
                    ShowLeft(__instance);
                }
                if (!inHand)
                {
                    ShowRight(__instance);
                    ___controlsText.text = flag.Takeable ? "size\ntake down\nchoose flag" : "size\nlower it first\nchoose flag";
                    Hints.FlagKeys(__instance, 3);
                }
                else if (pack && !aimed)
                {
                    ShowRight(__instance);
                    ___controlsText.text = flag.Takeable ? "take down\nchoose flag" : "lower it first\nchoose flag";
                }
                else
                {
                    ___controlsText.text = flag.Takeable ? "take down\n" : "lower it first\n";
                }
            }
            if (room)
            {
                ShowRight(__instance);
                ___controlsText.text = hoist ? "haul\nhang flag" : button is GPButtonRopeWinch || button is GPButtonSteeringWheel ? "use\nhang flag" : "\nhang flag";
            }
        }
    }

    internal static class Hints
    {
        private const float Ahead = 0.75f;
        private const float Below = 0.37f;

        private static readonly AccessTools.FieldRef<LookUI, TextMesh> LeftKey = AccessTools.FieldRefAccess<LookUI, TextMesh>("textLicon");
        private static readonly AccessTools.FieldRef<LookUI, TextMesh> RightKey = AccessTools.FieldRefAccess<LookUI, TextMesh>("textRIcon");
        private static readonly AccessTools.FieldRef<LookUI, Renderer> RightMouse = AccessTools.FieldRefAccess<LookUI, Renderer>("mouseRIcon");
        private static readonly AccessTools.FieldRef<LookUI, TextMesh> Small = AccessTools.FieldRefAccess<LookUI, TextMesh>("hintText");
        private static readonly TextMesh[] boxes = new TextMesh[2];
        private static readonly string[] keys = new string[2];

        private static LookUI owner;
        private static Vector3 lowest;
        private static Vector3 step;
        private static int seen = -2;
        private static string longer;
        private static string thicker;
        private static string bigger;
        private static Transform place;
        private static TextMesh line;
        private static string written;
        private static bool showing;

        internal static string Notice(Flagstaff staff)
        {
            Read();
            return "Flagstaff " + staff.description + " (" + longer + ": length, " + thicker + ": diameter)";
        }

        internal static void StaffKeys(LookUI ui, int lines)
        {
            Read();
            if (Ready(ui))
            {
                Show(0, longer, lines);
                Show(1, thicker, lines - 1);
            }
        }

        internal static void FlagKeys(LookUI ui, int lines)
        {
            Read();
            if (Ready(ui))
            {
                Show(0, bigger, lines);
            }
        }

        internal static void Renew()
        {
            seen = -2;
        }

        internal static void Hide(LookUI ui)
        {
            if (!showing || ui != owner)
            {
                return;
            }
            showing = false;
            for (int i = 0; i < boxes.Length; i++)
            {
                if (boxes[i] && boxes[i].gameObject.activeSelf)
                {
                    boxes[i].gameObject.SetActive(false);
                }
            }
        }

        internal static void Line(GoPointer pointer, Flagstaff staff)
        {
            bool on = staff && staff.sold && pointer.lookUI && GameState.playing && !GameState.inCursorMenu && !GameState.sleeping && !BoatCamera.on;
            if (on && !place)
            {
                Copy(pointer.lookUI);
            }
            if (!place)
            {
                return;
            }
            if (place.gameObject.activeSelf != on)
            {
                place.gameObject.SetActive(on);
            }
            if (!on)
            {
                return;
            }
            var eye = pointer.transform;
            place.position = eye.position + eye.forward * Ahead + Vector3.down * Below;
            place.LookAt(eye);
            if (!ReferenceEquals(written, staff.HeldWords))
            {
                line.text = written = staff.HeldWords;
            }
        }

        private static void Read()
        {
            if (Time.frameCount > seen + 1)
            {
                longer = KeyPanel.Longer.Name + "/" + KeyPanel.Shorter.Name;
                thicker = KeyPanel.Thicker.Name + "/" + KeyPanel.Thinner.Name;
                bigger = KeyPanel.Bigger.Name + "/" + KeyPanel.Smaller.Name;
            }
            seen = Time.frameCount;
        }

        private static void Show(int box, string key, int above)
        {
            if (!ReferenceEquals(keys[box], key))
            {
                boxes[box].text = keys[box] = key;
            }
            boxes[box].transform.localPosition = lowest - step * (above - 1);
            boxes[box].gameObject.SetActive(true);
            showing = true;
        }

        private static bool Ready(LookUI ui)
        {
            if (owner == ui && boxes[0] && boxes[1])
            {
                return true;
            }
            var left = LeftKey(ui);
            var right = RightKey(ui);
            if (!left || !right)
            {
                return false;
            }
            lowest = right.transform.localPosition;
            step = lowest - left.transform.localPosition;
            var mouse = RightMouse(ui);
            for (int i = 0; i < boxes.Length; i++)
            {
                if (boxes[i])
                {
                    Object.Destroy(boxes[i].gameObject);
                }
                bool shown = mouse && mouse.enabled;
                if (mouse)
                {
                    mouse.enabled = false;
                }
                boxes[i] = Object.Instantiate(right, right.transform.parent, false);
                if (mouse)
                {
                    mouse.enabled = shown;
                }
                keys[i] = null;
                boxes[i].name = "FlyingColors key " + i;
                boxes[i].gameObject.SetActive(false);
            }
            owner = ui;
            return true;
        }

        private static void Copy(LookUI ui)
        {
            var small = Small(ui);
            if (!small)
            {
                return;
            }
            place = new GameObject("FlyingColors size line").transform;
            line = Object.Instantiate(small, place, false);
            line.transform.localPosition = Vector3.zero;
            line.transform.localRotation = Quaternion.Inverse(ui.transform.rotation) * small.transform.rotation;
            line.transform.localScale = small.transform.lossyScale;
            written = null;
        }
    }

    [HarmonyPatch(typeof(LookUI), "HideIcons")]
    internal static class KeysHidden
    {
        private static void Postfix(LookUI __instance)
        {
            Hints.Hide(__instance);
        }
    }

    [HarmonyPatch(typeof(GoPointer), "LateUpdate")]
    internal static class SizeLine
    {
        private static void Postfix(GoPointer __instance, PickupableItem ___heldItem)
        {
            if (__instance == Hands.Pointer)
            {
                Hints.Line(__instance, ___heldItem as Flagstaff);
            }
        }
    }

    internal static class Sellers
    {
        private sealed class Table
        {
            internal int prefab;
            internal float root;
            internal float top;
        }

        private sealed class Stand
        {
            internal string port;
            internal int scene;
            internal string look;
            internal Vector3 seller;
            internal Vector3 foot;
            internal float yaw;
            internal float scale;
            internal Table table;
            internal int[] flags;
            internal Vector3 staff;
        }

        internal const string StallName = "FlyingColors flag stall";
        internal const string SellerName = "FlyingColors flag seller";
        internal const string StockName = "FlyingColors flag pack";
        internal const string StaffName = "FlyingColors flagstaff";

        private const float TableAhead = 0.95f;
        private const float PackRise = 0.082f;
        private static readonly Quaternion TableTurn = Quaternion.Euler(270f, 90f, 0f);
        private static readonly Quaternion PackTurn = Quaternion.Euler(90f, 180f, 0f);
        private static readonly Quaternion StaffTurn = Quaternion.Euler(90f, 0f, 0f);
        private static readonly Vector2[] PackPlaces = { new Vector2(-0.31f, 0.72f), new Vector2(0.31f, 0.72f), new Vector2(-0.31f, 1.18f), new Vector2(0.31f, 1.18f) };

        private static readonly Table AlAnkhTable = new Table { prefab = 67, root = 0.5004f, top = 0.612f };
        private static readonly Table EmeraldTable = new Table { prefab = 69, root = 0.498f, top = 0.5096f };
        private static readonly Table AestrinTable = new Table { prefab = 65, root = 0.698f, top = 0.7498f };

        private static readonly Stand[] Stands =
        {
            new Stand { port = "Gold Rock City", scene = 1, look = "shopkeeper (10)", seller = new Vector3(1567.126f, 5.570f, -329.049f), foot = new Vector3(1567.126f, 5.490f, -329.049f), yaw = 56.9f, scale = 2f, table = AlAnkhTable, flags = new[] { 1, 5, 9, 14 }, staff = new Vector3(0.87f, 0f, 1.2f) },
            new Stand { port = "Dragon Cliffs", scene = 9, look = "shopkeeper (8)", seller = new Vector3(-164.171f, 1.486f, -545.981f), foot = new Vector3(-164.171f, 1.516f, -545.981f), yaw = 66.3f, scale = 1f, table = EmeraldTable, flags = new[] { 204, 208, 210, 212 }, staff = new Vector3(0.74f, 0f, 1.5f) },
            new Stand { port = "Fort Aestrin", scene = 15, look = "shopkeeper (5)", seller = new Vector3(8.117f, 2.163f, 88.849f), foot = new Vector3(8.117f, 2.263f, 88.849f), yaw = 25.05f, scale = 1f, table = AestrinTable, flags = new[] { 101, 102, 103, 109 }, staff = new Vector3(-1.03f, 0f, 1.25f) }
        };

        private static readonly AccessTools.FieldRef<ShopArea, Shopkeeper> KeeperOf = AccessTools.FieldRefAccess<ShopArea, Shopkeeper>("keeper");

        internal static void OnSceneLoaded(Scene scene)
        {
            var stand = Stands.FirstOrDefault(s => s.scene == scene.buildIndex);
            if (stand == null || !FlagPack.Templates[0])
            {
                return;
            }
            var keepers = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Shopkeeper>(true))
                .Where(k => k.transform.parent && k.transform.parent.GetComponent<IslandSceneryScene>())
                .OrderBy(k => k.name == stand.look ? 0 : 1).ThenBy(k => (k.transform.localPosition - stand.foot).sqrMagnitude).ToList();
            var directory = PrefabsDirectory.instance.directory;
            var furniture = stand.table.prefab < directory.Length ? directory[stand.table.prefab] : null;
            if (keepers.Count == 0 || !furniture)
            {
                Plugin.Log.LogWarning("No flag seller at " + stand.port + ": " + (furniture ? "no shopkeeper to copy." : "no table."));
                return;
            }
            Build(stand, keepers[0], furniture);
        }

        private static void Build(Stand stand, Shopkeeper source, GameObject furniture)
        {
            int region = FlagCatalog.Find(stand.flags[0]).Region;
            var root = source.transform.parent;

            var stall = new GameObject(StallName).transform;
            stall.SetParent(root, false);
            stall.localPosition = stand.foot;
            stall.localRotation = Quaternion.Euler(0f, stand.yaw, 0f);
            stall.localScale = Vector3.one * stand.scale;

            var table = new GameObject("table").transform;
            table.SetParent(stall, false);
            table.localPosition = new Vector3(0f, stand.table.root, TableAhead);
            table.localRotation = TableTurn;
            table.gameObject.AddComponent<MeshFilter>().sharedMesh = furniture.GetComponent<MeshFilter>().sharedMesh;
            table.gameObject.AddComponent<MeshRenderer>().sharedMaterials = furniture.GetComponent<MeshRenderer>().sharedMaterials;
            var shape = furniture.GetComponent<BoxCollider>();
            if (shape)
            {
                var solid = table.gameObject.AddComponent<BoxCollider>();
                solid.center = shape.center;
                solid.size = shape.size;
            }

            var shop = new GameObject("shop area") { layer = 2 };
            shop.transform.SetParent(stall, false);
            shop.transform.localPosition = new Vector3(Mathf.Sign(stand.staff.x) * 0.2f, stand.table.top + 0.65f, TableAhead);
            var box = shop.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2f, 1.5f, 1.5f);
            var area = shop.AddComponent<ShopArea>();
            area.itemsForSale = new List<ShipItem>();

            var seller = Object.Instantiate(source.gameObject, root).GetComponent<Shopkeeper>();
            seller.gameObject.name = SellerName;
            seller.transform.localPosition = stand.seller;
            seller.transform.localRotation = Quaternion.Euler(0f, stand.yaw, 0f);
            seller.RegisterShop(area);
            KeeperOf(area) = seller;

            for (int i = 0; i < stand.flags.Length; i++)
            {
                var place = Place(stall, StockName, new Vector3(PackPlaces[i].x, stand.table.top + PackRise, PackPlaces[i].y), PackTurn);
                place.AddComponent<FlagStock>().flag = stand.flags[i];
                Sell(place, FlagPack.Templates[region]);
            }
            if (Flagstaff.Templates[region])
            {
                Sell(Place(stall, StaffName, stand.staff, StaffTurn), Flagstaff.Templates[region]);
            }
            Plugin.Log.LogInfo("Flag seller at " + stand.port + ", " + stand.flags.Length + " packs, the look of '" + source.name + "'.");
        }

        private static GameObject Place(Transform stall, string name, Vector3 at, Quaternion turn)
        {
            var place = new GameObject(name);
            place.SetActive(false);
            place.transform.SetParent(stall, false);
            place.transform.localPosition = at;
            place.transform.localRotation = turn;
            return place;
        }

        private static void Sell(GameObject place, GameObject item)
        {
            place.AddComponent<ShopItemSpawner>().itemPrefab = item;
            place.SetActive(true);
        }
    }
}
