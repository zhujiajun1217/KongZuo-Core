using UnityEngine;
using static UnityEngine.Mathf;

namespace KongZuo.EditorArt
{
    public static partial class KZPropFinish
    {
        enum Stock { Loose, Note, Photo, Ticket, Tag, Register, Book, Voucher, Card, Office }

        static Stock PaperType(string id) => id switch
        {
            "evidence.worksheet" => Stock.Office,
            "c2.friend" or "evidence.oldphoto" or "c2.portrait" => Stock.Photo,
            "c2.program" or "evidence.program" or "evidence.ritual" => Stock.Book,
            "c2.hint" or "c2.letter" or "c2.xuNote" => Stock.Note,
            "c2.voucher" => Stock.Voucher,
            "c2.label" => Stock.Tag,
            "evidence.ticket" => Stock.Ticket,
            "evidence.seatrecord" => Stock.Card,
            "evidence.register" => Stock.Register,
            _ => Stock.Loose
        };

        // The same fold coordinates drive the paper profile and the worn ink layer.
        static float Fold(Stock stock,float u,float v)
        {
            return stock switch
            {
                Stock.Note => v-.495f+.009f*(u-.5f),
                Stock.Loose => v-.483f+.023f*(u-.5f),
                Stock.Register => u-.527f+.012f*(v-.5f),
                Stock.Ticket => u-.164f,
                Stock.Voucher => v-.495f,
                Stock.Book => u-.062f,
                _ => 5
            };
        }

