#pragma once
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.Foundation.Collections.h>
#include <winrt/Windows.Graphics.Imaging.h>
#include <winrt/Windows.Media.Ocr.h>
#include <winrt/Windows.Storage.Streams.h>
#include <winrt/Windows.Globalization.h>
#include <vector>
#include <string>
#include <algorithm>
#include <map>
#include <cmath>
#include <cctype>
#include <cstdio>
#include <array>
#include <fstream>
#include <filesystem>
#include <objidl.h>
#include <gdiplus.h>
using namespace std;
using winrt::Windows::Media::Ocr::OcrEngine;
struct Car {const char *id,*name,*full;};
#include "catalog.h"
using Pixels=vector<uint32_t>;
struct Frame {int w,h; Pixels p;};
struct Line {int a,b;float y,m;float at(int x) const {return y+(x-a)*m;} };
struct Box {float x=0,y=0,w=0,h=0,m=0,skew=0;};
static int light(uint32_t p){return (int(p&255)+2*int(p>>8&255)+int(p>>16&255))/4;}
// Trace narrow bright lines at a reference height of 900 pixels. Search for
// both long sides of the selection outline instead of assuming a fixed phone position.
static Box findRow(const Frame& f,bool soft=false){
 int w=f.w,h=f.h;
 vector<Line> lines;
 vector<unsigned char> edges(w*h);
 for(int x=2;x<w-2;x+=3)for(int y=5;y<h-5;y++){
   int k=y*w+x;int v=light(f.p[k]);

   int gap=soft?6:4,contrast=soft?15:36;
   if(y<gap||y+gap>=h||v<(soft?39:63)||v<light(f.p[k-gap*w])+contrast||v<light(f.p[k+gap*w])+contrast)continue;
   if(v>=light(f.p[k-w])&&v>light(f.p[k+w]))edges[k]=1;
 }
 for(int x=2;x<w-150;x+=3)for(int y=5;y<h-5;y++){
   if(!edges[y*w+x])continue;
   int last=y, end=x, n=1;double sx=0,sy=y,sxx=0,sxy=0;
   for(int j=x+3;j<w-2 && j-end<=(soft?30:21);j+=3){
     int hit=-1;
     for(int dy:{0,-1,1,-2,2})if(edges[(last+dy)*w+j]){hit=last+dy;break;}
     if(hit<0)continue;
     edges[hit*w+j]=0;int dx=j-x;
     last=hit;end=j;n++;sx+=dx;sy+=hit;sxx+=dx*dx;sxy+=dx*hit;
   }
   if(end-x<135||end-x>512||3*n<(end-x)*(soft?.51:.63))continue;
   double slope=(n*sxy-sx*sy)/(n*sxx-sx*sx);
   if(abs(slope)<(soft?.33:.235))lines.push_back({x,end,float((sy-slope*sx)/n),float(slope)});
 }
 for(auto& a:lines)for(auto& b:lines){
   float width=(a.b-a.a+b.b-b.a)*.5f+13;
   int cx=(a.a+a.b+b.a+b.b)/4;
   float height=b.at(cx)-a.at(cx);
   if(height<width*.151||height>width*.29||abs(a.m-b.m)>.067||abs(a.a-b.a)>42||abs(a.b-b.b)>42)continue;
   float sl=(a.m+b.m)*.5f;
   Box box={cx-width*.5f,(a.at(cx)+b.at(cx))*.5f,width,height,sl,(b.a+b.b-a.a-a.b)*.5f/height};
   int dark=0,icon=0;
   for(int i=4;i<96;i++)for(int j=-32;j<=32;j+=4){
      int X=int(box.x+width*i*.01f+box.skew*height*j*.01f),Y=int(box.y+width*(i-50)*.01f*sl+height*j*.01f);
      if(X<0||X>=w||Y<0||Y>=h)continue;
      int l=light(f.p[Y*w+X]);if(l<113)dark++;if(i<18&&l>(soft?55:78))icon++;
   }
   if(dark>1100&&icon>=9)return box;
 }
 return {};
}
static string norm(string_view input){
 string s;for(size_t i=0;i<input.size();i++){
   unsigned char c=input[i];if(c==195&&i+1<input.size()){
     int d=(static_cast<unsigned char>(input[++i])&31);if(d<6)c=97;else if(d==7)c=99;else if(d<=11)c=101;else if(d<=15)c=105;else if(d==17)c=110;else if(d<=22)c=111;else if(d>=25&&d<=28)c=117;
   }
   if(c<128&&isalnum(c))s+=char(tolower(c));
 }
 return s;
}
static int edits(const string&a,const string&b){
 int d[96]; if(b.size()>=96||a.size()>=96)return 96;
 for(int i=0;i<=int(b.size());++i)d[i]=i;
 for(char c:a){int prev=d[0]++;for(int i=1;i<=int(b.size());i++){
   int t=d[i];d[i]=min({d[i]+1,d[i-1]+1,prev+(b[i-1]!=c)});prev=t;
 }}return d[b.size()];
}
// Compare the shapes of short names when Windows cannot read them.
// The samples are rendered locally with Windows fonts. No screen pixels are stored.
struct Signature {
 static constexpr int NX=104,NY=14;
 float ratio=0,energy=0;
 array<float,NX*NY> a{};
 Signature()=default;
 Signature(const uint8_t* data,int w,int h){
   int left=w,top=h,right=-1,bottom=-1;
   for(int x=0;x<w;x++){
     int n=0;for(int y=0;y<h;y++)n+=data[y*w+x]<138;
     if(n<2)continue;
     left=min(left,x);right=max(right,x);
     for(int y=0;y<h;y++)if(data[y*w+x]<138){top=min(top,y);bottom=max(bottom,y);}
   }
   if(right-left<6||bottom-top<6)return;
   ratio=float(right-left+1)/(bottom-top+1);
   // Area sample the trimmed ink into a small grid.
   for(int y=0;y<NY;y++)for(int x=0;x<NX;x++){
     float sum=0;
     for(int i=0;i<4;i++)for(int j=0;j<3;j++){
       int sx=left+int((x+(i+.5)/4)*(right-left+1)/NX);
       int sy=top+int((y+(j+.5)/3)*(bottom-top+1)/NY);
       sum+=1.f-data[sy*w+sx]/255.f;
     }
     float v=sum/12;a[y*NX+x]=v;energy+=v*v;
   }
 }
 float similarity(const Signature& t)const{
   if(!energy||!t.energy)return 0;
   float diff=abs(logf(t.ratio/ratio));if(diff>.33f)return 0;
   float sum=0;for(int i=0;i<NX*NY;i++)sum+=t.a[i]*a[i];
   return sum/sqrtf(t.energy*energy)-.17f*diff;
 }
};
struct Templates {
 vector<pair<const Car*,Signature>> rows;
 void add(const Car* car,string label){
   using namespace Gdiplus;
   constexpr int w=350,h=38;
   vector<uint32_t> pixels(w*h);
   vector<uint8_t> ink(w*h);
   Bitmap b(w,h,w*4,PixelFormat32bppARGB,(BYTE*)pixels.data());
   Graphics g(&b);SolidBrush dark(0xff000000);
   g.SetTextRenderingHint(TextRenderingHintAntiAliasGridFit);
   wstring name(label.begin(),label.end());
   StringFormat fmt(StringFormat::GenericTypographic());
   for(auto font:{L"Arial",L"Segoe UI"}){
      FontFamily family(font);
      for(int size:{16,21}){
        Font f(&family,float(size),FontStyleBold,UnitPixel);
        g.Clear(0xffffffff);
        g.DrawString(name.c_str(),-1,&f,PointF(4,1),&fmt,&dark);g.Flush(FlushIntentionSync);
        for(int k=0;k<w*h;k++)ink[k]=uint8_t(pixels[k]&255);
        rows.emplace_back(car,Signature(ink.data(),w,h));
      }
   }
 }
 Templates(){
   for(auto& c:cars){
     add(&c,c.name);
     if(string_view(c.id)=="elegy")add(&c,"Elegy");
     if(string_view(c.id)=="elegyventuras"){
       add(&c,"Venturas BLVD Elegy"); add(&c,"Elegy Venturas Blvd");
       add(&c,"Venturas Blvd Elegy");add(&c,"Elegy Venturas BLVD.");
     }
     if(c.name[0]=='\'')add(&c,string(c.name).substr(1));
   }
 }
 const Car* match(const Signature& s)const{
    const Car* first=nullptr;float a=0,b=0;
    for(auto& [c,t]:rows){
      float v=t.similarity(s);
      if(v>a){if(first!=c)b=a;first=c;a=v;}
      else if(first!=c)b=max(b,v);
    }
    return a>.805f&&a-b>.025f?first:nullptr;
 }
};


