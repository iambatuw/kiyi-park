using System.Collections.Generic;
using UnityEngine;

namespace Kiyi
{
    // Routes are shown on the map. The driver still steers, yields and parks.
    public sealed class TourRoute
    {
        const float Clearance=1.08f, CornerOffset=.18f;

        readonly struct Area
        {
            public readonly Vector2 Min,Max;

            public Area(Driving.Footprint body)
            {
                var extend=new Vector2(
                    Mathf.Abs(body.Right.x)*body.HalfW+Mathf.Abs(body.Forward.x)*body.HalfL,
                    Mathf.Abs(body.Right.y)*body.HalfW+Mathf.Abs(body.Forward.y)*body.HalfL)+Vector2.one*Clearance;
                Min=body.Center-extend;
                Max=body.Center+extend;
            }

            public bool Contains(Vector2 p)=>p.x>=Min.x&&p.x<=Max.x&&p.y>=Min.y&&p.y<=Max.y;

            public bool Crosses(Vector2 from,Vector2 offset)
            {
                float first=0,last=1;
                return Slice(from.x,offset.x,Min.x,Max.x,ref first,ref last)&&
                    Slice(from.y,offset.y,Min.y,Max.y,ref first,ref last);
            }

            static bool Slice(float start,float change,float min,float max,ref float first,ref float last)
            {
                if(Mathf.Abs(change)<.0001f)return start>=min&&start<=max;
                float a=(min-start)/change,b=(max-start)/change;
                first=Mathf.Max(first,Mathf.Min(a,b));
                last=Mathf.Min(last,Mathf.Max(a,b));
                return first<=last;
            }
        }

        readonly List<Area> fixedAreas=new List<Area>();
        readonly List<Vector2> corners=new List<Vector2>();
        readonly float[,] edges;
        readonly float[] cost,toEnd;
        readonly int[] previous;
        readonly bool[] visited;

        public TourRoute(IEnumerable<Driving.Footprint> solids)
        {
            foreach(var body in solids)fixedAreas.Add(new Area(body));
            foreach(var area in fixedAreas)
            {
                AddCorner(new Vector2(area.Min.x-CornerOffset,area.Min.y-CornerOffset));
                AddCorner(new Vector2(area.Min.x-CornerOffset,area.Max.y+CornerOffset));
                AddCorner(new Vector2(area.Max.x+CornerOffset,area.Min.y-CornerOffset));
                AddCorner(new Vector2(area.Max.x+CornerOffset,area.Max.y+CornerOffset));
            }
            int count=corners.Count;
            edges=new float[count,count];
            for(int i=0;i<count;i++)for(int j=i+1;j<count;j++)
                edges[i,j]=edges[j,i]=SegmentCost(corners[i],corners[j]);
            cost=new float[count];
            toEnd=new float[count];
            previous=new int[count];
            visited=new bool[count];
        }

        void AddCorner(Vector2 p)
        {
            // The roads are bounded by the four outer sidewalks and the promenade.
            if(p.x<-65||p.x>65||p.y<-61||p.y>65)return;
            foreach(var area in fixedAreas)if(area.Contains(p))return;
            corners.Add(p);
        }

        float SegmentCost(Vector2 from,Vector2 to)
        {
            var offset=to-from;
            foreach(var area in fixedAreas)if(area.Crosses(from,offset))return float.PositiveInfinity;
            return offset.magnitude;
        }

        Vector2 RoadAnchor(Vector2 start)
        {
            foreach(var area in fixedAreas)
            {
                if(!area.Contains(start))continue;
                // A correctly parked car can sit a few centimetres inside the map's extra clearance.
                var nearest=start;
                float best=.39f*.39f;
                void Consider(Vector2 end)
                {
                    float distance=(end-start).sqrMagnitude;
                    if(distance>=best)return;
                    foreach(var obstacle in fixedAreas)if(obstacle.Contains(end))return;
                    best=distance;
                    nearest=end;
                }
                Consider(new Vector2(area.Min.x-CornerOffset,start.y));
                Consider(new Vector2(area.Max.x+CornerOffset,start.y));
                Consider(new Vector2(start.x,area.Min.y-CornerOffset));
                Consider(new Vector2(start.x,area.Max.y+CornerOffset));
                return nearest;
            }
            return start;
        }

        public void Find(Vector2 start,Vector2 end,List<Vector2> points)
        {
            points.Clear();
            Vector2 position=start;
            start=RoadAnchor(start);
            float direct=SegmentCost(start,end);
            if(!float.IsPositiveInfinity(direct))
            {
                if(start!=position)points.Add(start);
                points.Add(end);
                return;
            }

            int count=corners.Count,last=-1;
            float best=float.PositiveInfinity;
            for(int i=0;i<count;i++)
            {
                cost[i]=SegmentCost(start,corners[i]);
                toEnd[i]=SegmentCost(corners[i],end);
                previous[i]=-1;
                visited[i]=false;
            }
            for(int step=0;step<count;step++)
            {
                int next=-1;
                float nearest=best;
                for(int i=0;i<count;i++)
                    if(!visited[i]&&cost[i]<nearest){next=i;nearest=cost[i];}
                if(next<0)break;

                visited[next]=true;
                float total=nearest+toEnd[next];
                if(total<best){best=total;last=next;}
                for(int i=0;i<count;i++)
                {
                    if(visited[i])continue;
                    float via=nearest+edges[next,i];
                    if(via<cost[i]){cost[i]=via;previous[i]=next;}
                }
            }
            if(last<0)return;
            points.Add(end);
            for(int i=last;i>=0;i=previous[i])points.Add(corners[i]);
            if(start!=position)points.Add(start);
            points.Reverse();
        }
    }
}
