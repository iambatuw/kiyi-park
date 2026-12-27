using System;
using System.Collections.Generic;
using UnityEngine;
using static Kiyi.Driving;
using C = UnityEngine.Color32;
using V = UnityEngine.Vector3;

namespace Kiyi
{
    /// <summary>Car artwork in metres. Origin on the road, bonnet towards local +Z.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SportsCar
    {
        public readonly Transform Root;

        readonly Transform body;
        readonly Material finish;
        readonly int model;
        readonly Transform[] knuckles, wheels;
        readonly GameObject stops, reversing;
        readonly GameObject signalLeft, signalRight;
        GameObject[] scratches, dents;
        bool wheelsBent;
        readonly float rollPerMetre;

        // A parked car is a single draw. Live cars share a wheel, a caliper and
        // two switchable lens meshes between all finishes of the same model.
        sealed class RunningGear
        {
            public Mesh wheel, caliper, stops, reversing, signalLeft, signalRight;
        }

        sealed class WearMeshes
        {
            public readonly Mesh[] scratches=new Mesh[4], dents=new Mesh[4];
        }

        sealed class Shell
        {
            public Mesh mesh;
            public readonly List<Transform> users = new List<Transform>();
        }

        static readonly string[] Names = { "Eksen R", "Rota 86", "Çakıl RS", "Şahin", "Toros" };
        static readonly string[] DisplayNames = { "EKSEN R", "ROTA 86", "ÇAKIL RS", "ŞAHİN", "TOROS" };
        public static int ModelCount=>Names.Length;
        public const int SahinModel=3;
        public const int TorosModel=4;
        public static string DisplayName(int model)=>DisplayNames[model];
        static readonly RunningGear[] Gear = new RunningGear[Names.Length];
        static readonly WearMeshes[] Wear = new WearMeshes[Names.Length];
        static readonly Mesh[] TrafficBrakes = new Mesh[Names.Length];
        static readonly Dictionary<int, Shell> Shells = new Dictionary<int, Shell>();
        static readonly List<int> Recent = new List<int>();

        static Transform Child(Transform parent, string name, Mesh mesh = null, Material material = null)
        {
            Transform item = new GameObject(name).transform;
            item.SetParent(parent, false);
            if (mesh != null)
            {
                item.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                item.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            return item;
        }

        public static SportsCar Create(Transform parent, Material finish, int model, Color paint,
                                       int livery, bool detailed, bool liveTraffic = false)
        {
            return new SportsCar(parent, finish, Mathf.Clamp(model, 0, ModelCount-1), paint,
                                 Mathf.Clamp(livery, 0, 3), detailed, liveTraffic);
        }

        SportsCar(Transform parent, Material finish, int model, C paint, int livery, bool detailed, bool liveTraffic)
        {
            this.finish=finish;
            this.model=model;
            Root = Child(parent, Names[model]);
            int key = (paint.r << 16) | (paint.g << 8) | paint.b | (model << 24)
                    | (livery << 27) | (detailed ? 1 << 29 : 0);
            var spec = Models[model];
            if (!Shells.TryGetValue(key, out Shell shell) || shell.mesh == null ||
                (detailed && (Gear[model] == null || Gear[model].wheel == null)))
            {
                var maker = new Coachwork(model, paint, livery, detailed);
                shell = new Shell { mesh = maker.Build() };
                Shells[key] = shell;
                if (detailed && (Gear[model] == null || Gear[model].wheel == null))
                    Gear[model] = maker.MakeGear();
            }
            body = Child(Root, "Gövde", shell.mesh, finish);
            if (!detailed)
            {
                if (liveTraffic)
                {
                    if (TrafficBrakes[model] == null)
                        TrafficBrakes[model] = new Coachwork(model,paint,livery,false).MakeBrakeLights();
                    stops = Child(body,"Fren",TrafficBrakes[model],finish).gameObject;
                    stops.SetActive(false);
                }
                return;
            }
            KeepRecent(key, shell, body);

            var gear = Gear[model];
            stops = Child(body, "Fren", gear.stops, finish).gameObject;
            reversing = Child(body, "Geri", gear.reversing, finish).gameObject;
            signalLeft = Child(body, "Sol sinyal", gear.signalLeft, finish).gameObject;
            signalRight = Child(body, "Sağ sinyal", gear.signalRight, finish).gameObject;
            stops.SetActive(false);
            reversing.SetActive(false);
            signalLeft.SetActive(false);
            signalRight.SetActive(false);
            knuckles = new Transform[4];
            wheels = new Transform[4];
            rollPerMetre = Mathf.Rad2Deg / spec.radius;
            for (int i = 0; i < 4; i++)
            {
                bool left = (i & 1) == 0;
                Transform pivot = Child(Root, i < 2 ? "Ön porya" : "Arka porya");
                pivot.localPosition = new V(left ? -spec.track : spec.track, spec.radius, i < 2 ? spec.front : spec.rear);
                knuckles[i] = pivot;
                var caliper = Child(pivot, "Kaliper", gear.caliper, finish);
                var rim = Child(pivot, "Jant", gear.wheel, finish);
                wheels[i] = rim;
                if (left)
                {
                    rim.localRotation = Left;
                    // Keep the fixed brake behind the hub on both sides.
                    caliper.localRotation = Quaternion.AngleAxis(180f, Z);
                }
            }
        }

        // Garage selections can generate many paint/graphic combinations.
        // Only evict unused shells. Traffic is from a small, fixed palette.
        static void KeepRecent(int key, Shell shell, Transform user)
        {
            shell.users.RemoveAll(t => t == null);
            shell.users.Add(user);
            Recent.Remove(key);
            Recent.Add(key);
            for (int i = Recent.Count - 4; i >= 0; --i)
            {
                int old = Recent[i];
                Shell cached = Shells[old];
                cached.users.RemoveAll(t => t == null);
                if (cached.users.Count > 0) continue;
                if (cached.mesh != null)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(cached.mesh);
                    else UnityEngine.Object.DestroyImmediate(cached.mesh);
                }
                Shells.Remove(old);
                Recent.RemoveAt(i);
            }
        }

        static readonly V X = V.right, Y = V.up, Z = V.forward;
        static readonly Quaternion Left = Quaternion.AngleAxis(180f, V.up);
        const float End = 2.124f;
        const float Floor = .157f;
        const float Tau = Mathf.PI * 2;

        public void Animate(float steeringDegrees, float totalTravelMetres, bool braking,
                            bool reverse, float leanDegrees, Indicator lit, BodyWear wear)
        {
            if (wheels == null || Root == null) return;
            var turn = Quaternion.AngleAxis(steeringDegrees, Y);
            var spin = Quaternion.AngleAxis((totalTravelMetres * rollPerMetre) % 360f, X);
            bool bent=wear.Dented!=ImpactPanel.None;
            if(bent)
            {
                for(int i=0;i<knuckles.Length;i++)
                {
                    bool front=i<2;
                    var offset=wear.WheelOffsets(front,(i&1)==0);
                    knuckles[i].localRotation=Quaternion.Euler(0,(front?steeringDegrees:0)+offset.x,offset.y);
                }
            }
            else
            {
                knuckles[0].localRotation=knuckles[1].localRotation=turn;
                if(wheelsBent)knuckles[2].localRotation=knuckles[3].localRotation=Quaternion.identity;
            }
            wheelsBent=bent;
            wheels[0].localRotation = wheels[2].localRotation = spin * Left;
            wheels[1].localRotation = wheels[3].localRotation = spin;
            var tilt = Quaternion.AngleAxis(Mathf.Clamp(leanDegrees, -3, 3), Z);
            body.localRotation = tilt;
            V centre = Y * .36f;
            body.localPosition = centre - tilt * centre;
            SetBrakeLights(braking);
            if (reversing.activeSelf != reverse) reversing.SetActive(reverse);
            bool left = (lit & Indicator.Left)!=0, right = (lit & Indicator.Right)!=0;
            if (signalLeft.activeSelf != left) signalLeft.SetActive(left);
            if (signalRight.activeSelf != right) signalRight.SetActive(right);
            SetWear(wear);
        }

        public void SetWear(BodyWear wear)
        {
            if(scratches==null)
            {
                if(wear.Scraped==ImpactPanel.None)return;
                var meshes=Wear[model];
                if(meshes==null||!meshes.scratches[0])
                    meshes=Wear[model]=new Coachwork(model,default,0,false).MakeWearMeshes();
                scratches=new GameObject[meshes.scratches.Length];
                dents=new GameObject[meshes.dents.Length];
                for(int i=0;i<scratches.Length;i++)
                {
                    scratches[i]=Child(body,meshes.scratches[i].name,meshes.scratches[i],finish).gameObject;
                    dents[i]=Child(body,meshes.dents[i].name,meshes.dents[i],finish).gameObject;
                }
            }
            for(int i=0;i<scratches.Length;i++)
            {
                var panel=(ImpactPanel)(1<<i);
                bool scrape=(wear.Scraped&panel)!=0,dent=(wear.Dented&panel)!=0;
                if(scratches[i].activeSelf!=scrape)scratches[i].SetActive(scrape);
                if(dents[i].activeSelf!=dent)dents[i].SetActive(dent);
            }
        }

        public void SetBrakeLights(bool braking)
        {
            if (stops && stops.activeSelf != braking) stops.SetActive(braking);
        }

        static float L(float a, float b, float t) => a + (b - a) * t;
        static float T(float a, float b, float x) => Mathf.Clamp01((x - a) / (b - a));
        static float Smooth(float t) => t * t * (3 - 2 * t);
        static float Sq(float t) => t * t;
        static float Bell(float t) => 1 / (1 + Sq(Sq(t)));
        static C Ink(int hex, byte gloss = 60) => new C((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, gloss);
        static C Shade(C c, float f) => new C((byte)Mathf.Min(255, c.r * f), (byte)Mathf.Min(255, c.g * f),
                                               (byte)Mathf.Min(255, c.b * f), c.a);

        // Cool graphite beneath warm enamel. Glass has a blue reflected sky
        // and a dark waterline. The shared Sunlit shader reserves alpha 255
        // for lit lenses. All other alpha values control the surface gloss.
        static readonly C Carbon = Ink(0x1B2331, 75), Gap = Ink(0x0B1422, 20), Tyre = Ink(0x202735, 18),
            Steel = Ink(0x647487, 160), Chrome = Ink(0xD4E6EA, 224), Pearl = Ink(0xFFF6E4, 163),
            Graphite = Ink(0x28374B, 142), Window = Ink(0x102337, 228), Horizon = Ink(0x396689, 222),
            Coral = Ink(0xFF4E55, 153), Tide = Ink(0x1FE2CF, 173), Sun = Ink(0xFFB634, 153),
            Tail = Ink(0xE42141, 192), Hot = Ink(0xFF3628, 255), Ice = Ink(0xDEFFFF, 255);

        // Loft input. Each section gives distance along the car, half-width,
        // centre deck height and outer shoulder height. Smooth all four panels
        // against the same section curves so the door and arch edges coincide.
        readonly struct Station
        {
            public readonly float z;
            public readonly V profile;
            public Station(float z, float width, float crown, float shoulder)
            {
                this.z = z;
                profile = new V(width, crown, shoulder);
            }
        }

        sealed class Shape
        {
            public readonly float front, rear, radius, screen, tail, header, rail, roof, sill, ridge, track;
            public readonly Station[] stations;

            public Shape(float front, float rear, float radius, float screen, float tail,
                         float header, float rail, float roof, float sill, float ridge, float track, params Station[] stations)
            {
                this.front = front; this.rear = rear; this.radius = radius;
                this.screen = screen; this.tail = tail; this.header = header; this.rail = rail;
                this.roof = roof; this.sill = sill; this.ridge = ridge; this.track = track;
                this.stations = stations;
            }

            V Tangent(int i)
            {
                Station a = stations[Mathf.Max(0, i - 1)], b = stations[Mathf.Min(i + 1, stations.Length - 1)];
                return (b.profile - a.profile) / (b.z - a.z);
            }

            public V Profile(float z)
            {
                int i = 0;
                while (i < stations.Length - 2 && stations[i + 1].z < z) i++;
                var a = stations[i];
                var b = stations[i + 1];
                float dz = b.z - a.z, t = T(a.z, b.z, z);
                return V.Lerp(a.profile, b.profile, Smooth(t)) +
                       (Tangent(i) * (1 - t) - Tangent(i + 1) * t) * (t * (1 - t) * dz);
            }
        }

        static readonly Shape[] Models =
        {
            new Shape(1.295f, -1.31f, .346f, 1.088f, -1.52f, .233f, -.828f, 1.256f, .754f, .57f, .813f,
                new Station(-End, .899f, .877f, .799f),
                new Station(-1.78f, .939f, .896f, .850f),
                new Station(-1.31f, .939f, .875f, .875f),
                new Station(-.85f, .914f, .834f, .811f),
                new Station(-.12f, .877f, .799f, .727f),
                new Station(.67f, .903f, .775f, .752f),
                new Station(1.28f, .939f, .731f, .807f),
                new Station(1.65f, .932f, .673f, .751f),
                new Station(1.99f, .883f, .598f, .591f),
                new Station(End, .846f, .536f, .519f)),
            new Shape(1.316f, -1.292f, .337f, .718f, -1.532f, .075f, -.903f, 1.341f, .777f, .617f, .813f,
                new Station(-End, .875f, .92f, .853f),
                new Station(-1.86f, .905f, .921f, .881f),
                new Station(-1.31f, .942f, .916f, .893f),
                new Station(-.6f, .905f, .885f, .839f),
                new Station(.415f, .896f, .862f, .814f),
                new Station(1.3f, .941f, .845f, .822f),
                new Station(1.90f, .899f, .792f, .732f),
                new Station(End, .861f, .735f, .666f)),
            new Shape(1.36f, -1.352f, .337f, .925f, -2.045f, .241f, -1.559f, 1.512f, .786f, .64f, .813f,
                new Station(-End, .858f, .998f, .942f),
                new Station(-1.85f, .915f, .976f, .922f),
                new Station(-1.36f, .937f, .957f, .915f),
                new Station(-.61f, .902f, .916f, .866f),
                new Station(.63f, .90f, .892f, .826f),
                new Station(1.34f, .936f, .873f, .842f),
                new Station(1.88f, .912f, .805f, .759f),
                new Station(End, .858f, .747f, .667f)),
            new Shape(1.247f,-1.248f,.30f,.748f,-1.16f,.41f,-.734f,1.445f,.725f,.632f,.713f,
                new Station(-End,.774f,.868f,.819f),
                new Station(-2.012f,.799f,.892f,.847f),
                new Station(-1.25f,.812f,.909f,.869f),
                new Station(-.62f,.809f,.932f,.888f),
                new Station(.25f,.81f,.927f,.886f),
                new Station(.78f,.804f,.891f,.849f),
                new Station(1.25f,.796f,.855f,.811f),
                new Station(2.03f,.78f,.802f,.758f),
                new Station(End,.752f,.776f,.725f)),
            new Shape(1.307f,-1.134f,.302f,.827f,-2.067f,.43f,-1.627f,1.495f,.71f,.645f,.696f,
                new Station(-End,.737f,.841f,.818f),
                new Station(-1.96f,.775f,.857f,.837f),
                new Station(-1.134f,.792f,.872f,.853f),
                new Station(-.505f,.787f,.892f,.875f),
                new Station(.29f,.797f,.911f,.887f),
                new Station(.84f,.801f,.907f,.874f),
                new Station(1.308f,.797f,.865f,.835f),
                new Station(1.91f,.769f,.797f,.763f),
                new Station(End,.725f,.779f,.742f))
        };

        delegate V Surface(float u, float v);
        delegate C Pigment(float u, float v);

        // Local patches have their own normal domains. This keeps glass and
        // enamel smooth, but leaves sharp creases on splitters and wheel spokes.
        sealed class Geometry
        {
            readonly List<V> points = new List<V>(4096);
            readonly List<V> normals = new List<V>(4096);
            readonly List<C> colors = new List<C>(4096);
            readonly List<int> triangles = new List<int>(8192);
            public V origin;
            public int side = 1;

            int Point(V p, C color)
            {
                int i = points.Count;
                if (side < 0) p = new V(-p.x, p.y, -p.z);
                points.Add(origin + p);
                normals.Add(default);
                colors.Add(color);
                return i;
            }

            void Triangle(int a, int b, int c, V outside)
            {
                V normal = V.Cross(points[b] - points[a], points[c] - points[a]);
                float size = normal.sqrMagnitude;
                if (size < 1e-16f) return;
                if (side < 0) outside = new V(-outside.x, outside.y, -outside.z);
                bool flip = V.Dot(normal, outside) < 0;
                triangles.Add(a);
                triangles.Add(flip ? c : b);
                triangles.Add(flip ? b : c);
                normal *= (flip ? -1 : 1) / Mathf.Sqrt(size);
                normals[a] += normal;
                normals[b] += normal;
                normals[c] += normal;
            }

            public void Quad(V a, V b, V c, V d, C color, V outside)
            {
                int i = Point(a, color);
                Point(b, color); Point(c, color); Point(d, color);
                Triangle(i, i + 1, i + 2, outside);
                Triangle(i, i + 2, i + 3, outside);
            }

            public void Grid(int columns, int rows, Surface sample, C color, V outside, Pigment tint = null)
            {
                int stride = columns + 1;
                for (int j = 0; j <= rows; j++)
                {
                    float v = j / (float)rows;
                    for (int i = 0; i <= columns; i++)
                    {
                        float u = i / (float)columns;
                        int k = Point(sample(u, v), tint == null ? color : tint(u, v));
                        if (i == 0 || j == 0) continue;
                        Triangle(k - stride - 1, k - stride, k, outside);
                        Triangle(k - stride - 1, k, k - 1, outside);
                    }
                }
            }

            // Oriented solid with local half axes.
            public void Box(V c, V x, V y, V z, C color)
            {
                Quad(c+x-y-z, c+x+y-z, c+x+y+z, c+x-y+z, color, x);
                Quad(c-x-y-z, c-x+y-z, c-x+y+z, c-x-y+z, color, -x);
                Quad(c-x+y-z, c+x+y-z, c+x+y+z, c-x+y+z, color, y);
                Quad(c-x-y-z, c+x-y-z, c+x-y+z, c-x-y+z, color, -y);
                Quad(c-x-y+z, c+x-y+z, c+x+y+z, c-x+y+z, color, z);
                Quad(c-x-y-z, c+x-y-z, c+x+y-z, c-x+y-z, color, -z);
            }

            public void Beam(V a, V b, float width, float height, C color)
            {
                V axis = (b - a).normalized;
                V right = V.Cross(axis, Mathf.Abs(axis.y) > .92f ? Z : Y).normalized;
                Box((a + b) * .5f, right * (width * .5f), V.Cross(axis, right) * (height * .5f),
                    (b - a) * .5f, color);
            }

            // Circular surfaces. Positive depth points away from the body.
            public void Ring(V centre, V axis, float r0, float r1, float z0, float z1, C color, int count,
                             bool inward = false)
            {
                V x = V.Cross(Y, axis).normalized, y = V.Cross(axis, x);
                if (r1 == 0)
                {
                    int pole = Point(centre + axis * z1, color);
                    for (int i = 0; i < count; i++)
                    {
                        float a = Tau * i / count;
                        V ray = Mathf.Cos(a) * x + Mathf.Sin(a) * y;
                        Point(centre + axis * z0 + ray * r0, color);
                    }
                    for (int i = 0; i < count; i++)
                        Triangle(pole + 1 + i, pole + 1 + (i+1)%count, pole, inward ? -axis : axis);
                    return;
                }
                int first = points.Count;
                for (int i = 0; i < count; i++)
                {
                    float angle = Tau * i / count;
                    V ray = Mathf.Cos(angle) * x + Mathf.Sin(angle) * y;
                    Point(centre + axis * z0 + ray * r0, color);
                    Point(centre + axis * z1 + ray * r1, color);
                }
                for (int i = 0; i < count; i++)
                {
                    int a = first + i * 2, b = first + ((i + 1) % count) * 2;
                    float angle = Tau * (i + .5f) / count;
                    V normal = r0 == r1 ? Mathf.Cos(angle) * x + Mathf.Sin(angle) * y : axis;
                    if (inward) normal = -normal;
                    Triangle(a, b, b + 1, normal);
                    Triangle(a, b + 1, a + 1, normal);
                }
            }

            public Mesh Bake(string name)
            {
                for (int i = 0; i < normals.Count; i++) normals[i] = normals[i].normalized;
                var mesh = new Mesh { name = name };
                if (points.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0, true);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        sealed class Coachwork
        {
            readonly Shape s;
            readonly int model, livery;
            readonly bool fine;
            readonly C body, dark, stripe, accent;
            readonly float arch;
            readonly Geometry g = new Geometry();
            bool Low => model == 0;
            bool Retro => model == 1;
            bool Hatch => model == 2;
            bool Sedan => model == SahinModel;
            bool Wagon => model == TorosModel;
            bool Classic => Sedan||Wagon;

            public Coachwork(int model, C paint, int livery, bool detailed)
            {
                this.model = model;
                this.livery = livery;
                fine = detailed;
                s = Models[model];
                arch = s.radius + .055f;
                paint.a = 210;
                body = paint;
                dark = Shade(body, .64f);
                stripe = paint.r + 2 * paint.g + paint.b > 560 ? Carbon : Pearl;
                accent = paint.b > paint.r || paint.g > paint.r ? Coral : Tide;
            }

            public Mesh Build()
            {
                Skin();
                Cabin();
                for (int side = -1; side <= 1; side += 2)
                {
                    Arch(side, s.front);
                    Arch(side, s.rear);
                    Doors(side);
                    Mirror(side);
                    if(!Classic)Bumper(side);
                    if (!fine)
                    {
                        g.side = side;
                        g.origin = new V(side * s.track, s.radius, s.front);
                        Wheel(g);
                        g.origin = new V(side * s.track, s.radius, s.rear);
                        Wheel(g);
                        g.origin = default;
                        g.side = 1;
                    }
                }
                Nose();
                TailPanel();
                IndicatorLenses(g,-1,false);
                IndicatorLenses(g,1,false);
                Aero();
                Graphics();
                return g.Bake(Names[model] + (fine ? " • gövde" : " • trafik"));
            }

            public RunningGear MakeGear()
            {
                var rim = new Geometry();
                var brakes = new Geometry();
                var reverse = new Geometry();
                var left = new Geometry();
                var right = new Geometry();
                Wheel(rim);
                Caliper(brakes);
                ReverseLights(reverse, true);
                IndicatorLenses(left,-1,true);
                IndicatorLenses(right,1,true);
                return new RunningGear
                {
                    wheel = rim.Bake("Jant ve lastik"), caliper = brakes.Bake("Kaliper"),
                    stops = MakeBrakeLights(), reversing = reverse.Bake("Geri lambası"),
                    signalLeft = left.Bake("Sol sinyal lambası"), signalRight = right.Bake("Sağ sinyal lambası")
                };
            }

            public WearMeshes MakeWearMeshes()
            {
                var meshes=new WearMeshes();
                for(int i=0;i<meshes.scratches.Length;i++)
                {
                    meshes.scratches[i]=WearMarks(i,false);
                    meshes.dents[i]=WearMarks(i,true);
                }
                return meshes;
            }

            Mesh WearMarks(int index,bool heavy)
            {
                bool side=index<2;
                int direction=index%2==0?-1:1;
                if(!side)direction=-direction;
                var outward=direction*(side?X:Z);
                var marks=new Geometry();
                float depth=side?.024f:.078f;

                void Strip(float start,float length,float height,float drift,float width,float lift,C color)
                {
                    marks.Grid(8,2,(u,v)=>
                    {
                        float along=start+u*length;
                        float y=height+u*drift+(2*v-1)*width*Mathf.Sin(Mathf.PI*u);
                        return side?Side(direction,along,y,lift):Face(direction,along,y,lift);
                    },color,outward);
                }

                if(heavy)
                {
                    Strip(-.62f,.98f,.431f,-.04f,.081f,depth,Ink(0x30343C,27));
                    Strip(-.53f,.83f,.399f,-.035f,.029f,depth+.003f,Ink(0x111B26,23));
                    Strip(-.52f,.69f,.462f,-.039f,.013f,depth+.005f,Ink(0xB0A69A,84));
                }
                else
                {
                    Strip(-.67f,.88f,.496f,-.108f,.025f,depth+.007f,Ink(0x33414B,33));
                    Strip(-.57f,.73f,.488f,-.091f,.009f,depth+.008f,Ink(0xCED0C6,95));
                    Strip(-.42f,.70f,.459f,-.08f,.012f,depth+.006f,Ink(0x666B6F,51));
                    Strip(-.23f,.29f,.444f,.032f,.009f,depth+.006f,Ink(0xB2ACA3,66));
                }
                string panel=PanelName((ImpactPanel)(1<<index));
                return marks.Bake(panel+(heavy?" • ezilme izi":" • sürtünme izi"));
            }

            public Mesh MakeBrakeLights()
            {
                var lamps=new Geometry();
                RearLights(lamps,true);
                return lamps.Bake("Fren lambası");
            }

            // Corners of the front and rear fascias wrap onto the wings.
            float Wrap(float x, float z)
            {
                float u = Mathf.Abs(x) / .94f;
                return z - Mathf.Sign(z) * (Classic?.052f:.178f) * u * u * u * Smooth(T(1.81f, End, Mathf.Abs(z)));
            }

            V Deck(float x, float z, float lift = 0)
            {
                V p = s.Profile(z);
                float u = Mathf.Abs(x) / p.x;
                float lip = Retro ? .044f : .067f;
                float rise = Smooth(T(Low ? .39f : .62f, Retro ? .93f : .875f, u));
                float y = L(p.y - .018f * u * u, p.z + lip, rise) - lip * Sq(T(.87f, 1, u));
                return new V(x, y + lift, Wrap(x, z));
            }

            static float Tuck(float t)
            {
                return .048f * Sq(1 - t) + .013f * Bell((t - .29f) * 5) + .008f * Sq(T(.8f, 1, t));
            }

            V Side(int side, float z, float y, float offset = 0)
            {
                V p = s.Profile(z);
                float t = T(Floor, p.z, y);
                float x = p.x - Tuck(t) + .008f + offset;
                return new V(side * x, y, Wrap(x, z));
            }

            V Face(int end, float u, float y, float offset = 0)
            {
                V p = s.Profile(end * End);
                float x = u * (p.x - Tuck(T(Floor, p.z, y)) + .008f);
                return new V(x, y, Wrap(x, end * End) + end * offset);
            }

            float Opening(float z)
            {
                float d = Mathf.Min(Mathf.Abs(z - s.front), Mathf.Abs(z - s.rear));
                if (d > arch) return L(s.radius, Floor, T(arch, arch + .018f, d));
                return s.radius + Mathf.Sqrt(Mathf.Max(0, arch * arch - d * d));
            }

            void Skin()
            {
                var sections = new SortedSet<float>();
                foreach (var knot in s.stations) sections.Add(knot.z);
                int samples = fine ? 22 : 9;
                foreach (float hub in new[] { s.rear, s.front })
                {
                    sections.Add(hub - arch - .018f);
                    sections.Add(hub + arch + .018f);
                    for (int i = 0; i <= samples; i++)
                        sections.Add(hub + Mathf.Cos(Mathf.PI * i / samples) * arch);
                }
                int longitudinal = fine ? 28 : 6;
                for (int i = 1; i < longitudinal; i++)
                {
                    float z = L(-End, End, i / (float)longitudinal);
                    if (Opening(z) == Floor) sections.Add(z);
                }
                float[] zs = new float[sections.Count];
                sections.CopyTo(zs);
                float ZAt(float t) => zs[Mathf.RoundToInt(t * (zs.Length - 1))];
                g.Grid(fine ? 32 : 12, zs.Length - 1, (u,t) =>
                {
                    float z = ZAt(t);
                    return Deck((u * 2 - 1) * s.Profile(z).x, z);
                }, body, Y, (u,t) => Shade(body, 1 - .054f * Sq(u * 2 - 1)));
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    int side = dir;
                    g.Grid(zs.Length - 1, fine ? 9 : 3, (u,v) =>
                    {
                        float z = ZAt(u);
                        return Side(side, z, L(Opening(z), s.Profile(z).z, v));
                    }, body, side * X, (u,v) =>
                    {
                        float z = ZAt(u), high = s.Profile(z).z;
                        float q = T(Floor, high, L(Opening(z), high, v));
                        return Shade(body, .73f + .24f * q + .07f * Bell((q - .78f) * 7));
                    });
                    g.Grid(fine ? 32 : 12, fine ? 9 : 3, (u,v) =>
                    {
                        float w = 2 * u - 1, z = side * End;
                        float top = Deck(w * s.Profile(z).x, z).y;
                        return Face(side, w, L(Floor, top, v));
                    }, body, side * Z, (u,v) => Shade(body, .74f + .26f * v));
                }
                g.Box(new V(0, .169f, 0), X * .659f, Y * .041f, Z * 2.07f, Gap);
                // A recessed belly closes each wheel well without intersecting a steered tyre.
                for (int i = 0; i < zs.Length - 1; i++)
                {
                    float a = zs[i], b = zs[i + 1];
                    for (int side = -1; side <= 1; side += 2)
                    {
                        V p = Side(side, a, Opening(a)), q = Side(side, b, Opening(b));
                        V r = new V(.635f * side, q.y, q.z), t = new V(.635f * side, p.y, p.z);
                        g.Quad(p, q, r, t, Gap, -Y);
                        if (p.y > Floor || q.y > Floor)
                            g.Quad(t, r, new V(r.x, .145f, r.z), new V(t.x, .145f, t.z), Gap, side * X);
                    }
                }
            }

            void Arch(int side, float hub)
            {
                int n = fine ? 22 : 9;
                C flare = Hatch ? Carbon : body;
                V Lip(int i, float offset, float width)
                {
                    float a = Mathf.Clamp(i, 0, n) * Mathf.PI / n;
                    float z = hub + Mathf.Cos(a) * (arch + width);
                    float y = i < 0 || i > n ? Floor : s.radius + Mathf.Sin(a) * (arch + width);
                    return Side(side, z, y, offset);
                }
                g.Grid(n + 2, fine ? 3 : 1, (u,v) =>
                {
                    int i = Mathf.RoundToInt(u * (n + 2)) - 1;
                    return Lip(i, .005f + .008f * (1 - v * v), L(-.009f, Hatch ? .043f : .028f, v));
                }, flare, X * side, (u,v) => Shade(flare, .80f + .22f * v));
                if (!fine) return;
                for (int i = -1; i <= n; i++)
                {
                    V a = Lip(i, .013f, -.009f), b = Lip(i + 1, .013f, -.009f);
                    V radial = (a + b) * .5f - new V(0, s.radius, hub);
                    radial.x = 0;
                    g.Quad(a, b, b - X * (side * .043f), a - X * (side * .043f), Gap, -radial);
                    if (Hatch && (i % 4) == 0)
                    {
                        V centre = Lip(i, .015f, .013f);
                        g.Ring(centre, side * X, .007f, 0, 0, .003f, Steel, 6);
                    }
                }
                if (Hatch)
                    g.Box(new V(.808f * side, .178f, hub - arch - .023f), X * .105f, Y * .105f,
                          new V(0, .004f, .012f), Carbon);
            }

            // Cabin boundary curves meet exactly at all four corners.
            float RoofZ(float u, float t) => L(s.rail + .073f * u * u, s.header - .086f * u * u, t);

            V Roof(float u, float t, float lift = 0)
            {
                float d = Sq(t * 2 - 1);
                return new V(u * (s.ridge - .022f * d), s.roof - .036f * d - .047f * Sq(u * u) + lift, RoofZ(u,t));
            }

            V Screen(int end, float u, float v, float lift = 0)
            {
                float z = (end > 0 ? s.screen : s.tail) - end * (end < 0 && (Hatch||Wagon) ? .092f : .204f) * u * u;
                V start = Deck(u * (s.sill - .023f), z, -.012f);
                V p = V.Lerp(start, Roof(u, end > 0 ? 1 : 0), v);
                float curve = v * (1 - v);
                p.x += u * .06f * curve;
                p.y += .082f * curve + lift;
                p.z += end * (.092f * curve + lift);
                return p;
            }

            V Quarter(int side, float t, float v, float lift = 0)
            {
                float z = L(s.tail + (Hatch||Wagon ? .092f : .204f), s.screen - .204f, t);
                V start = Deck(side * (s.sill - .023f * Sq(t * 2 - 1)), z, -.012f);
                V p = V.Lerp(start, Roof(side, t), v);
                float curve = v * (1 - v);
                p.x += side * (.06f * curve + lift);
                p.y += .082f * curve;
                p.z += (t * 2 - 1) * .092f * curve;
                return p;
            }

            C Glass(float u, float v)
            {
                float sky = .12f + .69f * Smooth(T(.02f, 1.06f, v)) + .16f * Bell((v - .31f + u * .12f) * 7);
                return C.Lerp(Window, Horizon, sky);
            }

            void Cabin()
            {
                C roof = livery == 3 || (Hatch && livery == 2) ? Graphite : body;
                g.Grid(fine ? 22 : 8, fine ? 12 : 4, (u,t) => Roof(2 * u - 1, t), roof, Y);
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    int side = dir;
                    V up = side * Z + Y;
                    float start = side > 0 ? .046f : .067f;
                    float finish = side > 0 ? .941f : .917f;
                    // Coloured A and C pillars, rubber glass surround, and the blue pane.
                    float edge = side < 0 ? .886f : .932f;
                    g.Grid(fine ? 18 : 6, fine ? 10 : 4, (u,v) => Screen(side, 2 * u - 1, v), body, up);
                    g.Grid(fine ? 18 : 6, fine ? 10 : 4, (u,v) =>
                           Screen(side, L(-edge, edge, u), L(.011f, .976f, v), .006f), Gap, up);
                    g.Grid(fine ? 24 : 8, fine ? 14 : 5, (u,v) =>
                           Screen(side, (2 * u - 1) * (edge - .033f - .021f * Sq(v)), L(start, finish, v), .011f),
                           Window, up, Glass);
                    g.Grid(fine ? 22 : 7, fine ? 9 : 3, (t,v) => Quarter(side,t,v), body, side * X);
                    float back = Wagon ? .07f : Hatch ? .085f : Retro ? .138f : .18f;
                    float front = .947f;
                    float Back(float v) => back + (1 - v) * (Hatch||Wagon ? -.033f : -.096f);
                    g.Grid(fine ? 18 : 6, fine ? 9 : 4, (t,v) =>
                           Quarter(side, L(Back(v), front, t), L(.013f, .978f, v), .006f), Gap, side * X);
                    V Pane(float t, float v, float h)
                    {
                        return Quarter(side, L(Back(v) + .025f + .026f * Sq(v), front - .023f, t),
                                       L(.063f, .924f, v), h);
                    }
                    g.Grid(fine ? 21 : 7, fine ? 10 : 4, (t,v) => Pane(t,v,.011f),
                           Window, side * X, (t,v) => Glass(1-t,v));
                    float b = Wagon ? .61f : Sedan ? .52f : Hatch ? .483f : Retro ? .327f : .226f;
                    g.Grid(1, fine ? 7 : 2, (u,v) => Pane(L(b-.018f, b+.018f, u) + v*(Classic?.008f:.035f),v,.015f),
                           Low ? Carbon : Gap, side * X);
                    if(Wagon)
                        g.Grid(2,6,(u,v)=>Pane(L(.328f,.365f,u)+v*.028f,v,.016f),Gap,side*X);
                    g.Grid(fine ? 16 : 5, 1, (t,v) => Quarter(side, t, v * .042f, .012f),
                           Retro ? Chrome : Carbon, side * X);
                    if (!fine) continue;
                    g.Grid(18, 1, (t,v) => Roof(side * (.887f + v * .016f), t, .002f),
                           Shade(roof,.58f), Y);
                    g.Grid(2, 9, (u,v) => Pane(.54f + .115f * u + .23f * v, v, .014f), Horizon, side * X,
                        (u,v) => C.Lerp(Glass(.4f,v), Ink(0x78ADCA, 212), .12f));
                    if (!Low)
                        g.Grid(2, 9, (u,v) => Pane(.083f + .041f * u + .209f * v, v, .014f), Horizon, side * X,
                            (u,v) => C.Lerp(Glass(.8f,v), Ink(0x78ADCA, 220), .13f));
                }
                if (fine) Cockpit();
            }

            void Cockpit()
            {
                // Dark bucket seats set just behind the tinted glass. A small
                // rear-view mirror, dash brow, wipers and rear demister lines.
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int d = sign;
                    g.Grid(8, 5, (u,v) =>
                    {
                        float x = (u - .5f) * 2;
                        float h = L(.076f, .456f - .052f * Sq(Sq(x)), v);
                        return Screen(1, d * .461f + x * (.208f - .04f * v), h, .014f);
                    }, Window, Y + Z, (u,v) => C.Lerp(Ink(0x182B41, 212), Glass(u,v), .25f));
                    g.Grid(7, 1, (u,v) => Screen(1, d * .461f + (2*u-1)*.119f, .36f + v*.016f, .016f),
                           Ink(0x395061, 220), Y + Z);
                    g.Grid(8, 1, (u,v) => Screen(1, d * .395f + L(-.307f,.296f,u),
                           .064f + .051f * u + .017f * v, .021f), Carbon, Y + Z);
                }
                g.Grid(22, 1, (u,v) => Screen(1, L(-.869f,.869f,u), .05f + .111f*v, .018f), Window, Y+Z);
                // The wheel and mirror read as shapes beneath the glass, so
                // keep their reflectivity close to the surrounding windscreen.
                g.Grid(18, 1, (u,v) =>
                {
                    float a = u * Mathf.PI;
                    float r = .149f + .024f*v;
                    return Screen(1, -.462f + Mathf.Cos(a)*r, .129f + Mathf.Sin(a)*r, .019f);
                }, Ink(0x13243A, 221), Y+Z);
                C mirror = Ink(0x294B68, 221);
                g.Grid(8, 1, (u,v) =>
                {
                    float x = 2*u-1, h = .026f-.012f*Sq(Sq(x));
                    return Screen(1,x*.109f,.855f + (2*v-1)*h,.014f);
                },mirror,Y+Z);
                g.Grid(1, 1, (u,v) => Screen(1, L(-.012f,.012f,u), .878f + .068f*v, .014f), mirror,Y+Z);
                for (int i = 1; i <= 6; i++)
                    g.Grid(20, 1, (u,v) => Screen(-1,L(-.78f,.78f,u), .108f + .101f*i + .006f*v, .014f),
                           Ink(0x344E63, 207), Y-Z);
                if (Hatch)
                    g.Grid(8, 1, (u,v) => Screen(-1, .09f - .681f*u, .113f + .049f*u + .026f*v, .021f),
                           Carbon, Y-Z);
            }

            void SideStroke(int side, float a, float y, float b, float h, float width, C color, float lift = .004f)
            {
                float len = Mathf.Sqrt(Sq(b - a) + Sq(h - y));
                g.Grid(1 + Mathf.CeilToInt(len * 6), 1, (t,v) =>
                {
                    float q = (v - .5f) * width / len;
                    return Side(side, L(a,b,t) - q * (h - y), L(y,h,t) + q * (b - a), lift);
                }, color, X * side);
            }

            void Doors(int side)
            {
                if(Classic)
                {
                    SideStroke(side,Wagon?-1.89f:-1.63f,.517f,1.68f,.535f,Wagon?.026f:.045f,Carbon,.009f);
                    if(Wagon)SideStroke(side,-1.89f,.542f,1.68f,.559f,.011f,Steel,.01f);
                    foreach(float edge in new[]{-.94f,-.267f,.635f})
                    {
                        float lower=edge<-.8f?.44f:.24f;
                        SideStroke(side,edge,.86f,edge+.037f,lower,.01f,Gap);
                    }
                    SideStroke(side,-.895f,.242f,.672f,.241f,.011f,Gap);
                    foreach(float handle in new[]{-.79f,-.12f})
                        SideStroke(side,handle-.047f,.759f,handle+.088f,.759f,.024f,Graphite,.018f);
                    return;
                }
                V outside = X * side;
                float start = s.rear + arch + .026f, end = s.front - arch - .025f;
                g.Grid(fine ? 16 : 4, 2, (u,v) =>
                {
                    float z = L(start, end, u);
                    float tip = Hatch ? .015f : .085f * Sq(1 - u);
                    return Side(side, z, L(.117f,.228f + tip,v), .054f - .047f*v);
                }, Hatch ? Carbon : dark, outside);
                g.Grid(fine ? 16 : 4, 1, (u,v) =>
                           Side(side,L(start,end,u), .117f + v * .034f, .06f - v * .003f),
                           livery > 1 ? accent : Carbon, outside);
                if (Low)
                {
                    g.Grid(fine ? 8 : 2, 3, (u,v) =>
                    {
                        float z = L(-.844f + .092f * v, -.72f + .355f*v, u);
                        return Side(side,z,L(.259f + u*.052f,.691f - u*.091f,v),.01f);
                    }, Gap, outside);
                    g.Grid(fine ? 8 : 2, 1, (u,v) =>
                        Side(side,L(-.768f,-.341f,u), .694f - .089f*u + .022f*v, .019f), dark, outside);
                    if (fine)
                        for (int i = 0; i < 3; i++)
                            SideStroke(side,-.733f,.39f+i*.08f,-.605f+i*.049f,.401f+i*.071f,.014f,Graphite,.016f);
                }
                else if (Retro)
                {
                    g.Grid(fine ? 18 : 5, 1, (u,v) =>
                           Side(side, L(start,end,u), .423f + .031f*v, .006f), Carbon, outside);
                    if (fine)
                        SideStroke(side,start,.453f,end,.453f,.007f,Chrome,.009f);
                }
                if (!fine) return;
                C seam = C.Lerp(dark, Gap, .55f);
                float a = Low ? -.341f : Hatch ? -.246f : -.623f;
                float b = Low ? .749f : Hatch ? .747f : .578f;
                float bottom = Hatch ? .266f : .251f;
                SideStroke(side, b, s.Profile(b).z, b+.043f, .366f, .009f, seam);
                SideStroke(side, b+.043f,.366f,b-.022f,bottom,.009f,seam);
                SideStroke(side, b-.022f,bottom,a+.061f,bottom,.009f,seam);
                SideStroke(side, a+.061f,bottom,a,.418f,.009f,seam);
                SideStroke(side, a,.418f,a-.037f,s.Profile(a).z,.009f,seam);
                if (Hatch)
                {
                    SideStroke(side,-.817f,s.Profile(-.817f).z,-.793f,.493f,.01f,seam);
                    SideStroke(side,-.793f,.493f,-.673f,bottom,.01f,seam);
                    SideStroke(side,-.673f,bottom,a+.061f,bottom,.009f,seam);
                }
                foreach (float handle in Hatch ? new[] { a + .099f, -.689f } : new[] { a + .098f })
                {
                    float y = s.Profile(handle).z - .129f;
                    SideStroke(side,handle-.065f,y,handle+.093f,y,.035f,Gap,.014f);
                    SideStroke(side,handle-.056f,y+.006f,handle+.086f,y+.006f,.020f,
                               Retro ? Chrome : Shade(body,1.14f),.02f);
                }
                if (Retro)
                {
                    for (int i = 0; i < 3; i++)
                        SideStroke(side, .674f + .053f*i,.59f,.707f + .053f*i,.737f,.021f,Carbon,.009f);
                }
                SideStroke(side, s.front + .442f,.435f,s.front+.558f,.441f,.035f,Carbon);
                SideStroke(side, s.front + .449f,.435f,s.front+.55f,.441f,.018f,Sun,.008f);
                if (!Hatch)
                {
                    V circle = Side(side,-1.74f,.676f,.008f);
                    g.Ring(circle, outside, .082f, .074f, 0,.001f, seam, 20);
                }
            }

            void Mirror(int side)
            {
                float z = s.screen - (Low ? .439f : .378f);
                V root = Side(side, z + .048f, s.Profile(z).z + .012f, -.07f);
                if(Classic)
                {
                    V housing=new V(side*.854f,root.y+.077f,z);
                    g.Beam(root,housing,.047f,.032f,Carbon);
                    g.Box(housing,X*.076f,Y*.042f,Z*.055f,Carbon);
                    g.Box(housing-Z*.056f,X*.066f,Y*.034f,Z*.004f,Horizon);
                    return;
                }
                V centre = new V(.941f * side, root.y + (Hatch ? .147f : .116f), z);
                g.Beam(root, centre - Y*.017f, .051f,.039f, Carbon);
                C cap = livery == 3 ? accent : Hatch ? Carbon : body;
                V Dome(float u, float v, float radius, float depth)
                {
                    float a = Tau * u;
                    float x = Mathf.Cos(a) * radius;
                    float y = Mathf.Sin(a) * radius;
                    return centre + new V(side * .116f*x, .055f*y + .017f*x, -.038f*x + depth);
                }
                int n = fine ? 18 : 8;
                g.Grid(n, fine ? 6 : 2, (u,v) => Dome(u,v, Mathf.Cos(v * Mathf.PI * .5f), .104f * Mathf.Sin(v * Mathf.PI * .5f)),
                    cap, Z, (u,v) => Mathf.Sin(u * Tau) < -.29f ? Carbon : cap);
                g.Grid(n, 1, (u,v) => Dome(u,v,1-v*.166f,-v*.020f), Carbon, -Z);
                g.Grid(n, 1, (u,v) => Dome(u,v,.834f*(1-v),-.020f-v*.002f), Horizon, -Z,
                      (u,v) => C.Lerp(Horizon, Chrome, .42f + .3f * Mathf.Sin(u * Tau)));
            }

            void Bumper(int end)
            {
                C trim = livery > 1 ? accent : Retro ? Chrome : Graphite;
                for (int band = 0; band < 3; band++)
                {
                    float y0 = band == 0 ? .114f : band == 1 ? .155f : .174f;
                    float y1 = band == 0 ? .155f : band == 1 ? .174f : .212f;
                    float d0 = band == 0 ? .066f : band == 1 ? .064f : .045f;
                    float d1 = band == 0 ? .064f : band == 1 ? .045f : -.002f;
                    g.Grid(fine ? 28 : 10, 1, (u,v) => Face(end, (u*2-1) * L(1.045f,1f,T(.114f,.212f,L(y0,y1,v))),
                            L(y0,y1,v), L(d0,d1,v)), band == 1 ? trim : Carbon, end * Z);
                    for (int d = -1; d <= 1; d += 2)
                    {
                        V Edge(float t)
                        {
                            float y = L(y0,y1,t);
                            return Face(end, d * L(1.045f,1f,T(.114f,.212f,y)), y, L(d0,d1,t));
                        }
                        V EndCap(float u, float t)
                        {
                            float hub = end < 0 ? s.rear : s.front;
                            float z = L(end*(End-.124f), hub + end*(arch+.017f), u);
                            float y = L(y0,y1,t) + .008f*u;
                            return Side(d, z, y, .006f + .022f * (1-T(.114f,.212f,y)));
                        }
                        C lip = band == 1 ? trim : Carbon;
                        g.Quad(Edge(0),EndCap(0,0),EndCap(0,1),Edge(1),lip,d*X);
                        g.Grid(fine ? 5 : 2,1,EndCap,lip,d*X);
                    }
                }
                if (Retro)
                    g.Grid(fine ? 24 : 8, 2, (u,v) => Face(end, (u * 2 - 1) * 1.008f,.391f + .065f*v,.018f),
                           Carbon, end * Z);
            }

            // Grille, intake and lighting graphics follow the double-curved
            // bumper. The inner and outer ends may have independent tapers.
            void Bar(Geometry geo, int end, float left0, float right0, float y0,
                     float left1, float right1, float y1, float offset, C color, int rows = 1)
            {
                int cols = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(right0 - left0) * (fine ? 13 : 5)));
                geo.Grid(cols,rows,(u,v) => Face(end,L(L(left0,right0,u), L(left1,right1,u),v),
                         L(y0,y1,v), offset), color, end * Z);
            }

