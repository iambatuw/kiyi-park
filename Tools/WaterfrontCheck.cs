// Unity Play Mode. Inspect the generated mesh, including slab faces hidden in a single screenshot.
// Each cut along the full 122 m promenade must have exactly one surface at each point.
if(!Application.isPlaying)throw new System.Exception("Enter Play Mode first");
var mesh=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)
    .Single(x=>x.name=="Yollar ve kaldırımlar").sharedMesh;
if(!mesh.isReadable)throw new System.Exception("Run this check in the Unity Editor with readable road geometry");
Vector3[] p=mesh.vertices,n=mesh.normals;
if(p.Length%4!=0)throw new System.Exception("Road mesh no longer consists of axis-aligned quads");
var cuts=new System.Collections.Generic.List<string>();
void Slice(float y,float z,bool top)
{
    const float epsilon=.0001f;
    var intervals=new System.Collections.Generic.List<Vector2>();
    for(int j=0;j<p.Length;j+=4)
    {
        if(top?n[j].y<.999f:n[j].z<.999f)continue;
        var lo=p[j];var hi=p[j];
        for(int i=1;i<4;i++){lo=Vector3.Min(lo,p[j+i]);hi=Vector3.Max(hi,p[j+i]);}
        if(y<lo.y-epsilon||y>hi.y+epsilon||z<lo.z-epsilon||z>hi.z+epsilon)continue;
        float x0=Mathf.Max(-61,lo.x),x1=Mathf.Min(61,hi.x);
        if(x1-x0>epsilon)intervals.Add(new Vector2(x0,x1));
    }
    float cursor=-61;
    foreach(var segment in intervals.OrderBy(t=>t.x))
    {
        if(Mathf.Abs(cursor-segment.x)>epsilon)
            throw new System.Exception($"Surface gap/overlap at x={segment.x}, previous end={cursor}, y={y}, z={z}");
        cursor=segment.y;
    }
    if(Mathf.Abs(cursor-61)>epsilon)throw new System.Exception("Incomplete coastline");
    cuts.Add($"{(top?"Top":"Front")} y={y}, z={z}, {intervals.Count} faces, 122 m");
}
foreach(float y in new[]{.015f,.065f,.11f,.15f,.184f})Slice(y,-61,false);
foreach(float z in new[]{-61.02f,-61.14f,-61.265f})Slice(.19f,z,true);
return cuts;