struct Catalog {
 Templates visual;
 const Car* venturas=nullptr;
 void load(filesystem::path path,bool personal){
   ifstream file(path);string line;
   while(getline(file,line)){
     auto eq=line.find("=");if(eq==string::npos||!eq||line[0]==35)continue;
     for(auto& c:cars)if(line.substr(eq+1)==c.id){
       if(personal)names[norm(line.substr(0,eq))]=&c;
       else add(line.substr(0,eq),&c);
       break;
     }
   }
 }
 map<string,const Car*> names;
 void add(string s,const Car* c){
   s=norm(s);if(s.empty())return;
   if(names.count(s)&&names[s]!=c)names[s]=nullptr;else names[s]=c;
 }
 Catalog(){ for(auto& c:cars)add(c.name,&c);
   for(auto& c:cars){
     string s=c.name;add(s,&c);add(c.full,&c);add(c.id,&c);
     if(s.size()>4&&s[0]==39){
       string base=s.substr(4),yr=s.substr(1,2);
       add(base+yr,&c);add((yr[0]>=51?"19":"20")+yr+base,&c);add(base+(yr[0]>=51?"19":"20")+yr,&c);
       if(!names.contains(norm(base)))add(base,&c);
     }
     if(string(c.id)=="blista2")add("Donnies 85 Blista",&c);
     if(string(c.id)=="dorado")add("Dorado 00",&c);
     if(string(c.id)=="double")add("03 Double-T",&c);
     if(string(c.id)=="vigero3")add("Vigero ZX",&c);
     if(string(c.id)=="schutzen")add("Schützen",&c);
     if(string(c.id)=="cometretro")add("Comet Retro",&c);
     if(string(c.id)=="blade500")add("Blade",&c);
     if(string(c.id)=="marshall")add("20 Marshall",&c);
     if(string_view(c.id)=="elegyventuras"){
       venturas=&c;
       for(string label:{"Venturas BLVD Elegy","Elegy Venturas BLVD","Venturas Boulevard Elegy","Elegy Venturas Boulevard","Venturas Elegy","Elegy Venturas"}){
         add(label,&c);add("90 "+label,&c);add(label+" 90",&c);add("90 Annis "+label,&c);add("Annis "+label,&c);
       }
     }
     if(string(c.id)=="gauntlet4")add("Devils Rope Gauntlet",&c);
   }
 }
 const Car* match(string s,bool exact=false)const{
   s=norm(s);if(s.size()<3||s.size()>40||s=="empty"||s=="vide"||s=="garage"||s=="request"||s=="demander")return nullptr;
   if(auto it=names.find(s);it!=names.end())return it->second;
   if(exact)return nullptr;
   // Some phone layouts clip the end of long garage names. Require two identifying tokens.
   if(venturas&&s.find("ventur")!=string::npos&&
      (s.find("eleg")!=string::npos||s.find("blv")!=string::npos||s.find("boule")!=string::npos))return venturas;
   int best=s.size()>=10?2:s.size()>=5?1:0;
   const Car* answer=nullptr; bool tie=false;
   for(auto& [key,car]:names){
     if(abs(int(key.size())-int(s.size()))>best)continue;
     int distance=edits(key,s);if(distance>best)continue;
     if(distance==best&&answer&&answer!=car)tie=true;
     if(distance<best||!answer){best=distance;answer=car;tie=false;}
      }
   if(!tie&&answer)return answer;
   // Prefixes and suffixes vary with locale. Accept only a distinctive
   // model token. Keep ambiguous generational variants unresolved.
   if(s.size()<6)return nullptr;
   size_t longest=0;answer=nullptr;tie=false;
   for(auto& c:cars){
     string key=norm(c.name);
     if(key.size()<4)continue;
     if(s.starts_with(key)||s.ends_with(key)){
        if(key.size()>longest){longest=key.size();answer=&c;tie=false;}
        else if(key.size()==longest&&answer!=&c)tie=true;
     }
   }
   return tie?nullptr:answer;

 }
};
// Deskew only the name strip. No frame, OCR output or phone text is written to disk.
static const Car* readCar(const Frame& f,Box b,OcrEngine const& engine,const Catalog& cat){
 using namespace winrt::Windows::Graphics::Imaging;
 using namespace winrt::Windows::Storage::Streams;
 constexpr int W=856,H=118;
 vector<uint8_t> gray(W*H,255);
 int lo=255,hi=0;
 for(int j=0;j<H;j++)for(int i=0;i<W;i++){
    float dy=(j-H*.5f)*b.w/1100.f,dx=(i/1100.f-.312f)*b.w;
    float x=b.x+b.w*.5f+dx+dy*b.skew,y=b.y+dx*b.m+dy;
    int k=int(x),l=int(y);if(k<0||k+1>=f.w||l<0||l+1>=f.h)continue;
    auto p=&f.p[l*f.w+k];float a=x-k,v=y-l;
    int g=int((1-v)*((1-a)*light(p[0])+a*light(p[1]))+v*((1-a)*light(p[f.w])+a*light(p[f.w+1])));
    lo=min(g,lo);hi=max(g,hi);gray[j*W+i]=uint8_t(255-g);
 }
 if(hi-lo<34)return {};
 for(auto& g:gray)g=uint8_t(clamp((int(g)-(255-hi)-(hi-lo)*.24)*510./(hi-lo),0.,255.));
 const Car* fuzzy=nullptr; const Car* shape=nullptr;
 for(int width:{552,792,416}){
    int h=H*width/W;
    Buffer buf(width*h);buf.Length(width*h);
    for(int y=0;y<h;y++)for(int x=0;x<width;x++)buf.data()[y*width+x]=gray[(y*H/h)*W+(x*W/width)];
    auto bmp=SoftwareBitmap::CreateCopyFromBuffer(buf,BitmapPixelFormat::Gray8,width,h);
    auto res=engine.RecognizeAsync(bmp).get();
    string label=winrt::to_string(res.Text());
    if(auto car=cat.match(label,true))return car;
    if(width==552){
      shape=cat.visual.match(Signature(gray.data(),W,H));
      if(shape&&(!label.size()||shape==cat.match(label)))return shape;
    }
    if(auto car=cat.match(label)){
       if(fuzzy==car)return car;
       if(!fuzzy)fuzzy=car;
    }
 }
 return shape?shape:fuzzy;
}



