using UnityEngine;
using static Kiyi.Geo;
using Random = System.Random;

namespace Kiyi
{
    /// <summary>Street-facing buildings, with their entrance on the local +Z side.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Architecture
    {
        // Sun-washed stucco, dark painted woodwork, and bands of reflected sky.
        // The fourth channel stores gloss, including on the decorative glass panels.
        static readonly Color Limewash = C("FFF3D8"), Chalk = C("FFFBEF"),
            Ink = C("183C54"), Brass = C("FFBC55", .42f), Wood = C("B96843"),
            Clay = C("D96343"), ClayLight = C("F38B57"), ClayDark = C("AB4335"),
            DeepGlass = C("22516A", .64f), SeaGlass = C("38879D", .66f),
            SkyGlass = C("6CC3CD", .65f), Glint = C("A4DEE0", .72f),
            Leaf = C("338163"), Shoot = C("82B84C"), Bloom = C("D83275"), Bud = C("FF7993");

        readonly struct Style
        {
            public readonly Color wall, trim, paint, canvas;
            public readonly string[] names;

            public Style(string plaster, string edge, string joinery, string shade, params string[] signs)
            {
                wall = C(plaster);
                trim = C(edge);
                paint = C(joinery);
                canvas = C(shade);
                names = signs;
            }
        }

        // Keep related trades and their hanging emblems together as signs vary by lot.
        static readonly Style[] Styles =
        {
            new Style("63CCCA", "FFF5E0", "176276", "FF7862", "MAVİ", "ADA", "MELTEM"),
            new Style("FFA687", "FFE5BC", "166D73", "E65140", "KAHVE", "KAFE", "KÖPÜK"),
            new Style("FFD466", "FFFAE9", "AD3E58", "F06687", "DONDURMA", "LİMON", "VANİLYA"),
            new Style("FFF2D6", "A3DEE0", "285994", "237DB3", "YELKEN", "KORDON", "MARİNA"),
            new Style("ADAEEC", "FFF3E0", "493D7D", "F59843", "FIRIN", "SİMİT", "PASTA"),
            new Style("FFF9E9", "D9F4EC", "137FA5", "17B4AD", "BALIK", "MEZE", "KIYI"),
            new Style("FA9B9B", "FFEDC3", "813F5C", "DF5260", "MERCAN", "İNCİ", "DENİZ"),
            new Style("A5DBAF", "FFE8BC", "245F50", "3DA264", "MANAV", "PAZAR", "BAHÇE")
        };

        public static void Building(Geo g, float width, float depth, int floors, int style, int seed)
        {
            new Lot(g, width, depth, floors, style, seed).Draw();
        }

        // A local coordinate frame for thin details on all four walls. Keeping an explicit
        // normal also lets the two faces of a blade sign share the same illustration.
        readonly struct Face
        {
            readonly Geo g;
            readonly Vector3 origin, along, normal;

            public Face(Geo geo, Vector3 point, Vector3 outward)
            {
                g = geo;
                origin = point;
                normal = outward;
                along = Vector3.Cross(Vector3.up, outward);
            }

            public Vector3 At(float x, float y, float z) => origin + x * along + y * Vector3.up + z * normal;

            public void Panel(float x, float y, float z, float w, float h, Color color)
            {
                Vector3 a = At(x - w * .5f, y - h * .5f, z), b = a + w * along, rise = h * Vector3.up;
                g.Quad(a, b, b + rise, a + rise, color);
            }

            public void Arc(float x, float y, float z, float radius, Color color, bool half = false, int sides = 16)
            {
                Vector3 center = At(x, y, z), last = center + radius * along;
                for (int i = 1; i <= (half ? sides / 2 : sides); i++)
                {
                    float angle = i * Mathf.PI * 2 / sides;
                    Vector3 next = center + radius * (Mathf.Cos(angle) * along + Mathf.Sin(angle) * Vector3.up);
                    g.Tri(center, last, next, color);
                    last = next;
                }
            }

            public void Stroke(float x, float y, float x2, float y2, float z, float width, Color color)
            {
                Vector3 a = At(x, y, z), b = At(x2, y2, z);
                Vector3 end = (b - a).normalized * (.5f * width);
                Vector3 edge = Vector3.Cross(normal, end);
                a -= end * .7f;
                b += end * .7f;
                g.Quad(a - edge, b - edge, b + edge, a + edge, color);
            }

            public void Reflection(float x, float y, float z, float w, float h, Color color)
            {
                float l = x - w * .5f, r = x + w * .5f;
                g.Quad(At(l, y - h * .32f, z), At(r, y + h * .14f, z),
                       At(r, y + h * .5f, z), At(l, y + h * .5f, z), color);
            }
        }

        sealed class Lot
        {
            const float Ground = 3.91f;
            readonly Geo g;
            readonly Face front;
            readonly Random dice;
            readonly int kind, floors;
            readonly float w, d, z, top, storey;
            readonly Style s;
            readonly Color stucco, shadow;
            readonly string shop;

            public Lot(Geo geo, float width, float depth, int count, int style, int seed)
            {
                g = geo;
                dice = new Random(seed);
                kind = style;
                s = Styles[kind];
                shop = s.names[dice.Next(s.names.Length)];
                stucco = Color.Lerp(s.wall, s.trim, (float)dice.NextDouble() * .29f);
                shadow = Color.Lerp(stucco, Ink, .26f);
                w = width - .56f;
                d = depth - .56f;
                z = d * .5f;
                floors = count;
                storey = 3.04f + .08f * dice.Next(4);
                top = Ground + (count - 1) * storey;
                front = new Face(g, z * Vector3.forward, Vector3.forward);
            }

            void Box(float x, float y, float offset, float width, float height, float depth, Color color)
                => g.Box(x, y, z + offset, width, height, depth, color);

            void Band(float y, float h, float lip, Color color)
                => g.Box(0, y, 0, w + 2 * lip, h, d + 2 * lip, color);

            public void Draw()
            {
                g.Box(0, top * .5f, 0, w, top, d, stucco);
                Band(.18f, .36f, .09f, shadow);
                Band(Ground - .18f, .28f, .075f, s.paint);
                Band(Ground, .2f, .22f, s.trim);
                Band(top - .2f, .12f, .085f, shadow);
                Band(top, .29f, .215f, s.trim);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (w * .5f - .11f);
                    g.Box(x, Ground * .5f, z - .11f, .48f, Ground - .07f, .48f, s.trim);
                    g.Box(x, Ground * .5f, .11f - z, .48f, Ground - .07f, .48f, s.trim);
                    if (kind == 1 || kind == 2 || kind == 4 || kind == 7)
                        Box(x, (top + Ground) * .5f, .04f, .32f, top - Ground, .12f, s.trim);
                    SecondaryWall(new Face(g, Vector3.right * (side * w / 2), Vector3.right * side), d, false);
                }
                SecondaryWall(new Face(g, Vector3.back * z, Vector3.back), w, true);
                StreetLevel();
                if (kind == 0 || kind == 3 || kind == 6) Seafront();
                else OldTown();
                if (kind == 7) MarketRoof();
                else if (kind == 1 || kind == 4) HipRoof();
                else Terrace();
            }

            void SecondaryWall(Face face, float length, bool back)
            {
                int bays = Mathf.Max(2, Mathf.RoundToInt((length - .6f) / 3.25f));
                float pitch = (length - .6f) / bays;
                bool modern = kind == 0 || kind == 3 || kind == 6;
                for (int level = 0; level < floors; level++)
                {
                    bool ground = level == 0;
                    float y = ground ? 1.72f : Ground + (level - .5f) * storey;
                    float h = ground ? 2.36f : 1.46f;
                    float span = pitch * (ground || modern ? .69f : .5f);
                    for (int i = 0; i < bays; i++)
                    {
                        float x = (i + .5f) * pitch - (length - .6f) * .5f;
                        if (ground && i == 0 && back)
                        {
                            face.Panel(x, 1.28f, .12f, 1.55f, 2.56f, s.trim);
                            face.Panel(x, 1.22f, .14f, 1.37f, 2.44f, s.paint);
                            face.Panel(x, 1.84f, .16f, 1.04f, .58f, SkyGlass);
                            face.Panel(x - .48f, 1.04f, .16f, .23f, .09f, Brass);
                            continue;
                        }
                        bool blind = !ground && dice.Next(6) == 0;
                        face.Panel(x, y, .025f, span + .2f, h + .2f, modern ? s.paint : s.trim);
                        face.Panel(x, y, .05f, span, h, blind ? shadow : DeepGlass);
                        if (blind)
                            face.Panel(x, y + h * .115f, .074f, span, h * .77f, s.trim);
                        else
                            face.Reflection(x, y, .074f, span, h, dice.Next(3) == 0 ? SkyGlass : SeaGlass);
                        face.Panel(x, y, .1f, .081f, h, modern ? s.trim : s.paint);
                        if (!modern || ground)
                            face.Panel(x, y - .5f * h - .05f, .118f, span + .35f, .15f, s.trim);
                    }
                }
            }

            // Street-level light and reflections are flat inlays. Solid reveals, canopy,
            // frames and door hardware give the close-up camera real parallax and shadows.
            void StreetLevel()
            {
                bool lobby = kind == 0 || kind == 3 || kind == 6;
                int bays = Mathf.Max(2, Mathf.RoundToInt(w / 3.3f));
                if (lobby && bays % 2 == 0) bays++;
                int door = lobby ? bays / 2 : dice.Next(bays);
                float pitch = (w - .8f) / bays;
                Box(0, 1.68f, .038f, w - .66f, 2.86f, .1f, s.paint);
                for (int i = 0; i < bays; i++)
                {
                    float x = (i + .5f - bays * .5f) * pitch;
                    float width = pitch - .19f;
                    if (i == door)
                    {
                        Box(x, 1.31f, .102f, width + .09f, 2.62f, .085f, s.paint);
                        front.Panel(x, 1.29f, .155f, width - .14f, 2.42f, DeepGlass);
                        front.Reflection(x, 1.29f, .172f, width - .14f, 2.42f, SeaGlass);
                        Box(x, 1.32f, .18f, .092f, 2.61f, .064f, s.trim);
                        for (int side = -1; side <= 1; side += 2)
                            Box(x + .176f * side, 1.1f, .232f, .062f, .61f, .116f, Brass);
                        Box(x, .05f, .175f, width + .1f, .1f, .19f, s.trim);
                        continue;
                    }
                    front.Panel(x, 1.55f, .112f, width, 2.27f, DeepGlass);
                    front.Reflection(x, 1.55f, .125f, width, 2.27f, SeaGlass);
                    float shine = i % 2 == 0 ? -.27f : -.414f;
                    front.Stroke(x + shine * width, 1.35f, x + (shine + .21f) * width, 2.36f, .14f, .108f, SkyGlass);
                    front.Stroke(x + (shine + .08f) * width, 1.35f, x + (shine + .29f) * width, 2.36f, .14f, .046f, SkyGlass);
                    front.Panel(x, 2.26f, .156f, width, .084f, s.paint);
                    front.Panel(x + width * .24f, 1.55f, .162f, .084f, 2.28f, s.paint);
                    Box(x, .42f, .102f, width + .105f, .144f, .29f, s.trim);
                    if (lobby)
                    {
                        front.Panel(x, 1.086f, .176f, width, .062f, Glint);
                        front.Panel(x, .989f, .176f, width, .029f, Glint);
                        if (i == door - 1) Crest(x - width * .087f);
                    }
                    else if (kind == 7 || kind == 4)
                    {
                        Box(x, .655f, .153f, width - .12f, .33f, .181f, Wood);
                        front.Panel(x, .787f, .25f, width - .11f, .094f, Brass);
                        for (int n = -3; n <= 3; n++)
                        {
                            Color goods = kind == 4 ? Brass : n < 0 ? Shoot : n < 2 ? Clay : Brass;
                            float size = Mathf.Min(.14f, width / 16);
                            front.Arc(x + n * width * .125f, .82f, .196f, size, goods, true, 10);
                        }
                    }
                    else if (kind == 1 || kind == 5 || kind == 2)
                    {
                        float cx = x + .04f * width;
                        front.Panel(cx, 2.106f, .18f, .034f, .3f, Ink);
                        front.Arc(cx, 1.917f, .172f, .103f, Limewash);
                        front.Arc(cx, 1.98f, .19f, .225f, Brass, true);
                        front.Panel(x, .754f, .172f, width - .1f, .55f, kind == 1 ? Wood : s.canvas);
                        front.Panel(x, 1.03f, .187f, width, .1f, s.trim);
                        if (kind == 2)
                        {
                            for (int scoop = -2; scoop <= 2; scoop++)
                                front.Arc(x - width * .123f + scoop * .204f, 1.075f, .162f, .096f,
                                          scoop % 2 == 0 ? Limewash : Bud, true, 8);
                        }
                        else if (kind == 1)
                        {
                            front.Panel(x - .51f, 1.169f, .178f, .231f, .194f, Limewash);
                            front.Panel(x - .51f, 1.257f, .187f, .275f, .036f, Brass);
                        }
                        else
                        {
                            for (int n = -2; n <= 2; n++)
                                front.Arc(x + .32f * n, .653f, .187f, .159f, Limewash, true, 8);
                        }
                        front.Panel(x + .294f * width, 1.31f, .194f, .49f, .47f, s.trim);
                        front.Panel(x + .294f * width, 1.31f, .206f, .413f, .396f, Ink);
                        for (int n = -1; n <= 1; n++)
                            front.Panel(x + .294f * width, 1.31f + .082f * n, .218f, n == 1 ? .16f : .29f, .028f, Limewash);
                    }
                }
                float signWidth = Mathf.Min(w - 1.06f, 2.04f + shop.Length * .62f);
                Box(0, 3.37f, .082f, w - .68f, .82f, .18f, s.trim);
                Box(0, 3.37f, .193f, signWidth, .815f, .111f, s.paint);
                front.Panel(0, 3.737f, .259f, signWidth - .18f, .039f, Brass);
                front.Panel(0, 3.003f, .259f, signWidth - .18f, .039f, Brass);
                Word(shop, 0, 3.361f, .276f, .448f, Limewash);
                if (lobby)
                {
                    float span = Mathf.Min(w - .55f, signWidth + .63f);
                    CurvedSlab(2.749f, span, 1.54f, s.trim, .207f);
                    CurvedSlab(2.616f, span - .16f, 1.495f, s.canvas, .065f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = (w * .5f - .137f) * side;
                        Box(x, 2.04f, .172f, .23f, .929f, .126f, s.paint);
                        Box(x, 2.04f, .232f, .165f, .702f, .097f, Brass);
                    }
                }
                else
                {
                    for (int i = 0; i < bays; i++)
                    {
                        float x = (i + .5f - bays * .5f) * pitch;
                        Awning(x, pitch - .025f, i == door);
                    }
                    Blade((door < bays * .5f ? 1 : -1) * (w * .5f - .176f));
                }
            }

            void Crest(float x)
            {
                if (kind == 3)
                {
                    g.Tri(front.At(x - .41f, 1.46f, .19f), front.At(x - .063f, 1.46f, .19f),
                          front.At(x - .063f, 2.05f, .19f), Limewash);
                    g.Tri(front.At(x, 1.46f, .19f), front.At(x + .283f, 1.46f, .19f),
                          front.At(x, 1.92f, .19f), Brass);
                    front.Panel(x, 1.37f, .19f, .824f, .08f, Limewash);
                }
                else if (kind == 0)
                {
                    front.Arc(x, 1.53f, .19f, .37f, Brass, true);
                    for (int i = 0; i < 3; i++)
                        front.Panel(x, 1.451f - .1f * i, .19f, .923f - .154f * i, .037f, Limewash);
                }
                else
                {
                    for (int i = -1; i <= 1; i += 2)
                    {
                        front.Stroke(x, 1.278f, x + i * .309f, 1.64f, .19f, .058f, Brass);
                        front.Stroke(x, 2.002f, x + i * .309f, 1.64f, .19f, .058f, Brass);
                    }
                    front.Arc(x, 1.64f, .19f, .112f, Limewash, false, 10);
                }
            }

            void Awning(float x, float span, bool doorway)
            {
                int count = Mathf.RoundToInt(span / .84f) * 2 + 1;
                float stripe = span / count, reach = doorway ? 1.56f : 1.3f;
                float drop = doorway ? 2.56f : 2.49f;
                for (int i = 0; i < count; i++)
                {
                    float left = x - .5f * span + stripe * i;
                    Color fabric = i % 2 == 0 ? s.canvas : Limewash;
                    Vector3 a = front.At(left, drop, reach), b = a + Vector3.right * stripe;
                    Vector3 c = front.At(left + stripe, 2.961f, .068f), e = c - Vector3.right * stripe;
                    g.Quad(a, b, c, e, fabric);
                    g.Quad(e, c, b, a, fabric);
                    front.Panel(left + stripe / 2, drop - .083f, reach, stripe, .166f, fabric);
                    if (kind == 2 || kind == 4)
                        g.Tri(a - Vector3.up * .16f, (a + b) * .5f - Vector3.up * .268f,
                              b - Vector3.up * .16f, fabric);
                }
                for (int i = -1; i <= 1; i += 2)
                {
                    float corner = x + i * (span / 2 - .06f);
                    g.Rod(front.At(corner, 2.22f, .066f), front.At(corner, drop, reach), .03f, s.paint, 4);
                }
            }

            void Blade(float x)
            {
                Box(x, 3.58f, .765f, .096f, .095f, 1.47f, s.paint);
                Box(x, 3.38f, .994f, .075f, .412f, .072f, Brass);
                Vector3 center = front.At(x, 3.014f, 1.015f);
                g.Rod(center - Vector3.right * .065f, center + Vector3.right * .065f, .441f, s.paint, 16);
                for (int side = -1; side <= 1; side += 2)
                {
                    Face badge = new Face(g, center, Vector3.right * side);
                    badge.Arc(0, 0, .078f, .373f, Limewash);
                    if (kind == 2)
                    {
                        g.Tri(badge.At(-.145f, .045f, .102f), badge.At(0, -.278f, .102f),
                              badge.At(.145f, .045f, .102f), Wood);
                        badge.Arc(0, .087f, .115f, .161f, Bloom);
                        badge.Arc(-.049f, .175f, .126f, .048f, Bud);
                    }
                    else if (kind == 5)
                    {
                        g.Tri(badge.At(-.266f, -.128f, .095f), badge.At(-.063f, 0, .095f),
                              badge.At(-.266f, .128f, .095f), s.paint);
                        badge.Arc(.038f, 0, .11f, .181f, s.paint);
                        badge.Arc(.113f, .045f, .12f, .047f, Limewash);
                    }
                    else if (kind == 7)
                    {
                        badge.Arc(0, -.043f, .116f, .182f, Clay);
                        badge.Stroke(.005f, .112f, -.109f, .207f, .127f, .086f, Leaf);
                    }
                    else if (kind == 4)
                    {
                        badge.Arc(0, 0, .098f, .232f, Wood);
                        badge.Arc(0, 0, .114f, .103f, Limewash);
                        for (int i = 0; i < 8; i++)
                            badge.Panel(.167f * Mathf.Cos(i * .785f), .167f * Mathf.Sin(i * .785f), .124f, .036f, .05f, Brass);
                    }
                    else
                    {
                        badge.Arc(-.157f, -.015f, .098f, .093f, s.paint);
                        badge.Arc(-.157f, -.015f, .106f, .053f, Limewash);
                        badge.Panel(.031f, -.06f, .118f, .328f, .213f, s.paint);
                        badge.Panel(0, -.217f, .118f, .432f, .043f, s.paint);
                        for (int i = -1; i <= 1; i++)
                            badge.Stroke(i * .088f, .098f, i * .088f - .038f, .21f, .118f, .032f, s.canvas);
                    }
                }
            }

            void Window(float x, float sill, float span, float height, bool arch, bool modern)
            {
                float center = sill + height * .5f;
                Color trim = modern ? s.paint : s.trim;
                bool bright = dice.Next(5) == 0;
                Color glass = bright ? SeaGlass : DeepGlass;
                Color sky = bright || dice.Next(3) == 0 ? SkyGlass : SeaGlass;
                front.Panel(x, center, .021f, span + .3f, height + .29f, shadow);
                front.Panel(x, center + .035f, .04f, span + .222f, height + .21f, trim);
                front.Panel(x, center, .065f, span, height, glass);
                front.Reflection(x, center, .083f, span, height, sky);
                if (arch)
                {
                    float spring = sill + height;
                    front.Arc(x, spring, .048f, span * .5f + .112f, trim, true);
                    front.Arc(x, spring, .091f, span * .5f, sky, true);
                    front.Panel(x, spring, .109f, span, .084f, s.paint);
                    front.Panel(x, spring + span * .25f, .109f, .066f, span * .5f, s.paint);
                }
                else
                    front.Panel(x, center + .323f * height, .102f, span, .072f, trim);
                front.Panel(x, center, .107f, .074f, height, arch ? s.paint : s.trim);
                if (!arch && dice.Next(5) == 0)
                {
                    float drop = height * (.22f + dice.Next(4) * .081f);
                    front.Panel(x, sill + height - drop / 2, .089f, span, drop, Color.Lerp(s.trim, stucco, .37f));
                    front.Panel(x, sill + height - drop, .096f, span, .072f, s.paint);
                }
                if (modern)
                {
                    front.Stroke(x - span * .412f, center + .103f * height,
                                 x - span * .307f, center + .28f * height, .099f, .074f, Glint);
                    if (span > 3f)
                    {
                        front.Panel(x - span * .273f, center, .109f, .072f, height, trim);
                        front.Panel(x + span * .273f, center, .109f, .072f, height, trim);
                    }
                }
                else Box(x, sill - .062f, .109f, span + .42f, .123f, .223f, s.trim);
            }

            void OldTown()
            {
                bool shutters = kind == 1 || kind == 5 || kind == 7;
                int bays = Mathf.Max(2, Mathf.RoundToInt((w - .6f) / (shutters ? 3.41f : 2.98f)));
                float pitch = (w - .6f) / bays;
                float span = Mathf.Min(shutters ? 1.66f : 1.84f, pitch * (shutters ? .52f : .631f));
                int offset = dice.Next(2);
                for (int level = 1; level < floors; level++)
                {
                    float y = Ground + (level - 1) * storey;
                    if (level > 1 && kind != 5) Band(y, .126f, .083f, s.trim);
                    for (int i = 0; i < bays; i++)
                    {
                        int interval = level <= 2 ? (kind == 2 ? 2 : 3) : Mathf.Max(4, bays);
                        bool balcony = (level == 1 && i == bays / 2) || (i + offset + level) % interval == 0;
                        bool arch = (kind == 2 || kind == 4) && (level == floors - 1 || level == 1);
                        float x = (i + .5f - bays * .5f) * pitch;
                        float sill = y + (balcony ? .225f : .693f);
                        float height = y + (arch ? 1.906f : 2.506f) - sill;
                        Window(x, sill, span, height, arch, false);
                        if (shutters && kind != 7)
                        {
                            float leaf = (pitch - span - .56f) * .405f;
                            for (int side = -1; side <= 1; side += 2)
                            {
                                float cx = x + side * (span * .5f + .145f + leaf * .5f);
                                float cy = sill + height / 2;
                                front.Panel(cx, cy, .078f, leaf, height + .116f, s.paint);
                                front.Panel(cx, cy, .091f, leaf * .742f, height - .18f, Color.Lerp(s.paint, Ink, .28f));
                                for (int n = -1; n <= 1; n++)
                                    front.Panel(cx, cy + n * height * .244f, .112f, leaf * .8f, .071f, s.paint);
                            }
                        }
                        if (kind == 7)
                        {
                            Box(x, y + 2.657f, .11f, span + .452f, .146f, .254f, s.paint);
                            front.Panel(x, sill + height * .5f, .121f, span, .071f, s.trim);
                        }
                        if (balcony)
                            Balcony(x, y + .14f, pitch * .857f, level <= 2 && i == bays / 2);
                        else if (kind == 4 && !arch)
                            Box(x, y + 2.67f, .117f, span + .46f, .135f, .263f, s.trim);
                    }
                }
            }

            void Balcony(float x, float y, float width, bool flowers)
            {
                float half = width * .5f;
                Box(x, y, .512f, width, .16f, 1.074f, s.trim);
                if (y < Ground + 4) Box(x, y - .082f, .492f, width - .157f, .064f, 1.006f, shadow);
                Box(x, y + 1.006f, .953f, width - .048f, .08f, .083f, s.paint);
                bool stone = kind == 2 || kind == 4;
                if (stone)
                    Box(x, y + .428f, .957f, width - .071f, .721f, .113f, s.trim);
                else
                    front.Panel(x, y + .346f, .96f, width - .156f, .056f, s.paint);
                int posts = stone ? 4 : Mathf.CeilToInt(width / .258f);
                for (int i = 1; i < posts; i++)
                    front.Panel(x + (width - .16f) * (i / (float)posts - .5f),
                                y + .512f, .958f, .052f, .927f, s.paint);
                for (int side = -1; side <= 1; side += 2)
                {
                    float edge = x + side * (half - .076f);
                    Box(edge, y + .521f, .955f, .084f, .923f, .086f, s.paint);
                    Box(edge, y + 1.006f, .484f, .084f, .08f, .911f, s.paint);
                    if (stone) Box(edge, y + .43f, .46f, .124f, .72f, .88f, s.trim);
                    else Box(edge, y + .5f, .497f, .052f, .942f, .045f, s.paint);
                }
                if (flowers) FlowerBox(x, y + .83f, z + 1.114f, Mathf.Min(1.56f, width * .742f));
            }

            void FlowerBox(float x, float y, float centerZ, float width)
            {
                g.Box(x, y, centerZ, width, .289f, .337f, Clay);
                g.Box(x, y + .107f, centerZ, width + .079f, .11f, .394f, ClayLight);
                for (int i = -1; i <= 1; i++)
                {
                    float cx = x + i * width * .315f;
                    float rise = .223f + dice.Next(7) * .027f;
                    g.Ball(new Vector3(cx, y + rise, centerZ), new Vector3(width * .523f, .425f, .481f),
                           i == 0 ? Shoot : Leaf, 6, 3);
                    g.Ball(new Vector3(cx + .062f, y + rise + .167f, centerZ + .138f),
                           new Vector3(.402f, .34f, .349f), i == 1 ? Bud : Bloom, 5, 3);
                    g.Ball(new Vector3(cx - .094f, y + rise - .06f, centerZ + .225f),
                           new Vector3(.313f, i == -1 ? .633f : .312f, .282f), i == 0 ? Bloom : Bud, 5, 3);
                }
            }

            void Seafront()
            {
                float tower = kind == 0 ? 0 : (w * .5f - 1.187f) * (dice.Next(2) == 0 ? -1 : 1);
                float run = kind == 0 ? w / 2 - 1.28f : w - 2.592f;
                int bays = Mathf.Max(1, Mathf.RoundToInt(run / 3.67f));
                float pitch = run / bays;
                if (kind != 0)
                    Box(tower, (top + Ground) / 2, .051f, 2.03f, top - Ground, .137f, kind == 3 ? s.paint : s.trim);
                for (int level = 1; level < floors; level++)
                {
                    float y = Ground + (level - 1) * storey;
                    bool deck = kind == 0 || level % 2 == 1;
                    for (int wing = 0; wing < (kind == 0 ? 2 : 1); wing++)
                    {
                        float mid = kind == 0 ? (1.064f + run * .5f) * (wing == 0 ? -1 : 1)
                                              : -Mathf.Sign(tower) * 1.1f;
                        for (int i = 0; i < bays; i++)
                        {
                            float x = mid + (i + .5f - bays * .5f) * pitch;
                            Window(x, y + (deck ? .224f : .692f), pitch - .423f, deck ? 2.31f : 1.82f, false, true);
                        }
                    }
                    if (kind == 3)
                    {
                        front.Arc(tower, y + 1.566f, .154f, .767f, Limewash);
                        front.Arc(tower, y + 1.566f, .166f, .615f, DeepGlass);
                        front.Arc(tower, y + 1.566f, .171f, .614f, SkyGlass, true);
                    }
                    if (deck)
                    {
                        if (kind == 0)
                        {
                            float span = w / 2 - 1.061f, center = 1.061f + span / 2;
                            Deck(-center, y, span);
                            Deck(center, y, span);
                        }
                        else Deck(0, y, w);
                        if (kind == 6 && level == 1) FlowerBox(tower * -.71f, y + .728f, z + 1.178f, 1.566f);
                    }
                    else CurvedSlab(y + .497f, w + .168f, .51f, s.trim, .15f);
                }
                if (kind == 0)
                {
                    float height = top - Ground + 1.569f;
                    Box(0, Ground + height / 2, -.194f, 2.026f, height, .722f, s.trim);
                    Box(0, Ground + height / 2, .192f, 1.195f, height + .253f, .129f, s.paint);
                    for (int i = -1; i <= 1; i += 2)
                        Box(i * .731f, Ground + height / 2, .167f, .103f, height - .17f, .144f, Brass);
                    const string hotel = "OTEL";
                    float ceiling = top + 1.114f;
                    for (int i = 0; i < hotel.Length; i++)
                        Letter(hotel[i], 0, ceiling - i * .934f, .276f, .632f, Limewash);
                    if (floors > 2)
                    {
                        for (int i = -2; i <= 2; i++)
                        {
                            float h = top - Ground - 2.72f - Mathf.Abs(i) * .29f;
                            front.Panel(i * .178f, Ground + .362f + h / 2, .274f, .073f, h, i == 0 ? Brass : SkyGlass);
                        }
                    }
                    g.Rod(front.At(0, top + 1.576f, -.27f), front.At(0, top + 1.576f, .166f), 1.012f, s.trim, 24);
                    Sun(0, top + 1.733f, .269f);
                }
                else if (kind == 6)
                {
                    for (int i = -2; i <= 2; i++)
                    {
                        float h = top - Ground + 1.57f - Mathf.Abs(i) * .345f;
                        Box(tower + i * .353f, Ground + h / 2, .022f, .244f, h, .433f, i % 2 == 0 ? s.paint : s.canvas);
                    }
                }
            }

            void Deck(float center, float y, float span)
            {
                CurvedSlab(y + .113f, span + .152f, 1.11f, s.trim, .202f, true, center);
                CurvedSlab(y + .592f, span - .073f, 1.028f, kind == 6 ? s.trim : SeaGlass, .713f, false, center);
                CurvedSlab(y + .991f, span - .052f, 1.044f, Chalk, .102f, true, center);
                int panels = Mathf.CeilToInt(span / 2.18f);
                float segment = (span - 1.154f) / panels;
                for (int i = 0; i < panels; i++)
                {
                    float x = center + (i - panels * .5f) * segment;
                    if (kind != 6)
                        front.Reflection(x + segment / 2, y + .59f, 1.036f, segment, .695f,
                                         Color.Lerp(SeaGlass, SkyGlass, .38f));
                    if (i > 0) front.Panel(x, y + .59f, 1.047f, .073f, .752f, Chalk);
                }
            }

            void Sun(float x, float y, float plane)
            {
                front.Arc(x, y, plane, .483f, Brass, true);
                front.Panel(x, y, plane + .009f, 1.583f, .094f, s.paint);
                for (int i = 1; i < 8; i++)
                {
                    float a = i * Mathf.PI / 8, u = Mathf.Cos(a), v = Mathf.Sin(a);
                    front.Stroke(x + .62f * u, y + .62f * v, x + .79f * u, y + .79f * v, plane, .077f, Brass);
                }
            }

            // A shallow U-shaped extrusion. Only the edge is needed for a glass balustrade.
            void CurvedSlab(float y, float width, float reach, Color color, float thickness, bool caps = true, float center = 0)
            {
                float radius = Mathf.Min(.533f, reach * .76f);
                Vector3 origin = front.At(center, y - thickness / 2, 0);
                Vector3 up = thickness * Vector3.up;
                Vector3 last = origin - Vector3.right * (width / 2);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i <= 3; i++)
                    {
                        float a = (side < 0 ? i : 3 - i) * Mathf.PI / 6;
                        float x = side * (width / 2 - radius + radius * Mathf.Cos(a));
                        Segment(origin + new Vector3(x, 0, reach - radius + radius * Mathf.Sin(a)));
                    }
                }
                Segment(origin + Vector3.right * (width / 2));