        static void Paper(KZPropMesh mesh, KZItemDefinition item, Vector2 size)
        {
            string id=item.id;
            Stock stock=PaperType(id);
            bool book=stock==Stock.Book, photo=stock==Stock.Photo, ticket=stock==Stock.Ticket;
            bool bound=stock==Stock.Register, office=stock==Stock.Office;
            bool soft=stock==Stock.Loose||stock==Stock.Note;
            float w=size.x,h=size.y,span=Max(w,h);
            int seed=0;
            foreach(char c in id) seed=(seed*31+c)%997;
            float flexibility=soft ? 1 : ticket ? .84f : book ? .21f : photo ? .46f : .58f;
            float thick=span*(office ? .00085f : book ? .033f : bound ? .0065f : soft ? .00165f : photo ? .0022f : .0031f);
            int nx=office ? 20 : 40, ny=ticket ? 56 : nx;
            var front=Print(id+"_front",stock);
            var back=item.backImage ? Print(id+"_back",stock,true) : Blank(stock);
            var edge=office ? back : photo ? ivory : paper;
            var spine=id=="evidence.ritual" ? oxblood : leather;

            // Map edge damage into UV space too, so the text stays undistorted.
            Vector2 Cut(float u,float v)
            {
                if(office) return new Vector2(u,v);
                float dx=Min(u,1-u),dy=Min(v,1-v);
                float corner=Max(0,(photo?.020f:soft?.030f:.016f)-dy)*.67f;
                float fuzz=soft?.014f:photo?.0022f:.005f;
                float left=fuzz*PerlinNoise(seed+Sign(.5f-u),v*48)+corner;
                float bottom=fuzz*PerlinNoise(u*52,seed+Sign(.5f-v))*Clamp01((dx-.075f)*12f);
                if(ticket)
                {
                    left+=u<.5f ? .014f*Abs(Sin(v*88))+.021f*PerlinNoise(v*66,4)+.043f*Max(0,1-v*6)
                        : .008f*Abs(Sin(v*88))+.101f*Max(0,1-v*5.7f);
                }
                if(soft||bound)
                {
                    float bite=.18f+(seed%51)*.011f;
                    if(u>.5f) left+=.033f*Max(0,1-Abs(v-bite)*39);
                    else if(!bound) left+=.020f*Max(0,1-Abs(v-.48f)*39);
                    float tear=.15f+seed%24*.025f;
                    if(v<.5f) bottom+=.026f*Max(0,1-Abs(u-tear)*36);
                    if(soft&&v>.5f) bottom+=.012f*Max(0,1-Abs(u-.8f+tear*.4f)*20);
                }
                return new Vector2(u+Sign(.5f-u)*left*Max(0,1-dx*6),
                                   v+Sign(.5f-v)*bottom*Max(0,1-dy*6));
            }

            Vector3 Point(float u,float v,float side)
            {
                float x=u-.5f,y=v-.5f;
                if(office)
                {
                    // New 2004 stationery bends under its own weight, without an old fold.
                    float bow=.023f*Sin(PI*u)*(.65f+.35f*v)+.009f*Sqr(v)*u+.006f*Sqr(1-u)*Sqr(1-v);
                    return new Vector3(w*x,h*y,side*thick*.5f-span*bow);
                }
                float d=Abs(Fold(stock,u,v));
                float rise=.003f+.012f*Sin(PI*u)*Sqr(Sin(PI*v));
                rise+=.005f*(1+Sin(6*u+seed)*Cos(5*v+seed));
                rise+=.0027f*(1+Sin(12*u+8*v+seed));
                if(!book) rise+=.011f*Max(0,1-d*5)+.0036f*Exp(-d*96);
                if(photo) rise=.012f+.08f*x*x+.013f*y*Sin(seed+u*4);
                float corner=(seed%2==0 ? u : 1-u)+(seed%3==0 ? v : 1-v);
                float curl=Max(0,1-corner/.235f);
                rise+=.076f*Sqr(curl)+.022f*Sqr(Max(0,1-(2-corner)/.24f));
                rise+=.009f*Sqr(Max(0,1-Min(u,1-u)*8))*(1+Sin(15*v+seed));
                // Roll the most lifted corner inwards along the diagonal.
                x-=Sign(x)*.030f*Sqr(curl)*flexibility;
                y-=Sign(y)*.030f*Sqr(curl)*flexibility;
                float z=side*thick*.5f-span*flexibility*rise;
                if(book||bound) z+=side*span*.004f*Exp(-u*31);
                return new Vector3(w*x,h*y,z);
            }

            var top=new Vector3[nx+1,ny+1];
            var bottom=new Vector3[nx+1,ny+1];
            for(int j=0;j<=ny;j++)
            for(int i=0;i<=nx;i++)
            {
                Vector2 p=Cut((float)i/nx,(float)j/ny);
                var a=top[i,j]=Point(p.x,p.y,-1);
                var b=bottom[i,j]=Point(p.x,p.y,1);
                int k=mesh.Add(a,p.x,p.y);
                mesh.Add(b,1-p.x,p.y);
                int stride=2*(nx+1);
                if(i*j==0)continue;
                mesh.Quad(front,k-stride-2,k-2,k,k-stride);
                mesh.Quad(back,k-stride-1,k-stride+1,k+1,k-1);
            }

            // Follow the actual perimeter, including the torn edges. Recess the
            // signatures between the two covers so the book reads in silhouette.
            void Rim(int i,int j,int di,int dj)
            {
                Vector3 a=top[i,j], b=top[i+di,j+dj], c=bottom[i+di,j+dj], d=bottom[i,j];
                if((book||bound)&&dj==-1) { mesh.Face(spine,a,b,c,d); return; }
                if(!book) { mesh.Face(edge,a,b,c,d); return; }
                Vector3 inset=new Vector3(-dj,di,0)*.0013f;
                Vector3 prev=a,last=b;
                for(int s=1;s<=10;s++)
                {
                    var delta=s==10?Vector3.zero:inset*(s%2==0?.85f:1.1f);
                    Vector3 next=Vector3.Lerp(a,d,s*.1f)+delta, end=Vector3.Lerp(b,c,s*.1f)+delta;
                    mesh.Face(s==1||s==10?spine:s%2==0?paper:ivory,prev,last,end,next);
                    prev=next;last=end;
                }
            }
            for(int i=0;i<nx;i++){Rim(i,0,1,0);Rim(i+1,ny,-1,0);}
            for(int j=0;j<ny;j++){Rim(nx,j,0,1);Rim(0,j+1,0,-1);}

            if(book||bound)
            {
                foreach(float v in new[]{.18f,.78f})
                {
                    var a=Point(.024f,v,-1);
                    var b=Point(.024f,v+.063f,-1);
                    var offset=Vector3.back*.00066f;
                    mesh.Tube(steel,a+offset,b+offset,.00053f);
                    foreach(var p in new[]{a,b}) mesh.Tube(steel,p+offset,p+Vector3.forward*.0018f,.00055f);
                }
            }
            if(stock==Stock.Tag)
            {
                foreach(float u in new[]{.037f,.963f})
                {
                    var p=Point(u,.956f,-1);
                    mesh.Tube(brass,p+Vector3.back*.0008f,p+Vector3.forward*.0013f,.004f,.0023f);
                }
            }
        }

        static float Sqr(float x) => x*x;
    }
}
