#pragma once
#include "standouts.h"
#include <objidl.h>
#include <gdiplus.h>
#include <filesystem>
#include <memory>
namespace fs=std::filesystem;
using namespace Gdiplus;
constexpr int CW=720, CH=432;
using Photo=shared_ptr<Bitmap>;
static Photo bitmap(int w,int h){return make_shared<Bitmap>(w,h,PixelFormat32bppARGB);}
static void savePng(Bitmap* b,fs::path file){
 const CLSID png={0x557cf406,0x1a04,0x11d3,{0x9a,0x73,0,0,0xf8,0x1e,0xf3,0x2e}};
 if(b->Save(file.c_str(),&png)!=Ok)throw runtime_error("PNG write failed");
}
static void lettering(Graphics& g,wstring s,int x,int y,int maxW,int px,DWORD col){
 FontFamily ff(L"Segoe UI");SolidBrush ink(col);StringFormat fmt(StringFormat::GenericTypographic());
 for(int sz=px;sz>11;sz--){
   Font font(&ff,float(sz),FontStyleBold,UnitPixel);RectF r;
   g.MeasureString(s.c_str(),-1,&font,PointF(0,0),&fmt,&r);
   if(r.Width<=maxW||sz==12){g.DrawString(s.c_str(),-1,&font,PointF(float(x),float(y+(px-sz)/2)),&fmt,&ink);break;}
 }
}
static Photo loadImage(fs::path folder,string id){
 auto file=folder/(id+".png");
 auto raw=make_shared<Bitmap>(file.c_str());
 if(raw->GetLastStatus()!=Ok||raw->GetWidth()<32||raw->GetHeight()<32)return {};
 return raw;
}
// Fit transparent catalog images into the same panel without cutting off wheels.
static Rect visibleBounds(Bitmap* p){
 int w=p->GetWidth(),h=p->GetHeight(),l=w,t=h,r=0,b=0;
 Rect full(0,0,w,h); BitmapData d{};
 if(p->LockBits(&full,ImageLockModeRead,PixelFormat32bppARGB,&d)!=Ok)return full;
 for(int y=0;y<h;y++){
  auto row=(DWORD*)((BYTE*)d.Scan0+d.Stride*y);
  for(int x=0;x<w;x++)if((row[x]>>24)>140){l=min(l,x);t=min(t,y);r=max(r,x);b=max(b,y);}
 }
 p->UnlockBits(&d);if(r<=l||b<=t)return full;
 l=max(0,l-3);t=max(0,t-3);
 return Rect(l,t,min(w,r+4)-l,min(h,b+4)-t);
}
// The stage is decoded once per preview worker. Images from the catalog
// are read-only and the camera direction comes from the original render.
static constexpr int StageH=322;
static Photo loadStudio(const fs::path& root){
 auto plate=loadImage(root,"studio");
 if(!plate)return {};
 auto surface=bitmap(CW,StageH);
 Graphics g(surface.get());
 g.Clear(0xff08090d);
 g.SetInterpolationMode(InterpolationModeHighQualityBicubic);
 int w=int(plate->GetWidth()),h=int(plate->GetHeight());
 // Raise the horizon for the elevated camera in the preview renders.
 int split=h*717/1000;
 g.DrawImage(plate.get(),Rect(-1,-1,CW+2,151),0,115,w,split-115,UnitPixel);
 g.DrawImage(plate.get(),Rect(-1,149,CW+2,StageH-148),0,split-2,w,h-split+2,UnitPixel);
 return surface;
}
static float sat(float f){return clamp(f,0.f,1.f);}
static int channel(float f){return int(clamp(f+.5f,0.f,255.f));}

