using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FlyingColors
{
    public sealed class Flagstaff : ShipItem
    {
        internal const int Index = 671;

        private const int StartTenths = 20;
        private const int LeastTenths = 2;
        private const int MostTenths = 80;
        private const int MostSteps = 45;
        private const float Thin = 0.04f;
        private const float RopeFrom = 0.5f;
        private const float RopeShare = 0.2f;
        private const float RopeOff = 0.05f;
        private const float HandRight = 0.3f;
        private const float HandDown = 0.6f;
        private const float HandStub = 0.08f;
        private const float InPocket = 0.7f;
        private const float DrawnFrom = 0.002f;
        private const float Leaning = 0.067f;
        private const float TurnShare = 1.2f;
        private const float MostTurn = 90f;
        private const float Flat = 0.8f;
        private const float FuelSteps = 1000f;
        private const float LitMark = 20000f;
        private const float BurnTime = 50f;
        private const float FootProbe = 0.1f;
        private const string ItemsBoard = "EmbarkCol";

        private static readonly Quaternion Upright = Quaternion.Euler(90f, 0f, 0f);
        private static readonly AccessTools.FieldRef<ShipItem, Collider> Met = AccessTools.FieldRefAccess<ShipItem, Collider>("currentlyStayedEmbarkCol");
        private static readonly Action<ShipItem> GameUpdate = AccessTools.MethodDelegate<Action<ShipItem>>(AccessTools.Method(typeof(ShipItem), "Update"));
        private static readonly Action<ShipItem, Vector3, Quaternion, Mesh> Ghost = AccessTools.MethodDelegate<Action<ShipItem, Vector3, Quaternion, Mesh>>(AccessTools.Method(typeof(ShipItem), "SetUpTargeter"));
        private static readonly AccessTools.FieldRef<ShipItem, bool> AtWall = AccessTools.FieldRefAccess<ShipItem, bool>("inRangeOfWall");
        private static readonly AccessTools.FieldRef<ShipItem, Vector3> Spot = AccessTools.FieldRefAccess<ShipItem, Vector3>("attachPos");
        private static readonly AccessTools.FieldRef<ShipItem, Quaternion> Stance = AccessTools.FieldRefAccess<ShipItem, Quaternion>("attachRot");
        private static readonly Action<ShipItem, Collider> Board = AccessTools.MethodDelegate<Action<ShipItem, Collider>>(AccessTools.Method(typeof(ShipItem), "EnterBoat"));

        private static readonly List<Transform> parts = new List<Transform>();

        internal static readonly List<Flagstaff> All = new List<Flagstaff>();
        internal static readonly GameObject[] Templates = new GameObject[FlagCatalog.Folders.Length];

        [SerializeField] private Transform body;

        internal Hoist Rope;

        private bool inHand;
        private bool stowed;
        private Light lamp;
        private float fuel;
        private bool lit;
        private int toldFuel = -1;
        private int toldSize = -1;
        private float tilt;
        private float lean;
        private int toldAngle;
        private bool toldLean;
        private string angle = "";
        private Vector3 met;
        private Vector3 into;

        internal string HeldWords { get; private set; }

        internal RigLine Line { get; private set; }
        internal int Region => Mathf.RoundToInt(amount) % 10;
        internal bool HasLantern => lamp;
        internal int Steps => Mathf.FloorToInt(health / 10f);
        internal int Tenths => Mathf.RoundToInt((health - 10f * Steps) * 10f);
        internal float Radius => Thin * (1f + 0.2f * Steps);
        internal float Run => RunOf(Tenths);
        internal Transform Body => body;
        internal bool Standing => sold && !inHand && !stowed && isActiveAndEnabled;
        internal bool Sizable => sold && !nailed && itemRigidbodyC && (held || itemRigidbodyC.attached && !stowed);
        internal Rigidbody Ship => currentActualBoat ? currentActualBoat.GetComponentInParent<Rigidbody>() : null;

        private static float RunOf(int tenths)
        {
            float length = tenths * 0.1f;
            return length - Mathf.Min(RopeFrom, length * RopeShare);
        }

        internal Vector3 RopeSide(Vector3 side)
        {
            Vector3 down = body.InverseTransformDirection(currentActualBoat ? -currentActualBoat.up : Vector3.down);
            down.z = 0f;
            side = down.sqrMagnitude > Leaning ? down.normalized : side;
            return Blocked(side) ? -side : side;
        }

        private bool Blocked(Vector3 side)
        {
            var copy = itemRigidbodyC.transform;
            return itemRigidbodyC.attached && Physics.Raycast(copy.TransformPoint(Vector3.back * (Tenths * 0.05f)), copy.TransformDirection(side), Radius + RopeOff, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        internal Vector3 RightOf(Vector3 eye)
        {
            eye = transform.InverseTransformPoint(eye);
            var side = new Vector3(-eye.y, eye.x, 0f);
            return side.sqrMagnitude < 0.0001f ? Vector3.up : side.normalized;
        }

        internal Vector3 RopeFoot(Vector3 side)
        {
            return Vector3.back * (Tenths * 0.1f - Run) + side * (Radius + RopeOff);
        }

        public override void Start()
        {
            base.Start();
            var outline = GetComponent<cakeslice.Outline>();
            outline.meshFilter = body.GetComponent<MeshFilter>();
            outline.meshRenderer = body.GetComponent<MeshRenderer>();
        }

        public override void OnLoad()
        {
            name = "flagstaff";
            int code = Mathf.RoundToInt(amount);
            fuel = code / 10 % 2000 / FuelSteps;
            if (Region == FlagCatalog.Emerald && StaffShape.Lantern)
            {
                lamp = new GameObject("flagstaff light").AddComponent<Light>();
                lamp.transform.SetParent(body, false);
                StaffShape.Glow(lamp);
                Shine(code >= LitMark);
            }
            Fit();
            if (sold)
            {
                Own();
                Flying.Dress(this);
            }
            StartCoroutine(Settled());
        }

        public override void OnBuy()
        {
            Own();
        }

        private void Own()
        {
            All.Add(this);
            Hands.Watch();
        }

        private new void OnDestroy()
        {
            if (All.Remove(this))
            {
                Hands.Watch();
                Flying.Sunk(this);
            }
            base.OnDestroy();
        }

        private void OnTransformParentChanged()
        {
            if (Rope)
            {
                Rope.Sail(Ship);
            }
        }

        private void Update()
        {
            GameUpdate(this);
            if (held && sold && AtWall(this))
            {
                Lean();
            }
        }

        private void Lean()
        {
            Quaternion stance = Stance(this);
            Vector3 normal = stance * Vector3.back;
            met = Spot(this);
            into = -normal;
            if (tilt == 0f && lean == 0f)
            {
                return;
            }
            Vector3 right = itemRigidbodyC.transform.rotation * Quaternion.Inverse(transform.rotation) * held.transform.right;
            Vector3 side = (Mathf.Abs(normal.y) > Flat ? Vector3.ProjectOnPlane(right, normal) : Vector3.Cross(Vector3.up, normal)).normalized;
            var frame = Quaternion.LookRotation(Vector3.Cross(Vector3.Dot(side, right) < 0f ? -side : side, normal), normal);
            stance = frame * Leant() * Quaternion.Inverse(frame) * stance;
            Vector3 place = met + normal * (Radius * Vector3.Cross(stance * Vector3.back, normal).magnitude);
            Stance(this) = stance;
            Spot(this) = place;
            Ghost(this, place, stance, GetComponent<MeshFilter>().sharedMesh);
        }

        private Quaternion Leant()
        {
            return Quaternion.Euler(tilt, 0f, 0f) * Quaternion.Euler(0f, 0f, -lean);
        }

        internal void Turn(float forward, float aside)
        {
            tilt = Mathf.Clamp(tilt + forward * TurnShare, -MostTurn, MostTurn);
            lean = Mathf.Clamp(lean + aside * TurnShare, -MostTurn, MostTurn);
            Pose();
            int now = Mathf.RoundToInt(aside == 0f ? tilt : lean);
            if (now != toldAngle || aside != 0f != toldLean)
            {
                toldAngle = now;
                toldLean = aside != 0f;
                angle = (toldLean ? ", lean " : ", tilt ") + now.ToString("+0;-0;0", CultureInfo.InvariantCulture) + "°";
                Say();
            }
        }

        public override void OnScroll(float input)
        {
            if (!sold)
            {
                base.OnScroll(input);
            }
            else if (!KeyPanel.Longer.Held)
            {
                Turn(input, 0f);
            }
        }

        private IEnumerator Settled()
        {
            while (!itemRigidbodyC.GetBody())
            {
                yield return null;
            }
            var ship = sold && saveable.GetParentObject() > 0 ? SaveLoadManager.instance.GetObject(saveable.GetParentObject()) : null;
            if (ship && !currentActualBoat && !held && !stowed)
            {
                BoardShip(ship);
            }
            LODGroup group;
            while (!(group = GetComponent<LODGroup>()))
            {
                yield return null;
            }
            var levels = group.GetLODs();
            levels[0].renderers = new Renderer[] { body.GetComponent<MeshRenderer>() };
            levels[levels.Length - 1].screenRelativeTransitionHeight = DrawnFrom;
            group.SetLODs(levels);
        }

        private void BoardShip(Component ship)
        {
            foreach (var area in ship.GetComponentsInChildren<BoatEmbarkCollider>(true))
            {
                var hull = area.transform.parent;
                if (area.walkCollider && area.CompareTag(ItemsBoard) && hull && hull.parent == ship.transform)
                {
                    Board(this, area.GetComponent<Collider>());
                    return;
                }
            }
        }

        public override void UpdateLookText()
        {
            int percent = lamp ? Mathf.RoundToInt(fuel * 100f) : -1;
            int size = Steps * 100 + Tenths;
            if (percent == toldFuel && size == toldSize)
            {
                return;
            }
            toldFuel = percent;
            toldSize = size;
            description = (Tenths * 0.1f).ToString("0.0", CultureInfo.InvariantCulture) + " m" + (Steps > 0 ? " x " + (200f * Radius).ToString("0.0", CultureInfo.InvariantCulture) + " cm" : "") + (percent < 0 ? "" : ", candle " + percent + " %");
            Say();
        }

        private void Say()
        {
            HeldWords = name + " " + description + angle;
        }

        public override void OnPickup()
        {
            base.OnPickup();
            heldRotationOffset = 0f;
            tilt = lean = toldAngle = 0;
            angle = "";
            Say();
            if (sold && !Settings.controlsTextEnabled)
            {
                NotificationUi.instance.ShowNotification(Hints.Notice(this));
            }
        }

        public override void OnEnterInventory()
        {
            base.OnEnterInventory();
            Met(this) = null;
        }

        public override void OnAltActivate()
        {
            bool mine = sold;
            base.OnAltActivate();
            if (mine && lamp)
            {
                Shine(!lit);
            }
        }

        public override bool OnItemClick(PickupableItem heldItem)
        {
            var candle = heldItem as ShipItemLanternFuel;
            if (!lamp || !sold || !candle || !candle.sold || candle.oilBottle)
            {
                return base.OnItemClick(heldItem);
            }
            candle.RequestCandle();
            fuel = 1f;
            Shine(lit);
            UISoundPlayer.instance.PlayUISound(UISounds.itemInventoryIn, 0.5f, 0.5f);
            return false;
        }

        private void Shine(bool on)
        {
            lit = on && fuel > 0f;
            lamp.enabled = lit;
            body.GetComponent<MeshRenderer>().sharedMaterials = StaffShape.Materials(Region, lit);
            Mark();
        }

        private void Mark()
        {
            amount = Region + 10f * Mathf.Round(fuel * FuelSteps) + (lit ? LitMark : 0f);
            UpdateLookText();
        }

        public override void ExtraFixedUpdate()
        {
            if (held || stowed || !itemRigidbodyC.attached)
            {
                base.ExtraFixedUpdate();
            }
        }

        public override void ExtraLateUpdate()
        {
            bool away = itemRigidbodyC.GetCurrentInventorySlot() || saveable.currentCrateId > 0;
            if (held != inHand || away != stowed)
            {
                Settle(held, away);
            }
            if (lit)
            {
                fuel -= Time.deltaTime * Sun.sun.timescale / BurnTime;
                var shade = Settings.lanternShadows ? LightShadows.Soft : LightShadows.None;
                if (lamp.shadows != shade)
                {
                    lamp.shadows = shade;
                }
                if (fuel <= 0f)
                {
                    fuel = 0f;
                    Shine(false);
                }
                else
                {
                    Mark();
                }
            }
        }

        public override void OnDrop()
        {
            base.OnDrop();
            if (!sold || itemRigidbodyC.GetCurrentInventorySlot() || saveable.currentCrateId > 0)
            {
                return;
            }
            var copy = itemRigidbodyC.transform;
            RaycastHit under;
            if (itemRigidbodyC.attached && !currentActualBoat && Physics.Raycast(met - into * FootProbe, into, out under, 2f * FootProbe))
            {
                transform.SetPositionAndRotation(copy.position, copy.rotation);
                var ship = under.collider.GetComponentInParent<BoatRefs>();
                if (ship && ship.GetComponent<SaveableObject>())
                {
                    BoardShip(ship);
                }
            }
            if (!itemRigidbodyC.attached)
            {
                transform.SetPositionAndRotation(body.position, body.rotation);
                if (currentActualBoat)
                {
                    itemRigidbodyC.ForceRigidbodyToWalkCol();
                }
                else
                {
                    ResetRigidbody();
                }
            }
            else if (currentActualBoat)
            {
                transform.SetPositionAndRotation(currentActualBoat.TransformPoint(currentWalkCol.InverseTransformPoint(copy.position)), currentActualBoat.rotation * Quaternion.Inverse(currentWalkCol.rotation) * copy.rotation);
            }
            else
            {
                transform.SetPositionAndRotation(copy.position, copy.rotation);
            }
            if (Rope && held && itemRigidbodyC.attached)
            {
                Rope.Side = RightOf(held.transform.position);
            }
            Settle(false, false);
        }

        private void Settle(bool hand, bool away)
        {
            if (stowed && !away)
            {
                transform.localScale = Vector3.one;
            }
            inHand = hand;
            stowed = away;
            Box();
            Pose();
            if (!away)
            {
                body.GetComponentsInChildren(true, parts);
                for (int i = 0; i < parts.Count; i++)
                {
                    parts[i].gameObject.layer = 0;
                }
            }
            if (Rope)
            {
                Rope.Rest(!hand && !away, !away);
                if (!hand && !away)
                {
                    Rope.Stretch();
                }
            }
        }

        private void Pose()
        {
            body.localPosition = inHand ? new Vector3(HandRight + Radius, -HandDown, 0f) : stowed ? Vector3.forward * (Tenths * 0.05f) : Vector3.zero;
            body.localRotation = inHand ? Leant() * Upright : Quaternion.identity;
        }

        private void Box()
        {
            float high = Tenths * 0.1f + StaffShape.Tip(Region) * Radius;
            Vector3 size = inHand ? Vector3.one * HandStub : new Vector3(2f * Radius, 2f * Radius, high);
            Vector3 middle = inHand ? Vector3.zero : Vector3.back * (high * 0.5f);
            Box(GetComponent<BoxCollider>(), size, middle);
            Box(itemRigidbodyC ? itemRigidbodyC.GetComponent<BoxCollider>() : null, size, middle);
        }

        private static void Box(BoxCollider box, Vector3 size, Vector3 middle)
        {
            if (box)
            {
                box.size = size;
                box.center = middle;
            }
        }

        internal bool Resize(int longer, int thicker)
        {
            int tenths = Mathf.Clamp(Tenths + longer, LeastTenths, MostTenths);
            int steps = Mathf.Clamp(Steps + thicker, 0, MostSteps);
            if (tenths == Tenths && steps == Steps || Rope && Rope.Span > RunOf(tenths))
            {
                return false;
            }
            health = tenths * 0.1f + 10f * steps;
            Fit();
            return true;
        }

        private void Fit()
        {
            float length = Tenths * 0.1f;
            var mesh = StaffShape.Mesh(Region, Tenths, Radius);
            GetComponent<MeshFilter>().sharedMesh = mesh;
            body.GetComponent<MeshFilter>().sharedMesh = mesh;
            body.GetComponent<MeshRenderer>().sharedMaterials = StaffShape.Materials(Region, lit);
            if (lamp)
            {
                lamp.transform.localPosition = Vector3.back * (length + StaffShape.LampAt * Radius);
            }
            Line = new RigLine { Part = gameObject, Staff = this, Mast = true, Way = new[] { Vector3.zero, Vector3.back * length }, Length = length, Radius = Radius };
            inventoryScale = Mathf.Min(1f, InPocket / length);
            Box();
            Pose();
            if (Rope)
            {
                Rope.Stretch();
            }
            UpdateLookText();
        }

        internal static void Register(PrefabsDirectory directory)
        {
            if (!RegionItems.Free(directory, Index, "flagstaffs"))
            {
                return;
            }
            if (!Templates[0])
            {
                if (!StaffShape.Learn(directory.directory))
                {
                    Plugin.Log.LogError("The game's table or gold mug was not found; flagstaffs are off.");
                    return;
                }
                for (int region = 0; region < Templates.Length; region++)
                {
                    Templates[region] = Build(region);
                }
            }
            RegionItems.Add(directory, Index, Templates);
        }

        private static GameObject Build(int region)
        {
            int number = RegionItems.Number(Index, region);
            string title = FlagCatalog.Folders[region] + " flagstaff";
            var mesh = StaffShape.Mesh(region, StartTenths, Thin);
            var materials = StaffShape.Materials(region, false);

            var root = RegionItems.New(number, title);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var hidden = root.AddComponent<MeshRenderer>();
            hidden.sharedMaterials = materials;
            hidden.enabled = false;
            root.AddComponent<BoxCollider>();
            root.AddComponent<Rigidbody>().isKinematic = true;

            var look = new GameObject("flagstaff look");
            look.transform.SetParent(root.transform, false);
            look.AddComponent<MeshFilter>().sharedMesh = mesh;
            look.AddComponent<MeshRenderer>().sharedMaterials = materials;

            var item = root.AddComponent<Flagstaff>();
            item.body = look.transform;
            item.name = title;
            item.value = 500;
            item.mass = 1f;
            item.category = TransactionCategory.toolsAndSupplies;
            item.wallAttachment = true;
            item.inventoryRotationX = 90f;
            item.health = StartTenths * 0.1f;
            item.amount = region + 10f * FuelSteps;
            root.AddComponent<SaveablePrefab>().prefabIndex = number;
            return root;
        }
    }

    [HarmonyPatch(typeof(ShipItemLanternFuel), nameof(ShipItemLanternFuel.AllowOnItemClick))]
    internal static class CandleOnStaff
    {
        private static void Postfix(ShipItemLanternFuel __instance, GoPointerButton lookedAtButton, ref bool __result)
        {
            if (!__result && __instance.sold && !__instance.oilBottle)
            {
                var staff = lookedAtButton as Flagstaff;
                __result = staff && staff.sold && staff.HasLantern;
            }
        }
    }

    [HarmonyPatch(typeof(BoatLocalItems))]
    internal static class PackedAway
    {
        [HarmonyPatch("CacheCurrentItems")]
        [HarmonyPrefix]
        private static void Far(BoatLocalItems __instance)
        {
            Flying.Keep(__instance.GetComponent<SaveableObject>().sceneIndex);
        }

        [HarmonyPatch("CacheItemsOnSinking")]
        [HarmonyPrefix]
        private static void Sinking(BoatLocalItems __instance)
        {
            Flying.Keep(__instance.GetComponent<SaveableObject>().sceneIndex);
        }
    }

    [HarmonyPatch(typeof(BuyItemUI), "ClickBuyOrSell")]
    internal static class SaleWithFlags
    {
        private static bool Prefix(BuyItemUI __instance)
        {
            var staff = __instance.activeItem as Flagstaff;
            if (!staff || !staff.Rope)
            {
                return true;
            }
            NotificationUi.instance.ShowNotification("Take the flags down first");
            return false;
        }
    }

    internal sealed class Board
    {
        internal readonly Vector2 Low;
        internal readonly Vector2 High;

        internal Board(float left, float bottom, float right, float top)
        {
            Low = new Vector2(left, bottom);
            High = new Vector2(right, top);
        }

        internal Vector2 At(float round, float along)
        {
            return new Vector2(Mathf.Lerp(Low.x, High.x, Mathf.PingPong(round * 2f, 1f)), Mathf.Lerp(Low.y, High.y, Mathf.PingPong(along / Carving.Piece, 1f)));
        }
    }

    internal static class StaffShape
    {
        private const int TableItem = 67;
        private const int GoldItem = 103;
        private const int LanternItem = 111;

        internal const float LampAt = 2.3f;

        private static readonly Board PaleTable = new Board(0.185f, 0.4205f, 0.1975f, 0.4455f);
        private static readonly Board RedTable = new Board(0.0073f, 0.489f, 0.0235f, 0.5035f);
        private static readonly Board GreyTable = new Board(0.2878f, 0.442f, 0.3033f, 0.4635f);
        private static readonly Board[] boards = { PaleTable, RedTable, GreyTable };
        private static readonly Vector2[][] ends =
        {
            new[] { new Vector2(1f, 0f), new Vector2(1.3f, 0.1f), new Vector2(1.3f, 0.5f), new Vector2(0.8f, 0.8f), new Vector2(1.9f, 1.7f), new Vector2(1.9f, 2.5f), new Vector2(0.9f, 3.8f), new Vector2(0.3f, 4.8f), new Vector2(0f, 6.6f) },
            null,
            new[] { new Vector2(1f, 0f), new Vector2(1.35f, 0.1f), new Vector2(1.35f, 0.55f), new Vector2(0.7f, 0.8f), new Vector2(1.45f, 1.5f), new Vector2(1.75f, 2.4f), new Vector2(1.35f, 3.3f), new Vector2(0f, 3.9f) }
        };
        private static readonly Dictionary<int, Mesh> meshes = new Dictionary<int, Mesh>();
        private static readonly Material[][] looks = new Material[3][];
        private const int Frame = 2;
        private const float FrameGlow = 0.25f;
        private const float FrameLow = 1.45f;
        private const float FrameHigh = 3.2f;
        private static readonly int[] lanternParts = { 0, 1, Frame, 0, 0, Frame };
        private static readonly Vector2[][] lantern =
        {
            new[] { new Vector2(1f, 0f), new Vector2(0.7f, 0.3f), new Vector2(0.7f, 0.7f) },
            new[] { new Vector2(1.9f, FrameLow), new Vector2(1.9f, FrameHigh) },
            new[] { new Vector2(1.9f, FrameHigh), new Vector2(1.35f, 3.75f) },
            new[] { new Vector2(1.35f, 3.75f), new Vector2(2.45f, 3.75f) },
            new[] { new Vector2(2.45f, 3.75f), new Vector2(2.55f, 3.92f), new Vector2(1.1f, 4.5f), new Vector2(0.4f, 4.8f), new Vector2(0.4f, 5.1f), new Vector2(0f, 5.7f) },
            new[] { new Vector2(0.7f, 0.7f), new Vector2(1.35f, 0.9f), new Vector2(1.9f, FrameLow) }
        };
        private static Material[] shining;
        private static Light flame;

        internal static bool Lantern => flame;

        internal static bool Learn(GameObject[] items)
        {
            var table = items[TableItem] ? items[TableItem].GetComponent<MeshRenderer>() : null;
            var cup = items[GoldItem] ? items[GoldItem].GetComponentInChildren<MeshRenderer>(true) : null;
            if (!table || !cup)
            {
                return false;
            }
            looks[FlagCatalog.AlAnkh] = new[] { Wood(table, new Color(1.175f, 1.15f, 1.075f)), Metal(cup, new Color(1f, 0.72f, 0.22f)) };
            looks[FlagCatalog.Aestrin] = new[] { Wood(table, new Color(0.81f, 0.775f, 0.75f)), Metal(cup, new Color(0.85f, 0.58f, 0.3f)) };
            var red = Wood(table, new Color(1f, 0.85f, 0.79f));
            var deep = Wood(table, new Color(0.7f, 0.595f, 0.553f));
            var light = LanternItem < items.Length && items[LanternItem] ? items[LanternItem].GetComponent<ShipItemLight>() : null;
            var lit = AccessTools.Field(typeof(ShipItemLight), "paperRenderer");
            var unlit = AccessTools.Field(typeof(ShipItemLight), "paperOffMat");
            var paper = light && lit != null ? lit.GetValue(light) as Renderer : null;
            var dull = light && unlit != null ? unlit.GetValue(light) as Material : null;
            flame = paper && paper.sharedMaterial && dull ? light.GetComponentInChildren<Light>(true) : null;
            if (!flame)
            {
                Plugin.Log.LogWarning("The game's yellow lantern was not found; the Emerald flagstaff's lantern gives no light.");
            }
            looks[FlagCatalog.Emerald] = new[] { red, flame ? dull : red, deep };
            shining = new[] { red, flame ? paper.sharedMaterial : red, Glowing(deep) };
            return true;
        }

        private static Material Wood(MeshRenderer table, Color tint)
        {
            return new Material(table.sharedMaterial) { color = tint };
        }

        private static Material Glowing(Material wood)
        {
            var lit = new Material(wood);
            lit.EnableKeyword("_EMISSION");
            lit.SetTexture("_EmissionMap", wood.mainTexture);
            lit.SetColor("_EmissionColor", wood.color * FrameGlow);
            return lit;
        }

        private static Material Metal(MeshRenderer cup, Color colour)
        {
            var metal = new Material(cup.sharedMaterial) { color = colour };
            metal.SetFloat("_Metallic", 0.72f);
            metal.SetFloat("_Glossiness", 0.62f);
            return metal;
        }

        internal static Material[] Materials(int region, bool lit)
        {
            return lit ? shining : looks[region];
        }

        internal static void Glow(Light lamp)
        {
            lamp.type = flame.type;
            lamp.color = flame.color;
            lamp.intensity = flame.intensity;
            lamp.range = flame.range;
            lamp.shadowStrength = flame.shadowStrength;
            lamp.shadowBias = flame.shadowBias;
            lamp.shadowNormalBias = flame.shadowNormalBias;
            lamp.shadowNearPlane = flame.shadowNearPlane;
            lamp.renderMode = flame.renderMode;
            lamp.cullingMask = flame.cullingMask;
        }

        internal static float Tip(int region)
        {
            var end = region == FlagCatalog.Emerald ? lantern[lantern.Length - 2] : ends[region];
            return end[end.Length - 1].y;
        }

        internal static Mesh Mesh(int region, int tenths, float radius)
        {
            int key = (Mathf.RoundToInt(radius * 1000f) * 100 + tenths) * 10 + region;
            Mesh mesh;
            if (meshes.TryGetValue(key, out mesh) && mesh)
            {
                return mesh;
            }
            float length = tenths * 0.1f;
            var staff = new Vector2[Mathf.CeilToInt(length / Carving.Piece - 0.01f) + 1];
            for (int i = 0; i < staff.Length; i++)
            {
                staff[i] = new Vector2(1f, Mathf.Min(length, i * Carving.Piece) / radius);
            }
            var carving = new Carving(boards[region]);
            carving.Turn(0, 0f, radius, staff);
            carving.Foot(radius);
            End(carving, region, length, radius);
            return meshes[key] = carving.Done("flagstaff");
        }

        private static void End(Carving carving, int region, float length, float radius)
        {
            if (region != FlagCatalog.Emerald)
            {
                carving.Turn(1, length, radius, ends[region]);
                return;
            }
            for (int i = 0; i < lantern.Length; i++)
            {
                if (i == lantern.Length - 1)
                {
                    carving.Upright();
                }
                carving.Turn(lanternParts[i], length, radius, lantern[i]);
            }
            carving.Bars(Frame, length, radius, FrameLow, FrameHigh);
        }
    }

    internal sealed class Carving
    {
        internal const int Sides = 8;
        internal const float Piece = 2f;

        private const float BarIn = 1.8f;
        private const float BarOut = 2.06f;
        private const float BarHalf = 7f;
        private const float BarTip = 0.1f;

        private static readonly Quaternion Outward = Quaternion.Euler(-90f, 0f, 0f);

        private readonly Board board;
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<Vector2> spots = new List<Vector2>();
        private int upright = int.MaxValue;
        private readonly List<int>[] corners = { new List<int>(), new List<int>(), new List<int>() };

        internal Carving(Board board)
        {
            this.board = board;
        }

        internal void Upright()
        {
            upright = points.Count;
        }

        internal void Turn(int part, float foot, float size, params Vector2[] shape)
        {
            var rings = new Vector3[shape.Length][];
            for (int i = 0; i < shape.Length; i++)
            {
                rings[i] = new Vector3[Sides];
                for (int side = 0; side < Sides; side++)
                {
                    rings[i][side] = Quaternion.Euler(0f, 360f / Sides * side, 0f) * new Vector3(0f, foot + shape[i].y * size, shape[i].x * size);
                }
            }
            Loft(part, false, rings);
        }

        internal void Blade(int part, float foot, float size, float thick, Vector2[] right, Vector2[] left)
        {
            var rings = new Vector3[right.Length][];
            for (int i = 0; i < right.Length; i++)
            {
                Vector2 middle = (right[i] + left[i]) * 0.5f;
                float deep = Mathf.Min(thick, (right[i] - left[i]).magnitude * 0.5f);
                rings[i] = new[] { new Vector3(middle.x, middle.y, deep), new Vector3(right[i].x, right[i].y, 0f), new Vector3(middle.x, middle.y, -deep), new Vector3(left[i].x, left[i].y, 0f) };
                for (int j = 0; j < 4; j++)
                {
                    rings[i][j] = rings[i][j] * size + Vector3.up * foot;
                }
            }
            Loft(part, true, rings);
        }

        private void Loft(int part, bool hard, Vector3[][] rings)
        {
            int round = rings[0].Length;
            int first = points.Count;
            for (int i = 0; !hard && i < rings.Length; i++)
            {
                for (int side = 0; side < round; side++)
                {
                    Add(rings[i][side], side / (float)round);
                }
            }
            for (int i = 1; i < rings.Length; i++)
            {
                for (int side = 0; side < round; side++)
                {
                    int next = (side + 1) % round;
                    int a = first + (i - 1) * round + side;
                    int b = first + (i - 1) * round + next;
                    int c = a + round;
                    int d = b + round;
                    if (hard)
                    {
                        a = Add(rings[i - 1][side], side / (float)round);
                        b = Add(rings[i - 1][next], (side + 1) / (float)round);
                        c = Add(rings[i][side], side / (float)round);
                        d = Add(rings[i][next], (side + 1) / (float)round);
                    }
                    Corner(part, a, b, c);
                    Corner(part, b, d, c);
                }
            }
        }

        internal void Bars(int part, float foot, float size, float low, float high)
        {
            for (int bar = 0; bar < Sides; bar++)
            {
                float angle = 360f / Sides * bar;
                int first = points.Count;
                for (int end = 0; end < 2; end++)
                {
                    float height = foot + (end == 0 ? low : high) * size;
                    Add(Quaternion.Euler(0f, angle - BarHalf, 0f) * new Vector3(0f, height, BarIn * size), 0f);
                    Add(Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, height, BarOut * size), 0.1f);
                    Add(Quaternion.Euler(0f, angle + BarHalf, 0f) * new Vector3(0f, height, BarIn * size), 0.2f);
                }
                int tip = Add(Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, foot + (low - BarTip) * size, BarIn * size), 0.1f);
                for (int side = 0; side < 2; side++)
                {
                    Corner(part, first + side, first + side + 1, first + side + 3);
                    Corner(part, first + side + 1, first + side + 4, first + side + 3);
                    Corner(part, first + side + 1, first + side, tip);
                }
            }
        }

        internal void Foot(float radius)
        {
            int first = points.Count;
            for (int side = 0; side < Sides; side++)
            {
                Add(Quaternion.Euler(0f, 360f / Sides * side, 0f) * new Vector3(0f, 0f, radius), side / (float)Sides);
            }
            for (int side = 2; side < Sides; side++)
            {
                Corner(0, first, first + side, first + side - 1);
            }
        }

        private int Add(Vector3 point, float round)
        {
            points.Add(Outward * point);
            spots.Add(board.At(round, point.y));
            return points.Count - 1;
        }

        private void Corner(int part, int a, int b, int c)
        {
            if (points[a] != points[b] && points[b] != points[c] && points[c] != points[a])
            {
                corners[part].Add(a);
                corners[part].Add(b);
                corners[part].Add(c);
            }
        }

        internal Mesh Done(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetUVs(0, spots);
            mesh.subMeshCount = corners[2].Count > 0 ? 3 : corners[1].Count > 0 ? 2 : 1;
            for (int part = 0; part < mesh.subMeshCount; part++)
            {
                mesh.SetTriangles(corners[part], part);
            }
            mesh.RecalculateNormals();
            if (upright < points.Count)
            {
                var normals = mesh.normals;
                for (int i = upright; i < points.Count; i++)
                {
                    normals[i] = new Vector3(points[i].x, points[i].y, 0f).normalized;
                }
                mesh.normals = normals;
            }
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