            void Headlight(int side)
            {
                V Panel(float u, float v, float raise)
                {
                    float inner = .419f + v*.322f, outer = .901f - v*.032f;
                    float z = L(2.054f - .075f*u, 1.787f - .187f*u, v);
                    return Deck(side * L(inner,outer,u) * s.Profile(z).x, z, raise);
                }
                g.Grid(fine ? 12 : 4, fine ? 10 : 3, (u,v) => Panel(u,v,.007f), Gap, Y);
                g.Grid(fine ? 9 : 3, fine ? 7 : 2, (u,v) =>
                       Panel(.073f + u*.835f,.097f + v*.837f,.013f), Graphite, Y);
                g.Grid(fine ? 12 : 4, 2, (u,v) => Panel(.038f + u*.904f,.053f + v*.173f,.018f), Ice, Y);
                g.Grid(1, fine ? 9 : 3, (u,v) => Panel(.826f + u*.116f,.182f + v*.773f,.019f), Ice, Y);
                if (!fine) return;
                for (int j = 0; j < 3; j++)
                {
                    float t = .322f + j * .185f;
                    g.Grid(5, 2, (u,v) => Panel(.169f + u*.53f,t + v*.116f,.018f), Chrome, Y);
                    g.Grid(3, 1, (u,v) => Panel(.236f + u*.392f,t + v*.066f,.021f), Ice, Y);
                }
            }

