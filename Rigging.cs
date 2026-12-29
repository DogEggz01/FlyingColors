using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FlyingColors
{
    internal sealed class RigLine
    {
        internal GameObject Part;
        internal Flagstaff Staff;
        internal bool Mast;
        internal bool Piece;
        internal Vector3[] Way;
        internal float Length;
        internal float Radius;
        internal float Rank;

        internal Vector3 Low => Way[0];
        internal Vector3 High => Way[Way.Length - 1];

        private Vector3 least;
        private Vector3 most;

        internal void Reach(float far)
        {
            least = most = Way[0];
            for (int i = 1; i < Way.Length; i++)
            {
                least = Vector3.Min(least, Way[i]);
                most = Vector3.Max(most, Way[i]);
            }
            far += Radius;
            least -= new Vector3(far, far, far);
            most += new Vector3(far, far, far);
        }

        internal bool Reaches(Vector3 place)
        {
            return place.x > least.x && place.x < most.x && place.y > least.y && place.y < most.y && place.z > least.z && place.z < most.z;
        }
    }

    internal static class Course
    {
        internal static float Length(Vector3[] way)
        {
            float length = 0f;
            for (int i = 1; i < way.Length; i++)
            {
                length += (way[i] - way[i - 1]).magnitude;
            }
            return length;
        }

        internal static Vector3 At(Vector3[] way, float along)
        {
            for (int i = 1; ; i++)
            {
                float piece = (way[i] - way[i - 1]).magnitude;
                if (along <= piece || i == way.Length - 1)
                {
                    return Vector3.LerpUnclamped(way[i - 1], way[i], along / piece);
                }
                along -= piece;
            }
        }

        internal static float Off(Vector3[] way, Vector3 place)
        {
            float at;
            return Off(way, place, out at);
        }

        internal static float Off(Vector3[] way, Vector3 place, out float at)
        {
            float least = float.MaxValue;
            float before = 0f;
            at = 0f;
            for (int i = 1; i < way.Length; i++)
            {
                Vector3 piece = way[i] - way[i - 1];
                float length = piece.magnitude;
                float along = Mathf.Clamp01(Vector3.Dot(place - way[i - 1], piece) / piece.sqrMagnitude);
                float off = (way[i - 1] + piece * along - place).magnitude;
                if (off < least)
                {
                    least = off;
                    at = before + length * along;
                }
                before += length;
            }
            return least;
        }

        internal static Vector3[] Cut(Vector3[] way, float from, float to)
        {
            var cut = new List<Vector3> { At(way, from) };
            float along = 0f;
            for (int i = 1; i < way.Length - 1; i++)
            {
                along += (way[i] - way[i - 1]).magnitude;
                if (along > from && along < to)
                {
                    cut.Add(way[i]);
                }
            }
            cut.Add(At(way, to));
            return cut.ToArray();
        }
    }

    internal static class Rigging
    {
        private const float Reach = 1.8f;
        private const float Beside = 0.25f;
        private const float LeastRope = 2f;
        private const float StayThick = 0.05f;
        private const float MostThick = 0.5f;
        private const float Upright = 0.7f;
        private const float MostLean = 15f;
        private const float MostAside = 0.8f;
        private const float MostGap = 1f;
        private const float LeastMore = 0.5f;
        private const float LeastPiece = 0.1f;
        private const float LeastSeen = 2f;
        private const float LeastOut = 1f;
        private const float Same = 0.3f;
        private const float Slight = 0.1f;
        private const float Rising = 0.5f;
        private const float Pulley = 0.5f;
        private const float MostTurn = 45f;
        private const string Joiner = "SwanRigMerge";
        private const string Fixed = "deck_";
        private const string Fittings = "~ns";

        private static readonly string[] Signs = { "shroud", "ratline", "static" };
        private static readonly List<RigLine> lines = new List<RigLine>();
        private static readonly List<RigLine> poles = new List<RigLine>();
        private static readonly Dictionary<Renderer, List<Rope>> scans = new Dictionary<Renderer, List<Rope>>();
        private static Transform ship;
        private static bool stale;
        private static Material anyRope;

        internal static Transform Model { get; private set; }
        internal static IList<RigLine> Lines => lines;

        internal static void Forget()
        {
            stale = true;
        }

        internal static RigLine Pointed(Transform eye)
        {
            float least = float.MaxValue;
            var best = OnShip(eye, ref least);
            for (int i = 0; i < Flagstaff.All.Count; i++)
            {
                var staff = Flagstaff.All[i];
                float reach = Reach + staff.Line.Length;
                if (staff.Standing && (staff.Body.position - eye.position).sqrMagnitude < reach * reach
                    && Nearer(staff.Body.InverseTransformPoint(eye.position), staff.Body.InverseTransformDirection(eye.forward), staff.Line, ref least))
                {
                    best = staff.Line;
                }
            }
            return best;
        }

        private static bool Nearer(Vector3 from, Vector3 look, RigLine line, ref float least)
        {
            float far;
            float miss = Mathf.Max(0f, Distance(from, look, line, out far) - line.Radius);
            float score = miss + far * 0.05f + line.Rank;
            if (miss > Beside || score >= least)
            {
                return false;
            }
            least = score;
            return true;
        }

        private static RigLine OnShip(Transform eye, ref float least)
        {
            var owned = Owned();
            if (!owned)
            {
                return null;
            }
            if (stale || owned != ship)
            {
                Read(owned);
            }
            if (!Model)
            {
                return null;
            }
            Vector3 from = Model.InverseTransformPoint(eye.position);
            Vector3 look = Model.InverseTransformDirection(eye.forward);
            RigLine best = null;
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Reaches(from) && lines[i].Part && lines[i].Part.activeInHierarchy && Nearer(from, look, lines[i], ref least))
                {
                    best = lines[i];
                }
            }
            return best;
        }

        private static Transform Owned()
        {
            var last = GameState.lastBoat;
            if (last != GameState.lastOwnedBoat && last && last.GetComponent<SaveableObject>().extraSetting)
            {
                return last;
            }
            return GameState.lastOwnedBoat;
        }

        private static float Distance(Vector3 from, Vector3 look, RigLine line, out float far)
        {
            float least = float.MaxValue;
            far = 0f;
            for (int i = 1; i < line.Way.Length; i++)
            {
                Vector3 low = line.Way[i - 1];
                Vector3 way = line.Way[i] - low;
                float length = way.magnitude;
                way /= length;
                Vector3 gap = low - from;
                float turn = Vector3.Dot(look, way);
                float ahead = Vector3.Dot(look, gap);
                float along = Vector3.Dot(way, gap);
                float flat = 1f - turn * turn;
                float away = Mathf.Clamp(flat < 0.0001f ? ahead : (ahead - turn * along) / flat, 0f, Reach);
                float up = Mathf.Clamp(away * turn - along, 0f, length);
                away = Mathf.Clamp(ahead + up * turn, 0f, Reach);
                float miss = (from + look * away - low - way * up).magnitude;
                if (miss < least)
                {
                    least = miss;
                    far = away;
                }
            }
            return least;
        }

        internal static void Read(Transform owned)
        {
            if (owned != ship)
            {
                scans.Clear();
                ship = owned;
            }
            stale = false;
            lines.Clear();
            poles.Clear();
            var refs = owned.GetComponent<BoatRefs>();
            Model = refs ? refs.boatModel : null;
            if (!Model)
            {
                return;
            }
            Dictionary<Transform, string> parts = null;
            var joined = JoinedUnder(Model);
            foreach (var drawn in Model.GetComponentsInChildren<Renderer>())
            {
                var filter = drawn.GetComponent<MeshFilter>();
                var mesh = filter ? filter.sharedMesh : null;
                bool piece = joined && drawn.transform.IsChildOf(joined);
                if (!mesh || !(piece ? mesh.isReadable : drawn.enabled))
                {
                    continue;
                }
                var way = ToModel(drawn.transform);
                var mast = piece ? null : MastOf(drawn, mesh);
                if (mast)
                {
                    AddMast(mast, mesh.bounds, way);
                    continue;
                }
                bool rope = RopeOf(drawn);
                if (piece ? !rope || !drawn.name.StartsWith(Fixed) || drawn.name.EndsWith(Fittings) : !rope && !Named(drawn.transform, ref parts, owned))
                {
                    continue;
                }
                if (drawn.GetComponent<GPButtonRatlines>() || drawn.GetComponent<Hoist>() || UnderSail(drawn.transform))
                {
                    continue;
                }
                List<Rope> ropes;
                if (!scans.TryGetValue(drawn, out ropes))
                {
                    scans[drawn] = ropes = Ropes(drawn, mesh, way);
                }
                foreach (var found in ropes)
                {
                    AddRope(drawn.gameObject, found, rope);
                }
            }
            AddBareMasts();
            Uncover();
            Join();
            foreach (var line in lines)
            {
                line.Reach(Reach + Beside);
            }
            foreach (var hoist in Hoist.All)
            {
                if (hoist.transform.parent == Model)
                {
                    hoist.Line = Nearest(hoist);
                }
            }
        }

        internal static Vector4 Masthead(Transform owned)
        {
            var refs = owned.GetComponent<BoatRefs>();
            if (!refs || !refs.boatModel)
            {
                return Vector4.zero;
            }
            var before = Model;
            Model = refs.boatModel;
            stale = true;
            lines.Clear();
            poles.Clear();
            foreach (var drawn in Model.GetComponentsInChildren<MeshRenderer>())
            {
                var filter = drawn.GetComponent<MeshFilter>();
                var mesh = filter && drawn.enabled ? filter.sharedMesh : null;
                var mast = mesh ? MastOf(drawn, mesh) : null;
                if (mast)
                {
                    AddMast(mast, mesh.bounds, ToModel(drawn.transform));
                }
            }
            AddBareMasts();
            Vector3 top = Vector3.zero;
            foreach (var pole in poles)
            {
                if (pole.High.y > top.y)
                {
                    top = pole.High;
                }
            }
            Vector4 found = Vector4.zero;
            if (top != Vector3.zero)
            {
                found = owned.InverseTransformPoint(Model.TransformPoint(top));
                found.w = top.y;
            }
            Model = before;
            return found;
        }

        private static RigLine Nearest(Hoist hoist)
        {
            RigLine best = null;
            float least = Beside;
            foreach (var line in lines)
            {
                float off = line.Reaches(hoist.Foot) ? hoist.Strays(line) : least;
                if (off < least)
                {
                    least = off;
                    best = line;
                }
            }
            return best;
        }

        private static void Uncover()
        {
            for (int i = poles.Count - 1; i >= 0; i--)
            {
                var pole = poles[i];
                if (!pole.Part.GetComponent<MeshFilter>() && poles.Exists(other => other.Length > pole.Length && Course.Off(other.Way, pole.Low) < MostAside && Course.Off(other.Way, pole.High) < MostAside))
                {
                    lines.Remove(pole);
                    poles.RemoveAt(i);
                }
            }
        }

        private static Transform JoinedUnder(Transform model)
        {
            foreach (Transform child in model)
            {
                if (child.GetComponent(Joiner))
                {
                    return child;
                }
            }
            return null;
        }

        private static List<Rope> Ropes(Renderer drawn, Mesh mesh, Matrix4x4 way)
        {
            var ropes = mesh.isReadable ? Strands.Read(mesh, drawn.sharedMaterials, way) : new List<Rope>();
            var box = InModel(mesh.bounds, way);
            if (ropes.Count == 0 && box.size.y >= LeastSeen && Mathf.Abs(box.center.z) + box.extents.z >= LeastOut)
            {
                ropes = RopeScan.Read(mesh, way, box);
            }
            return ropes;
        }

        private static Transform HullOf(Transform model)
        {
            var hull = model;
            while (hull.parent && !hull.GetComponent<BoatRefs>())
            {
                hull = hull.parent;
            }
            return hull;
        }

        internal static Vector3 PortOf(Transform model)
        {
            Vector3 bow = model.InverseTransformDirection(HullOf(model).forward);
            return Mathf.Abs(bow.x) >= Mathf.Abs(bow.z) ? Vector3.forward * Mathf.Sign(bow.x) : Vector3.left * Mathf.Sign(bow.z);
        }

        internal static Transform WalkOf(Transform model, out Matrix4x4 way)
        {
            way = Matrix4x4.identity;
            var hull = HullOf(model);
            var embark = model.GetComponentInChildren<BoatEmbarkCollider>(true);
            if (!embark)
            {
                embark = hull.GetComponentInChildren<BoatEmbarkCollider>(true);
            }
            if (!embark)
            {
                return null;
            }
            if (model.IsChildOf(embark.transform.parent))
            {
                for (var part = model; part != embark.transform.parent; part = part.parent)
                {
                    way = Matrix4x4.TRS(part.localPosition, part.localRotation, part.localScale) * way;
                }
            }
            return embark.walkCollider;
        }

        private static bool Stack()
        {
            foreach (var low in poles)
            {
                foreach (var high in poles)
                {
                    if (low != high && Stands(high, low))
                    {
                        lines.Remove(high);
                        poles.Remove(high);
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool Stands(RigLine high, RigLine low)
        {
            int last = low.Way.Length - 1;
            Vector3 head = low.Way[last];
            Vector3 foot = high.Low;
            Vector3 under = (head - low.Way[last - 1]).normalized;
            Vector3 over = (high.Way[1] - foot).normalized;
            if (under.y < Upright || Vector3.Angle(under, over) > MostLean
                || high.Way[high.Way.Length - 1].y < head.y + LeastMore
                || foot.y < (low.Low.y + head.y) * 0.5f || foot.y > head.y + MostGap
                || Vector3.ProjectOnPlane(foot - head, under).magnitude > MostAside)
            {
                return false;
            }
            Vector3 from = head + under * ((Mathf.Min(foot.y, head.y) - head.y) / under.y);
            Vector3 to = foot + over * ((Mathf.Max(foot.y, head.y) - foot.y) / over.y);
            var way = new List<Vector3>(low.Way);
            way[last] = from;
            if ((to - from).magnitude > LeastPiece)
            {
                way.Add(to);
            }
            for (int i = 1; i < high.Way.Length; i++)
            {
                way.Add(high.Way[i]);
            }
            low.Part = high.Part;
            low.Way = way.ToArray();
            low.Length = Course.Length(low.Way);
            return true;
        }

        private static void Join()
        {
            var pieces = lines.FindAll(line => line.Piece);
            pieces.Sort((one, other) => other.High.y.CompareTo(one.High.y));
            var next = new int[pieces.Count];
            var from = new float[next.Length];
            for (int i = 0; i < next.Length; i++)
            {
                pieces[i].Reach(Pulley);
                next[i] = Above(pieces, i, out from[i]);
            }
            var rope = new int[next.Length];
            var order = new int[next.Length];
            var lengths = new float[next.Length];
            var own = new Vector3[next.Length][];
            for (int i = 0; i < next.Length; i++)
            {
                order[i] = rope[i] = i;
                own[i] = pieces[i].Way;
                if (next[i] >= 0)
                {
                    rope[i] = rope[next[i]];
                    Extend(pieces[i], pieces[next[i]], from[i]);
                }
                lengths[i] = pieces[i].Length;
            }
            Array.Sort(lengths, order);
            var whole = new List<int>();
            for (int i = order.Length - 1; i >= 0; i--)
            {
                int at = order[i];
                bool part = false;
                for (int k = 0; k < whole.Count && !part; k++)
                {
                    part = rope[whole[k]] == rope[at] && Along(own[at], pieces[whole[k]].Way);
                }
                if (!part)
                {
                    whole.Add(at);
                    pieces[at].Piece = false;
                }
            }
            lines.RemoveAll(line => line.Piece);
        }

        private static int Above(List<RigLine> pieces, int at, out float from)
        {
            var line = pieces[at];
            Vector3 top = line.High;
            Vector3 ahead = top + (top - line.Way[line.Way.Length - 2]).normalized * (Pulley * 0.5f);
            int next = -1;
            float least = Pulley;
            from = 0f;
            for (int i = 0; i < at && pieces[i].High.y >= top.y + LeastMore; i++)
            {
                if (!pieces[i].Reaches(ahead))
                {
                    continue;
                }
                float along;
                float off = Course.Off(pieces[i].Way, ahead, out along);
                if (off < least && along < MostGap && Vector3.Angle(top - line.Low, pieces[i].High - top) < MostTurn)
                {
                    least = off;
                    next = i;
                    from = along;
                }
            }
            return next >= 0 && poles.Exists(pole => Course.Off(pole.Way, top) < MostAside && Course.Off(pole.Way, line.Low) >= MostAside) ? -1 : next;
        }

        private static void Extend(RigLine line, RigLine above, float from)
        {
            var way = new List<Vector3>(line.Way);
            foreach (var place in Course.Cut(above.Way, from, above.Length))
            {
                if ((place - way[way.Count - 1]).magnitude < LeastPiece)
                {
                    way[way.Count - 1] = place;
                }
                else
                {
                    way.Add(place);
                }
            }
            line.Part = above.Part;
            line.Way = way.ToArray();
            line.Length = Course.Length(line.Way);
            line.Radius = Mathf.Max(line.Radius, above.Radius);
            line.Rank = RankOf(line);
        }

        private static bool Along(Vector3[] piece, Vector3[] way)
        {
            foreach (var place in piece)
            {
                if (Course.Off(way, place) >= Beside)
                {
                    return false;
                }
            }
            return true;
        }

        private static float RankOf(RigLine line)
        {
            return Slight * (1f - (line.High.y - line.Low.y) / line.Length + Mathf.Max(0f, 1f - line.Length / LeastRope));
        }

        internal static Material AnyRope()
        {
            foreach (var ship in SaveLoadManager.instance.GetCurrentObjects())
            {
                var refs = anyRope || !ship ? null : ship.GetComponent<BoatRefs>();
                if (refs && refs.boatModel)
                {
                    anyRope = RopeFor(refs.boatModel.gameObject, refs.boatModel);
                }
            }
            return anyRope;
        }

        internal static Material RopeFor(GameObject part, Transform model)
        {
            var own = part.GetComponent<Renderer>();
            var rope = own ? RopeOf(own) : null;
            foreach (var drawn in model.GetComponentsInChildren<Renderer>(true))
            {
                if (rope)
                {
                    break;
                }
                rope = RopeOf(drawn);
            }
            return rope;
        }

        private static Matrix4x4 ToModel(Transform part)
        {
            var way = Matrix4x4.identity;
            for (; part != Model; part = part.parent)
            {
                way = Matrix4x4.TRS(part.localPosition, part.localRotation, part.localScale) * way;
            }
            return way;
        }

        internal static Bounds InModel(Bounds box, Matrix4x4 way)
        {
            Vector3 x = way.MultiplyVector(new Vector3(box.extents.x, 0f, 0f));
            Vector3 y = way.MultiplyVector(new Vector3(0f, box.extents.y, 0f));
            Vector3 z = way.MultiplyVector(new Vector3(0f, 0f, box.extents.z));
            return new Bounds(way.MultiplyPoint3x4(box.center), 2f * new Vector3(
                Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
                Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z)));
        }

        private static bool UnderSail(Transform part)
        {
            for (; part && part != Model; part = part.parent)
            {
                if (part.GetComponent<Sail>() || part.GetComponent<SailConnections>())
                {
                    return true;
                }
            }
            return false;
        }

        private static Material RopeOf(Renderer drawn)
        {
            foreach (var material in drawn.sharedMaterials)
            {
                if (IsRope(material))
                {
                    return material;
                }
            }
            return null;
        }

        internal static bool IsRope(Material material)
        {
            return material && material.name.IndexOf("rope", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool Named(Transform part, ref Dictionary<Transform, string> parts, Transform owned)
        {
            if (parts == null)
            {
                parts = new Dictionary<Transform, string>();
                foreach (var option in owned.GetComponentsInChildren<BoatPartOption>(true))
                {
                    parts[option.transform] = option.optionName;
                    foreach (var child in option.childOptions ?? new GameObject[0])
                    {
                        if (child && !parts.ContainsKey(child.transform))
                        {
                            parts[child.transform] = option.optionName;
                        }
                    }
                }
            }
            for (; part && part != Model; part = part.parent)
            {
                string option;
                if (Signed(part.name) || parts.TryGetValue(part, out option) && Signed(option))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool Signed(string name)
        {
            foreach (string sign in Signs)
            {
                if (name != null && name.IndexOf(sign, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static Mast MastOf(Renderer drawn, Mesh mesh)
        {
            var mast = drawn.GetComponent<Mast>();
            if (mast)
            {
                return mast;
            }
            mast = drawn.transform.parent.GetComponent<Mast>();
            var own = mast ? mast.GetComponent<MeshFilter>() : null;
            return own && own.sharedMesh == mesh && !mast.GetComponent<Renderer>().enabled ? mast : null;
        }

        private static void AddMast(Mast mast, Bounds box, Matrix4x4 way)
        {
            Vector3 one = way.MultiplyPoint3x4(new Vector3(0f, 0f, box.min.z));
            Vector3 other = way.MultiplyPoint3x4(new Vector3(0f, 0f, box.max.z));
            float thick = Mathf.Min(way.MultiplyVector(new Vector3(box.extents.x, 0f, 0f)).magnitude, way.MultiplyVector(new Vector3(0f, box.extents.y, 0f)).magnitude);
            var line = Add(mast.gameObject, true, mast.onlyStaysails ? StayThick : Mathf.Min(thick, MostThick), one.y < other.y ? one : other, one.y < other.y ? other : one);
            if (line != null && !mast.onlyStaysails)
            {
                poles.Add(line);
            }
        }

        private static void AddBareMasts()
        {
            foreach (var mast in Model.GetComponentsInChildren<Mast>())
            {
                if (!mast.onlyStaysails && !mast.GetComponent<MeshFilter>())
                {
                    AddBareMast(mast);
                }
            }
            while (Stack())
            {
            }
        }

        private static void AddBareMast(Mast mast)
        {
            var way = ToModel(mast.transform);
            Vector3 place = way.MultiplyPoint3x4(Vector3.zero);
            Vector3 up = way.MultiplyVector(Vector3.forward).normalized;
            foreach (var pole in mast.mastCols ?? new CapsuleCollider[0])
            {
                if (!pole || !pole.gameObject.activeInHierarchy || !pole.transform.IsChildOf(Model))
                {
                    continue;
                }
                var at = ToModel(pole.transform);
                Vector3 half = Vector3.zero;
                half[pole.direction] = pole.height * 0.5f;
                Vector3 middle = at.MultiplyPoint3x4(pole.center);
                half = at.MultiplyVector(half);
                if (Vector3.ProjectOnPlane(half, up).magnitude > half.magnitude * Mathf.Sin(MostLean * Mathf.Deg2Rad) || Vector3.ProjectOnPlane(middle - place, up).magnitude > MostAside)
                {
                    continue;
                }
                half = half.y < 0f ? -half : half;
                Vector3 foot = middle - half;
                Vector3 head = middle + half;
                if (poles.Exists(other => (other.Low - foot).magnitude < Same && (other.High - head).magnitude < Same))
                {
                    continue;
                }
                var line = Add(mast.gameObject, true, Mathf.Min(pole.radius * at.MultiplyVector(Vector3.right).magnitude, MostThick), foot, head);
                if (line != null)
                {
                    poles.Add(line);
                }
            }
        }

        private static void AddRope(GameObject part, Rope rope, bool sure)
        {
            var way = rope.Way.ToArray();
            var line = new RigLine { Part = part, Piece = rope.Piece, Way = way, Length = Course.Length(way), Radius = rope.Radius };
            if (sure || line.High.y - line.Low.y >= Rising * line.Length)
            {
                line.Rank = RankOf(line);
                lines.Add(line);
            }
        }

        private static RigLine Add(GameObject part, bool mast, float radius, params Vector3[] way)
        {
            float length = Course.Length(way);
            if (length < LeastRope)
            {
                return null;
            }
            var line = new RigLine { Part = part, Mast = mast, Way = way, Length = length, Radius = radius };
            lines.Add(line);
            return line;
        }
    }

    internal sealed class Rope
    {
        internal readonly List<Vector3> Way = new List<Vector3>();
        internal float Radius;
        internal bool Piece;
    }

    internal static class RopeScan
    {
        private const int Size = 256;
        private const float Widest = 0.4f;
        private const float Jump = 0.1f;
        private const float Aside = 0.15f;
        private const float Deep = 0.25f;
        private const float Gap = 0.6f;
        private const float Apart = 0.25f;
        private const float FootWithin = 3f;
        private const float Young = 1f;
        private const float Shortest = 2f;
        private const float Bend = 0.1f;
        private const float FootHigh = 0.3f;

        private static Material ink;

        internal static List<Rope> Read(Mesh mesh, Matrix4x4 way, Bounds box)
        {
            box.Expand(0.1f);
            float deep = Mathf.Max(Mathf.Abs(box.min.z), Mathf.Abs(box.max.z));
            var seen = Draw(mesh, way, box, deep);
            var ropes = new List<Rope>();
            Follow(seen, 0, box, deep, 1f, ropes);
            Follow(seen, Size, box, deep, -1f, ropes);
            return ropes;
        }

        private static Color32[] Draw(Mesh mesh, Matrix4x4 way, Bounds box, float deep)
        {
            if (!ink)
            {
                ink = new Material(Shader.Find("Hidden/Internal-Colored"));
                ink.SetInt("_Cull", (int)CullMode.Off);
                ink.SetInt("_ZWrite", 1);
                ink.SetInt("_ZTest", (int)CompareFunction.LessEqual);
            }
            var depth = RenderTexture.GetTemporary(Size * 2, Size, 24, RenderTextureFormat.Depth);
            var flat = RenderTexture.GetTemporary(Size * 2, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            depth.filterMode = FilterMode.Point;
            var steps = new CommandBuffer();
            steps.SetRenderTarget(depth);
            steps.ClearRenderTarget(true, false, Color.clear);
            for (int side = 0; side < 2; side++)
            {
                steps.SetViewport(new Rect(side * Size, 0f, Size, Size));
                steps.SetViewProjectionMatrices(Matrix4x4.identity, View(box, side == 0 ? deep : -deep));
                for (int part = 0; part < mesh.subMeshCount; part++)
                {
                    steps.DrawMesh(mesh, way, ink, part, 0);
                }
            }
            steps.Blit(depth, flat);
            var before = RenderTexture.active;
            Graphics.ExecuteCommandBuffer(steps);
            steps.Release();
            RenderTexture.active = flat;
            var copy = new Texture2D(Size * 2, Size, TextureFormat.RGBA32, false, true);
            copy.ReadPixels(new Rect(0f, 0f, Size * 2, Size), 0, 0, false);
            var seen = copy.GetPixels32();
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(depth);
            RenderTexture.ReleaseTemporary(flat);
            Object.Destroy(copy);
            if (!SystemInfo.usesReversedZBuffer)
            {
                for (int i = 0; i < seen.Length; i++)
                {
                    seen[i].r = (byte)(255 - seen[i].r);
                }
            }
            return seen;
        }

        private static Matrix4x4 View(Bounds box, float outer)
        {
            var view = Matrix4x4.identity;
            view.m00 = 1f / box.extents.x;
            view.m03 = -box.center.x / box.extents.x;
            view.m11 = 1f / box.extents.y;
            view.m13 = -box.center.y / box.extents.y;
            view.m22 = -2f / outer;
            view.m23 = 1f;
            return view;
        }

        private static void Follow(Color32[] seen, int from, Bounds box, float deep, float side, List<Rope> ropes)
        {
            float wide = box.size.x / Size;
            float tall = box.size.y / Size;
            float bottom = float.MaxValue;
            var tracks = new List<Rope>();
            var runs = new List<Vector3>();
            var taken = new bool[Size];
            for (int row = 0; row < Size; row++)
            {
                float y = box.min.y + (row + 0.5f) * tall;
                Runs(seen, row * Size * 2 + from, box.min.x, wide, deep, runs);
                if (runs.Count == 0)
                {
                    continue;
                }
                bottom = Mathf.Min(bottom, y);
                System.Array.Clear(taken, 0, runs.Count);
                for (int i = 0; i < tracks.Count; i++)
                {
                    var track = tracks[i];
                    Vector3 last = track.Way[track.Way.Count - 1];
                    int best = y - last.y > Gap ? -1 : Nearest(runs, last);
                    if (best < 0)
                    {
                        continue;
                    }
                    if (taken[best] && y - track.Way[0].y < Young)
                    {
                        tracks.RemoveAt(i--);
                        continue;
                    }
                    taken[best] = true;
                    track.Way.Add(new Vector3(runs[best].x, y, runs[best].z));
                    if (y - track.Way[0].y < FootHigh)
                    {
                        track.Radius = Mathf.Max(track.Radius, runs[best].y * 0.5f);
                    }
                }
                for (int i = 0; i < runs.Count && y - bottom <= FootWithin; i++)
                {
                    if (!taken[i] && !Beside(tracks, runs[i], y))
                    {
                        var track = new Rope { Radius = runs[i].y * 0.5f };
                        track.Way.Add(new Vector3(runs[i].x, y, runs[i].z));
                        tracks.Add(track);
                    }
                }
            }
            foreach (var track in tracks)
            {
                var way = track.Way;
                int last = way.Count - 1;
                if (way[last].y - way[0].y < Shortest)
                {
                    continue;
                }
                for (int i = 0; i <= last; i++)
                {
                    way[i] = new Vector3(way[i].x, way[i].y, way[i].z * side);
                }
                var rope = new Rope { Radius = track.Radius };
                Straighten(way, 0, last, rope.Way);
                rope.Way.Add(way[last]);
                ropes.Add(rope);
            }
        }

        private static void Runs(Color32[] seen, int at, float left, float wide, float deep, List<Vector3> runs)
        {
            float step = deep / 255f;
            runs.Clear();
            for (int i = 0; i < Size; i++)
            {
                int outer = seen[at + i].r;
                if (outer == 0)
                {
                    continue;
                }
                int start = i;
                while (i + 1 < Size && seen[at + i + 1].r > 0 && Mathf.Abs(seen[at + i + 1].r - seen[at + i].r) * step < Jump)
                {
                    i++;
                    outer = Mathf.Max(outer, seen[at + i].r);
                }
                float across = (i - start + 1) * wide;
                if (across < Widest)
                {
                    runs.Add(new Vector3(left + (start + i + 1) * 0.5f * wide, across, outer * step - across * 0.5f));
                }
            }
        }

        private static int Nearest(List<Vector3> runs, Vector3 last)
        {
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < runs.Count; i++)
            {
                float aside = Mathf.Abs(runs[i].x - last.x);
                float inward = Mathf.Abs(runs[i].z - last.z);
                if (aside < Aside && inward < Deep && aside + inward < least)
                {
                    least = aside + inward;
                    best = i;
                }
            }
            return best;
        }

        private static bool Beside(List<Rope> tracks, Vector3 run, float y)
        {
            foreach (var track in tracks)
            {
                Vector3 last = track.Way[track.Way.Count - 1];
                if (y - last.y <= Gap && Mathf.Abs(run.x - last.x) + Mathf.Abs(run.z - last.z) < Apart)
                {
                    return true;
                }
            }
            return false;
        }

        internal static void Straighten(List<Vector3> way, int from, int to, List<Vector3> into)
        {
            Vector3 line = (way[to] - way[from]).normalized;
            float most = Bend;
            int worst = -1;
            for (int i = from + 1; i < to; i++)
            {
                float off = Vector3.Cross(line, way[i] - way[from]).magnitude;
                if (off > most)
                {
                    most = off;
                    worst = i;
                }
            }
            if (worst < 0)
            {
                into.Add(way[from]);
                return;
            }
            Straighten(way, from, worst, into);
            Straighten(way, worst, to, into);
        }
    }

    internal static class Strands
    {
        private const float End = 0.12f;
        private const float Step = 0.25f;
        private const float Thickest = 0.2f;
        private const float Slender = 0.1f;

        internal static List<Rope> Read(Mesh mesh, Material[] materials, Matrix4x4 way)
        {
            var points = mesh.vertices;
            var group = new int[points.Length];
            var first = new Dictionary<Vector3, int>(points.Length);
            for (int i = 0; i < points.Length; i++)
            {
                int same;
                if (!first.TryGetValue(points[i], out same))
                {
                    first[points[i]] = same = i;
                }
                group[i] = same;
            }
            bool mixed = System.Array.Exists(materials, Rigging.IsRope);
            for (int part = 0; part < mesh.subMeshCount; part++)
            {
                if (mesh.GetTopology(part) != MeshTopology.Triangles || mixed && (part >= materials.Length || !Rigging.IsRope(materials[part])))
                {
                    continue;
                }
                var corners = mesh.GetTriangles(part);
                for (int i = 0; i < corners.Length; i += 3)
                {
                    int root = Root(group, corners[i]);
                    group[Root(group, corners[i + 1])] = root;
                    group[Root(group, corners[i + 2])] = root;
                }
            }
            var last = new int[points.Length];
            var before = new int[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = way.MultiplyPoint3x4(points[i]);
                int root = Root(group, i);
                before[i] = last[root] - 1;
                last[root] = i + 1;
            }
            var ropes = new List<Rope>();
            for (int i = 0; i < points.Length; i++)
            {
                var rope = last[i] == 0 ? null : Follow(points, before, last[i] - 1);
                if (rope != null)
                {
                    ropes.Add(rope);
                }
            }
            return ropes;
        }

        private static int Root(int[] group, int at)
        {
            while (group[at] != at)
            {
                at = group[at] = group[group[at]];
            }
            return at;
        }

        private static int Farthest(Vector3[] points, int[] before, int from, Vector3 place)
        {
            int best = from;
            float most = -1f;
            for (int i = from; i >= 0; i = before[i])
            {
                float far = (points[i] - place).sqrMagnitude;
                if (far > most)
                {
                    most = far;
                    best = i;
                }
            }
            return best;
        }

        private static Rope Follow(Vector3[] points, int[] before, int from)
        {
            Vector3 low = points[Farthest(points, before, from, points[from])];
            Vector3 high = points[Farthest(points, before, from, low)];
            float length = (high - low).magnitude;
            if (length < HungFlag.Heights[0])
            {
                return null;
            }
            if (low.y > high.y)
            {
                Vector3 other = low;
                low = high;
                high = other;
            }
            Vector3 up = (high - low) / length;
            int steps = Mathf.Max(1, Mathf.RoundToInt((length - 2f * End) / Step));
            var middles = new Vector3[steps + 2];
            var counts = new int[steps + 2];
            var thick = new float[steps + 2];
            for (int i = from; i >= 0; i = before[i])
            {
                int step = StepOf(points[i] - low, up, length, steps);
                middles[step] += points[i];
                counts[step]++;
            }
            for (int step = 0; step < counts.Length; step++)
            {
                middles[step] /= Mathf.Max(1, counts[step]);
            }
            for (int i = from; i >= 0; i = before[i])
            {
                int step = StepOf(points[i] - low, up, length, steps);
                thick[step] = Mathf.Max(thick[step], Vector3.ProjectOnPlane(points[i] - middles[step], up).magnitude);
            }
            var way = new List<Vector3>();
            float sum = 0f;
            for (int step = 0; step < counts.Length; step++)
            {
                if (counts[step] > 0)
                {
                    way.Add(middles[step]);
                    sum += thick[step];
                }
            }
            float radius = sum / way.Count;
            if (radius > Mathf.Min(Thickest, length * Slender))
            {
                return null;
            }
            var rope = new Rope { Radius = radius, Piece = true };
            RopeScan.Straighten(way, 0, way.Count - 1, rope.Way);
            rope.Way.Add(way[way.Count - 1]);
            return rope;
        }

        private static int StepOf(Vector3 point, Vector3 up, float length, int steps)
        {
            float along = Vector3.Dot(point, up);
            return along < End ? 0 : along > length - End ? steps + 1 : 1 + Mathf.Min(steps - 1, (int)((along - End) / (length - 2f * End) * steps));
        }
    }

    internal static class Gunwale
    {
        private const int WalkLayer = 1 << 8;
        private const float Step = 0.05f;
        private const float Highest = 4f;
        private const float Cap = 0.4f;
        private const float Outside = 0.25f;
        private const float Across = 0.85f;
        private const float Beside = 0.2f;
        private const float Long = 1.5f;
        private const float Inward = 0.3f;
        private const float Steep = 0.5f;

        private static Vector3 port;
        private static Matrix4x4 toWalk;

        internal static bool At(RigLine line)
        {
            port = Rigging.PortOf(Rigging.Model);
            return !line.Mast && line.High.y - line.Low.y > line.Length * Steep && Mathf.Abs(Vector3.Dot(line.Low, port)) - Mathf.Abs(Vector3.Dot(line.High, port)) > Inward;
        }

        internal static float Over(RigLine line)
        {
            port = Rigging.PortOf(Rigging.Model);
            var walk = Rigging.WalkOf(Rigging.Model, out toWalk);
            if (!walk)
            {
                return 0f;
            }
            float aft = Top(walk, line, -Beside);
            float here = Top(walk, line, 0f);
            float fore = Top(walk, line, Beside);
            return Mathf.Max(Mathf.Min(aft, fore), Mathf.Min(Mathf.Max(aft, fore), here));
        }

        private static float Top(Transform walk, RigLine line, float aside)
        {
            float side = -1f;
            foreach (var hit in Met(walk, line, aside, 0f))
            {
                side = Mathf.Max(side, Follow(hit.collider, walk, line, aside, 0f));
            }
            if (side < 0f)
            {
                return 0f;
            }
            float top = side;
            for (float from = side; from < side + Step * 1.5f; from += Step)
            {
                foreach (var hit in Met(walk, line, aside, from))
                {
                    float end = Follow(hit.collider, walk, line, aside, from);
                    if (end <= side + Cap)
                    {
                        top = Mathf.Max(top, end);
                    }
                }
            }
            return top + Step;
        }

        private static RaycastHit[] Met(Transform walk, RigLine line, float aside, float along)
        {
            return System.Array.FindAll(Physics.RaycastAll(Level(walk, line, aside, along), Across, WalkLayer, QueryTriggerInteraction.Ignore), hit => IsSide(hit.collider as MeshCollider, walk));
        }

        private static float Follow(Collider solid, Transform walk, RigLine line, float aside, float along)
        {
            RaycastHit hit;
            while (along < Highest && solid.Raycast(Level(walk, line, aside, along + Step), out hit, Across))
            {
                along += Step;
            }
            return along;
        }

        private static Ray Level(Transform walk, RigLine line, float aside, float along)
        {
            Vector3 outward = port * Mathf.Sign(Vector3.Dot(line.Low, port));
            Vector3 from = Course.At(line.Way, along) + Vector3.Cross(Vector3.up, port) * aside + outward * Outside;
            return new Ray(walk.TransformPoint(toWalk.MultiplyPoint3x4(from)), walk.TransformDirection(toWalk.MultiplyVector(-outward)));
        }

        private static bool IsSide(MeshCollider solid, Transform walk)
        {
            if (!solid)
            {
                return false;
            }
            var size = Rigging.InModel(solid.sharedMesh.bounds, walk.worldToLocalMatrix * solid.transform.localToWorldMatrix).size;
            float along = Mathf.Abs(Vector3.Dot(size, toWalk.MultiplyVector(Vector3.Cross(Vector3.up, port))));
            return along >= Long && along > size.y;
        }
    }

    public sealed class Hoist : GoPointerButton
    {
        private const float Thick = 0.012f;
        private const float Off = 0.05f;
        private const float ClickHigh = 2.5f;
        private const float ClickThick = 0.07f;
        private const float EyeDrop = 1f;
        private const float ArmReach = 1.5f;
        private const float PointReach = 1.8f;
        private const float MostPull = 50f;
        private const float Speed = 1.5f;
        private const float Hurry = 2f;
        private const float Fall = 40f;
        private const float AtTop = 0.05f;
        private const float OneRope = 0.1f;
        private const float Settle = 0.05f;
        private const int WalkLayer = 1 << 8;

        internal static readonly List<Hoist> All = new List<Hoist>();

        internal readonly List<HungFlag> Flags = new List<HungFlag>();
        internal GameObject Part;
        internal RigLine Line;
        internal Vector3 Foot;
        internal Vector3 Stand;
        internal float Run;
        internal Rigidbody Ship;
        internal Flagstaff Staff;
        internal Vector3 Side;
        internal string HaulWords;

        private Vector3[] way;
        private MeshCollider click;
        private float pull;

        internal Vector3[] Way => way;
        internal float Span => Flags[Flags.Count - 1].Top - Flags[0].At;

        internal static Hoist On(RigLine line)
        {
            if (line.Staff)
            {
                return line.Staff.Rope;
            }
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].Line == line || All[i].transform.parent == Rigging.Model && All[i].Strays(line) < OneRope)
                {
                    return All[i];
                }
            }
            return null;
        }

        internal float Strays(RigLine line)
        {
            Vector3 up = transform.localPosition + transform.localRotation * (Course.At(way, Mathf.Min(Run, ClickHigh)) - Vector3.forward * (line.Radius + Off));
            return Mathf.Max(Course.Off(line.Way, Foot), Course.Off(line.Way, up));
        }

        internal static bool Room(RigLine line, int size)
        {
            var hoist = On(line);
            return hoist ? hoist.Flags[0].At >= HungFlag.Heights[size] : !line.Staff || line.Staff.Run >= HungFlag.Heights[0];
        }

        internal static bool Hang(FlagPack pack, RigLine line, Vector3 eye)
        {
            if (!Room(line, pack.Size))
            {
                return false;
            }
            int size = pack.Size;
            var hoist = On(line);
            if (!hoist && line.Staff)
            {
                while (line.Staff.Run < HungFlag.Heights[size])
                {
                    size--;
                }
                hoist = Raise(line.Staff, line.Staff.RopeSide(line.Staff.RightOf(eye)));
            }
            else if (!hoist)
            {
                eye = Rigging.Model.InverseTransformPoint(eye);
                bool side = Gunwale.At(line);
                float start = side ? Gunwale.Over(line) : Start(line, eye);
                float room = side ? line.Length - start : line.Length;
                while (size > 0 && room < HungFlag.Heights[size])
                {
                    size--;
                }
                hoist = Make(line, eye, Mathf.Clamp(start, 0f, line.Length - HungFlag.Heights[size]));
            }
            hoist.Flags.Insert(0, HungFlag.Make(hoist, pack.Region, pack.FlagId, size, 0f));
            return true;
        }

        internal static Hoist RopeOn(Ray ray)
        {
            Hoist best = null;
            float least = PointReach;
            for (int i = 0; i < All.Count; i++)
            {
                RaycastHit hit;
                if (All[i].isActiveAndEnabled && All[i].click.Raycast(ray, out hit, least))
                {
                    least = hit.distance;
                    best = All[i];
                }
            }
            return best;
        }

        internal static GoPointerButton Behind(Ray ray)
        {
            var rope = RopeOn(ray);
            if (rope)
            {
                return rope;
            }
            HungFlag best = null;
            float least = PointReach;
            for (int i = 0; i < All.Count; i++)
            {
                var flag = All[i].Flags[0];
                RaycastHit hit;
                if (flag.Takeable && All[i].isActiveAndEnabled && flag.Touch.Raycast(ray, out hit, least))
                {
                    least = hit.distance;
                    best = flag;
                }
            }
            return best;
        }

        internal static GoPointerButton Around(Ray ray)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var flag = All[i].Flags[0];
                if (flag.Takeable && All[i].isActiveAndEnabled && flag.Around(ray))
                {
                    return flag;
                }
            }
            return null;
        }

        private static Hoist Make(RigLine line, Vector3 eye, float start)
        {
            var way = Course.Cut(line.Way, start, line.Length);
            float hand = Mathf.Min(Course.Length(way), ClickHigh);
            Vector3 foot = way[0];
            Vector3 up = Course.At(way, hand) - foot;
            Vector3 side = Vector3.ProjectOnPlane(eye - foot, up).normalized;
            var turn = Quaternion.LookRotation(side, up);
            var back = Quaternion.Inverse(turn);
            for (int i = 0; i < way.Length; i++)
            {
                way[i] = back * (way[i] - foot);
            }
            var hoist = Build(Rigging.Model, line.Part, line.Low, foot + side * (line.Radius + Off), turn, eye, way);
            hoist.Line = line;
            return hoist;
        }

        internal static Hoist Raise(Flagstaff staff, Vector3 side)
        {
            var hoist = Build(staff.Body, staff.gameObject, Vector3.zero, staff.RopeFoot(side), Quaternion.LookRotation(side, Vector3.back), Vector3.zero, new[] { Vector3.zero, Vector3.up * staff.Run });
            hoist.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            hoist.Staff = staff;
            hoist.Side = side;
            hoist.Ship = staff.Ship;
            staff.Rope = hoist;
            return hoist;
        }

        internal static Hoist Build(Transform model, GameObject part, Vector3 foot, Vector3 place, Quaternion turn, Vector3 stand, Vector3[] way)
        {
            float run = Course.Length(way);
            var go = new GameObject("flag hoist");
            go.transform.SetParent(model, false);
            go.transform.localPosition = place;
            go.transform.localRotation = turn;
            go.AddComponent<MeshFilter>().sharedMesh = Tube(way, Thick);
            var rope = part.GetComponent<Flagstaff>() ? null : Rigging.RopeFor(part, model);
            go.AddComponent<MeshRenderer>().sharedMaterial = rope ? rope : Rigging.AnyRope();
            var click = go.AddComponent<MeshCollider>();
            click.sharedMesh = Tube(Course.Cut(way, 0f, Mathf.Min(run, ClickHigh)), ClickThick);
            click.convex = true;
            click.isTrigger = true;
            var hoist = go.AddComponent<Hoist>();
            hoist.way = way;
            hoist.click = click;
            hoist.Part = part;
            hoist.Foot = foot;
            hoist.Stand = stand;
            hoist.Run = run;
            hoist.Ship = model.GetComponentInParent<Rigidbody>();
            All.Add(hoist);
            Hands.Watch();
            return hoist;
        }

        private static float Start(RigLine line, Vector3 eye)
        {
            float nearest;
            float away = Course.Off(line.Way, eye, out nearest);
            float lowest = nearest - Mathf.Sqrt(Mathf.Max(0f, ArmReach * ArmReach - away * away));
            float rise = Course.At(line.Way, nearest).y - line.Low.y;
            float hip = rise <= 0.01f * nearest ? 0f : (eye.y - EyeDrop - line.Low.y) * nearest / rise;
            return Mathf.Min(nearest, Mathf.Max(lowest, hip));
        }

        internal void Place(Transform seat, float at, float high)
        {
            Vector3 low = Course.At(way, at);
            seat.localPosition = low;
            seat.localRotation = Quaternion.FromToRotation(Vector3.up, Course.At(way, at + high) - low);
        }

        public override void OnActivate(GoPointer activatingPointer)
        {
            HaulWords = GameInput.GetKeyCode(InputName.MoveUp, false, false) + " raise\n  " + GameInput.GetKeyCode(InputName.MoveDown, false, false) + " lower";
            if (activatingPointer.type == GoPointer.PointerType.crosshairMouse)
            {
                if (Settings.winchesWithMouse)
                {
                    MouseLook.ToggleMouseLook(false);
                }
                else
                {
                    Grab(activatingPointer);
                }
            }
            UISoundPlayer.instance.PlayUISound(UISounds.winchClick, 0.33f, 0.85f);
        }

        private void Grab(GoPointer hand)
        {
            stickyClickedBy = hand;
            hand.StickyClick(this);
            Refs.ovrController.enabled = false;
            Refs.charController.Move(Vector3.down * Settle);
            Refs.mouseCrosshair.SetActive(false);
        }

        public override void OnUnactivate(GoPointer activatingPointer)
        {
            if (Settings.winchesWithMouse && activatingPointer.type == GoPointer.PointerType.crosshairMouse)
            {
                MouseLook.ToggleMouseLook(true);
                UISoundPlayer.instance.PlayBigItemDropSound();
            }
        }

        public override void ExtraLateUpdate()
        {
            Reopen(this);
            if (stickyClickedBy)
            {
                float keys = stickyClickedBy.movement.GetKeyboardDelta().y;
                pull = keys < 0f ? MostPull : keys > 0f ? -MostPull : 0f;
            }
            else if (isClicked && (isClickedBy.pointer.type != GoPointer.PointerType.crosshairMouse || Settings.winchesWithMouse))
            {
                pull = Mathf.Clamp(pull + isClickedBy.GetDeltaRotation().y, -MostPull, MostPull);
            }
            else
            {
                pull = 0f;
                return;
            }
            if (pull != 0f)
            {
                Haul(pull / MostPull * Speed * Plugin.HaulSpeed.Value * (GameInput.GetKey(InputName.Run) ? Hurry : 1f) * Time.deltaTime);
            }
        }

        internal static void Reopen(GoPointerButton shut)
        {
            if (shut.unclickable)
            {
                shut.unclickable = false;
                shut.gameObject.layer = 0;
            }
        }

        internal void Haul(float by)
        {
            by = Mathf.Clamp(by, -Flags[0].At, Run - Flags[Flags.Count - 1].Top);
            for (int i = 0; by != 0f && i < Flags.Count; i++)
            {
                Flags[i].MoveTo(Flags[i].At + by);
            }
        }

        internal bool Grow(HungFlag flag, float by)
        {
            if (Flags[Flags.Count - 1].Top + by > Run)
            {
                return false;
            }
            for (int i = Flags.IndexOf(flag) + 1; i < Flags.Count; i++)
            {
                Flags[i].MoveTo(Flags[i].At + by);
            }
            return true;
        }

        internal void Stretch()
        {
            float top = Flags[Flags.Count - 1].Top;
            float by = Staff.Run - top;
            if (by > 0f && top < Run - AtTop)
            {
                by = 0f;
            }
            Side = Staff.RopeSide(Side);
            transform.localPosition = Staff.RopeFoot(Side);
            transform.localRotation = Quaternion.LookRotation(Side, Vector3.back);
            if (Run != Staff.Run)
            {
                Run = Staff.Run;
                way[1] = Vector3.up * Run;
                var filter = GetComponent<MeshFilter>();
                Destroy(filter.sharedMesh);
                Destroy(click.sharedMesh);
                filter.sharedMesh = Tube(way, Thick);
                click.sharedMesh = Tube(Course.Cut(way, 0f, Mathf.Min(Run, ClickHigh)), ClickThick);
            }
            for (int i = 0; i < Flags.Count; i++)
            {
                Flags[i].MoveTo(Mathf.Max(0f, Flags[i].At + by));
            }
        }

        internal void Rest(bool usable, bool flying)
        {
            click.enabled = usable;
            for (int i = 0; i < Flags.Count; i++)
            {
                Flags[i].Rest(usable, flying);
            }
        }

        internal void Sail(Rigidbody ship)
        {
            Ship = ship;
            for (int i = 0; i < Flags.Count; i++)
            {
                Flags[i].Sheet.GetComponent<WindClothSimple>().shipRigidbody = ship;
            }
        }

        internal void Take(HungFlag flag)
        {
            Flags.Remove(flag);
            Destroy(flag.Seat.gameObject);
            if (Flags.Count == 0)
            {
                Drop();
            }
        }

        internal void Drop()
        {
            UnStickyClick();
            if (Staff)
            {
                Staff.Rope = null;
                Flying.Forget(Staff);
            }
            All.Remove(this);
            Hands.Watch();
            Destroy(gameObject);
        }

        internal static bool Shown(GameObject part, Transform model)
        {
            for (var at = part ? part.transform : null; at && at.gameObject.activeSelf; at = at.parent)
            {
                if (at.parent == model)
                {
                    return true;
                }
            }
            return false;
        }

        internal static void Follow()
        {
            foreach (var hoist in All)
            {
                bool shown = hoist.Staff || Shown(hoist.Part, hoist.transform.parent);
                if (hoist.gameObject.activeSelf != shown)
                {
                    hoist.gameObject.SetActive(shown);
                }
            }
        }

        internal static void GiveBack()
        {
            foreach (var hoist in All.ToArray())
            {
                var model = hoist.transform.parent;
                if (hoist.Staff || Shown(hoist.Part, model))
                {
                    continue;
                }
                Vector3 deck = Deck(model, hoist.Stand);
                for (int i = 0; i < hoist.Flags.Count; i++)
                {
                    var flag = hoist.Flags[i];
                    FlagPack.Lay(hoist.Ship, model, deck + Vector3.up * FlagPack.Pile(i), flag.Region, flag.FlagId, flag.Size);
                }
                Plugin.Log.LogInfo(hoist.Flags.Count + " flags are packs on the deck of " + hoist.Ship.name + ": what they hung on was changed at the shipyard.");
                hoist.Drop();
            }
        }

        internal static Vector3 Deck(Transform model, Vector3 stand)
        {
            Matrix4x4 way;
            var walk = Rigging.WalkOf(model, out way);
            Vector3 port = Rigging.PortOf(model);
            for (float share = 1f; walk && share >= 0f; share -= 0.25f)
            {
                RaycastHit hit;
                Vector3 from = stand - port * (Vector3.Dot(stand, port) * (1f - share));
                if (Physics.Raycast(walk.TransformPoint(way.MultiplyPoint3x4(from)), walk.TransformDirection(Vector3.down), out hit, Fall, WalkLayer, QueryTriggerInteraction.Ignore) && hit.transform.IsChildOf(walk))
                {
                    return way.inverse.MultiplyPoint3x4(walk.InverseTransformPoint(hit.point));
                }
            }
            return stand + Vector3.down * EyeDrop;
        }

        private void OnDestroy()
        {
            UnStickyClick();
            if (All.Remove(this))
            {
                Hands.Watch();
            }
            Destroy(GetComponent<MeshFilter>().sharedMesh);
            Destroy(GetComponent<MeshCollider>().sharedMesh);
        }

        private static Mesh Tube(Vector3[] way, float thick)
        {
            int last = way.Length - 1;
            var points = new Vector3[way.Length * 4];
            var spots = new Vector2[points.Length];
            var corners = new int[last * 24];
            float along = 0f;
            for (int i = 0; i <= last; i++)
            {
                var lean = Quaternion.FromToRotation(Vector3.up, way[Mathf.Min(i + 1, last)] - way[Mathf.Max(i - 1, 0)]);
                along += i == 0 ? 0f : (way[i] - way[i - 1]).magnitude;
                for (int side = 0; side < 4; side++)
                {
                    int at = i * 4 + side;
                    points[at] = way[i] + lean * Quaternion.Euler(0f, 90f * side, 0f) * new Vector3(0f, 0f, thick);
                    spots[at] = new Vector2(side / 3f, along * 4f);
                    if (i == last)
                    {
                        continue;
                    }
                    int next = i * 4 + (side + 1) % 4;
                    int corner = at * 6;
                    corners[corner] = at;
                    corners[corner + 1] = corners[corner + 3] = next;
                    corners[corner + 2] = corners[corner + 5] = at + 4;
                    corners[corner + 4] = next + 4;
                }
            }
            var mesh = new Mesh { name = "flag hoist", vertices = points, uv = spots, triangles = corners };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    public sealed class HungFlag : GoPointerButton
    {
        internal static readonly float[] Heights = { 0.3f, 0.5f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.4f };
        private static readonly int[] Columns = { 4, 6, 9, 12, 15, 18, 18, 21 };
        private static readonly int[] Rows = { 3, 4, 6, 8, 10, 12, 12, 14 };

        private const float UsualShape = 1.5f;
        private const float Bottom = 0.05f;
        private const float ClickBelow = 3f;
        private const float ClickFrom = 0.1f;
        private const float ClickLong = 1.5f;
        private const float ClickHigh = 1f;
        private const float ClickThick = 0.4f;
        private const float ViewOut = 4f;
        private const float LeastView = 0.4f;

        private static readonly Dictionary<int, Mesh> sheets = new Dictionary<int, Mesh>();

        internal Hoist Hoist;
        internal int Region;
        internal int FlagId;
        internal int Size;
        internal float At;
        internal float Long;
        internal Transform Seat;
        internal Transform Sheet;
        internal BoxCollider Touch;

        private Cloth cloth;
        private Vector3 flies;
        private cakeslice.Outline shown;

        internal float High => Heights[Size];
        internal float Top => At + Heights[Size];
        internal bool Takeable => At <= Bottom && Hoist.Flags[0] == this;

        internal static HungFlag Make(Hoist hoist, int region, int flagId, int size, float at)
        {
            var seat = new GameObject("flag seat").transform;
            seat.SetParent(hoist.transform, false);
            hoist.Place(seat, at, Heights[size]);
            var go = new GameObject("flag");
            go.transform.SetParent(seat, false);
            go.AddComponent<MeshRenderer>().enabled = false;
            var click = go.AddComponent<BoxCollider>();
            click.isTrigger = true;
            var flag = go.AddComponent<HungFlag>();
            flag.Hoist = hoist;
            flag.Seat = seat;
            flag.Touch = click;
            flag.Region = region;
            flag.FlagId = flagId;
            flag.Size = size;
            flag.At = at;
            flag.flies = Vector3.right;
            flag.Turn(hoist.Ship ? Wind.currentWind - hoist.Ship.velocity : Wind.currentWind);
            flag.Sew();
            go.SetActive(at < ClickBelow);
            return flag;
        }

        public override void Start()
        {
            base.Start();
            shown = GetComponent<cakeslice.Outline>();
            shown.meshRenderer = Sheet.GetComponent<SkinnedMeshRenderer>();
        }

        public override void OnUnactivate(GoPointer activatingPointer)
        {
            if (Takeable)
            {
                FlagPack.Give(Region, FlagId, Size, Sheet.position, activatingPointer);
                Hoist.Take(this);
            }
        }

        public override void ExtraLateUpdate()
        {
            Hoist.Reopen(this);
            Turn(cloth.externalAcceleration);
        }

        internal bool Around(Ray ray)
        {
            Vector3 eye = transform.InverseTransformPoint(ray.origin) - Touch.center;
            Vector3 half = Touch.size * 0.5f;
            RaycastHit hit;
            return Mathf.Abs(eye.x) < half.x && Mathf.Abs(eye.y) < half.y && Mathf.Abs(eye.z) < half.z
                && Touch.Raycast(new Ray(ray.GetPoint(ViewOut), -ray.direction), out hit, ViewOut) && ViewOut - hit.distance >= LeastView;
        }

        private void Turn(Vector3 wind)
        {
            Vector3 way = Seat.InverseTransformDirection(wind);
            way.y = 0f;
            if (way.sqrMagnitude > 0.01f && Vector3.Angle(way, flies) > 5f)
            {
                flies = way;
                transform.localRotation = Along(way);
            }
        }

        internal static Quaternion Along(Vector3 way)
        {
            return Quaternion.LookRotation(Vector3.Cross(way, Vector3.up), Vector3.up);
        }

        internal void MoveTo(float at)
        {
            At = at;
            Hoist.Place(Seat, at, High);
            bool near = at < ClickBelow;
            if (gameObject.activeSelf != near)
            {
                gameObject.SetActive(near);
            }
        }

        internal void Rest(bool usable, bool flying)
        {
            Touch.enabled = usable;
            Sheet.GetComponent<FlagCloth>().Rest(flying);
        }

        internal bool Step(int by)
        {
            int size = Size + by;
            if (size < 0 || size >= Heights.Length || !Hoist.Grow(this, Heights[size] - High))
            {
                return false;
            }
            Size = size;
            Hoist.Place(Seat, At, High);
            Sew();
            return true;
        }

        internal void Change(int id)
        {
            FlagId = id;
            Sew();
        }

        private void Sew()
        {
            var flag = FlagCatalog.Find(FlagId);
            bool rests = Sheet && Sheet.GetComponent<FlagCloth>().Resting;
            if (Sheet)
            {
                Destroy(Sheet.gameObject);
            }

            var skin = Weave("flag cloth", Seat, transform.localRotation, flag, Size, Sew);
            Sheet = skin.transform;
            Long = High * ShapeOf(skin.sharedMaterial);
            cloth = skin.GetComponent<Cloth>();
            skin.GetComponent<WindClothSimple>().shipRigidbody = Hoist.Ship;
            if (rests)
            {
                skin.GetComponent<FlagCloth>().Rest(false);
            }

            GetComponent<MeshRenderer>().sharedMaterial = skin.sharedMaterial;
            if (shown)
            {
                shown.meshRenderer = skin;
            }
            var box = GetComponent<BoxCollider>();
            float wide = Mathf.Min(Long, ClickLong);
            float high = Mathf.Max(High, ClickHigh);
            box.center = new Vector3(ClickFrom + wide * 0.5f, high * 0.5f, 0f);
            box.size = new Vector3(wide, high, ClickThick);
            lookText = flag == null ? "Flag" : flag.Name;
        }

        private static float ShapeOf(Material material)
        {
            return Mathf.Clamp(material.mainTexture.width / (float)material.mainTexture.height, 0.5f, 2f);
        }

        internal static SkinnedMeshRenderer Weave(string name, Transform parent, Quaternion turn, Flag flag, int size, Action again)
        {
            var material = FlagCatalog.Cloth(flag);
            float shape = ShapeOf(material);
            float high = Heights[size];
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = turn;
            var skin = go.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = Cut(size, shape);
            skin.sharedMaterial = material;
            Pictures.Draws(flag, skin, again);
            skin.localBounds = new Bounds(new Vector3(0f, high * 0.5f, 0f), Vector3.one * Mathf.Max(high, high * shape) * 2.4f);
            var cloth = go.AddComponent<Cloth>();
            cloth.damping = 0f;
            cloth.stretchingStiffness = 0.99f;
            cloth.bendingStiffness = 0f;
            cloth.useTethers = true;
            cloth.useGravity = true;
            cloth.clothSolverFrequency = 90f;
            cloth.worldVelocityScale = 0f;
            cloth.worldAccelerationScale = 0f;
            var points = cloth.vertices;
            var holds = cloth.coefficients;
            for (int i = 0; i < holds.Length; i++)
            {
                holds[i] = new ClothSkinningCoefficient { maxDistance = points[i].x < 0.001f ? 0f : float.MaxValue, collisionSphereDistance = float.MaxValue };
            }
            cloth.coefficients = holds;
            go.AddComponent<WindClothSimple>().staticMultiplier = 2f;
            go.AddComponent<FlagCloth>();
            return skin;
        }

        private static Mesh Cut(int size, float shape)
        {
            int key = size * 1000 + Mathf.RoundToInt(shape * 100f);
            Mesh mesh;
            if (sheets.TryGetValue(key, out mesh) && mesh)
            {
                return mesh;
            }
            int across = Mathf.Max(2, Mathf.RoundToInt(Columns[size] * shape / UsualShape));
            int up = Rows[size];
            float high = Heights[size];
            var points = new Vector3[(across + 1) * (up + 1)];
            var spots = new Vector2[points.Length];
            var corners = new int[across * up * 6];
            for (int y = 0, i = 0; y <= up; y++)
            {
                for (int x = 0; x <= across; x++, i++)
                {
                    points[i] = new Vector3(high * shape * x / across, high * y / up, 0.02f * Mathf.Sin(x * 1.3f));
                    spots[i] = new Vector2(x / (float)across, y / (float)up);
                }
            }
            for (int y = 0, i = 0; y < up; y++)
            {
                for (int x = 0; x < across; x++, i += 6)
                {
                    int at = y * (across + 1) + x;
                    corners[i] = at;
                    corners[i + 1] = corners[i + 4] = at + across + 1;
                    corners[i + 2] = corners[i + 3] = at + 1;
                    corners[i + 5] = at + across + 2;
                }
            }
            mesh = new Mesh { name = "flag", vertices = points, uv = spots, triangles = corners };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            sheets[key] = mesh;
            return mesh;
        }
    }

    public sealed class FlagCloth : MonoBehaviour
    {
        private const float MostTurn = 10f;

        private static int lastFrame;

        private Quaternion left;
        private bool gone;
        private bool resting;

        internal bool Resting => resting;

        private void Awake()
        {
            enabled = false;
        }

        private void OnBecameInvisible()
        {
            left = transform.rotation;
            gone = true;
        }

        private void OnBecameVisible()
        {
            if (gone && !resting && Quaternion.Angle(left, transform.rotation) > MostTurn)
            {
                enabled = true;
            }
            gone = false;
        }

        internal void Rest(bool flying)
        {
            resting = !flying;
            enabled = flying;
            GetComponent<Cloth>().enabled = false;
        }

        private void Update()
        {
            var cloth = GetComponent<Cloth>();
            cloth.enabled = false;
            if (Time.frameCount != lastFrame)
            {
                lastFrame = Time.frameCount;
                cloth.enabled = true;
                enabled = false;
            }
        }
    }

    public static class FleetFlag
    {
        private const string Key = Plugin.Guid + ".fleet";
        private const float Share = 0.1f;
        private const int Biggest = 4;
        private const int Numbers = 100000;

        private static readonly Action again = Change;
        private static int changes;

        public static Action Changed { get; set; }

        public static int Stamp => changes * Numbers + Flown;

        public static Texture Picture
        {
            get
            {
                var flag = FlagCatalog.Find(Flown);
                return flag == null ? null : FlagCatalog.Cloth(flag).mainTexture;
            }
        }

        private static int Flown
        {
            get
            {
                string text;
                int id;
                return GameState.modData.TryGetValue(Key, out text) && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) ? id : FlagCatalog.None.Id;
            }
        }

        public static bool Choose(Action closed)
        {
            return FlagPage.Open(closed, Flown);
        }

        public static bool Close()
        {
            return FlagPage.CloseFleet();
        }

        public static Vector4 Masthead(Transform ship)
        {
            return Rigging.Masthead(ship);
        }

        public static GameObject Hang(Transform ship, Vector4 masthead)
        {
            var flag = FlagCatalog.Find(Flown);
            if (flag == null)
            {
                return null;
            }
            int size = 0;
            for (int i = 1; i <= Biggest; i++)
            {
                if (Mathf.Abs(HungFlag.Heights[i] - masthead.w * Share) < Mathf.Abs(HungFlag.Heights[size] - masthead.w * Share))
                {
                    size = i;
                }
            }
            Vector3 way = ship.InverseTransformDirection(Wind.currentWind);
            way.y = 0f;
            var skin = HungFlag.Weave("fleet flag", ship, way.sqrMagnitude > 0.01f ? HungFlag.Along(way) : Quaternion.identity, flag, size, again);
            skin.transform.localPosition = (Vector3)masthead - Vector3.up * HungFlag.Heights[size];
            return skin.gameObject;
        }

        internal static void Pick(int id)
        {
            GameState.modData[Key] = id.ToString(CultureInfo.InvariantCulture);
            Changed?.Invoke();
        }

        private static void Change()
        {
            changes++;
            Changed?.Invoke();
        }
    }

    internal static class Flying
    {
        internal const string Key = Plugin.Guid + ".flags";

        private const string StaffMark = "staff";
        private const int SunkMark = -3;

        private static readonly Dictionary<int, List<string>> waiting = new Dictionary<int, List<string>>();
        private static readonly Dictionary<int, string> staffs = new Dictionary<int, string>();
        private static readonly AccessTools.FieldRef<SaveableObject, bool> Loaded = AccessTools.FieldRefAccess<SaveableObject, bool>("loaded");

        internal static void Save()
        {
            try
            {
                GameState.modData[Key] = string.Join("\n", waiting.Values.SelectMany(kept => kept).Concat(staffs.Values).Concat(Hoist.All.Select(Line)).ToArray());
            }
            catch (Exception problem)
            {
                Plugin.Log.LogError("The flying flags could not be written to the save; it keeps those of the save before. " + problem);
            }
        }

        internal static void Load()
        {
            string text;
            if (!GameState.modData.TryGetValue(Key, out text))
            {
                return;
            }
            foreach (string line in text.Split('\n'))
            {
                int owner;
                var told = line.Split('\t');
                if (told[0] == StaffMark)
                {
                    if (told.Length > 1 && int.TryParse(told[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out owner))
                    {
                        staffs[owner] = line;
                    }
                    else
                    {
                        Plugin.Log.LogWarning("Flags on a flagstaff could not be read from the save: " + line);
                    }
                    continue;
                }
                if (!int.TryParse(told[0], out owner))
                {
                    if (line.Length > 0)
                    {
                        Plugin.Log.LogWarning("Flags on a ship could not be read from the save: " + line);
                    }
                    continue;
                }
                List<string> lines;
                if (!waiting.TryGetValue(owner, out lines))
                {
                    waiting[owner] = lines = new List<string>();
                }
                lines.Add(line);
            }
            foreach (var ship in SaveLoadManager.instance.GetCurrentObjects())
            {
                if (ship && Loaded(ship))
                {
                    Dress(ship);
                }
            }
        }

        internal static void Dress(SaveableObject ship)
        {
            List<string> lines;
            var refs = waiting.TryGetValue(ship.sceneIndex, out lines) ? ship.GetComponent<BoatRefs>() : null;
            if (!refs || !refs.boatModel)
            {
                return;
            }
            waiting.Remove(ship.sceneIndex);
            foreach (string line in lines)
            {
                try
                {
                    Hang(ship, refs.boatModel, line.Split('\t'));
                }
                catch (Exception problem)
                {
                    Plugin.Log.LogWarning("Flags on " + ship.name + " could not be read from the save (" + problem.Message + "): " + line);
                }
            }
        }

        internal static void Keep(int ship)
        {
            foreach (var staff in Flagstaff.All)
            {
                if (staff.Rope && staff.Getsaveable().GetParentObject() == ship)
                {
                    staffs[staff.Getsaveable().instanceId] = Line(staff.Rope);
                }
            }
        }

        internal static void Forget(Flagstaff staff)
        {
            staffs.Remove(staff.Getsaveable().instanceId);
        }

        internal static void Sunk(Flagstaff staff)
        {
            var saved = staff.Getsaveable();
            if (ReferenceEquals(saved, null) || saved.GetParentObject() != SunkMark)
            {
                return;
            }
            if (ReferenceEquals(staff.Rope, null) || staff.Rope.Flags.Count == 0)
            {
                staffs.Remove(saved.instanceId);
            }
            else
            {
                staffs[saved.instanceId] = Line(staff.Rope);
            }
        }

        internal static void Dress(Flagstaff staff)
        {
            string line;
            int id = staff.Getsaveable().instanceId;
            if (!staffs.TryGetValue(id, out line))
            {
                return;
            }
            staffs.Remove(id);
            try
            {
                var told = line.Split('\t');
                Vector3 side = Point(told[2]).normalized;
                var flags = Flags(told[3]);
                Fly(Hoist.Raise(staff, side), flags);
            }
            catch (Exception problem)
            {
                Plugin.Log.LogWarning("Flags on a flagstaff could not be read from the save (" + problem.Message + "): " + line);
            }
        }

        private static List<float[]> Flags(string text)
        {
            var flags = text.Split(';').Select(Numbers).ToList();
            foreach (var flag in flags)
            {
                if (flag.Length < 4 || !(flag[2] >= 0f && flag[2] < HungFlag.Heights.Length && flag[0] >= 0f && flag[0] < FlagCatalog.Folders.Length))
                {
                    throw new FormatException("a flag needs four numbers, one of the three regions and one of the eight sizes");
                }
            }
            return flags;
        }

        private static void Fly(Hoist hoist, List<float[]> flags)
        {
            foreach (var flag in flags)
            {
                hoist.Flags.Add(HungFlag.Make(hoist, (int)flag[0], (int)flag[1], (int)flag[2], flag[3]));
            }
        }

        private static void Hang(SaveableObject ship, Transform model, string[] told)
        {
            var part = Find(model, told[1]);
            Vector3 stand = Point(told[5]);
            var flags = Flags(told[7]);
            if (!part || !Hoist.Shown(part, model))
            {
                Vector3 deck = Hoist.Deck(model, stand);
                for (int i = 0; i < flags.Count; i++)
                {
                    FlagPack.Stow(ship, model, deck + Vector3.up * FlagPack.Pile(i), (int)flags[i][0], (int)flags[i][1], (int)flags[i][2]);
                }
                Plugin.Log.LogInfo(flags.Count + " flags are packs on the deck of " + ship.name + ": what they hung on is gone (" + told[1] + ").");
                return;
            }
            var turn = Numbers(told[4]);
            var way = told[6].Split(';').Select(Point).ToArray();
            if (way.Length < 2)
            {
                throw new FormatException("a rope needs two points");
            }
            Fly(Hoist.Build(model, part, Point(told[2]), Point(told[3]), new Quaternion(turn[0], turn[1], turn[2], turn[3]), stand, way), flags);
        }

        private static string Line(Hoist hoist)
        {
            string flags = string.Join(";", hoist.Flags.Select(flag => Text(flag.Region, flag.FlagId, flag.Size, flag.At)).ToArray());
            if (!ReferenceEquals(hoist.Staff, null))
            {
                return string.Join("\t", new[] { StaffMark, hoist.Staff.Getsaveable().instanceId.ToString(CultureInfo.InvariantCulture), Text(hoist.Side), flags });
            }
            var place = hoist.transform;
            var turn = place.localRotation;
            return string.Join("\t", new[]
            {
                hoist.Ship.GetComponent<SaveableObject>().sceneIndex.ToString(CultureInfo.InvariantCulture),
                hoist.Part ? PathOf(hoist.Part.transform, place.parent) : "0:",
                Text(hoist.Foot),
                Text(place.localPosition),
                Text(turn.x, turn.y, turn.z, turn.w),
                Text(hoist.Stand),
                string.Join(";", hoist.Way.Select(Text).ToArray()),
                flags
            });
        }

        private static string PathOf(Transform part, Transform model)
        {
            var names = new List<string>();
            for (; part != model; part = part.parent)
            {
                int before = 0;
                for (int i = 0; i < part.GetSiblingIndex(); i++)
                {
                    before += part.parent.GetChild(i).name == part.name ? 1 : 0;
                }
                names.Insert(0, before + ":" + Plain(part.name));
            }
            return string.Join("/", names.ToArray());
        }

        private static GameObject Find(Transform model, string path)
        {
            var part = model;
            foreach (string step in path.Split('/'))
            {
                int colon = step.IndexOf(':');
                int before = int.Parse(step.Substring(0, colon), CultureInfo.InvariantCulture);
                string name = step.Substring(colon + 1);
                part = part.Cast<Transform>().Where(child => Plain(child.name) == name).Skip(before).FirstOrDefault();
                if (!part)
                {
                    return null;
                }
            }
            return part.gameObject;
        }

        private static string Plain(string name)
        {
            return name.Replace('/', '_').Replace('\t', '_').Replace('\n', '_');
        }

        private static string Text(Vector3 point)
        {
            return Text(point.x, point.y, point.z);
        }

        private static string Text(params float[] numbers)
        {
            return string.Join(" ", numbers.Select(number => number.ToString("0.#####", CultureInfo.InvariantCulture)).ToArray());
        }

        private static float[] Numbers(string text)
        {
            return text.Split(' ').Select(number => float.Parse(number, CultureInfo.InvariantCulture)).ToArray();
        }

        private static Vector3 Point(string text)
        {
            var numbers = Numbers(text);
            return new Vector3(numbers[0], numbers[1], numbers[2]);
        }
    }

    [HarmonyPatch(typeof(SaveLoadManager))]
    internal static class SavedText
    {
        [HarmonyPatch("SaveModData")]
        [HarmonyPrefix]
        private static void Save()
        {
            Flying.Save();
        }

        [HarmonyPatch("LoadModData")]
        [HarmonyPostfix]
        private static void Load()
        {
            try
            {
                Flying.Load();
            }
            catch (Exception problem)
            {
                Plugin.Log.LogError("The flying flags could not be read from the save. " + problem);
            }
        }
    }

    [HarmonyPatch(typeof(SaveableObject), "Load")]
    internal static class LoadedShip
    {
        private static void Postfix(SaveableObject __instance, bool ___loaded)
        {
            if (___loaded)
            {
                Flying.Dress(__instance);
            }
        }
    }

    [HarmonyPatch(typeof(Shipyard))]
    internal static class YardWork
    {
        [HarmonyPatch("UpdateOrder", typeof(bool))]
        [HarmonyPostfix]
        private static void Ordered()
        {
            Hoist.Follow();
        }

        [HarmonyPatch("CancelOrder")]
        [HarmonyPostfix]
        private static void Cancelled()
        {
            Hoist.Follow();
        }

        [HarmonyPatch("DischargeShip")]
        [HarmonyPostfix]
        private static void Left()
        {
            if (!GameState.currentShipyard)
            {
                Hoist.GiveBack();
            }
        }
    }
}
