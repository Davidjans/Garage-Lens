#include <windows.h>

#include "vision.h"
#include "art.h"
#include "stability.h"
int wmain(int argc,wchar_t**argv){
 winrt::init_apartment();auto engine=OcrEngine::TryCreateFromUserProfileLanguages(); if(!engine){puts("No OCR engine");return 2;}
 GdiplusStartupInput gi;ULONG_PTR tok;GdiplusStartup(&tok,&gi,nullptr);
 fs::path images=argc>1?fs::path(argv[1]):fs::path("../plugins/GarageLens/images");
 Catalog cat;int bad=0;
 auto studio=loadStudio(images.parent_path());if(!studio){puts("No studio.png");return 4;}
 auto variants=images.parent_path()/"variants.txt";
 cat.load(variants,false);
 ifstream lines(variants);string line;int count=0;
 while(getline(lines,line)){
   auto eq=line.find('=');if(eq==string::npos||line[0]=='#')continue;
   auto* c=cat.match(line.substr(0,eq));++count;
   if(!c||line.substr(eq+1)!=c->id){++bad;printf("variant mismatch: %s\n",line.c_str());}
 }
 if(count!=398)++bad;
 printf("%d aliases, %d errors\n",count,bad);
 for(string label:{"Elegy Venturas BLVD","Venturas BLVD Elegy","Venturas Blvd. Elegy","90 Annis Venturas BLVD Elegy","Elegy Venturas B...","Venturas BLVD El","Elegy Venturas BIVD","Venturas BLVD Elegy 90"}){
   auto c=cat.match(label);if(!c||string_view(c->id)!="elegyventuras"){bad++;printf("miss: %s\n",label.c_str());}
 }
 for(string label:{"90 Elegy","Elegy","Drifter Elegy","Chameleon Elegy"}){
   auto c=cat.match(label);if(!c||string_view(c->id)!="elegy")bad++;
 }
 if(cat.match("Venturas"))bad++;
 Selection s; Box a{412,142,310,67},b{421,221,310,67};
 s.observe(1000,a,&cars[0]);
 auto check=[&](uint64_t when,const Car* want){
    if((s.visible(when)?s.shown:nullptr)!=want){bad++;printf("Stability test failed at %llu\n",when);}
 };
 check(1050,&cars[0]);
 s.observe(1140,{},nullptr);s.observe(1280,{},nullptr);check(1340,&cars[0]);
 s.observe(1420,a,nullptr);check(1480,&cars[0]);
 s.observe(1580,a,&cars[1]);check(1580,&cars[0]);
 s.observe(1700,a,&cars[0]);check(1700,&cars[0]);
 s.observe(1840,b,&cars[1]);check(1840,&cars[1]);
 s.observe(1960,b,&cars[2]);s.observe(2080,b,&cars[2]);check(2080,&cars[2]);
 s.observe(2230,{},nullptr);s.observe(2370,{},nullptr);s.observe(2500,{},nullptr);
 check(2500,&cars[2]);s.observe(2690,{},nullptr);check(2690,&cars[2]);check(3140,nullptr);
 s.observe(3200,a,&cars[0]);check(4300,nullptr);
 // Continuous motion with changing coordinates, repeated OCR losses, phone pulses.
 s.clear();s.observe(10000,a,&cars[1],1050,true);
 for(int i=1;i<=150;i++){
   auto now=10000+i*115;
   bool ink=i%23==0;
   s.observe(now,ink?b:Box{},nullptr,1050,true,ink);
   check(now,&cars[1]);
 }
 s.observe(27380,b,&cars[2],1050,true);s.observe(27500,b,&cars[2],1050,true);
 check(27500,&cars[2]);
 s.observe(27600,a,nullptr,1050,true,false,true);
 s.observe(27720,a,nullptr,1050,true,false,true);check(27720,nullptr);
 s.observe(28000,a,&cars[1],1050,true);
 for(int j=1;j<=66;j++)s.observe(28000+j*100,{},nullptr,1050,true);
 check(34600,nullptr);s.clear();
 for(string label:{"vide","Empty","Garage","Request","ZZzzZZZ","Retour"})if(cat.match(label)){bad++;puts("unexpected label");}
 for(int i=0;i<10;i++) {
   s.observe(35000+i*250,a,&cars[1]);s.observe(35130+i*250,{},nullptr);
   check(35200+i*250,&cars[1]);
 }
 printf("Timing and negative tests complete, %d errors\n",bad);


 for(auto& c:cars)if(cat.match(c.name)!=&c){printf("ambiguous %s\n",c.name);bad++;}
 int portraits=0,baseCount=0;
 for(auto& c:cars){
   bool used=false;
   auto panel=vehicleCard(c,images,studio,true,&used);
   if(!panel){printf("missing %s\n",c.id);bad++;continue;}
   if(used)portraits++;
   if(fs::exists("previews"))savePng(panel.get(),fs::path("previews")/(string(c.id)+".png"));
   auto p=rgba(panel);if(!p[100*CW+100]||p[0])bad++;
   auto base=vehicleCard(c,images,studio,false);
   if(base)baseCount++;else bad++;
   if(used&&base&&rgba(base)==p)bad++;
 }
 printf("%d portraits, %d original images\n",portraits,baseCount);
 if(portraits!=194||baseCount!=281)bad++;
 printf("%llu entries, %d errors\n",std::size(cars),bad);
 for(int i=2;i<argc;i++){
 auto bm=(HBITMAP)LoadImage(nullptr,argv[i],IMAGE_BITMAP,0,0,LR_LOADFROMFILE|LR_CREATEDIBSECTION);
 if(!bm){puts("no image");return 1;}
 BITMAP b{};GetObject(bm,sizeof(b),&b); Frame f{b.bmWidth,b.bmHeight,Pixels(b.bmWidth*b.bmHeight)};
 BITMAPINFO bi{{sizeof(BITMAPINFOHEADER),f.w,-f.h,1,32,BI_RGB}};auto dc=CreateCompatibleDC(nullptr);
 GetDIBits(dc,bm,0,f.h,f.p.data(),&bi,DIB_RGB_COLORS); DeleteDC(dc);DeleteObject(bm);
 Frame cropped{1386,783,Pixels(1386*783)};
 if(f.w!=1600||f.h!=900)return 3;
 for(int y=0;y<783;y++)copy_n(f.p.begin()+(y+63)*1600+107,1386,cropped.p.begin()+1386*y);
 f=move(cropped);
 auto box=findRow(f);auto car=box.w?readCar(f,box,engine,cat):nullptr;
 printf("%d x=%g y=%g w=%g m=%g => %s\n",i,box.x,box.y,box.w,box.m,car?car->id:"-");
 if(car){
   // Shift, tilt and blur a captured phone list in memory. Suppress OCR
   // for the whole interval to isolate the independent HUD retention path.
   LabelTrace anchor(f,box);Selection drift;int renewals=0,softHits=0;
   drift.observe(1000,box,car,1050,true);
   for(int j=0;j<15;j++){
     Frame sim{f.w,f.h,Pixels(f.p.size())};
     int shift=(j*31)%132-65,dy=(j*53)%168-76;
     float tilt=((j%7)-3)*.039f;
     for(int y=3;y<f.h-3;y++)for(int x=3;x<f.w-3;x++){
       int X=x-shift,Y=y-dy-int(tilt*(X-box.x-box.w*.5f));
       if(X<2||X>=f.w-2||Y<3||Y>=f.h-3)continue;
       int pos=Y*f.w+X;
       int v=(light(f.p[pos])+light(f.p[pos-f.w])+light(f.p[pos+f.w]))/3;
       if(j%2==1)v=v*49/100;
       sim.p[y*f.w+x]=0xff000000u+v*0x010101u;
     }
     auto mb=findRow(sim);
     if(!mb.w){mb=findRow(sim,true);if(mb.w)softHits++;}
     LabelTrace ink(sim,mb);
     bool matched=anchor.matches(ink);
     if(matched)renewals++;
     auto time=1550+j*550;
     drift.observe(time,mb,nullptr,1050,true,matched);
     if(!drift.visible(time)||drift.shown!=car)bad++;
   }
   printf("Motion %s: %d/15 trace matches (%d soft frames), errors=%d\n",car->id,renewals,softHits,bad);
   if(renewals<3)bad++;
 }


 if(car){auto img=vehicleCard(*car,images,studio); if(img)savePng(img.get(),string(car->id)+".png");}
 }studio.reset();GdiplusShutdown(tok);return bad;
}