// Draw a front three-quarter cutout at natural aspect ratio. Derive the
// contact shadow from the silhouette rather than assuming a car wheelbase.
static void showroom(Graphics& g,const Photo& pic,const Photo& studio){
 if(studio)g.DrawImage(studio.get(),0,0,CW,StageH);
 Rect src=visibleBounds(pic.get());
 float k=min(642.f/src.Width,300.f/src.Height);
 int w=max(1,int(src.Width*k+.5f)),h=max(1,int(src.Height*k+.5f));
 int x=(CW-w)/2,y=314-h;
 auto vehicle=bitmap(w,h);
 {
   Graphics subject(vehicle.get());
   subject.Clear(0);
   subject.SetInterpolationMode(InterpolationModeHighQualityBicubic);
   subject.SetPixelOffsetMode(PixelOffsetModeHalf);
   subject.DrawImage(pic.get(),Rect(0,0,w,h),src.X,src.Y,src.Width,src.Height,UnitPixel);
 }
 vector<int> baseline(CW,0);
 BitmapData d{};Rect rect(0,0,w,h);
 if(vehicle->LockBits(&rect,ImageLockModeRead|ImageLockModeWrite,PixelFormat32bppARGB,&d)==Ok){
   auto px=[&](int i,int j)->uint32_t&{return ((uint32_t*)((BYTE*)d.Scan0+j*d.Stride))[i];};
   auto open=[&](int a,int b){return (a<0||b<0||a>=w||b>=h)?1.f:1.f-(px(a,b)>>24)/255.f;};
   for(int j=0;j<h;j++)for(int i=0;i<w;i++){
     uint32_t& p=px(i,j);
     unsigned a=p>>24;
     if(a<45)continue;
     if(a>155)baseline[x+i]=j+y;
     float u=float(i)/w,v=float(j)/h;
     float l=1.f-u;
     // Broad softboxes, fine highlights along the silhouette, and dark contact points.
     float keyL=0.f;
     float keyR=0.f;
     for(int d1=1;d1<=12;d1++){
       float weight=.006f*(13-d1);
       keyL+=weight*open(i-d1,j-d1/2);
       keyR+=weight*open(i+d1,j-d1/2);
     }
     float red=(p>>16)&255,green=(p>>8)&255,blue=p&255;
     float light=(.25f*red+.56f*green+.19f*blue)/255.f;
     float gleam=.22f+.78f*light;
     float tintL=(keyL*(.32f+.68f*l)+.34f*l*l*gleam);
     float tintR=(keyR*(.30f+.70f*u)+.42f*u*u*gleam);
     float exposure=.81f+.27f*light-.09f*v-.31f*(l*l+u*u);
     float r=max(0.f,red*exposure-4.f),gc=max(0.f,green*exposure-4.f),b=max(0.f,blue*exposure-2.f);
     r+=(255-r)*tintL*.95f;
     gc+=(255-gc)*tintR*.83f;
     b+=(255-b)*sat(tintR+tintL*.52f);
     p=(a<<24)|(channel(r)<<16)|(channel(gc)<<8)|channel(b);
   }
   vehicle->UnlockBits(&d);
 }
 // Spread the silhouette just under the tires and let it fall off on the floor.
 auto shadow=bitmap(CW,StageH);
 BitmapData sd{};Rect whole(0,0,CW,StageH);
 if(shadow->LockBits(&whole,ImageLockModeWrite,PixelFormat32bppARGB,&sd)==Ok){
   for(int i=0;i<CW;i++){
     float sum=0,weight=0;
     for(int delta=-32;delta<=32;delta++){
       if(i+delta<0||i+delta>=CW||baseline[i+delta]<100)continue;
       float q=33.f-abs(delta);weight+=q;sum+=q*baseline[i+delta];
     }
     float edge=sum/max(weight,1.f);
     for(int j=0;j<StageH;j++){
       float t=(j-edge-1)/((j<edge)?25.f:13.f);
       float shade=.93f*weight/1089.f/(1.f+t*t);
       shade*=sat((j-73.f)/79.f);
       ((DWORD*)((BYTE*)sd.Scan0+j*sd.Stride))[i]=DWORD(255.f*shade)<<24;
     }
   }
   shadow->UnlockBits(&sd);
   g.DrawImage(shadow.get(),0,0,CW,StageH);
 }
 g.DrawImage(vehicle.get(),x,y,w,h);
 LinearGradientBrush fade(Point(0,296),Point(0,StageH),Color(0x0008090d),Color(0xff08090d));
 g.FillRectangle(&fade,0,296,CW,StageH-296);
}