// Geometry-independent, coarse projection of the selected label. This only
// renews a confirmed HUD entry. It cannot identify or activate a new car.
struct LabelTrace {
 array<float,88> ink{};
 float energy=0;
 bool blank=false;
 LabelTrace()=default;
 LabelTrace(const Frame& f,Box b){
   if(b.w<150||b.h<28||f.p.empty())return;
   float peak=0;int strong=0;
   for(int i=0;i<88;++i){
     float dx=(.19f+.57f*(i+.5f)/88-.5f)*b.w;
     float low=255,high=0,total=0;
     for(int j=-9;j<=9;++j){
        float dy=j*b.h*.033f;
        int x=int(b.x+b.w*.5f+dx+dy*b.skew),y=int(b.y+dx*b.m+dy);
        if(x<0||x>=f.w||y<0||y>=f.h)return;
        float l=float(light(f.p[y*f.w+x]));
        low=min(low,l);high=max(high,l);total+=l;
     }
     peak=max(peak,high-low);if(high-low>36)++strong;
     ink[i]=max(0.f,total/19-low-3);
     energy+=ink[i]*ink[i];
   }
   blank=peak<29 && !strong;
   if(strong<4||energy<190)energy=0;
 }
 bool matches(const LabelTrace& rhs)const{
    if(!energy||!rhs.energy)return false;
    for(int shift=-3;shift<=3;shift++){
      float dot=0;
      for(int i=max(0,-shift);i<min(88,88-shift);i++)dot+=ink[i]*rhs.ink[i+shift];
      if(dot>.84f*sqrtf(energy*rhs.energy))return true;
    }
    return false;
 }
};