                void Segment(Vector3 next)
                {
                    g.Quad(last, next, next + up, last + up, color);
                    if (caps)
                    {
                        g.Tri(origin + up, last + up, next + up, color);
                        g.Tri(origin, next, last, color);
                    }
                    last = next;
                }
            }

            void MarketRoof()
            {
                float hx = w / 2 + .156f, hz = d / 2 + .156f;
                float rise = Mathf.Min(2.838f, hx * .485f), eave = top + .19f;
                for (int side = -1; side <= 1; side += 2)
                {
                    var roof = new Face(g, new Vector3(hx * side, eave, 0), Vector3.right * side);
                    RoofFace(roof, hz, hz, hx, rise);
                    var end = new Face(g, new Vector3(0, eave, side * hz), Vector3.forward * side);
                    Vector3 peak = end.At(0, rise, 0);
                    g.Tri(end.At(-hx, 0, 0), end.At(hx, 0, 0), peak, stucco);
                    for (int edge = -1; edge <= 1; edge += 2)
                    {
                        g.Rod(end.At(hx * edge, 0, 0), peak, .097f, Clay, 6);
                        end.Stroke(0, rise - .194f, (hx - .342f) * edge, -.04f, .045f, .156f, s.paint);
                    }
                    float y = .389f * rise;
                    end.Arc(0, y, .033f, .592f, s.trim);
                    end.Arc(0, y, .051f, .474f, s.paint);
                    for (int i = -1; i <= 1; i++)
                        end.Panel(0, y + i * .174f, .073f, .713f, .063f, s.trim);
                }
                g.Rod(new Vector3(0, eave + rise, -hz), new Vector3(0, eave + rise, hz), .114f, ClayLight, 8);
                Band(eave, .157f, .209f, s.trim);
            }

            void HipRoof()
            {
                float hx = w / 2 + .162f, hz = d / 2 + .162f;
                float ridge = Mathf.Max(.457f, hx - hz * .68f);
                float rise = Mathf.Min(2.185f, Mathf.Min(hz * .406f, hx * .393f));
                float eave = top + .178f;
                Band(top + .137f, .106f, .194f, ClayDark);
                for (int side = -1; side <= 1; side += 2)
                {
                    RoofFace(new Face(g, new Vector3(0, eave, side * hz), Vector3.forward * side),
                             hx, ridge, hz, rise);
                    RoofFace(new Face(g, new Vector3(hx * side, eave, 0), Vector3.right * side),
                             hz, 0, hx - ridge, rise);
                    for (int end = -1; end <= 1; end += 2)
                        g.Rod(new Vector3(side * hx, eave, end * hz),
                              new Vector3(side * ridge, eave + rise, 0), .088f, ClayLight, 6);
                }
                g.Rod(new Vector3(-ridge, eave + rise, 0), new Vector3(ridge, eave + rise, 0), .122f, ClayLight, 7);
                float cx = (dice.Next(2) == 0 ? -1 : 1) * hx * .426f;
                float cz = -hz * .386f;
                float y = eave + rise;
                g.Box(cx, eave + rise * .48f, cz, .885f, rise + .315f, .687f, s.trim);
                g.Box(cx, y + .175f, cz, .773f, .299f, .566f, ClayDark);
                g.Box(cx, y + .345f, cz, 1.015f, .138f, .82f, Clay);
                if (kind == 4) Clock(top + 1.153f);
            }

            void Clock(float y)
            {
                Box(0, y - .625f, -.156f, 2.12f, 1.245f, .611f, s.trim);
                g.Rod(front.At(0, y, -.47f), front.At(0, y, .149f), 1.06f, s.trim, 24);
                front.Arc(0, y, .167f, .895f, s.paint, false, 24);
                front.Arc(0, y, .188f, .774f, Chalk, false, 24);
                for (int i = 0; i < 12; i++)
                {
                    float u = Mathf.Cos(i * Mathf.PI / 6), v = Mathf.Sin(i * Mathf.PI / 6);
                    front.Stroke(.592f * u, y + .592f * v, .68f * u, y + .68f * v, .202f, .062f, s.paint);
                }
                front.Stroke(0, y, .287f, y + .218f, .218f, .098f, s.paint);
                front.Stroke(0, y, -.43f, y + .286f, .218f, .078f, s.paint);
                front.Arc(0, y, .239f, .092f, s.canvas, false, 8);
            }

            void RoofFace(Face face, float halfSpan, float ridge, float run, float height)
            {
                // Separate courses and tapered highlights suggest clay pantiles without
                // instancing hundreds of tiny cylinders along each roof slope.
                int courses = Mathf.CeilToInt(run / .472f);
                for (int i = 0; i < courses; i++)
                {
                    float a = i / (float)courses, b = (i + 1f) / courses;
                    float lo = Mathf.Lerp(halfSpan, ridge, a), hi = Mathf.Lerp(halfSpan, ridge, b);
                    float lip = Mathf.Min(.016f, height / courses * .12f);
                    Color shade = Color.Lerp(Clay, ClayLight, dice.Next(6) * .058f);
                    var left = face.At(-lo, height * a, -a * run);
                    var right = face.At(lo, height * a, -a * run);
                    var edge = Vector3.up * lip;
                    g.Quad(left, right, right + edge, left + edge, ClayDark);
                    var upper = face.At(hi, height * b, -b * run);
                    if (hi <= .0001f) g.Tri(left + edge, right + edge, upper, shade);
                    else g.Quad(left + edge, right + edge, upper, face.At(-hi, height * b, -b * run), shade);
                }
                int strips = Mathf.FloorToInt(halfSpan / .246f);
                for (int i = 1; i < strips; i++)
                {
                    float x = halfSpan * (i * 2f / strips - 1f);
                    float end = ridge == halfSpan ? .997f :
                        Mathf.Min(.997f, (halfSpan - Mathf.Abs(x) - .046f) / (halfSpan - ridge));
                    float y = end * height + .026f;
                    g.Quad(face.At(x - .031f, .026f, 0), face.At(x + .034f, .026f, 0),
                           face.At(x + .034f, y, -run * end), face.At(x - .031f, y, -run * end),
                           i % 3 == 0 ? ClayLight : Clay);
                }
            }

            void Terrace()
            {
                float y = top + .156f;
                g.Box(0, y - .058f, 0, w, .146f, d, Color.Lerp(s.trim, shadow, .48f));
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (w / 2 - .112f);
                    float end = side * (z - .112f);
                    g.Box(x, y + .207f, 0, .224f, .427f, d, stucco);
                    g.Box(x, y + .445f, 0, .262f, .085f, d, s.trim);
                    g.Box(0, y + .207f, end, w - .448f, .427f, .224f, stucco);
                    g.Box(0, y + .445f, end, w - .448f, .085f, .262f, s.trim);
                }
                float sign = dice.Next(2) == 0 ? -1 : 1;
                float boxX = sign * (w * .5f - 1.956f), boxZ = -z + 1.73f;
                float h = 1.874f + .34f * dice.Next(3);
                g.Box(boxX, y + h * .5f, boxZ, 2.775f, h, 2.127f, stucco);
                g.Box(boxX, y + h, boxZ, 3.148f, .184f, 2.458f, s.trim);
                g.Box(boxX - .591f, y + .8f, boxZ + 1.086f, .938f, 1.604f, .087f, s.paint);
                for (int i = 0; i < 3; i++)
                    g.Box(boxX + .644f, y + 1.081f + .136f * i, boxZ + 1.075f, .767f, .077f, .066f, Ink);
                if (kind == 2 || kind == 5)
                {
                    float cx = -sign * (w * .5f - 2.958f);
                    float cz = z - 2.024f;
                    Color frame = kind == 5 ? s.paint : Wood;
                    for (int i = -1; i <= 1; i += 2)
                    {
                        for (int j = -1; j <= 1; j += 2)
                            g.Box(cx + i * 2.06f, y + 1.13f, cz + j * 1.159f, .163f, 2.26f, .163f, frame);
                        g.Box(cx, y + 2.204f, cz + i * 1.159f, 4.615f, .176f, .173f, frame);
                    }
                    for (int i = -5; i <= 5; i++)
                        g.Box(cx + i * .452f, y + 2.379f, cz, .247f, .182f, 2.976f, frame);
                    FlowerBox(cx, y + .58f, z - .344f, 2.121f);
                    if (kind == 2 && w > 9.58f)
                        Parasol(new Vector3(sign * (w / 2 - 1.86f), y, cz));
                    if (kind == 5)
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            float branch = i > 1 ? 2.046f : 1.422f + i * .317f;
                            float level = 2.498f - Mathf.Max(i - 1, 0) * .395f;
                            var p = new Vector3(cx + sign * branch, y + level, cz + 1.323f);
                            g.Ball(p, new Vector3(.667f, .535f, .566f), Leaf, 5, 3);
                            g.Ball(p + new Vector3(.09f, .043f, .224f), new Vector3(.548f, .488f, .374f),
                                   i % 2 == 0 ? Bud : Bloom, 5, 3);
                        }
                    }
                }
                else
                {
                    float cx = -sign * w * .211f;
                    float cz = -z + 1.811f;
                    g.Box(cx, y + .44f, cz, 2.126f, .883f, 1.332f, s.trim);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        float px = cx + i * .477f;
                        g.Rod(new Vector3(px, y + .868f, cz), new Vector3(px, y + .933f, cz), .405f, Ink, 10);
                        for (int j = -2; j <= 2; j++)
                            g.Box(px, y + .942f, cz + j * .113f, .772f, .039f, .04f, shadow);
                    }
                    if (kind == 3)
                    {
                        // Aegean rooftop thermosiphon with a sloped glazed collector.
                        float tz = z - 1.043f;
                        g.Rod(new Vector3(-1.221f, y + 1.309f, tz - 1.64f),
                              new Vector3(1.221f, y + 1.309f, tz - 1.64f), .306f, s.trim, 10);
                        for (int i = -1; i <= 1; i += 2)
                            g.Box(i * .912f, y + .587f, tz - 1.64f, .084f, 1.174f, .084f, s.paint);
                        Quaternion tilt = Quaternion.Euler(26f, 0, 0);
                        Vector3 p = new Vector3(0, y + .663f, tz - .791f);
                        g.Box(p, new Vector3(2.402f, .099f, 1.997f), Limewash, tilt);
                        for (int i = -1; i <= 1; i++)
                            g.Box(p + new Vector3(i * .77f, .067f, 0), new Vector3(.725f, .063f, 1.894f), DeepGlass, tilt);
                        Pennant(new Vector3(sign * (w / 2 - 1.433f), y, tz), -sign);
                    }
                }
            }

            void Pennant(Vector3 basePoint, float direction)
            {
                Vector3 head = basePoint + Vector3.up * 3.51f;
                g.Rod(basePoint, head, .061f, s.paint, 6);
                g.Ball(head, new Vector3(.206f, .206f, .206f), Brass, 6, 3);
                Vector3 a = head - .179f * Vector3.up;
                Vector3 b = a - .979f * Vector3.up;
                Vector3 c = a + new Vector3(direction * .659f, -.125f, .172f);
                Vector3 e = c - .597f * Vector3.up;
                Vector3 tip = a + new Vector3(direction * 1.877f, -.34f, -.113f);
                g.Quad(a, b, e, c, Clay);
                g.Quad(c, e, b, a, Clay);
                g.Tri(c, e, tip, Brass);
                g.Tri(tip, e, c, Brass);
            }

            void Parasol(Vector3 origin)
            {
                Vector3 peak = origin + Vector3.up * 2.542f;
                g.Rod(origin, peak, .043f, Wood, 6);
                g.Rod(origin + .733f * Vector3.up, origin + .823f * Vector3.up, .581f, s.trim, 10);
                Vector3 edge = origin + Vector3.up * 2.086f;
                Vector3 last = edge + Vector3.right * 1.353f;
                for (int i = 1; i <= 10; i++)
                {
                    float angle = Mathf.PI * i * .2f;
                    Vector3 next = edge + 1.353f * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    Color fabric = i % 2 == 0 ? Limewash : s.canvas;
                    Vector3 hem = Vector3.up * .134f;
                    g.Tri(peak, next, last, fabric);
                    g.Tri(peak, last, next, fabric);
                    g.Quad(last - hem, last, next, next - hem, fabric);
                    last = next;
                }
            }

            // Original single-line capitals on a 6 x 8 grid. A space lifts the pen.
            // The camera on +Z sees local -X to its right, so the words advance toward -X.
            static string Path(char c)
            {
                switch (c)
                {
                    case 'A': return "003860 1353";
                    case 'B': return "00085867655404 5463615000";
                    case 'C': case 'Ç': return "6758180701105061";
                    case 'D': return "00084866624000";
                    case 'E': return "68080060 0454";
                    case 'F': return "000868 0454";
                    case 'H': return "0008 6068 0464";
                    case 'I': return "183858 3038 1050";
                    case 'İ': return "3036";
                    case 'K': return "0008 0368 2460";
                    case 'L': return "080060";
                    case 'M': return "0008346860";
                    case 'N': return "00086068";
                    case 'O': case 'Ö': return "105061675818070110";
                    case 'P': return "00085867655404";
                    case 'R': return "00085867655404 3460";
                    case 'S': return "675818070514546361501001";
                    case 'T': return "0868 3830";
                    case 'U': case 'Ü': return "080110506168";
                    case 'V': return "083068";
                    case 'Y': return "083468 3430";
                    case 'Z': return "08680060";
                    default: return "";
                }
            }

            void Word(string text, float x, float y, float depth, float height, Color color)
            {
                for (int i = 0; i < text.Length; i++)
                    Letter(text[i], x + ((text.Length - 1) * .5f - i) * height * 1.228f, y, depth, height, color);
            }

            void Letter(char c, float x, float y, float depth, float height, Color color)
            {
                string path = Path(c);
                float step = height * .125f, weight = step * 1.367f;
                float ax = 0, ay = 0;
                bool drawing = false;
                for (int i = 0; i < path.Length;)
                {
                    if (path[i] == ' ')
                    {
                        drawing = false;
                        i++;
                        continue;
                    }
                    float bx = x + (3 - (path[i++] - '0')) * step;
                    float by = y + ((path[i++] - '0') - 4) * step;
                    if (drawing) front.Stroke(ax, ay, bx, by, depth, weight, color);
                    ax = bx;
                    ay = by;
                    drawing = true;
                }
                if (c == 'İ')
                    front.Panel(x, y + step * 4.447f, depth, weight, weight, color);
                if (c == 'Ö' || c == 'Ü')
                    for (int i = -1; i <= 1; i += 2)
                        front.Panel(x + i * 1.79f * step, y + step * 5.36f, depth, weight, weight, color);
                if (c == 'Ç')
                    front.Stroke(x + .71f * step, y - 5.408f * step, x - .635f * step, y - 4.49f * step, depth, weight, color);
            }
        }
    }
}
