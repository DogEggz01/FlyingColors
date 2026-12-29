using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using BepInEx;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FlyingColors
{
    internal sealed class Flag
    {
        internal readonly int Id;
        internal readonly int Region;
        internal readonly string Name;
        internal readonly string File;

        internal Flag(int id, int region, string name, string file)
        {
            Id = id;
            Region = region;
            Name = name;
            File = file;
        }
    }

    internal static class FlagCatalog
    {
        internal const int AlAnkh = 0;
        internal const int Emerald = 1;
        internal const int Aestrin = 2;
        internal const int Own = 3;

        private const string ClothShader = "Ciconia Studio/Double Sided/Transparent/Diffuse Bump Cutout";
        private const int ClothQueue = 2000;
        private const int Longest = 1024;

        internal static readonly string[] Folders = { "Al'Ankh", "Emerald", "Aestrin" };

        internal static readonly Flag None = new Flag(0, AlAnkh, "No flag", "");

        internal static readonly Flag[] All =
        {
            new Flag(1, AlAnkh, "Ottoman navy", "ottoman-navy"),
            new Flag(2, AlAnkh, "Ottoman Empire", "ottoman-empire"),
            new Flag(13, AlAnkh, "Ottoman, 1793", "ottoman-1793"),
            new Flag(3, AlAnkh, "Grand Turk", "grand-turk"),
            new Flag(4, AlAnkh, "Barbarossa", "barbarossa"),
            new Flag(5, AlAnkh, "Algiers", "algiers"),
            new Flag(8, AlAnkh, "Tunis", "tunis"),
            new Flag(9, AlAnkh, "Tripoli", "tripoli"),
            new Flag(10, AlAnkh, "Tripoli, striped", "tripoli-striped"),
            new Flag(11, AlAnkh, "Morocco", "morocco"),
            new Flag(12, AlAnkh, "Morocco, red", "morocco-red"),
            new Flag(14, AlAnkh, "Tlemcen", "tlemcen"),
            new Flag(15, AlAnkh, "Muscat", "muscat"),
            new Flag(6, AlAnkh, "Persia", "persia"),
            new Flag(7, AlAnkh, "Persia, navy", "persia-navy"),
            new Flag(16, AlAnkh, "Egypt, Mamluks", "egypt"),
            new Flag(19, AlAnkh, "Adal", "adal"),
            new Flag(17, AlAnkh, "Mogadishu", "mogadishu"),
            new Flag(18, AlAnkh, "Tanzanian coast", "tanzanian-coast"),
            new Flag(101, Aestrin, "Venice", "venice"),
            new Flag(102, Aestrin, "Genoa", "genoa"),
            new Flag(103, Aestrin, "Ragusa", "ragusa"),
            new Flag(104, Aestrin, "Tuscany's galleys", "tuscany-galleys"),
            new Flag(105, Aestrin, "France, the king", "france-king"),
            new Flag(106, Aestrin, "France, merchants", "france-merchants"),
            new Flag(107, Aestrin, "France, striped", "france-striped"),
            new Flag(108, Aestrin, "France, old banner", "france-old-banner"),
            new Flag(109, Aestrin, "Spain, Burgundy cross", "spain-burgundy"),
            new Flag(110, Aestrin, "Spain, 1785", "spain-1785"),
            new Flag(111, Aestrin, "Castile", "castile"),
            new Flag(112, Aestrin, "Portugal", "portugal"),
            new Flag(113, Aestrin, "Order of Christ", "order-of-christ"),
            new Flag(114, Aestrin, "England", "england"),
            new Flag(115, Aestrin, "England, red ensign", "england-red-ensign"),
            new Flag(116, Aestrin, "Great Britain", "great-britain"),
            new Flag(117, Aestrin, "Great Britain, red ensign", "great-britain-red-ensign"),
            new Flag(118, Aestrin, "Sweden", "sweden"),
            new Flag(119, Aestrin, "Sweden, navy", "sweden-navy"),
            new Flag(120, Aestrin, "Holy Roman Empire", "holy-roman-empire"),
            new Flag(121, Aestrin, "Lübeck", "luebeck"),
            new Flag(122, Aestrin, "Hamburg", "hamburg"),
            new Flag(123, Aestrin, "Bremen", "bremen"),
            new Flag(124, Aestrin, "Danzig", "danzig"),
            new Flag(125, Aestrin, "Byzantium", "byzantium"),
            new Flag(126, Aestrin, "Ancona", "ancona"),
            new Flag(127, Aestrin, "Pisa", "pisa"),
            new Flag(128, Aestrin, "Aragon", "aragon"),
            new Flag(129, Aestrin, "Knights Hospitaller", "knights-hospitaller"),
            new Flag(134, Aestrin, "Order of Malta", "order-of-malta"),
            new Flag(130, Aestrin, "Trebizond", "trebizond"),
            new Flag(131, Aestrin, "Rostock", "rostock"),
            new Flag(132, Aestrin, "Stralsund", "stralsund"),
            new Flag(133, Aestrin, "Elbing", "elbing"),
            new Flag(135, Aestrin, "Pirates, skull and bones", "pirates-bones"),
            new Flag(136, Aestrin, "Pirates, Roberts", "pirates-roberts"),
            new Flag(137, Aestrin, "Pirates, Wynn", "pirates-wynn"),
            new Flag(138, Aestrin, "Pirates, Rackham", "pirates-rackham"),
            new Flag(201, Emerald, "Ming, gong and drum", "ming-gong-and-drum"),
            new Flag(202, Emerald, "Ming, road clearing", "ming-road-clearing"),
            new Flag(205, Emerald, "Koxinga", "koxinga"),
            new Flag(203, Emerald, "Qing, yellow banner", "qing-yellow-banner"),
            new Flag(217, Emerald, "Qing, dragon", "qing-dragon"),
            new Flag(204, Emerald, "Japan", "japan"),
            new Flag(213, Emerald, "Tokugawa", "tokugawa"),
            new Flag(206, Emerald, "Satsuma", "satsuma"),
            new Flag(211, Emerald, "Ryukyu", "ryukyu"),
            new Flag(219, Emerald, "Korea, the king", "korea-king"),
            new Flag(218, Emerald, "Korea, 1882", "korea-1882"),
            new Flag(207, Emerald, "Tunquin", "tunquin"),
            new Flag(216, Emerald, "Siam, 1782", "siam-1782"),
            new Flag(220, Emerald, "Siam, white elephant", "siam-elephant"),
            new Flag(208, Emerald, "Banten", "banten"),
            new Flag(209, Emerald, "Batavia", "batavia"),
            new Flag(210, Emerald, "Lanfang", "lanfang"),
            new Flag(222, Emerald, "Aceh", "aceh"),
            new Flag(221, Emerald, "Sulu", "sulu"),
            new Flag(212, Emerald, "VOC", "voc"),
            new Flag(214, Emerald, "English company", "english-company"),
            new Flag(215, Emerald, "English company, 1707", "english-company-1707"),
            new Flag(223, Emerald, "Swedish company", "swedish-company"),
        };

        private static readonly Dictionary<int, Flag> byId = All.ToDictionary(flag => flag.Id);
        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private static readonly HashSet<string> missed = new HashSet<string>();
        private static Material blank;
        private static Shader shader;

        internal static Flag Find(int id)
        {
            if (id >= Pictures.First)
            {
                return Pictures.Find(id);
            }
            Flag flag;
            return byId.TryGetValue(id, out flag) ? flag : null;
        }

        internal static bool IsRead(Flag flag)
        {
            return flag.Region == Own ? Pictures.Has(flag.File) : materials.ContainsKey(flag.File);
        }

        internal static Material Cloth(Flag flag)
        {
            if (flag != null && flag.Region == Own)
            {
                return Pictures.Of(flag.File).Cloth;
            }
            Material material;
            if (flag != null && materials.TryGetValue(flag.File, out material) && material)
            {
                return material;
            }
            var picture = flag == null ? null : Read(flag);
            if (!picture)
            {
                return blank ? blank : blank = NewCloth(null);
            }
            return materials[flag.File] = NewCloth(picture);
        }

        internal static Material NewCloth(Texture2D picture)
        {
            if (!shader)
            {
#pragma warning disable SW014
                shader = Resources.FindObjectsOfTypeAll<Shader>().FirstOrDefault(s => s.name == ClothShader) ?? Shader.Find("Standard");
#pragma warning restore SW014
            }
            var material = new Material(shader) { mainTexture = picture ? picture : Texture2D.whiteTexture, color = Color.white, renderQueue = ClothQueue };
            material.SetFloat("_Cutoff", 0.5f);
            material.SetFloat("_Glossiness", 0f);
            material.SetFloat("_SpecularIntensity", 0f);
            material.SetColor("_SpecColor", Color.black);
            return material;
        }

        private static Texture2D Read(Flag flag)
        {
            string path = Path.Combine(Path.Combine(Path.Combine(Plugin.Folder, "Flags"), Folders[flag.Region]), flag.File + ".png");
            if (!File.Exists(path))
            {
                Miss(flag.File, "not found");
                return null;
            }
            var file = Pictures.Bytes(path);
            var picture = file == null ? null : Still(flag.File, file);
            if (!picture)
            {
                Miss(flag.File, "could not be read");
            }
            return picture;
        }

        internal static Texture2D Still(string name, byte[] file)
        {
            bool png = Pictures.Png(file);
            if (!png && !Pictures.Jpg(file))
            {
                return null;
            }
            var picture = Sheet(name);
            if (!picture.LoadImage(file, true) || png && picture.width != (file[18] << 8 | file[19]))
            {
                Object.Destroy(picture);
                return null;
            }
            return Mathf.Max(picture.width, picture.height) > Longest ? Shrink(picture, name) : picture;
        }

        internal static void Miss(string name, string why)
        {
            if (missed.Add(name))
            {
                Plugin.Log.LogWarning("Flag picture " + why + ": " + name);
            }
        }

        internal static Texture2D Sheet(string name, int wide = 2, int high = 2)
        {
            return new Texture2D(wide, high, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        }

        private static Texture2D Shrink(Texture2D picture, string name)
        {
            float share = Longest / (float)Mathf.Max(picture.width, picture.height);
            int wide = Mathf.Max(1, Mathf.RoundToInt(picture.width * share));
            int high = Mathf.Max(1, Mathf.RoundToInt(picture.height * share));
            var drawn = RenderTexture.GetTemporary(wide, high, 0, RenderTextureFormat.ARGB32);
            var before = RenderTexture.active;
            Graphics.Blit(picture, drawn);
            RenderTexture.active = drawn;
            var small = Sheet(name, wide, high);
            small.ReadPixels(new Rect(0f, 0f, wide, high), 0, 0, true);
            small.Apply(true, true);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(drawn);
            Object.Destroy(picture);
            return small;
        }
    }

    internal static class Pictures
    {
        internal const int First = 1000;
        internal const string Key = Plugin.Guid + ".pictures";

        private const string Note =
            "Flying Colors: your own flags\r\n\r\n" +
            "Put your pictures here, as PNG, JPG or GIF files. They are on the last pages of every flag list in the game.\r\n" +
            "A new picture is there the next time you open the list.\r\n" +
            "A picture changed under the same name shows on its flags within a few seconds, while the game runs.\r\n\r\n" +
            "Best size: 768 x 512 pixels (3 wide to 2 high). It suits every flag size. Bigger pictures are made smaller (1024 on the long side).\r\n" +
            "Other shapes work too: the flag is as long as your picture, from half as long as high to twice as long as high.\r\n" +
            "Transparent parts of a PNG or GIF are cut out, for tails and points.\r\n\r\n" +
            "An animated GIF plays on the flag at its own speed, up to 50 pictures a second, however long it is.\r\n" +
            "It is shown 768 pixels on its long side at most, so a bigger GIF gains nothing. Files up to 50 MB.\r\n\r\n" +
            "Your saves remember a flag by its file name. If the file is gone, the flag is white until you put it back.\r\n\r\n" +
            "There are two folders, and both are read:\r\n" +
            "BepInEx\\config\\FlyingColors\\Flags\\Custom (a mod manager leaves it alone when it updates the mod)\r\n" +
            "Flags\\Custom beside FlyingColors.dll\r\n\r\n" +
            "For a program that writes a picture here while the game runs: write the whole file under another name\r\n" +
            "and rename it, or write it in one go. A file that is not whole is left out until it is.\r\n";

        private static readonly string[] Kinds = { ".png", ".jpg", ".jpeg", ".gif" };
        private static readonly Dictionary<string, OwnPicture> byFile = new Dictionary<string, OwnPicture>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<OwnPicture> every = new List<OwnPicture>();
        private static readonly List<OwnPicture> moving = new List<OwnPicture>();
        private static string[] folders;
        private static PictureWatch watch;

        internal static void Prepare()
        {
            folders = new[]
            {
                Path.Combine(Path.Combine(Path.Combine(Paths.ConfigPath, "FlyingColors"), "Flags"), "Custom"),
                Path.Combine(Path.Combine(Plugin.Folder, "Flags"), "Custom")
            };
            foreach (string folder in folders)
            {
                try
                {
                    Directory.CreateDirectory(folder);
                    string note = Path.Combine(folder, "README.txt");
                    if (!File.Exists(note) || File.ReadAllText(note) != Note)
                    {
                        File.WriteAllText(note, Note);
                    }
                }
                catch (Exception problem)
                {
                    Plugin.Log.LogWarning("The folder for your own flags could not be made: " + folder + " (" + problem.Message + ")");
                }
            }
        }

        internal static List<Flag> List()
        {
            var found = new SortedDictionary<string, Flag>(StringComparer.OrdinalIgnoreCase);
            var known = Known();
            foreach (string folder in folders.Where(Directory.Exists))
            {
                foreach (string file in Directory.GetFiles(folder).Select(Path.GetFileName))
                {
                    if (Kinds.Contains(Path.GetExtension(file).ToLowerInvariant()) && !found.ContainsKey(file))
                    {
                        found[file] = Own(First + Place(known, file), file);
                    }
                }
            }
            return found.Values.ToList();
        }

        internal static Flag Find(int id)
        {
            var known = Known();
            return id - First < known.Length ? Own(id, known[id - First]) : null;
        }

        internal static int Keep(string file)
        {
            var known = Known();
            int place = Place(known, file);
            if (place < 0)
            {
                place = known.Length;
                GameState.modData[Key] = string.Join("\n", known.Concat(new[] { file }).ToArray());
            }
            return First + place;
        }

        internal static bool Has(string file)
        {
            return byFile.ContainsKey(file);
        }

        internal static OwnPicture Of(string file)
        {
            OwnPicture picture;
            if (!byFile.TryGetValue(file, out picture))
            {
                if (!watch)
                {
                    watch = Hands.Host.gameObject.AddComponent<PictureWatch>();
                }
                byFile[file] = picture = new OwnPicture(file, folders);
                every.Add(picture);
            }
            return picture;
        }

        internal static void Draws(Flag flag, Renderer drawn, Action again)
        {
            if (flag != null && flag.Region == FlagCatalog.Own)
            {
                Of(flag.File).Add(drawn, again);
            }
        }

        internal static void Playing(OwnPicture picture, bool on)
        {
            if (on)
            {
                moving.Add(picture);
            }
            else
            {
                moving.Remove(picture);
            }
            watch.enabled = moving.Count > 0;
        }

        internal static void Look()
        {
            float now = Time.realtimeSinceStartup;
            for (int i = 0; i < every.Count; i++)
            {
                every[i].Look(now);
            }
        }

        internal static void Play(float by)
        {
            for (int i = 0; i < moving.Count; i++)
            {
                moving[i].Play(by);
            }
        }

        internal static byte[] Bytes(string path)
        {
            try
            {
                if (path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) && new FileInfo(path).Length > Gif.Biggest)
                {
                    return new byte[0];
                }
                return File.ReadAllBytes(path);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            return null;
        }

        internal static bool Png(byte[] file)
        {
            return file.Length > 24 && file[0] == 0x89 && file[1] == 'P' && file[2] == 'N' && file[3] == 'G';
        }

        internal static bool Jpg(byte[] file)
        {
            return file.Length > 3 && file[0] == 0xFF && file[1] == 0xD8;
        }

        internal static bool Whole(byte[] file)
        {
            int last = file.Length - 1;
            return Png(file) ? file[last - 7] == 'I' && file[last - 6] == 'E' && file[last - 5] == 'N' && file[last - 4] == 'D' : Jpg(file) && file[last - 1] == 0xFF && file[last] == 0xD9;
        }

        private static Flag Own(int id, string file)
        {
            return new Flag(id, FlagCatalog.Own, Path.GetFileNameWithoutExtension(file), file);
        }

        private static string[] Known()
        {
            string text;
            return GameState.modData.TryGetValue(Key, out text) ? text.Split('\n') : new string[0];
        }

        private static int Place(string[] known, string file)
        {
            return Array.FindIndex(known, name => string.Equals(name, file, StringComparison.OrdinalIgnoreCase));
        }
    }

    internal sealed class OwnPicture
    {
        private const float Between = 2f;
        private const float Peek = 0.1f;
        private const int Unused = 10;

        private struct User
        {
            internal Renderer Drawn;
            internal Action Again;
        }

        private static readonly long Gone = DateTime.FromFileTimeUtc(0).Ticks;

        internal readonly Material Cloth;

        private readonly string name;
        private readonly string[] paths;
        private readonly List<User> users = new List<User>();
        private Texture face;
        private Texture2D sheet;
        private Gif gif;
        private long taken = -1;
        private long refused = -1;
        private long shown;
        private float after;
        private float wait;
        private int unused;

        internal OwnPicture(string name, string[] folders)
        {
            this.name = name;
            paths = folders.Select(folder => Path.Combine(folder, name)).ToArray();
            Cloth = FlagCatalog.NewCloth(null);
            face = Cloth.mainTexture;
            string why = Take(0f);
            if (why != null)
            {
                FlagCatalog.Miss(name, why);
            }
        }

        internal void Add(Renderer drawn, Action again)
        {
            for (int i = 0; i < users.Count; i++)
            {
                if (users[i].Drawn == drawn)
                {
                    users.RemoveAt(i);
                    break;
                }
            }
            users.Add(new User { Drawn = drawn, Again = again });
        }

        internal void Look(float now)
        {
            if (gif != null && gif.Problem != null)
            {
                Plugin.Log.LogWarning("Flag picture stopped, its file is damaged: " + name + " (" + gif.Problem + ")");
                Stop();
            }
            bool used = false;
            for (int i = users.Count - 1; i >= 0; i--)
            {
                var drawn = users[i].Drawn;
                if (!drawn || !drawn.sharedMaterial || drawn.sharedMaterial.mainTexture != face)
                {
                    users.RemoveAt(i);
                }
                else
                {
                    used |= drawn.gameObject.activeInHierarchy;
                }
            }
            if (!used)
            {
                if (gif != null && ++unused >= Unused)
                {
                    Stop();
                    taken = -1;
                }
                return;
            }
            unused = 0;
            if (now >= after && Seen())
            {
                Take(now);
            }
        }

        internal void Play(float by)
        {
            if (!gif.Due(by) || wait > 0f && (wait -= by) > 0f)
            {
                return;
            }
            if (Seen())
            {
                Paint();
                gif.Ask();
            }
            else
            {
                wait = Peek;
            }
        }

        private bool Seen()
        {
            for (int i = 0; i < users.Count; i++)
            {
                var drawn = users[i].Drawn;
                if (drawn && drawn.isVisible)
                {
                    return true;
                }
            }
            return false;
        }

        private static long Stamp(string path)
        {
            try
            {
                return File.GetLastWriteTimeUtc(path).Ticks;
            }
            catch (Exception)
            {
                return Gone;
            }
        }

        private string Take(float now)
        {
            string path = null;
            long time = 0;
            for (int i = 0; i < paths.Length && path == null; i++)
            {
                long at = Stamp(paths[i]);
                if (at != Gone)
                {
                    path = paths[i];
                    time = at;
                }
            }
            if (time == taken || time == refused)
            {
                return null;
            }
            if (path == null)
            {
                taken = 0;
                return "not found";
            }
            bool other = sheet && time != shown;
            var file = Pictures.Bytes(path);
            if (file == null)
            {
                return sheet ? null : "could not be read";
            }
            after = now + Between;
            refused = time;
            Gif moving = null;
            Texture2D still = null;
            if (Gif.Is(file))
            {
                try
                {
                    moving = Gif.Open(file);
                }
                catch (Exception)
                {
                }
                if (moving != null && other && !moving.Whole)
                {
                    moving.Close();
                    moving = null;
                }
            }
            else if (!other || Pictures.Whole(file))
            {
                still = FlagCatalog.Still(name, file);
            }
            if (moving == null && !still)
            {
                return "could not be read";
            }
            taken = shown = time;
            refused = -1;
            Show(moving, still);
            return null;
        }

        private void Show(Gif moving, Texture2D still)
        {
            Stop();
            var old = sheet;
            if (moving != null)
            {
                if (!old || !old.isReadable || old.width != moving.Wide || old.height != moving.High)
                {
                    sheet = FlagCatalog.Sheet(name, moving.Wide, moving.High);
                }
                gif = moving;
                Paint();
                if (moving.Frames > 1)
                {
                    Pictures.Playing(this, true);
                }
                else
                {
                    gif = null;
                }
            }
            else if (old && !old.isReadable && old.width == still.width && old.height == still.height && old.format == still.format)
            {
                Graphics.CopyTexture(still, old);
                Object.Destroy(still);
            }
            else
            {
                sheet = still;
            }
            if (sheet != old)
            {
                Cloth.mainTexture = face = sheet;
                if (old)
                {
                    Object.Destroy(old);
                }
                Again();
            }
        }

        private void Paint()
        {
            sheet.GetRawTextureData<uint>().CopyFrom(gif.Sheet);
            sheet.Apply(false);
        }

        private void Stop()
        {
            if (gif != null)
            {
                gif.Close();
                gif = null;
                Pictures.Playing(this, false);
            }
        }

        private void Again()
        {
            var before = users.ToArray();
            users.Clear();
            foreach (var user in before)
            {
                if (user.Drawn)
                {
                    user.Again();
                }
            }
        }
    }

    public sealed class PictureWatch : MonoBehaviour
    {
        private void Awake()
        {
            enabled = false;
            InvokeRepeating(nameof(Look), 1f, 1f);
        }

        private void Look()
        {
            Pictures.Look();
        }

        private void Update()
        {
            Pictures.Play(Mathf.Min(Time.deltaTime, Time.unscaledDeltaTime));
        }
    }

    internal sealed class Gif
    {
        internal const int Biggest = 50 << 20;

        private const int Longest = 768;
        private const int MostPoints = 1 << 23;
        private const int MostCodes = 4096;
        private const int Head = 13;
        private const int LeastDelay = 2;
        private const int UsualDelay = 10;
        private const double Tick = 0.01;
        private const double MostBehind = 0.25;

        private static readonly AutoResetEvent asked = new AutoResetEvent(false);
        private static volatile Gif[] all = new Gif[0];
        private static Thread reader;

        internal int Wide;
        internal int High;
        internal int Frames;
        internal bool Whole;
        internal uint[] Sheet;
        internal string Problem;

        private readonly uint[] colours = new uint[256];
        private readonly int[] from = new int[MostCodes];
        private readonly int[] length = new int[MostCodes];
        private byte[] file;
        private int size;
        private int end;
        private int next;
        private uint[] canvas;
        private uint[] kept;
        private byte[] points;
        private int across;
        private int down;
        private int left;
        private int top;
        private int wide;
        private int high;
        private int after;
        private double starts;
        private double ends;
        private double clock;
        private double until;
        private volatile bool working;

        internal static bool Is(byte[] file)
        {
            return file.Length > Head && file[0] == 'G' && file[1] == 'I' && file[2] == 'F';
        }

        internal static Gif Open(byte[] file)
        {
            var gif = new Gif { file = file, size = file.Length, across = file[6] | file[7] << 8, down = file[8] | file[9] << 8 };
            long most = (long)gif.across * gif.down;
            if (most == 0 || most > MostPoints || !gif.Count())
            {
                return null;
            }
            float share = Math.Min(1f, Longest / (float)Math.Max(gif.across, gif.down));
            gif.Wide = Math.Max(1, (int)Math.Round(gif.across * share));
            gif.High = Math.Max(1, (int)Math.Round(gif.down * share));
            gif.canvas = new uint[most];
            int sheet = 0;
            for (int w = gif.Wide, h = gif.High; ; w = Math.Max(1, w >> 1), h = Math.Max(1, h >> 1))
            {
                sheet += w * h;
                if (w == 1 && h == 1)
                {
                    break;
                }
            }
            gif.Sheet = new uint[sheet];
            gif.next = gif.end;
            if (!gif.Unpack())
            {
                return null;
            }
            if (gif.Frames > 1)
            {
                all = all.Concat(new[] { gif }).ToArray();
            }
            return gif;
        }

        internal void Close()
        {
            all = all.Where(gif => gif != this).ToArray();
        }

        internal bool Due(float by)
        {
            clock += by;
            return !working && clock >= starts;
        }

        internal void Ask()
        {
            clock = Math.Min(clock, starts + MostBehind);
            until = clock;
            working = true;
            if (reader == null)
            {
                reader = new Thread(Work) { IsBackground = true, Name = "Flying Colors GIF" };
                reader.Start();
            }
            asked.Set();
        }

        private static void Work()
        {
            while (true)
            {
                asked.WaitOne();
                foreach (var gif in all)
                {
                    if (gif.working)
                    {
                        gif.Go();
                        gif.working = false;
                    }
                }
            }
        }

        private void Go()
        {
            try
            {
                Unpack();
            }
            catch (Exception problem)
            {
                Problem = problem.Message;
                starts = double.MaxValue;
            }
        }

        private bool Count()
        {
            int most = 0;
            bool back = false;
            int at = Head + Table(file[10]);
            while (at < size && !Whole)
            {
                int on = -1;
                if (file[at] == 0x3B)
                {
                    Whole = true;
                }
                else if (file[at] == 0x21 && at + 2 < size)
                {
                    on = Skip(at + 2);
                    back |= on > 0 && file[at + 1] == 0xF9 && file[at + 2] > 3 && (file[at + 3] >> 2 & 7) > 2;
                }
                else if (file[at] == 0x2C && at + 10 < size)
                {
                    long area = (long)Word(at + 5) * Word(at + 7);
                    on = area > MostPoints ? -1 : Skip(at + 11 + Table(file[at + 9]));
                    if (on > 0)
                    {
                        most = Math.Max(most, (int)area);
                        end = on;
                        Frames++;
                    }
                }
                if (on < 0)
                {
                    break;
                }
                at = on;
            }
            points = new byte[most];
            kept = back ? new uint[across * down] : null;
            return Frames > 0;
        }

        private int Skip(int at)
        {
            while (at < size && file[at] != 0)
            {
                at += file[at] + 1;
            }
            return at < size ? at + 1 : -1;
        }

        private int Word(int at)
        {
            return file[at] | file[at + 1] << 8;
        }

        private static int Table(int flags)
        {
            return (flags & 0x80) == 0 ? 0 : 3 << (flags & 7) + 1;
        }

        private bool Unpack()
        {
            bool drawn;
            do
            {
                int delay;
                drawn = Draw(out delay);
                starts = ends;
                ends += (delay < LeastDelay ? UsualDelay : delay) * Tick;
            }
            while (ends <= until);
            Lay();
            return drawn;
        }

        private bool Draw(out int delay)
        {
            if (next >= end)
            {
                next = Head + Table(file[10]);
                Array.Clear(canvas, 0, canvas.Length);
            }
            else if (after == 2)
            {
                int show = Math.Max(0, Math.Min(wide, across - left));
                for (int y = top; y < Math.Min(top + high, down) && show > 0; y++)
                {
                    Array.Clear(canvas, y * across + left, show);
                }
            }
            else if (after > 2)
            {
                Array.Copy(kept, canvas, canvas.Length);
            }
            delay = after = 0;
            int hole = -1;
            while (file[next] == 0x21)
            {
                if (file[next + 1] == 0xF9 && file[next + 2] > 3)
                {
                    after = file[next + 3] >> 2 & 7;
                    delay = Word(next + 4);
                    hole = (file[next + 3] & 1) == 0 ? -1 : file[next + 6];
                }
                next = Skip(next + 2);
            }
            if (after > 2)
            {
                Array.Copy(canvas, kept, canvas.Length);
            }
            left = Word(next + 1);
            top = Word(next + 3);
            wide = Word(next + 5);
            high = Word(next + 7);
            int flags = file[next + 9];
            int table = next + 10;
            int data = table + Table(flags);
            int many = Table(flags) / 3;
            if (many == 0)
            {
                table = Head;
                many = Table(file[10]) / 3;
            }
            for (int i = 0, at = table; i < 256; i++, at += 3)
            {
                colours[i] = i < many && i != hole ? file[at] | (uint)file[at + 1] << 8 | (uint)file[at + 2] << 16 | 0xFF000000 : 0;
            }
            int read = Read(data + 1, file[data], wide * high);
            Paint(read, (flags & 0x40) != 0);
            next = Skip(data + 1);
            return read > 0;
        }

        private int Read(int at, int least, int area)
        {
            if (least < 1 || least > 8)
            {
                return 0;
            }
            byte[] source = file, to = points;
            int clear = 1 << least, stop = clear + 1, free = stop + 1, width = least + 1;
            int bits = 0, have = 0, block = 0, done = 0, last = 0, run = 0;
            while (done < area)
            {
                while (have < width)
                {
                    if (block == 0 && (block = source[at++]) == 0)
                    {
                        return done;
                    }
                    bits |= source[at++] << have;
                    have += 8;
                    block--;
                }
                int code = bits & (1 << width) - 1;
                bits >>= width;
                have -= width;
                if (code == clear)
                {
                    free = stop + 1;
                    width = least + 1;
                    run = 0;
                    continue;
                }
                if (code == stop)
                {
                    return done;
                }
                if (run > 0 && free < MostCodes)
                {
                    from[free] = last;
                    length[free++] = run + 1;
                    if (free == 1 << width && width < 12)
                    {
                        width++;
                    }
                }
                int many = 1;
                if (code < clear)
                {
                    to[done] = (byte)code;
                }
                else if (run > 0 && code < free)
                {
                    many = Math.Min(length[code], area - done);
                    for (int i = from[code], j = done, over = done + many; j < over; i++, j++)
                    {
                        to[j] = to[i];
                    }
                }
                else
                {
                    return done;
                }
                last = done;
                run = many;
                done += many;
            }
            return done;
        }

        private void Paint(int read, bool woven)
        {
            uint[] to = canvas, ink = colours;
            byte[] source = points;
            int step = woven ? 8 : 1, round = woven ? 0 : 3;
            for (int at = 0, row = 0; at < read; at += wide)
            {
                if (top + row < down)
                {
                    int over = at + Math.Min(Math.Min(wide, across - left), read - at);
                    for (int i = at, j = (top + row) * across + left; i < over; i++, j++)
                    {
                        uint colour = ink[source[i]];
                        if (colour != 0)
                        {
                            to[j] = colour;
                        }
                    }
                }
                row += step;
                while (row >= high && round < 3)
                {
                    round++;
                    row = 8 >> round;
                    step = 16 >> round;
                }
            }
        }

        private void Lay()
        {
            if (Wide == across && High == down)
            {
                for (int y = 0; y < High; y++)
                {
                    Array.Copy(canvas, (High - 1 - y) * Wide, Sheet, y * Wide, Wide);
                }
            }
            else
            {
                for (int y = 0; y < High; y++)
                {
                    int low = (High - 1 - y) * down / High, tall = Math.Max(1, (High - y) * down / High - low);
                    for (int x = 0; x < Wide; x++)
                    {
                        int near = x * across / Wide;
                        Sheet[y * Wide + x] = Spot(near, low, Math.Max(1, (x + 1) * across / Wide - near), tall);
                    }
                }
            }
            for (int at = 0, w = Wide, h = High; w > 1 || h > 1;)
            {
                int to = at + w * h, right = w > 1 ? 1 : 0, up = h > 1 ? w : 0, half = Math.Max(1, w >> 1), rows = Math.Max(1, h >> 1);
                for (int y = 0; y < rows; y++)
                {
                    for (int x = 0, i = at + 2 * y * w, j = to + y * half; x < half; x++, i += 2, j++)
                    {
                        Sheet[j] = Mix(Mix(Sheet[i], Sheet[i + right]), Mix(Sheet[i + up], Sheet[i + up + right]));
                    }
                }
                at = to;
                w = half;
                h = rows;
            }
        }

        private uint Spot(int x, int y, int w, int h)
        {
            uint red = 0, green = 0, blue = 0, full = 0;
            for (int row = y; row < y + h; row++)
            {
                for (int i = row * across + x, over = i + w; i < over; i++)
                {
                    uint colour = canvas[i];
                    red += colour & 0xFF;
                    green += colour >> 8 & 0xFF;
                    blue += colour >> 16 & 0xFF;
                    full += colour >> 31;
                }
            }
            return full == 0 ? 0 : red / full | green / full << 8 | blue / full << 16 | (uint)(255 * full / (w * h)) << 24;
        }

        private static uint Mix(uint a, uint b)
        {
            if (a < 0x1000000)
            {
                a = b & 0xFFFFFF;
            }
            else if (b < 0x1000000)
            {
                b = a & 0xFFFFFF;
            }
            return ((a ^ b) & 0xFEFEFEFE) / 2 + (a & b);
        }
    }

    public sealed class FlagStock : MonoBehaviour
    {
        public int flag;
    }

    public sealed class FlagPack : ShipItem
    {
        internal const int Index = 670;
        internal const int StartSize = 2;

        private const int MailGood = 51;
        private const float Scale = 0.402f;
        private const float PatchLength = 0.3f;
        private const float PatchHeight = 0.22f;
        private const float PatchDepth = -0.065f;

        private static readonly Quaternion FaceUp = Quaternion.Euler(90f, 0f, 0f);

        internal static readonly GameObject[] Templates = new GameObject[FlagCatalog.Folders.Length];

        [SerializeField] private MeshFilter look;
        [SerializeField] private MeshRenderer patch;

        private bool owned;

        internal RigLine Aimed { get; private set; }
        internal int FlagId => Mathf.RoundToInt(amount);
        internal int Region => Mathf.RoundToInt(health) % 10;
        internal int Size => Mathf.RoundToInt(health) / 10;

        internal void Set(int region, int flag, int size)
        {
            health = Code(region, size);
            amount = flag;
            Show();
        }

        private static int Code(int region, int size)
        {
            return size * 10 + region;
        }

        internal static float Pile(int place)
        {
            return 0.12f + 0.2f * place;
        }

        public override void Start()
        {
            base.Start();
            var outline = GetComponent<cakeslice.Outline>();
            outline.meshFilter = look;
            outline.meshRenderer = look.GetComponent<MeshRenderer>();
        }

        public override void OnLoad()
        {
            var stock = !sold && transform.parent ? transform.parent.GetComponent<FlagStock>() : null;
            if (stock)
            {
                amount = stock.flag;
            }
            Show();
            StartCoroutine(HideFarOff());
        }

        public override void UpdateLookText()
        {
            string words = sold ? name : "";
            if (!ReferenceEquals(lookText, words))
            {
                lookText = words;
            }
        }

        public override void OnPickup()
        {
            base.OnPickup();
            Rigging.Forget();
        }

        public override void ExtraLateUpdate()
        {
            var line = held && sold && !FlagPage.Shown ? Rigging.Pointed(held.transform) : null;
            if (line != Aimed)
            {
                Aimed = line;
            }
        }

        public override void OnAltActivate()
        {
            owned = sold;
            base.OnAltActivate();
        }

        public override void OnAltActivate(GoPointer activatingPointer)
        {
            if (!owned || FlagPage.Busy)
            {
                return;
            }
            if (Aimed == null)
            {
                FlagPage.Open(this);
            }
            else if (Hoist.Hang(this, Aimed, activatingPointer.transform.position))
            {
                activatingPointer.DropItem();
                Destroy(colChecker);
                Destroy(gameObject);
                DestroyItem();
            }
        }

        internal static void Give(int region, int flag, int size, Vector3 at, GoPointer hand)
        {
            Hands.Host.StartCoroutine(Giving(region, flag, size, at, hand));
        }

        private static IEnumerator Giving(int region, int flag, int size, Vector3 at, GoPointer hand)
        {
            bool full = hand.GetHeldItem();
            Vector3 feet = hand.transform.position + Vector3.down;
            var pack = Make(region, flag, size, full ? feet : at, hand.transform.rotation);
            while (pack && !pack.colChecker)
            {
                yield return null;
            }
            yield return new WaitForFixedUpdate();
            if (!full && pack && !hand.GetHeldItem())
            {
                hand.PickUpItem(pack);
                if (Hands.PointedAt(hand) == pack)
                {
                    Hands.PointedAt(hand) = null;
                }
            }
        }

        private static FlagPack Make(int region, int flag, int size, Vector3 at, Quaternion turn)
        {
            var pack = Instantiate(Templates[region], at, turn, FloatingOriginManager.instance.transform).GetComponent<FlagPack>();
            pack.sold = true;
            pack.Set(region, flag, size);
            pack.GetComponent<SaveablePrefab>().RegisterToSave();
            return pack;
        }

        internal static void Lay(Rigidbody ship, Transform model, Vector3 place, int region, int flag, int size)
        {
            var pack = Make(region, flag, size, model.TransformPoint(place), model.rotation * FaceUp);
            pack.GetComponent<SaveablePrefab>().SetParentObject(ship.GetComponent<SaveableObject>().sceneIndex);
        }

        internal static void Stow(SaveableObject ship, Transform model, Vector3 place, int region, int flag, int size)
        {
            Vector3 at = ship.transform.InverseTransformPoint(model.TransformPoint(place));
            ship.localItems.AddCachedItemFromSaveData(new SavePrefabData(at, model.rotation * FaceUp, RegionItems.Number(Index, region), true, false, Code(region, size), flag, -1, 0, -1, ship.sceneIndex, 0, 0));
        }

        private void Show()
        {
            var flag = FlagCatalog.Find(FlagId);
            name = flag == null ? "Flag" : "Flag: " + flag.Name;
            var cloth = FlagCatalog.Cloth(flag);
            patch.sharedMaterial = cloth;
            Pictures.Draws(flag, patch, Show);
            float shape = cloth.mainTexture.width / (float)cloth.mainTexture.height;
            float length = Mathf.Min(PatchLength, PatchHeight * shape);
            patch.transform.localScale = new Vector3(length, length / shape, 1f);
            UpdateLookText();
        }

        private IEnumerator HideFarOff()
        {
            LODGroup group;
            while (!(group = GetComponent<LODGroup>()))
            {
                yield return null;
            }
            var levels = group.GetLODs();
            levels[0].renderers = new Renderer[] { look.GetComponent<MeshRenderer>(), patch };
            group.SetLODs(levels);
        }

        internal static void Register(PrefabsDirectory directory)
        {
            var items = directory.directory;
            int mail = PrefabsDirectory.GoodToItemIndex(MailGood);
            var source = items != null && mail < items.Length ? items[mail] : null;
            if (!source || !source.GetComponent<MeshRenderer>())
            {
                Plugin.Log.LogError("The game's mail package was not found; flag packs are off.");
                return;
            }
            if (!RegionItems.Free(directory, Index, "flag packs"))
            {
                return;
            }
            if (!Templates[0])
            {
                var sheet = Sheet();
                for (int region = 0; region < Templates.Length; region++)
                {
                    Templates[region] = Build(source, sheet, region);
                }
            }
            RegionItems.Add(directory, Index, Templates);
        }

        private static GameObject Build(GameObject mail, Mesh sheet, int region)
        {
            int number = RegionItems.Number(Index, region);
            string title = FlagCatalog.Folders[region] + " flag pack";
            var mesh = mail.GetComponent<MeshFilter>().sharedMesh;
            var materials = mail.GetComponent<MeshRenderer>().sharedMaterials;
            var box = mail.GetComponent<BoxCollider>();

            var root = RegionItems.New(number, title);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var hidden = root.AddComponent<MeshRenderer>();
            hidden.sharedMaterials = materials;
            hidden.enabled = false;
            var solid = root.AddComponent<BoxCollider>();
            solid.center = box.center * Scale;
            solid.size = box.size * Scale;
            root.AddComponent<Rigidbody>().isKinematic = true;

            var parcel = new GameObject("flag pack look");
            parcel.transform.SetParent(root.transform, false);
            parcel.transform.localScale = Vector3.one * Scale;
            var filter = parcel.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            parcel.AddComponent<MeshRenderer>().sharedMaterials = materials;

            var picture = new GameObject("flag pack picture");
            picture.transform.SetParent(root.transform, false);
            picture.transform.localPosition = new Vector3(0f, 0f, PatchDepth);
            picture.AddComponent<MeshFilter>().sharedMesh = sheet;
            var shown = picture.AddComponent<MeshRenderer>();
            shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var item = root.AddComponent<FlagPack>();
            item.look = filter;
            item.patch = shown;
            item.name = title;
            item.value = 1000;
            item.mass = 1f;
            item.category = TransactionCategory.toolsAndSupplies;
            item.inventoryRotation = 180f;
            item.health = Code(region, StartSize);
            item.amount = FlagCatalog.All.First(flag => flag.Region == region).Id;
            root.AddComponent<SaveablePrefab>().prefabIndex = number;
            return root;
        }

        private static Mesh Sheet()
        {
            var mesh = new Mesh
            {
                name = "flag pack picture",
                vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) },
                uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) },
                normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    public sealed class PageButton : GoPointerButton
    {
        internal int Does;

        public override void OnActivate()
        {
            FlagPage.Press(Does);
        }
    }

    public sealed class FlagPage : MonoBehaviour
    {
        internal const int Back = -1;
        internal const int On = -2;

        private const int Across = 4;
        private const int Places = 12;
        private const float Wide = 1.52f;
        private const float High = 1.04f;
        private const float Deep = 0.03f;
        private const float Column = 0.345f;
        private const float Row = 0.255f;
        private const float TopRow = 0.25f;
        private const float PictureWide = 0.285f;
        private const float PictureHigh = 0.175f;
        private const float NameDown = 0.116f;
        private const float HeadingHigh = 0.0245f;
        private const float NameHigh = 0.0168f;
        private const float NumberHigh = 0.0179f;
        private const int NameLong = 30;
        private const int LeastFont = 28;
        private const int FontShare = 24;
        private const int MeasuredFont = 100;
        private const float Ahead = 0.85f;
        private const float Share = 0.535f;
        private const int UiLayer = 5;
        private const float AtNight = 0.55f;
        private const float NoneShape = 1.5f;
        private const float NoneAlpha = 0.25f;
        private const int PaperQueue = 2440;
        private const int PictureQueue = 2450;
        private const int WordsQueue = 2460;

        private static FlagPage instance;
        private static int lastFrame;

        private readonly PageButton[] tiles = new PageButton[Places];
        private readonly TextMesh[] names = new TextMesh[Places];
        private TextMesh heading;
        private TextMesh number;
        private TextMesh help;
        private Material paper;
        private Material press;

        private FlagPack pack;
        private HungFlag flag;
        private Action done;
        private Flag picked;
        private Action refill;
        private MouseButtonPointer cursor;
        private GoPointer hand;
        private GoPointer noHand;
        private List<Flag> flags;
        private List<Flag> own;
        private int page;
        private int next;
        private float light;

        internal static bool Shown => instance && instance.gameObject.activeSelf;
        internal static bool Busy => Shown || lastFrame == Time.frameCount;

        internal static void Open(FlagPack pack)
        {
            Open(pack, null, null, Of(pack.Region), pack.FlagId);
        }

        internal static void Open(HungFlag flag)
        {
            Open(null, flag, null, Of(flag.Region), flag.FlagId);
        }

        internal static bool Open(Action done, int current)
        {
            var every = new List<Flag> { FlagCatalog.None };
            for (int region = 0; region < FlagCatalog.Folders.Length; region++)
            {
                every.AddRange(Of(region));
                every.AddRange(new Flag[(Places - every.Count % Places) % Places]);
            }
            return Open(null, null, done, every, current);
        }

        private static bool Open(FlagPack pack, HungFlag flag, Action done, List<Flag> flags, int current)
        {
            if (Busy)
            {
                return false;
            }
            if (!instance)
            {
                instance = Build();
            }
            instance.Show(pack, flag, done, flags, current);
            return true;
        }

        internal static bool CloseFleet()
        {
            if (!Shown || instance.done == null)
            {
                return false;
            }
            instance.Close();
            return true;
        }

        private static List<Flag> Of(int region)
        {
            return FlagCatalog.All.Where(f => f.Region == region).ToList();
        }

        internal static void Press(int does)
        {
            if (does >= 0)
            {
                instance.picked = instance.At(does);
            }
            else
            {
                instance.Turn(instance.page + (does == On ? 1 : -1));
            }
        }

        private int OwnPage => (flags.Count + Places - 1) / Places;
        private int Pages => OwnPage + Mathf.Max(1, (own.Count + Places - 1) / Places);

        private Flag At(int tile)
        {
            bool mine = page >= OwnPage;
            var list = mine ? own : flags;
            int at = (mine ? page - OwnPage : page) * Places + tile;
            return at < list.Count ? list[at] : null;
        }

        private void Show(FlagPack forPack, HungFlag forFlag, Action whenDone, List<Flag> list, int current)
        {
            pack = forPack;
            flag = forFlag;
            done = whenDone;
            flags = list;
            own = Pictures.List();
            light = Mathf.Lerp(1f, AtNight, Sun.sun.GetNightLerp());
            paper.SetColor("_Emission", new Color(0.9f * light, 0.9f * light, 0.925f * light));
            press.SetColor("_EmissionColor", new Color(0.85f * light, 0.79f * light, 0.725f * light));
            picked = null;
            lastFrame = Time.frameCount;
            gameObject.SetActive(true);
            int at = own.FindIndex(f => f.Id == current);
            Turn(at >= 0 ? OwnPage + at / Places : Mathf.Max(0, flags.FindIndex(f => f != null && f.Id == current)) / Places);
            UISoundPlayer.instance.PlayUISound(UISounds.crateOpen, 1f, 1f);
        }

        private void OnEnable()
        {
            cursor = MouseButtonPointer.instance;
            hand = cursor.linkedPointer;
            cursor.linkedPointer = noHand;
            Hands.PointedAt(Hands.Pointer) = null;
            MouseLook.ToggleMouseLookAndCursor(false);
        }

        private void OnDisable()
        {
            if (cursor)
            {
                cursor.linkedPointer = hand;
            }
            if (done == null && !GameState.wasInSettingsMenu)
            {
                MouseLook.ToggleMouseLookAndCursor(true);
            }
        }

        private void Close()
        {
            lastFrame = Time.frameCount;
            gameObject.SetActive(false);
            UISoundPlayer.instance.PlayUISound(UISounds.crateClose, 1f, 1f);
            done?.Invoke();
        }

        private void Pick()
        {
            int id = picked.Region == FlagCatalog.Own ? Pictures.Keep(picked.File) : picked.Id;
            if (pack)
            {
                pack.Set(pack.Region, id, pack.Size);
            }
            else if (flag)
            {
                flag.Change(id);
            }
            else
            {
                FleetFlag.Pick(id);
            }
            Close();
        }

        private void Turn(int to)
        {
            page = Mathf.Clamp(to, 0, Pages - 1);
            bool mine = page >= OwnPage;
            Write(heading, mine ? "Custom flags" : FlagCatalog.Folders[flags[page * Places].Region] + " flags", HeadingHigh, 0.8f);
            Write(number, page + 1 + " / " + Pages, NumberHigh, 0.2f);
            help.gameObject.SetActive(mine && own.Count == 0);
            for (int i = 0; i < Places; i++)
            {
                var shown = At(i);
                tiles[i].gameObject.SetActive(false);
                names[i].gameObject.SetActive(shown != null);
                if (shown != null)
                {
                    Write(names[i], shown.Name.Length > NameLong ? shown.Name.Substring(0, NameLong - 1) + "..." : shown.Name, NameHigh, Column - 0.01f);
                }
            }
            next = 0;
            Fill();
        }

        private void Fill()
        {
            for (bool read = false; next < Places && !read; next++)
            {
                var shown = At(next);
                if (shown == null)
                {
                    next = Places;
                    return;
                }
                bool none = shown == FlagCatalog.None;
                read = !none && !FlagCatalog.IsRead(shown);
                var picture = none ? Texture2D.whiteTexture : FlagCatalog.Cloth(shown).mainTexture;
                float shape = none ? NoneShape : picture.width / (float)picture.height;
                float high = Mathf.Min(PictureHigh, PictureWide / shape);
                var tile = tiles[next];
                tile.transform.localScale = new Vector3(high * shape, high, 1f);
                tile.GetComponent<BoxCollider>().size = new Vector3(PictureWide / (high * shape), PictureHigh / high, 0.01f);
                var paint = tile.GetComponent<MeshRenderer>().sharedMaterial;
                paint.mainTexture = picture;
                paint.color = new Color(1.1f * light, 1.1f * light, 1.1f * light, none ? NoneAlpha : 1f);
                tile.gameObject.SetActive(true);
                Pictures.Draws(shown, tile.GetComponent<MeshRenderer>(), refill ?? (refill = Refill));
            }
        }

        private void Refill()
        {
            if (Shown)
            {
                Turn(page);
            }
        }

        private void LateUpdate()
        {
            bool shut = GameInput.GetKeyDown(InputName.Activate) || GameInput.GetKeyDown(InputName.Inventory);
            if (!pack && !flag && done == null || !GameState.inCursorMenu || GameState.wasInSettingsMenu || shut && lastFrame != Time.frameCount)
            {
                Close();
                return;
            }
            if (picked != null && !GameInput.GetKey(InputName.PickUp) && !GameInput.GetKeyUp(InputName.PickUp))
            {
                Pick();
                return;
            }
            if (next < Places)
            {
                Fill();
            }
        }

        private static void Write(TextMesh text, string words, float high, float widest)
        {
            int size = text.fontSize = Mathf.Max(LeastFont, Screen.height / FontShare);
            var style = text.fontStyle;
            text.text = words;
            text.font.RequestCharactersInTexture("H", MeasuredFont, style);
            CharacterInfo sign;
            text.font.GetCharacterInfo('H', out sign, MeasuredFont, style);
            float each = high * MeasuredFont / (Mathf.Max(1, sign.maxY - sign.minY) * size);
            text.font.RequestCharactersInTexture(words, size, style);
            float wide = 0f;
            foreach (string line in words.Split('\n'))
            {
                float run = 0f;
                foreach (char letter in line)
                {
                    text.font.GetCharacterInfo(letter, out sign, size, style);
                    run += sign.advance;
                }
                wide = Mathf.Max(wide, run);
            }
            text.transform.localScale = Vector3.one * (Mathf.Min(each, widest / Mathf.Max(1f, wide)) / (text.characterSize * 0.1f));
        }

        private static FlagPage Build()
        {
            var panel = BuyItemUI.instance.menu.transform;
            var hold = new GameObject("flag page");
            hold.SetActive(false);
            hold.transform.SetParent(GameObject.Find("UI camera").transform, false);
            hold.transform.localPosition = Vector3.forward * Ahead;
            hold.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            hold.transform.localScale = Vector3.one * Share;
            var made = hold.AddComponent<FlagPage>();
            var idle = new GameObject("no hand");
            idle.SetActive(false);
            idle.transform.SetParent(hold.transform, false);
            made.noHand = idle.AddComponent<GoPointer>();

            var sheet = Copy(panel.Find("info/bg"), hold.transform);
            while (sheet.childCount > 0)
            {
                DestroyImmediate(sheet.GetChild(0).gameObject);
            }
            var box = sheet.GetComponent<MeshFilter>().sharedMesh.bounds;
            sheet.localScale = new Vector3(Wide / box.size.x, High / box.size.y, Deep / box.size.z);
            sheet.localPosition = -Vector3.Scale(box.center, sheet.localScale);
            sheet.localRotation = Quaternion.identity;
            made.paper = Painted(sheet, PaperQueue);
            made.paper.color = Color.black;
            float front = Deep * 0.5f + 0.004f;

            var rest = hold.AddComponent<BoxCollider>();
            rest.isTrigger = true;
            rest.size = new Vector3(Wide, High, 0.01f);

            var words = panel.Find("info/text");
            made.heading = Words(words, hold.transform, 0f, 0.43f, front);
            made.number = Words(words, hold.transform, 0f, -0.44f, front);
            made.help = Words(words, hold.transform, 0f, 0f, front);
            Write(made.help, "Put PNG, JPG or GIF pictures in this folder of the game:\nBepInEx \\ config \\ FlyingColors \\ Flags \\ Custom", HeadingHigh, 1.3f);

            var paint = new Material(Shader.Find("Sprites/Default")) { renderQueue = PictureQueue };
            for (int i = 0; i < Places; i++)
            {
                float right = (i % Across - (Across - 1) * 0.5f) * Column;
                float up = TopRow - i / Across * Row;
                var tile = GameObject.CreatePrimitive(PrimitiveType.Quad);
                DestroyImmediate(tile.GetComponent<Collider>());
                tile.name = "flag " + (i + 1);
                tile.transform.SetParent(hold.transform, false);
                Lay(tile.transform, right, up, front);
                tile.AddComponent<BoxCollider>();
                var shown = tile.GetComponent<MeshRenderer>();
                shown.sharedMaterial = new Material(paint);
                shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                made.tiles[i] = Clickable(tile, Vector3.one, i);
                made.names[i] = Words(words, hold.transform, right, up - NameDown, front);
                made.names[i].fontStyle = FontStyle.Bold;
            }
            Destroy(paint);

            made.Arrow(panel.Find("buy button"), "<", -0.16f, front, Back);
            made.Arrow(panel.Find("buy button"), ">", 0.16f, front, On);
            foreach (var part in hold.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = UiLayer;
            }
            return made;
        }

        private void Arrow(Transform source, string sign, float right, float front, int does)
        {
            var arrow = Copy(source, transform);
            arrow.localPosition = new Vector3(-right, -0.46f, front);
            arrow.localRotation = Quaternion.identity;
            arrow.localScale = Vector3.one * 0.5f;
            foreach (var part in arrow.GetComponentsInChildren<MeshRenderer>(true))
            {
                var text = part.GetComponent<TextMesh>();
                if (text)
                {
                    text.text = sign;
                    Painted(part.transform, WordsQueue);
                    continue;
                }
                part.transform.localScale = Vector3.Scale(part.transform.localScale, new Vector3(0.38f, 0.65f, 0.1f));
                if (press)
                {
                    part.sharedMaterial = press;
                }
                else
                {
                    press = Painted(part.transform, PictureQueue);
                    press.color = Color.black;
                }
                var box = part.GetComponent<MeshFilter>().sharedMesh.bounds;
                part.gameObject.AddComponent<BoxCollider>().center = box.center;
                Clickable(part.gameObject, new Vector3(box.size.x, box.size.y, Mathf.Max(box.size.z, 0.01f / part.transform.lossyScale.z)), does);
            }
        }

        private static PageButton Clickable(GameObject thing, Vector3 size, int does)
        {
            var box = thing.GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var button = thing.AddComponent<PageButton>();
            button.Does = does;
            return button;
        }

        private static TextMesh Words(Transform source, Transform parent, float right, float up, float front)
        {
            var text = Copy(source, parent).GetComponent<TextMesh>();
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            Lay(text.transform, right, up, front);
            Painted(text.transform, WordsQueue);
            return text;
        }

        private static void Lay(Transform thing, float right, float up, float front)
        {
            thing.localPosition = new Vector3(-right, up, front);
            thing.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        private static Material Painted(Transform thing, int queue)
        {
            var shown = thing.GetComponent<MeshRenderer>();
            return shown.sharedMaterial = new Material(shown.sharedMaterial) { renderQueue = queue };
        }

        private static Transform Copy(Transform source, Transform parent)
        {
            var copy = Instantiate(source.gameObject, parent, false);
            foreach (var part in copy.GetComponentsInChildren<Component>(true).Reverse())
            {
                if (part is MonoBehaviour || part is Collider)
                {
                    DestroyImmediate(part);
                }
            }
            foreach (var part in copy.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.SetActive(true);
            }
            return copy.transform;
        }
    }
}
