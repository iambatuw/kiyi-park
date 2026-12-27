using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using static UnityEngine.Mathf;

namespace Kiyi
{
    // A single vector canvas for the road instruments and menu artwork.
    public sealed class Dashboard : MaskableGraphic, IPointerDownHandler, IPointerUpHandler, IPointerMoveHandler, IPointerExitHandler
    {
        readonly List<UIVertex> vertices=new List<UIVertex>(4800);
        readonly List<int> indices=new List<int>(9600);
        readonly List<Text> labels=new List<Text>();
        readonly List<(Rect rect,int id)> targets=new List<(Rect,int)>();
        readonly Dictionary<int,int> pressed=new Dictionary<int,int>();
        Font[] fonts;
        int cursor, last;
        Vector2 pointer=new Vector2(-500,-500);
        Vector2 swipe;
        public float W=>rectTransform.rect.width;
        public float H=>rectTransform.rect.height;
        public const int Regular=0, Bold=1, Condensed=2, Italic=3;
        static readonly CultureInfo Turkish=CultureInfo.GetCultureInfo("tr-TR");

        public static string FormatSeconds(float seconds)=>seconds.ToString("0.0",Turkish)+" sn";
        public static string FormatMetres(float metres)=>metres.ToString("0.00",Turkish)+" m";

        public static Dashboard Create(Transform root)
        {
            var canvas=new GameObject("Kıyı • HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.transform.SetParent(root,false);
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1440,810);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var d=Attach(canvas.transform);
            if(!EventSystem.current)
            {
                var sys=new GameObject("Girdi",typeof(EventSystem),typeof(InputSystemUIInputModule));
                sys.transform.SetParent(root,false);
            }
            Canvas.ForceUpdateCanvases();
            return d;
        }

        public static Dashboard Panel(Transform parent,string title,Vector3 center,Quaternion orientation,
                                      float w,float h,float pixelsPerMetre=3000)
        {
            var go=new GameObject(title,typeof(RectTransform),typeof(Canvas));
            var rect=(RectTransform)go.transform;
            rect.SetParent(parent,false);
            go.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            rect.sizeDelta=new Vector2(w,h)*pixelsPerMetre;
            rect.localScale=Vector3.one/pixelsPerMetre;
            rect.localPosition=center;
            rect.localRotation=orientation;
            return Attach(rect);
        }

        static Dashboard Attach(Transform parent)
        {
            var go=new GameObject("Gösterge",typeof(RectTransform),typeof(CanvasRenderer));
            go.transform.SetParent(parent,false);
            var rect=(RectTransform)go.transform;
            rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
            rect.pivot=Vector2.up; rect.offsetMin=rect.offsetMax=Vector2.zero;
            var d=go.AddComponent<Dashboard>();
            d.fonts=new[]{Resources.Load<Font>("Fonts/Barlow-SemiBold"),Resources.Load<Font>("Fonts/Barlow-ExtraBold"),
                Resources.Load<Font>("Fonts/BarlowCondensed-Bold"),Resources.Load<Font>("Fonts/BarlowCondensed-ExtraBoldItalic")};
            return d;
        }

        public void Begin()
        {
            vertices.Clear(); indices.Clear(); cursor=0; targets.Clear();
        }
        public void End()
        {
            for(int i=cursor;i<labels.Count;i++) if(labels[i].enabled) labels[i].enabled=false;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); vh.AddUIVertexStream(vertices,indices);
        }

