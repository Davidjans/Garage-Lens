// Offline integration test for the Garage Lens card and HUD submission.
// Simulate the host window, phone input and public VISE canvas. Do not load a game.
#include <windows.h>
#include <cassert>
#include <cstdio>
static HWND fixtureWindow;
#define GetForegroundWindow() fixtureWindow
#include "../source/plugin.cpp"
#undef GetForegroundWindow
static const char* vehicleIds[]={"baller8","banshee","emerus","dominatorclassic"};
static const fs::path root=fs::absolute("plugins/GarageLens");

struct HostCapture{
 unsigned creates{},uploads{},draws{};
 float x{},y{},w{},h{};
 Pixels pixels;
 Photo frame(){
   auto c=bitmap(CW,CH);BitmapData d{};Rect bounds(0,0,CW,CH);
   assert(c->LockBits(&bounds,ImageLockModeWrite,PixelFormat32bppARGB,&d)==Ok);
   for(int j=0;j<CH;j++)for(int i=0;i<CW;i++){
     uint32_t v=pixels[j*CW+i];((uint32_t*)((BYTE*)d.Scan0+j*d.Stride))[i]=(v&0xff00ff00)|((v&255)<<16)|((v>>16)&255);
   }
   c->UnlockBits(&d);return c;
 }
};
static vise_draw_api_v1 testHost(HostCapture& cap){
 vise_draw_api_v1 draw{};draw.size=sizeof(draw);draw.ctx=&cap;
 draw.create_canvas=[](void* c,uint32_t w,uint32_t h)->uint32_t{assert(w==720&&h==432);++static_cast<HostCapture*>(c)->creates;return 5;};
 draw.update_canvas=[](void* c,uint32_t id,const uint8_t* p,size_t n,uint32_t stride)->int{
   assert(id==5&&stride==4*CW&&n==CW*CH*4);
   auto& ctx=*static_cast<HostCapture*>(c);ctx.uploads++;ctx.pixels.resize(CW*CH);
   memcpy(ctx.pixels.data(),p,n);return 1;
 };
 draw.draw_canvas=[](void* c,uint32_t id,float x,float y,float w,float h,float r,float g,float b,float a)->int{
   assert(id==5&&r==1&&g==1&&b==1&&a==1);
   auto& ctx=*static_cast<HostCapture*>(c);ctx.draws++;ctx.x=x;ctx.y=y;ctx.w=w;ctx.h=h;return 1;
 };
 draw.destroy_canvas=[](void*,uint32_t id){assert(id==5);};
 return draw;
}
static void run(){
 assert(fs::is_directory(root/"portraits"));
 State s;s.folder=root;
 auto config=root/"GarageLens.ini";
 auto setting=[&](const wchar_t* name){return GetPrivateProfileIntW(L"Preview",name,0,config.c_str());};
 s.xPercent=setting(L"LeftPercent")*.01f;s.yPercent=setting(L"TopPercent")*.01f;s.widthPercent=setting(L"WidthPercent")*.01f;
 s.portraits=setting(L"UsePortraits")!=0;assert(s.portraits);
 auto& list=s.reader.list;

 for(string id:vehicleIds){
  auto car=named(id);assert(car);

  auto model=find_if(begin(models),end(models),[&](auto& m){return id==m.id;});assert(model!=end(models));
  list.observe(list.make,model->hash);list.observe(list.label,model->hash);
 }
 assert(list.ready()&&list.count==4);
 HostCapture cap;auto draw=testHost(cap);
 s.worker=CreateThread(nullptr,0,threadMain,&s,0,nullptr);assert(s.worker);
 unsigned n=0;
 auto studio=loadStudio(root);
 fs::create_directories("build/previews");
 for(int index:{0,1,2,3,2,1,0}){
  string row=to_string(index),id=vehicleIds[index];
  phoneEvent(&s,vise::view("GLNative:row"),vise::view(row));
  auto car=named(id);assert(s.wanted==car);
  auto start=GetTickCount64();
  while(GetTickCount64()-start<4000){
   {lock_guard l(s.guard);if(s.panel.active&&s.panel.car==car)break;}
   Sleep(1);
  }
  {lock_guard l(s.guard);assert(s.panel.active&&s.panel.car==car&&s.panel.pixels);}
  ++n;
  bool used=false;auto direct=vehicleCard(*car,root/"images",studio,true,&used);assert(used&&direct);
  for(auto [w,h]:{pair{1920,1080},pair{2560,1440},pair{3840,2160},pair{3440,1440}}){
   phoneEvent(&s,vise::view("GLNative:pulse"),vise::view(""));
   draw.viewport_width=float(w);draw.viewport_height=float(h);
   auto draws=cap.draws;hud(&s,&draw);
   assert(s.publicHud&&cap.draws==draws+1&&cap.creates==1&&cap.uploads==n);
   assert(abs(cap.x-w*.15)<.01&&abs(cap.y-h*.34)<.01&&abs(cap.w-min(w*.21,h*.51))<.01&&abs(cap.h-cap.w*.6)<.01);
   assert(cap.x+cap.w<w&&cap.y+cap.h<h);
   if(n==1)printf("%dx%d HUD x=%.2f y=%.2f width=%.2f height=%.2f\n",w,h,cap.x,cap.y,cap.w,cap.h);
  }
  assert(cap.pixels==rgba(direct));
  assert(cap.pixels[0]==0&&cap.pixels.back()==0);
  auto exported=cap.frame();
  savePng(exported.get(),fs::path("build/previews")/(id+".png"));
  auto png=loadImage("build/previews",id);assert(png && rgba(png)==cap.pixels);
  printf("PASS %u %s -> %s, portrait loaded, RGBA exact, verified preview\n",n,id.c_str(),car->name);
 }
 s.running=false;assert(WaitForSingleObject(s.worker,4000)==WAIT_OBJECT_0);CloseHandle(s.worker);
 phoneEvent(&s,vise::view("GLNative:hide"),vise::view(""));hud(&s,&draw);
 assert(cap.draws==28&&cap.uploads==7);draw.destroy_canvas(&cap,s.canvas);
 printf("PASS | offline HUD | 4 portraits | 7 selections | 28 draw calls | hide OK\n");

 // Compose examples with the same native code as the preview worker.
 auto board=bitmap(1080,1008);
 Graphics g(board.get());
 g.Clear(0xff232427);
 g.SetInterpolationMode(InterpolationModeHighQualityBicubic);
 g.SetPixelOffsetMode(PixelOffsetModeHalf);
 const Car* examples[]={named("dominatorclassic"),named("elegyventuras"),named("baller8"),
                        &editions[184].card,&editions[172].card,named("emerus")};
 for(int i=0;i<6;i++){
   bool portrait=false;
   auto pic=vehicleCard(*examples[i],root/"images",studio,true,&portrait);
   assert(pic&&portrait);
   assert(g.DrawImage(pic.get(),Rect(24+(i%2)*528,24+(i/2)*328,504,302))==Ok);
 }
 savePng(board.get(),"build/previews/studio.png");
}
int main(){
 SetProcessDPIAware();
 fixtureWindow=CreateWindowExW(0,L"STATIC",L"Garage Lens test",WS_POPUP,0,0,1920,1080,nullptr,nullptr,GetModuleHandle(nullptr),nullptr);
 assert(fixtureWindow);
 GdiplusStartupInput arg;ULONG_PTR token{};if(GdiplusStartup(&token,&arg,nullptr)!=Ok)return 2;
 run();GdiplusShutdown(token);DestroyWindow(fixtureWindow);
}