            void Nose()
            {
                if(Wagon){WagonFace(1);return;}
                if(Sedan){SedanFace(1);return;}
                if (Low)
                {
                    Bar(g,1,-.568f,.568f,.195f,-.414f,.414f,.439f,.009f,Gap,4);
                }
                else if (Retro)
                {
                    Bar(g,1,-.839f,.839f,.186f,-.749f,.749f,.342f,.009f,Gap,3);
                    Bar(g,1,-.983f,.983f,.485f,-.946f,.946f,.676f,.01f,Carbon,3);
                }
                else
                {
                    Bar(g,1,-.539f,.539f,.193f,-.667f,.667f,.443f,.009f,Gap,3);
                    Bar(g,1,-.667f,.667f,.443f,-.403f,.403f,.671f,.009f,Gap,3);
                    Bar(g,1,-.978f,.978f,.574f,-.922f,.922f,.70f,.013f,Carbon,3);
                }
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int d = sign;
                    if (Low)
                    {
                        Headlight(d);
                        Bar(g,1,d*.644f,d*.967f,.206f,d*.498f,d*.941f,.456f,.011f,Carbon,4);
                        Bar(g,1,d*.666f,d*.909f,.231f,d*.551f,d*.902f,.43f,.017f,Gap,3);
                        Bar(g,1,d*.512f,d*.915f,.469f,d*.539f,d*.905f,.505f,.013f,Ice);
                        if (fine)
                            for (int j = 0; j < 3; j++)
                                Bar(g,1,d*(.668f - .027f*j),d*.893f,.255f + j*.055f,
                                    d*(.661f - .027f*j),d*.893f,.267f + j*.055f,.024f,Steel);
                    }
                    else if (Retro)
                    {
                        for (int j = 0; j < 2; j++)
                        {
                            float u = d * (.547f + .221f*j);
                            V p = Face(1,u,.579f,.032f);
                            V n = (Z + d * X * (.137f + .134f*j)).normalized;
                            int count = fine ? 24 : 10;
                            g.Ring(p,n,.094f,.079f,-.02f,.004f,Chrome,count);
                            g.Ring(p,n,.079f,.068f,.004f,.003f,Graphite,count);
                            g.Ring(p,n,.068f,0,.004f,.024f,j == 0 ? Ink(0xFFF0CA,255) : Ice,count);
                        }
                    }
                    else
                    {
                        Bar(g,1,d*.64f,d*.939f,.215f,d*.751f,d*.973f,.447f,.013f,Carbon,3);
                        Bar(g,1,d*.495f,d*.93f,.59f,d*.423f,d*.894f,.682f,.02f,Horizon,2);
                        Bar(g,1,d*.505f,d*.896f,.613f,d*.474f,d*.895f,.651f,.024f,Ice);
                        Bar(g,1,d*.473f,d*.511f,.59f,d*.4f,d*.456f,.68f,.023f,Ice);
                        V p = Face(1,.803f*d,.323f,.032f);
                        V n = (d*.32f*X + Z).normalized;
                        g.Ring(p,n,.083f,.064f,-.024f,.005f,Graphite,fine ? 22 : 10);
                        g.Ring(p,n,.064f,0,.005f,.016f,Sun,fine ? 22 : 10);
                    }
                    if (fine && !Hatch)
                    {
                        g.Grid(1, 20, (u,t) =>
                        {
                            float z = L(s.screen-.11f, Low ? 1.962f : 2.078f, t);
                            float x = L(Low ? .549f : .597f, Low ? .316f : .563f, t);
                            return Deck(d * (x + .006f*u), z, .003f);
                        }, dark, Y);
                    }
                }
                if (fine)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float y = Retro ? .515f + .041f*i : Hatch ? .242f + .06f*i : .222f + .051f*i;
                        float u = Retro ? .397f : Hatch ? .534f + i*.023f : .517f - i*.029f;
                        Bar(g,1,-u,u,y,-u,u,y+.009f,.017f,Graphite);
                    }
                    V p = Deck(0,2.01f,.008f);
                    Emblem(p, X, new V(0,.44f,-1).normalized, Y, .055f);
                }
                NumberPlate(1, Retro ? .31f : .32f);
            }

            void TailPanel()
            {
                if(Wagon){WagonFace(-1);return;}
                if(Sedan){SedanFace(-1);return;}
                Bar(g,-1,-.978f,.978f,.18f,-.871f,.871f,.327f,.013f,Carbon,3);
                Bar(g,-1,-.594f,.594f,.178f,-.449f,.449f,.265f,.022f,Gap,2);
                if (Low)
                    Bar(g,-1,-.927f,.927f,.597f,-.991f,.991f,.788f,.012f,Carbon,4);
                else if (Retro)
                    Bar(g,-1,-.971f,.971f,.558f,-.969f,.969f,.815f,.016f,Gap,3);
                else
                    Bar(g,-1,-.947f,.947f,.663f,-.991f,.991f,.798f,.012f,Graphite,3);

                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int d = sign;
                    if (Low)
                    {
                        Bar(g,-1,d*.509f,d*.919f,.354f,d*.445f,d*.893f,.546f,.011f,Gap,3);
                        if (fine)
                            for (int i = 0; i < 5; i++)
                                Bar(g,-1,d*(.473f+i*.084f),d*(.502f+i*.084f),.51f,
                                    d*(.533f+i*.084f),d*(.563f+i*.084f),.379f,.021f,Graphite);
                    }
                    else if (Hatch)
                    {
                        Bar(g,-1,d*.673f,d*.981f,.611f,d*.731f,d*.962f,.904f,.015f,Carbon,4);
                        if (fine)
                        {
                            SideStroke(d,-2.081f,.726f,-1.858f,.803f,.11f,Carbon,.011f);
                            SideStroke(d,-2.08f,.749f,-1.86f,.822f,.042f,Tail,.02f);
                        }
                    }
                    if (!Retro || d < 0)
                    {
                        int pipes = Low || Retro ? 2 : 1;
                        for (int i = 0; i < pipes; i++)
                        {
                            float x = Retro ? .622f + .165f*i : .681f + .163f*i;
                            float r = Hatch ? .093f : .069f;
                            var p = Face(-1, x*d, .25f, .048f);
                            V n = (d*.107f*X - Z).normalized;
                            int count = fine ? 22 : 9;
                            g.Ring(p,n,r,r,-.083f,.016f,Steel,count);
                            g.Ring(p,n,r,r*.805f,.016f,.016f,Chrome,count);
                            g.Ring(p,n,r*.805f,0,.016f,-.019f,Gap,count);
                        }
                    }
                    if (fine)
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            float x = d*(.093f+i*.141f);
                            g.Box(new V(x,.167f,-2.028f),X*.012f,Y*.064f,new V(0,.027f,-.157f),Graphite);
                        }
                        Bar(g,-1,d*.713f,d*.89f,.355f,d*.728f,d*.899f,.38f,.029f,Tail);
                    }
                }
                RearLights(g,false);
                ReverseLights(g,false);
                if (fine)
                {
                    float y = Low ? .648f : Retro ? .689f : .826f;
                    Emblem(new V(0,y,-End-.028f),X,Y,-Z,.063f);
                }
                NumberPlate(-1, Hatch ? .547f : .462f);
            }

            void SedanFace(int end)
            {
                float lower=end>0?.57f:.637f,upper=lower+.155f;
                Bar(g,end,-.977f,.977f,.306f,-.99f,.99f,.46f,.063f,Carbon,3);
                Bar(g,end,-.976f,.976f,.431f,-.977f,.977f,.451f,.067f,Graphite);
                Bar(g,end,-.962f,.962f,lower,-.978f,.978f,upper,.02f,Gap,3);
                if(end>0)
                {
                    for(int i=0;i<4;i++)
                    {
                        float height=lower+.029f+.029f*i;
                        Bar(g,end,-.463f,.463f,height,-.463f,.463f,height+.007f,.029f,Graphite);
                    }
                    for(int side=-1;side<=1;side+=2)
                    {
                        Bar(g,end,side*.497f,side*.865f,lower+.023f,side*.497f,side*.865f,upper-.024f,.031f,Steel);
                        Bar(g,end,side*.524f,side*.839f,lower+.039f,side*.524f,side*.839f,upper-.041f,.036f,Ink(0xFFEBD0,228),2);
                    }
                }
                else
                {
                    RearLights(g,false);
                    ReverseLights(g,false);
                }
                NumberPlate(end,.392f);
            }

            void WagonFace(int end)
            {
                Bar(g,end,-.965f,.965f,.302f,-.98f,.98f,.434f,.065f,Graphite,3);
                Bar(g,end,-.956f,.956f,.415f,-.967f,.967f,.44f,.066f,Carbon);
                if(end>0)
                {
                    Bar(g,end,-.93f,.93f,.547f,-.934f,.934f,.749f,.019f,Carbon);
                    for(int i=0;i<4;i++)
                    {
                        float y=.574f+i*.041f;
                        Bar(g,end,-.5f,.5f,y,-.5f,.5f,y+.012f,.032f,i==3?Steel:Graphite);
                    }
                    for(int side=-1;side<=1;side+=2)
                    {
                        Bar(g,end,side*.54f,side*.901f,.577f,side*.54f,side*.901f,.724f,.035f,Steel);
                        Bar(g,end,side*.564f,side*.884f,.602f,side*.564f,side*.884f,.705f,.042f,Ink(0xFFF2D6,218),2);
                    }
                    Emblem(new V(0,.657f,End+.041f),X,Y,Z,.031f);
                }
                else
                {
                    Bar(g,end,-.94f,.94f,.525f,-.94f,.94f,.796f,.024f,Graphite);
                    Bar(g,end,-.659f,.659f,.558f,-.659f,.659f,.732f,.029f,body);
                    Bar(g,end,-.21f,.21f,.711f,-.21f,.21f,.741f,.041f,Carbon);
                    RearLights(g,false);
                    ReverseLights(g,false);
                    if(fine)g.Beam(Screen(-1,-.04f,.11f,.015f),Screen(-1,.55f,.29f,.016f),.021f,.017f,Gap);
                }
                NumberPlate(end,end>0?.381f:.612f);
            }

            void RearLights(Geometry target, bool lit)
            {
                C lens = lit ? Hot : Tail;
                C shine = lit ? Ink(0xFF9771, 255) : Ink(0xFF5360, 171);
                float push = lit ? .01f : 0;
                if(Wagon)
                {
                    for(int side=-1;side<=1;side+=2)
                    {
                        Bar(target,-1,side*.719f,side*.901f,.563f,side*.719f,side*.901f,.679f,.035f+push,lens);
                        Bar(target,-1,side*.751f,side*.875f,.615f,side*.751f,side*.875f,.651f,.039f+push,shine);
                    }
                    return;
                }
                if(Sedan)
                {
                    for(int side=-1;side<=1;side+=2)
                    {
                        Bar(target,-1,side*.565f,side*.859f,.668f,side*.565f,side*.859f,.761f,.039f+push,lens);
                        Bar(target,-1,side*.588f,side*.839f,.726f,side*.588f,side*.839f,.741f,.043f+push,shine);
                    }
                    return;
                }
                if (Low)
                {
                    Bar(target,-1,-.931f,.931f,.706f,-.946f,.946f,.75f,.021f+push,lens);
                    Bar(target,-1,-.94f,.94f,.732f,-.944f,.944f,.747f,.025f+push,shine);
                }
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int d = sign;
                    if (Retro)
                    {
                        for (int j = 0; j < 2; j++)
                        {
                            float u = .514f + j*.262f;
                            V centre = Face(-1,d*u,.687f,.045f + push);
                            V n = (X*(d*(.125f+.159f*j))-Z).normalized;
                            int count = fine ? 28 : 12;
                            if (!lit)
                                target.Ring(centre,n,.114f,.101f,-.03f,.002f,Steel,count);
                            target.Ring(centre,n,.101f,.082f,.002f,.01f,lens,count);
                            target.Ring(centre,n,.082f,.057f,.01f,.012f,shine,count);
                            target.Ring(centre,n,.057f,0,.012f,.008f,lit ? lens : Ink(0x922136,198),count);
                        }
                    }
                    else if (Hatch)
                    {
                        Bar(target,-1,d*.315f,d*.907f,.706f,d*.367f,d*.933f,.765f,.024f+push,lens);
                        Bar(target,-1,d*.899f,d*.744f,.656f,d*.93f,d*.819f,.873f,.027f+push,lens,3);
                        Bar(target,-1,d*.362f,d*.864f,.737f,d*.379f,d*.885f,.76f,.031f+push,shine);
                        Bar(target,-1,d*.81f,d*.885f,.801f,d*.842f,d*.91f,.865f,.035f+push,shine);
                    }
                    else
                    {
                        Bar(target,-1,d*.818f,d*.891f,.627f,d*.856f,d*.943f,.726f,.029f+push,lens);
                        Bar(target,-1,d*.391f,d*.891f,.627f,d*.358f,d*.901f,.66f,.034f+push,lens);
                        if (fine)
                            for (int i = 0; i < 6; i++)
                                Bar(target,-1,d*(.41f+i*.064f),d*(.454f+i*.064f),.638f,
                                    d*(.429f+i*.064f),d*(.469f+i*.064f),.653f,.038f+push,shine);
                    }
                }
                if (fine)
                    target.Grid(12,1,(u,v) => Screen(-1,L(-.341f,.341f,u), .921f+v*.041f,.015f+push),
                                lit ? Hot : Ink(0x8F233D, 138),Y-Z);
            }

            void ReverseLights(Geometry target, bool lit)
            {
                C color = lit ? Ice : Steel;
                if(Wagon)
                {
                    for(int side=-1;side<=1;side+=2)
                        Bar(target,-1,side*.732f,side*.892f,.528f,side*.732f,side*.892f,.554f,lit?.048f:.037f,color);
                    return;
                }
                float y = Sedan ? .692f : Hatch ? .687f : Retro ? .645f : .628f;
                for (int sign = -1; sign <= 1; sign += 2)
                    Bar(target,-1,sign*.186f,sign*.321f,y,sign*.202f,sign*.338f,
                        y+.045f,lit ? .041f : .032f,color);
            }

            void IndicatorLenses(Geometry target,int side,bool lit)
            {
                C amber=lit?Ink(0xFFAA28,255):Ink(0x995018,119);
                if(Wagon)
                {
                    float depth=lit?.056f:.044f;
                    Bar(target,1,side*.62f,side*.89f,.495f,side*.62f,side*.89f,.544f,depth,amber);
                    Bar(target,-1,side*.721f,side*.903f,.688f,side*.721f,side*.903f,.753f,depth,amber);
                    return;
                }
                if(Sedan)
                {
                    float depth=lit?.052f:.041f;
                    Bar(target,1,side*.876f,side*.967f,.604f,side*.876f,side*.967f,.692f,depth,amber);
                    Bar(target,-1,side*.872f,side*.961f,.668f,side*.872f,side*.961f,.761f,depth,amber);
                    return;
                }
                float front=Low?.406f:Retro?.317f:.426f;
                float rear=Low?.764f:Retro?.484f:.557f;
                float inside=Retro?.685f:.76f;
                float offset=lit?.054f:.046f;
                Bar(target,1,side*inside,side*.936f,front,side*(inside+.008f),side*.925f,front+.044f,offset,amber);
                Bar(target,-1,side*.697f,side*.906f,rear,side*.709f,side*.897f,rear+.032f,offset,amber);
            }

            void Emblem(V centre, V right, V up, V normal, float unit)
            {
                V x = right * unit, y = up * unit * .69f;
                g.Quad(centre-x,centre+y,centre+x,centre-y,Chrome,normal);
                centre += normal * .002f;
                for (int i = -1; i <= 1; i+=2)
                    g.Quad(centre,centre+x*(i*.63f),centre+x*(i*.352f)-y*.301f,
                           centre-y*.633f,Graphite,normal);
            }

            // Compact 3x5 signwriter's alphabet for the two Turkish plates.
            static int Letters(char c)
            {
                switch (c)
                {
                    case '0': return 0x75557;
                    case '2': return 0x71747;
                    case '3': return 0x71717;
                    case '4': return 0x55711;
                    case '5': return 0x74717;
                    case '6': return 0x74757;
                    case '8': return 0x75757;
                    case 'K': return 0x55655;
                    case 'P': return 0x75744;
                    case 'T': return 0x72222;
                    case 'R': return 0x75655;
                    default: return 0;
                }
            }

            void NumberPlate(int end, float y)
            {
                V centre = new V(0, y, end * (End + (Classic?.078f:.046f)));
                V right = -end * X;
                V normal = end * Z;
                void Rect(float x, float h, float w, float height, float depth, C c)
                {
                    V p = centre + right*x + Y*h + normal*depth;
                    V a = right * (w*.5f), b = Y*(height*.5f);
                    g.Quad(p-a-b,p+a-b,p+a+b,p-a+b,c,normal);
                }
                if (fine) g.Box(centre-normal*.018f, X*.276f,Y*.069f,Z*.018f,Gap);
                Rect(0,0,.52f,.111f,.002f,Pearl);
                Rect(-.234f,0,.048f,.111f,.004f,Ink(0x165DB4,101));
                if (!fine)
                {
                    Rect(0,0,.34f,.032f,.007f,Steel);
                    return;
                }
                void Letter(char symbol, float x, float h, float w, float height, C color)
                {
                    int glyph = Letters(symbol);
                    for (int row = 0; row < 5; row++)
                    {
                        int bits = (glyph >> ((4 - row) * 4)) & 7;
                        if (bits == 7) Rect(x,h+(2-row)*height,3*w,height,.006f,color);
                        else
                            for (int col = 0; col < 3; col++)
                                if ((bits & (4 >> col)) != 0)
                                    Rect(x+(col-1)*w,h+(2-row)*height,w,height,.006f,color);
                    }
                }
                Letter('T',-.244f,-.022f,.005f,.004f,Pearl);
                Letter('R',-.224f,-.022f,.005f,.004f,Pearl);
                string text = Wagon ? "35KP012" : Sedan ? "35KP131" : Low ? "35KP035" : Retro ? "35KP086" : "35KP242";
                for (int i = 0; i < text.Length; i++)
                {
                    float x = -.159f + i*.054f + (i>=2 ? .019f : 0) + (i>=4 ? .019f : 0);
                    Letter(text[i],x,0,.012f,.014f,Gap);
                }
            }

            void Aero()
            {
                if(Wagon)
                {
                    for(int side=-1;side<=1;side+=2)
                    {
                        var rear=Roof(side*.77f,.105f);
                        var front=Roof(side*.77f,.719f);
                        g.Beam(rear,rear+Y*.078f,.059f,.045f,Carbon);
                        g.Beam(front,front+Y*.078f,.059f,.045f,Carbon);
                        g.Beam(rear+Y*.078f,front+Y*.078f,.037f,.03f,Graphite);
                    }
                    return;
                }
                if(Sedan)return;
                if (Low)
                {
                    // Rear engine cover with exposed bridge and floating vanes.
                    g.Grid(fine ? 14 : 6, fine ? 9 : 3, (u,v) =>
                          Deck((2*u-1)*L(.514f,.63f,v), L(-1.965f,-1.383f,v),.006f), Carbon,Y);
                    for (int i = 0; i < 5; i++)
                    {
                        float z = -1.891f + .095f*i;
                        float width = .514f + i*.017f;
                        g.Grid(fine ? 16 : 6, 2, (u,v) =>
                                 Deck((2*u-1)*width,z+v*.044f,.021f-.009f*v),
                               i==0 ? Graphite : Steel,Y);
                    }
                    g.Grid(fine ? 28 : 10,3,(u,v) =>
                    {
                        float x = 2*u-1;
                        return Deck(x*.829f,L(-End,-1.997f,v),.012f+.037f*Sq(1-v)+.019f*Sq(x));
                    },body,Y);
                    g.Grid(fine ? 28 : 10,1,(u,v) =>
                    {
                        float x = 2*u-1;
                        return Deck(x*.829f,-End, L(-.01f,.049f+.019f*Sq(x),v));
                    },dark,-Z);
                    for (int side = -1; side <= 1; side += 2)
                        g.Grid(4, 1, (u,v) => Deck(side*.829f,L(-End,-1.997f,u),
                            L(-.006f,.031f+.037f*Sq(1-u),v)),body,side*X);
                    g.Grid(fine ? 28 : 10,1,(u,v) =>
                    {
                        float x = 2*u-1;
                        return Deck(x*.829f,-1.997f, L(-.006f,.012f+.019f*x*x,v));
                    },body,Z);
                    if (fine)
                    {
                        for (int d = -1; d <= 1; d+=2)
                        {
                            for (int i = 0; i < 3; i++)
                            {
                                float z = -1.65f + i*.097f;
                                g.Grid(5,1,(u,v) => Deck(d*L(.647f,.816f,u),z+u*.064f+v*.037f,.004f),Graphite,Y);
                            }
                        }
                    }
                    return;
                }
                float y0 = Retro ? .894f : 1.417f;
                float y1 = Retro ? 1.111f : 1.564f;
                float z0 = Retro ? -1.833f : -1.524f;
                float z1 = Retro ? -1.934f : -1.807f;
                float width1 = Retro ? .884f : .738f;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float x = sign * (Retro ? .512f : .547f);
                    g.Beam(new V(x,y0,z0),new V(x,y1,z1),.055f,.111f,Carbon);
                    if (Retro)
                        g.Box(new V(sign*.861f,y1,-1.933f), X*.021f,Y*.074f,new V(0,-.019f,.148f),body);
                }
                C wing = Retro ? body : Carbon;
                int count = fine ? 18 : 6;
                V Spoiler(float u, float v, float h)
                {
                    float x = 2 * u - 1;
                    return new V(width1*x, y1+.029f*x*x+h-.031f*v, z1+(v-.5f)*(Retro ? .214f : .362f)+.057f*x*x);
                }
                g.Grid(count,2,(u,v) => Spoiler(u,v,.032f),wing,Y);
                g.Grid(count,2,(u,v) => Spoiler(u,v,-.019f),Carbon,-Y);
                g.Grid(count,1,(u,v) => Spoiler(u,0,L(-.019f,.032f,v)),wing,-Z);
                g.Grid(count,1,(u,v) => Spoiler(u,1,L(-.019f,.032f,v)),wing,Z);
                for (int d = 0; d < 2; d++)
                    g.Grid(1,1,(u,v) => Spoiler(d,u,L(-.019f,.032f,v)),wing,(2*d-1)*X);
                if (Retro)
                {
                    for (int d = -1; d <= 1; d+=2)
                        for (int i = 0; i < 4; i++)
                            g.Grid(fine ? 6 : 2, 1, (u,v) => Deck(d*L(.293f,.478f,u),
                                    .913f+.061f*i + v*.031f,.006f),Carbon,Y);
                }
                else
                {
                    g.Grid(fine ? 12 : 6,5,(u,v) =>
                    {
                        float q = 2*u-1;
                        return Deck(q*L(.413f,.367f,v),L(1.067f,1.588f,v),.012f+.07f*v*(1-Sq(Sq(q))));
                    }, body,Y);
                    g.Grid(fine ? 12 : 6,1,(u,v) =>
                    {
                        float q = 2*u-1;
                        return Deck(q*.367f,1.588f,.007f+v*(.005f+.07f*(1-Sq(Sq(q)))));
                    },Carbon,Z);
                    if (fine) g.Beam(Roof(0,.185f),Roof(0,.185f)+new V(0,.143f,-.131f),.019f,.018f,Carbon);
                }
            }

            void LongStripe(float a, float b, float slant, C color)
            {
                float Lane(float u, float z) => L(a,b,u) + slant*z;
                void HoodBand(float start, float end, bool onScoop)
                {
                    int rows = Mathf.CeilToInt((end-start)*(fine ? 14 : 5));
                    g.Grid(4, rows, (u,v) =>
                    {
                        float z = L(start,end,v), x = Lane(u,z);
                        float q = x / L(.413f,.367f,v);
                        float h = onScoop ? .012f + .07f * v * (1 - Sq(Sq(q))) : 0;
                        return Deck(x,z,.005f+h);
                    },color,Y);
                }
                if (!Hatch) HoodBand(s.screen - .113f, End, false);
                else
                {
                    HoodBand(s.screen - .113f,1.067f,false);
                    HoodBand(1.067f,1.588f,true);
                    HoodBand(1.588f,End,false);
                }
                g.Grid(3, fine ? 14 : 4, (u,v) =>
                           Roof(Lane(u,RoofZ(0,v)) / s.ridge,v,.004f),color,Y);
                if (!Hatch)
                    g.Grid(3, fine ? 10 : 4, (u,v) =>
                    {
                        float z = L(-End,Low ? -1.997f : s.tail+.095f,v);
                        float lip = Low ? .014f + .037f*Sq(1-v) + .019f*Sq(Lane(u,z)/.829f) : 0;
                        return Deck(Lane(u,z),z,.005f+lip);
                    },color,Y);
            }

            void RaceNumber(Surface face, V normal)
            {
                int count = fine ? 36 : 12;
                for (int i = 0; i < count; i++)
                {
                    float a = Tau*i/count;
                    float b = Tau*(i+1)/count;
                    V P(float t,float r) => face(Mathf.Cos(t)*r,Mathf.Sin(t)*r);
                    g.Quad(P(a,1),P(a,.913f),P(b,.913f),P(b,1),Carbon,normal);
                    for (int j = 0; j < 3; j++)
                    {
                        float r0 = .913f*j/3, r1 = .913f*(j+1)/3;
                        g.Quad(P(a,r0),P(a,r1),P(b,r1),P(b,r0),Pearl,normal);
                    }
                }
                // Slanted competition numbers.
                for (int i = 0; i < 2; i++)
                {
                    int digit = Letters(i == 0 ? '3' : '5');
                    for (int row = 0; row < 5; row++)
                        for (int col = 0; col < 3; col++)
                        {
                            if ((digit & (1 << ((4-row)*4 + 2-col))) == 0) continue;
                            g.Grid(1,1,(u,v) =>
                            {
                                float y = (2 - row + v - .5f)*.204f;
                                float x = (2*i-1)*.32f + (col-1.5f+u)*.165f + y*.192f;
                                return face(x,y)+normal*.006f;
                            }, Carbon, normal);
                        }
                }
            }

            void Graphics()
            {
                if (livery == 0) return;
                if (livery == 1)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        LongStripe(side*.034f,side*.21f,0,stripe);
                        LongStripe(side*.235f,side*.254f,0,accent);
                        SideStroke(side,-.776f,.318f,.79f,.318f,.042f,stripe,.019f);
                    }
                    return;
                }
                if (livery == 2)
                {
                    LongStripe(-.403f,-.192f,.019f,stripe);
                    LongStripe(-.171f,-.113f,.019f,accent);
                    RaceNumber((x,y) => Roof(.103f+x*.591f, .5f+y*(.341f/(s.header-s.rail)),.014f),Y);
                }
                else
                {
                    // A segmented sunset reflected in alternating bands of sea
                    // and foam. Both doors echo the graphic on the roof.
                    for (int i = 0; i < 6; i++)
                    {
                        int row = i;
                        g.Grid(fine ? 14 : 6, fine ? 5 : 2, (u,v) =>
                        {
                            float y = -1 + (row + v*.837f)/3;
                            float x = (u*2-1)*Mathf.Sqrt(Mathf.Max(0,1-y*y));
                            return Roof(.592f*x,(y*.334f)/(s.header-s.rail)+.526f,.007f);
                        }, C.Lerp(Coral,Sun,row*.2f),Y);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        int row = i;
                        g.Grid(fine ? 28 : 10, 2, (u,v) =>
                        {
                            float z = -.271f + row*.081f + v*.054f + .027f*Mathf.Sin(12*u+row*.73f);
                            return Roof((2*u-1)*(.787f-row*.049f),.5f+z/(s.header-s.rail),.013f);
                        },i==2 ? Pearl : i==0 ? Horizon : Tide,Y);
                    }
                    for (int j = 0; j < 3; j++)
                    {
                        float shift = j * .094f;
                        g.Grid(fine ? 12 : 4,2,(u,v) =>
                        {
                            float z = L(Hatch ? 1.614f : 1.289f,2.041f,u);
                            float x = L(.42f,-.407f,u)+shift+.066f*v;
                            return Deck(x,z,.009f);
                        },j==0 ? Coral : j==1 ? Pearl : Tide,Y);
                    }
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        int row = j;
                        g.Grid(fine ? 24 : 7, 2, (u,v) =>
                        {
                            float z = L(-.807f,.812f,u);
                            float wave = livery == 2 ? .29f*Sq(1-u) : .051f*Mathf.Sin(8.2f*u+.31f*row)+.11f*(1-u);
                            float y = .263f + wave + row*.067f + v*.056f;
                            return Side(side,z,y,.022f);
                        }, livery==2 ? (j==1 ? accent : stripe) : (j==0 ? Tide : j==1 ? Pearl : Coral),side*X);
                    }
                    if (livery == 2)
                        RaceNumber((x,y) => Side(side, .204f + x*.207f*side, .477f+y*.207f,.031f),side*X);
                }
            }

            void Caliper(Geometry target)
            {
                C enamel = Retro ? Sun : Coral;
                target.Grid(10, 1, (u,v) =>
                {
                    float angle = L(-.53f,.53f,u);
                    float r = L(.126f,.202f,v);
                    return new V(.066f,r*Mathf.Sin(angle),-r*Mathf.Cos(angle));
                },enamel,X);
                target.Box(new V(.04f,0,-.158f), X*.023f,Y*.073f,Z*.034f,Shade(enamel,.8f));
                target.Box(new V(.067f,0,-.163f),X*.002f,Y*.032f,Z*.007f,Pearl);
            }

            // Wheel local axis +X faces out. The left wheel is turned through
            // 180 degrees before rolling, so both tyres move with road travel.
            void Wheel(Geometry target)
            {
                int n = fine ? 44 : 12;
                float r = s.radius, edge = Classic ? .177f : Low ? .254f : Retro ? .232f : .224f;
                float outer = Low ? .135f : .126f;
                C lip = Retro ? Chrome : Hatch ? Pearl : Steel;
                C alloy = Retro ? Ink(0xCDA55B, 177) : Hatch ? Pearl : Ink(0xA9C0CD,195);
                void Ring(float a,float b,float x,float y,C c,bool inv = false) =>
                    target.Ring(default,X,a,b,x,y,c,n,inv);

                Ring(r,r,-.096f,.096f,Tyre);
                Ring(r,r-.023f,.096f,outer,Tyre);
                Ring(r-.023f,edge,outer,outer,Tyre);
                Ring(edge,edge-.019f,outer,outer+.001f,lip);
                if(Classic)
                {
                    Ring(r,r-.023f,-.096f,-outer,Tyre,true);
                    Ring(r-.023f,0,-outer,-outer,Gap,true);
                    Ring(edge-.019f,.061f,outer+.002f,outer+.015f,Steel);
                    Ring(.061f,0,outer+.016f,outer+.016f,Wagon?Chrome:Carbon);
                    int holes=Wagon?6:8;
                    for(int i=0;i<holes;i++)
                    {
                        float angle=i*Tau/holes;
                        V hole=new V(0,.127f*Mathf.Sin(angle),.127f*Mathf.Cos(angle));
                        target.Ring(hole,X,Wagon?.017f:.012f,0,outer+.014f,outer+.014f,Gap,8);
                    }
                    return;
                }
                if (!fine)
                {
                    Ring(edge-.019f,0,outer-.006f,outer-.006f,Graphite);
                    for (int i = 0; i < 5; i++)
                    {
                        float angle = i*Tau/5;
                        V ray = new V(0,Mathf.Sin(angle),Mathf.Cos(angle));
                        V across = V.Cross(ray,X);
                        V p = X*outer + ray*.043f, q = X*outer+ray*(edge-.012f);
                        target.Quad(p-across*.022f,p+across*.022f,q+across*.038f,q-across*.038f,lip,X);
                    }
                    Ring(.057f,0,outer+.003f,outer+.004f,Steel);
                    return;
                }
                Ring(r,r-.023f,-.096f,-outer,Tyre,true);
                Ring(r-.023f,0,-outer,-outer,Gap,true);
                Ring(r-.029f,r-.035f,outer+.001f,outer+.002f,Carbon);
                Ring(edge+.009f,edge+.005f,outer+.002f,outer+.001f,Gap);
                Ring(edge-.019f,edge-.019f,-.084f,outer,Graphite,true);
                Ring(edge-.019f,0,-.084f,-.084f,Gap);
                Ring(.203f,.203f,.023f,.043f,Graphite);
                Ring(.203f,.117f,.043f,.043f,Steel);
                Ring(.117f,0,.043f,.045f,Graphite);
                for (int i = 0; i < 22; i++)
                {
                    float a = i * Tau / 22;
                    V ray = new V(0,Mathf.Sin(a),Mathf.Cos(a));
                    target.Ring(ray*.175f,X,.008f,0,.044f,.044f,Graphite,6);
                }
                for (int row = -1; row <= 1; row++)
                {
                    float x = row * .064f;
                    Ring(r+.001f,r+.001f,x-.005f,x+.005f,Gap);
                }
                for (int i = 0; i < 38; i++)
                {
                    float angle = Tau * i / 38;
                    for (int d = -1; d <= 1; d+=2)
                    {
                        V P(float u, float v)
                        {
                            float a = angle+.097f*u+.018f*v;
                            return new V(d*L(.034f,.101f,u), Mathf.Sin(a)*(r+.001f), Mathf.Cos(a)*(r+.001f));
                        }
                        target.Quad(P(0,0),P(0,1),P(1,1),P(1,0),Gap,P(0,0));
                    }
                }
                int spokes = Low ? 5 : Retro ? 8 : 6;
                for (int i = 0; i < spokes; i++)
                {
                    float angle = Tau * i / spokes;
                    V ray = new V(0,Mathf.Sin(angle),Mathf.Cos(angle));
                    V across = V.Cross(ray,X);
                    // Tapered split spokes, recessed centre and milled top facet.
                    int forks = Hatch ? 1 : 2;
                    for (int j = 0; j < forks; j++)
                    {
                        float spread = forks == 1 ? 0 : (j == 0 ? -1 : 1);
                        V p = X*(outer-.021f) + ray*.046f + across*spread*.009f;
                        V q = X*(outer+.001f) + ray*(edge-.009f) + across*(Low ? spread*.061f+.031f : spread*.036f);
                        V inner = across*(Hatch ? .027f : .011f);
                        V tip = across*(Hatch ? .042f : .014f);
                        V inset = X*.031f;
                        target.Quad(p-inner,p+inner,q+tip,q-tip,alloy,X);
                        target.Quad(p-inner,q-tip,q-tip-inset,p-inner-inset,Steel,-across);
                        target.Quad(p+inner,q+tip,q+tip-inset,p+inner-inset,Steel,across);
                        target.Quad(p-inner,p-inner*.61f,q-tip*.61f+X*.002f,q-tip,Chrome,X);
                    }
                }
                Ring(.079f,.061f,outer-.025f,outer-.013f,alloy);
                Ring(.061f,.036f,outer-.013f,outer-.013f,Graphite);
                Ring(.036f,.027f,outer-.013f,outer-.009f,Chrome);
                Ring(.027f,0,outer-.009f,outer-.009f,Low ? Coral : Carbon);
                for (int i = 0; i < 5; i++)
                {
                    float a = Tau*i/5;
                    V hub = new V(0,.048f*Mathf.Sin(a),.048f*Mathf.Cos(a));
                    target.Ring(hub,X,.009f,0,outer-.012f,outer-.008f,Chrome,6);
                }
            }
        }
    }
}