// A studio portrait already includes its own lighting, shadows and floor.
static Photo card(const Car& car,const Photo& pic,const Photo& studio,bool portrait=false){
 auto b=bitmap(CW,CH);Graphics g(b.get());g.SetSmoothingMode(SmoothingModeAntiAlias);
 g.SetTextRenderingHint(TextRenderingHintAntiAliasGridFit);g.SetInterpolationMode(InterpolationModeHighQualityBicubic);
 GraphicsPath panel;
 for(auto pt:{Point(1,1),Point(CW-53,1),Point(CW-53,CH-53),Point(1,CH-53)}){
   int angle=pt.Y>1?(pt.X>1?0:90):(pt.X>1?270:180);panel.AddArc(pt.X,pt.Y,52,52,angle,90);}
 panel.CloseFigure();g.Clear(0);g.SetClip(&panel);
 SolidBrush base(0xff08090d);g.FillRectangle(&base,0,0,CW,CH);
 if(portrait){
   int w=int(pic->GetWidth()),h=int(pic->GetHeight());
   g.SetPixelOffsetMode(PixelOffsetModeHalf);
   // Preserve aspect ratio for tall vehicles. Mirror a thin band of
   // background at each side to keep the roof and tires in the frame.
   ImageAttributes attr;
   attr.SetWrapMode(WrapModeTileFlipXY);
   int side=max(0,(CW*h/StageH-w)/2);
   g.DrawImage(pic.get(),Rect(0,0,CW,StageH),-side,0,w+2*side,h,UnitPixel,&attr);
   g.SetPixelOffsetMode(PixelOffsetModeDefault);
   LinearGradientBrush fade(Point(0,287),Point(0,323),Color(0x0008090d),Color(0xff08090d));
   g.FillRectangle(&fade,0,287,CW,36);
 }else if(string_view(car.id)=="elegyventuras" && pic->GetWidth()*9==pic->GetHeight()*16){
   g.DrawImage(pic.get(),Rect(0,0,CW,321),0,43,960,428,UnitPixel);
   LinearGradientBrush fade(Point(0,282),Point(0,322),Color(0x0008090d),Color(0xff08090d));
   g.FillRectangle(&fade,0,282,CW,40);
 }else{
   showroom(g,pic,studio);
 }
 string name=car.name,full=car.full;
 if(full.size()>4&&full[0]==39)full.erase(0,4);
 string make=full.substr(0,full.find(' '));
 if(full==name||full.find(' ')==string::npos||name.starts_with(make+" "))make="Garage Lens";
 for(char& c:make)c=(char)toupper((unsigned char)c);
 wstring spaced;for(char c:make){spaced+=c;spaced+=L'\x2009';}
 lettering(g,spaced,31,331,505,20,0xff63e7dc);
 lettering(g,wstring(name.begin(),name.end()),29,353,563,47,0xfffafbff);
 for(int k=0;k<3;k++){
   SolidBrush stripe(k==0?0xff54e4de:k==1?0xffbc88da:0xffff548e);
   int x=602+24*k;Point points[]={{x,395},{x+17,361},{x+33,361},{x+16,395}};g.FillPolygon(&stripe,points,4);
 }
 g.ResetClip();Pen outline(0x59c8badd,1.8f);g.DrawPath(&outline,&panel);
 return b;
}

// Load just the current selection on the preview worker. If a portrait is
// absent, malformed or unsupported, switch to the local catalog instead.
static Photo vehicleCard(const Car& car,const fs::path& images,const Photo& studio,bool prefer=true,bool* used=nullptr){
 if(used)*used=false;
 // Decode sheets only on the image worker. Use the stock frame and lettering.
 if(auto e=cardEdition(car)){
   if(prefer){
     auto n=e->tile/15,cell=e->tile%15;
     auto sheet=loadImage(images.parent_path()/L"standouts",string("atlas")+(n<10?"0":"")+to_string(n));
     if(sheet&&sheet->GetWidth()==1448&&sheet->GetHeight()==1086){
       int x=cell%3,y=cell/3;
       int x0=x*1448/3+2,x1=(x+1)*1448/3-2,y0=y*1086/5+2,y1=(y+1)*1086/5-2;
       auto pic=bitmap(508,227);
       bool ok=false;
       {Graphics draw(pic.get());draw.SetInterpolationMode(InterpolationModeHighQualityBicubic);
        ok=draw.DrawImage(sheet.get(),Rect(0,0,508,227),x0,y0,x1-x0,y1-y0,UnitPixel)==Ok;}
       if(ok){if(used)*used=true;return card(car,pic,studio,true);}
     }
   }
   auto base=named(e->base);
   return base?vehicleCard(*base,images,studio,prefer):Photo{};
 }
 const bool special=string_view(car.id)=="elegyventuras";
 if(prefer){
   auto p=loadImage(images.parent_path()/L"portraits",car.id);
   if(p && p->GetWidth()==508 && (p->GetHeight()==227||p->GetHeight()==248)){
     if(used)*used=true;
     return card(car,p,studio,true);
   }
 }
 auto p=loadImage(images,car.id);
 if(p)return card(car,p,studio);
 if(special){
   for(const auto& base:cars)if(string_view(base.id)=="elegy")
     return vehicleCard(base,images,studio,prefer,used);
 }
 return {};
}

static Pixels rgba(Photo p){
 Pixels out(CW*CH);BitmapData d{};Rect rc(0,0,CW,CH);
 if(p->LockBits(&rc,ImageLockModeRead,PixelFormat32bppARGB,&d)!=Ok)return out;
 for(int y=0;y<CH;y++)for(int x=0;x<CW;x++){
   auto v=((uint32_t*)((BYTE*)d.Scan0+y*d.Stride))[x];
   out[y*CW+x]=(v&0xff00ff00)|((v&255)<<16)|((v>>16)&255);
 }
 p->UnlockBits(&d);return out;
}