        public int Take(){int k=last;last=0;return k;}
        public Vector2 Swipe(){var delta=swipe;swipe=Vector2.zero;return delta;}
        public void Cancel(){pressed.Clear();targets.Clear();last=0;swipe=Vector2.zero;}
        public bool Held(int action)=>pressed.ContainsValue(action);
        Vector2 Local(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,null,out var p);
            return new Vector2(p.x,-p.y);
        }
        int Hit(Vector2 p)
        {
            for(int i=targets.Count-1;i>=0;i--) if(targets[i].rect.Contains(p)) return targets[i].id;
            return -1;
        }
        public void OnPointerDown(PointerEventData e){pointer=Local(e);pressed[e.pointerId]=Hit(pointer);}
        public void OnPointerUp(PointerEventData e)
        {
            pointer=Local(e);
            if(pressed.TryGetValue(e.pointerId,out int action)&&action>0&&action==Hit(pointer)) last=action;
            pressed.Remove(e.pointerId);
        }
        public void OnPointerMove(PointerEventData e)
        {
            if(pressed.TryGetValue(e.pointerId,out int action)&&action<0)swipe+=e.delta;
            pointer=Local(e);
        }
        public void OnPointerExit(PointerEventData e){pointer=new Vector2(-100,-100);pressed.Remove(e.pointerId);}
        public bool Target(Rect r,int action)
        {
            targets.Add((r,action));
            return r.Contains(pointer)||Held(action);
        }
        public void Label(string message,float x,float y,float size,Color c,int font=Bold,int align=0,float width=900)
        {
            if(cursor==labels.Count)
            {
                var obj=new GameObject("Etiket",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));
                obj.layer=gameObject.layer;
                obj.transform.SetParent(transform,false);
                var tx=obj.GetComponent<Text>();
                tx.raycastTarget=false; tx.supportRichText=false; tx.alignByGeometry=true;
                tx.horizontalOverflow=HorizontalWrapMode.Overflow;
                tx.verticalOverflow=VerticalWrapMode.Overflow;
                tx.rectTransform.anchorMin=tx.rectTransform.anchorMax=Vector2.up;
                labels.Add(tx);
            }
            Text t=labels[cursor++];
            t.enabled=true;
            t.rectTransform.pivot=new Vector2(align*.5f,.5f);
            t.rectTransform.anchoredPosition=new Vector2(Round(x),-Round(y));
            t.rectTransform.sizeDelta=new Vector2(width,Round(size*1.6f));
            t.font=fonts[font]; t.fontSize=RoundToInt(size);
            t.color=c;
            t.alignment=align==0?TextAnchor.MiddleLeft:align==1?TextAnchor.MiddleCenter:TextAnchor.MiddleRight;
            t.text=message;
        }
        int Point(float x,float y,Color c)
        {
            var v=UIVertex.simpleVert;
            v.position=new Vector3(x,-y,0); v.color=c;
            vertices.Add(v);return vertices.Count-1;
        }
        void Face(int i,int j,int k){indices.Add(i);indices.Add(j);indices.Add(k);}
        public void Tri(Vector2 a,Vector2 b,Vector2 c,Color color)
        {
            int i=Point(a.x,a.y,color);Point(b.x,b.y,color);Point(c.x,c.y,color);
            Face(i,i+1,i+2);
        }
        public void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int i=Point(a.x,a.y,color);Point(b.x,b.y,color);Point(c.x,c.y,color);Point(d.x,d.y,color);
            Face(i,i+1,i+2);Face(i,i+2,i+3);
        }
        public void Fade(float x,float y,float w,float h,Color a,Color b,bool down=false)
        {
            int i=Point(x,y,a);Point(x+w,y,down?a:b);Point(x+w,y+h,b);Point(x,y+h,down?b:a);
            Face(i,i+1,i+2);Face(i,i+2,i+3);
        }
        public void Box(float x,float y,float w,float h,Color c,float radius=0)
        {
            if(radius<=0){Fade(x,y,w,h,c,c);return;}
            float r=Min(radius,Min(w,h)*.5f);
            int center=Point(x+w*.5f,y+h*.5f,c);
            int prev=0;
            for(int k=0;k<4;k++)
            {
                float cx=k==0||k==3?x+w-r:x+r;
                float cy=k<=1?y+h-r:y+r;
                for(int j=0;j<=5;j++)
                {
                    float a=(k+j*.2f)*PI*.5f;
                    int n=Point(cx+r*Cos(a),cy+r*Sin(a),c);
                    if(prev!=0)Face(center,prev,n);
                    prev=n;
                }
            }
            Face(center,prev,center+1);
        }
        public void Disc(float x,float y,float r,Color color,int segments=36)
        {
            int m=Point(x,y,color);
            for(int i=0;i<segments;i++)
            {
                float a=2*PI*i/segments;
                int j=Point(x+r*Cos(a),y+r*Sin(a),color);
                if(i>0) Face(m,j-1,j);
            }
            Face(m,m+segments,m+1);
        }
        public void Arc(float x,float y,float radius,float start,float degrees,float weight,Color c,int n=40)
        {
            for(int i=0;i<=n;i++)
            {
                float a=(start+degrees*i/n)*Deg2Rad;
                int j=Point(x+Cos(a)*radius,y+Sin(a)*radius,c);
                Point(x+Cos(a)*(radius-weight),y+Sin(a)*(radius-weight),c);
                if(i>0) {Face(j-2,j,j+1); Face(j-2,j+1,j-1);}
            }
        }
        public void Line(Vector2 a,Vector2 b,float w,Color c)
        {
            var s=(b-a).normalized; s=new Vector2(-s.y,s.x)*w*.5f;
            Quad(a-s,a+s,b+s,b-s,c);
        }
        public void Line(float x,float y,float x2,float y2,float w,Color c)
            => Line(new Vector2(x,y),new Vector2(x2,y2),w,c);
        public void Star(float x,float y,float r,Color c)
        {
            var o=new Vector2(x,y);
            for(int i=0;i<10;i++)
            {
                Vector2 P(int k)
                {
                    float a=(k*36-90)*Deg2Rad;
                    return o+new Vector2(Cos(a),Sin(a))*r*(k%2==0?1:.49f);
                }
                Tri(o,P(i),P(i+1),c);
            }
        }
    }
}
