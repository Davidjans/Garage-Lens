// Garage Lens 0.4.1 — Windows x64, VISE 0.5.0
#include <windows.h>
#include <dwmapi.h>
#pragma comment(lib,"dwmapi.lib")
#include <atomic>
#include <mutex>
#include <fstream>
#include <vise.hpp>
#include "bridge.h"
#include "vision.h"
#include "art.h"
#include "stability.h"
namespace {
struct Display {
 shared_ptr<const Pixels> pixels;
 DWORD64 until=0;
 unsigned revision=0;
 bool active=false;
};
struct State {
 vise::Host host; ViseUiDrawBridge ui{};
 vise_handle_t tick{},hud{},phoneEvents[3]{};
 atomic<uint64_t> phonePulse{0},leaveUntil{0};
 atomic<bool> running{true},enabled{true};
 HANDLE worker=nullptr;
 mutex guard;
 Display panel;
 string note;DWORD64 noteUntil=0;
 uint32_t canvas=0,uploaded=0;
 double delay=0;bool prevL=false;
 fs::path folder;
 bool portraits=true;
 int interval=180; unsigned holdMs=1050;
 float xPercent=.15f,yPercent=.345f,widthPercent=.211f;
};
State* instance=nullptr;
HWND gameWindow(){
 HWND wnd=GetForegroundWindow();DWORD pid=0;GetWindowThreadProcessId(wnd,&pid);
 RECT r{}; if(!wnd||pid!=GetCurrentProcessId()||IsIconic(wnd)||!GetClientRect(wnd,&r)||r.right<720||r.bottom<480)return nullptr;
 return wnd;
}
void tell(State& s,string msg){
 lock_guard l(s.guard);s.note=std::move(msg);s.noteUntil=GetTickCount64()+2300;
}
void hide(State& s){
 lock_guard l(s.guard);s.panel.active=false;
}
// VISE Luau reports only phone lifetime and the edge of a back/select press.
void VISE_CALL phoneEvent(void* ctx,vise_str_view_t name,vise_str_view_t) noexcept {
 auto& s=*(State*)ctx;auto now=GetTickCount64();
 if(vise::view(name)=="GarageLens:open"){s.phonePulse=now;return;}
 if(vise::view(name)=="GarageLens:closed")s.phonePulse=0;
 s.leaveUntil=now+260;
 hide(s);
}
void detachPhone(State& s){
 for(auto h:s.phoneEvents)if(h.id)s.host.unsubscribe_event(h);
}
void VISE_CALL tick(void* ctx,double dt) noexcept try{
 auto& s=*(State*)ctx;
 s.delay-=dt;if(s.delay>0)return;s.delay=.08;
 if(!gameWindow())return;
 bool ctrl=(GetAsyncKeyState(VK_CONTROL)&0x8000)&&(GetAsyncKeyState(VK_SHIFT)&0x8000);
 bool l=ctrl&&(GetAsyncKeyState('L')&0x8000);
 if(l&&!s.prevL){s.enabled=!s.enabled.load();hide(s);tell(s,s.enabled?"Garage Lens   ON":"Garage Lens   OFF");}
 s.prevL=l;
}catch(...){}
void VISE_CALL hud(void* ctx,const vise_draw_api_v1* d) noexcept try{
 auto& s=*(State*)ctx;if(!d||!gameWindow())return;
 Display p;string note;
 {lock_guard l(s.guard);p=s.panel;if(s.noteUntil>GetTickCount64())note=s.note;}
 auto now=GetTickCount64();float W=d->viewport_width,H=d->viewport_height;
 if(W<100||H<100)return;
 if(!note.empty()&&d->draw_text){
   d->draw_rect(d->ctx,W*.31f,H*.083f,W*.38f,H*.05f,.04f,.09f,.13f,.94f,10);
   d->draw_text(d->ctx,W*.5f,H*.095f,vise::view(note),H/900.f,.43f,1.f,.85f,1.f,VISE_TEXT_ALIGN_CENTER);
 }
 if(!s.enabled||!p.active||p.until<=now||!p.pixels||p.pixels->empty())return;
 auto& ui=s.ui;
 if(!s.canvas)s.canvas=ui.create_canvas(ui.ctx,CW,CH);
 if(!s.canvas)return;
 if(s.uploaded!=p.revision){
   if(!ui.update_canvas(ui.ctx,s.canvas,(uint8_t*)p.pixels->data(),p.pixels->size()*4,CW*4))return;
   s.uploaded=p.revision;
 }
 float width=min(H*.51f,W*s.widthPercent),height=width*CH/CW;
 float x=min(W*s.xPercent,W-width),y=min(H*s.yPercent,H-height);
 ui.draw_canvas(ui.ctx,s.canvas,x,y,width,height,1,1,1,1);
}catch(...){}
// Ignore frames obscured by another top-level window. Limit capture to the game
// client area, and check the foreground again after the copy.
bool unobscured(HWND wnd,RECT rect){
 if(gameWindow()!=wnd)return false;
 RECT current{};if(!GetWindowRect(wnd,&current)||rect.left<current.left||rect.right>current.right||rect.top<current.top||rect.bottom>current.bottom)return false;
 int checked=0;
 for(HWND h=GetWindow(wnd,GW_HWNDPREV);h;h=GetWindow(h,GW_HWNDPREV)){
  if(++checked>512)return false;
  if(!IsWindowVisible(h)||IsIconic(h))continue;
  RECT other{},cut{};
  if(!GetWindowRect(h,&other)||!IntersectRect(&cut,&rect,&other))continue;
  if((cut.right-cut.left)<4||(cut.bottom-cut.top)<4)continue;
  DWORD pid=0;GetWindowThreadProcessId(h,&pid);
  if(pid==GetCurrentProcessId())continue;
  DWORD cloaked=0;
  if(SUCCEEDED(DwmGetWindowAttribute(h,DWMWA_CLOAKED,&cloaked,sizeof(cloaked)))&&cloaked)continue;
  if((GetWindowLongPtrW(h,GWL_EXSTYLE)&WS_EX_TRANSPARENT)!=0)continue;
  return false;
 }
 return true;
}
Frame sample(HWND wnd){
 RECT r{};if(!GetClientRect(wnd,&r))return {};
 POINT p{};if(!ClientToScreen(wnd,&p))return {};
 int H=r.bottom,W=r.right;if(H<480||W<720)return {};

 int sw=min(W,int(H*1.54)),sh=int(H*.87);
 int x=(W-sw)/2,y=int(.07*H);
 int w=int(900.*sw/H+.5),h=int(900.*sh/H+.5);
 RECT src{p.x+x,p.y+y,p.x+x+sw,p.y+y+sh};
 if(!unobscured(wnd,src))return {};
 Frame f{w,h,Pixels(size_t(w)*h)};
 HDC screen=GetDC(nullptr);if(!screen)return {};
 HDC dc=CreateCompatibleDC(screen);
 BITMAPINFO info{{sizeof(BITMAPINFOHEADER),w,-h,1,32,BI_RGB}};
 void* data=nullptr;auto dib=CreateDIBSection(screen,&info,DIB_RGB_COLORS,&data,nullptr,0);
 bool ok=false;
 if(dib&&dc&&data){
  auto old=SelectObject(dc,dib);SetStretchBltMode(dc,HALFTONE);SetBrushOrgEx(dc,0,0,nullptr);
  ok=StretchBlt(dc,0,0,w,h,screen,src.left,src.top,sw,sh,SRCCOPY)!=FALSE;
  GdiFlush();if(ok)memcpy(f.p.data(),data,f.p.size()*4);SelectObject(dc,old);
 }
 if(dib)DeleteObject(dib);if(dc)DeleteDC(dc);ReleaseDC(nullptr,screen);
 if(!ok||!unobscured(wnd,src))return {};
 return f;
}
void loop(State& s){
 if(!fs::exists(s.folder/L"images"/L"comet7.png"))s.host.log(VISE_LOG_INFO,"Garage Lens: optional catalog cache absent. Use Get_Images.exe for fallback images.");
 auto engine=OcrEngine::TryCreateFromUserProfileLanguages();
 if(!engine){auto langs=OcrEngine::AvailableRecognizerLanguages();if(langs.Size())engine=OcrEngine::TryCreateFromLanguage(langs.GetAt(0));}
 if(!engine){tell(s,"Garage Lens   /   Install Windows OCR");s.host.log(VISE_LOG_WARN,"Garage Lens: Windows OCR unavailable");return;}
 Catalog cat;
 cat.load(s.folder/L"variants.txt",false);
 cat.load(s.folder/L"aliases.txt",true);
 auto images=s.folder/L"images";
 const auto studio=loadStudio(s.folder);
 if(!studio)s.host.log(VISE_LOG_WARN,"Garage Lens: studio.png missing, using black backdrop");
 Selection selection;LabelTrace trace;
 // Reuse a small set of recent cards while moving up and down the list.
 struct Cached {const Car* car; shared_ptr<const Pixels> pixels;};
 vector<Cached> cache;auto next=GetTickCount64();
 s.host.log(VISE_LOG_INFO,"Garage Lens: Windows OCR ready");
 while(s.running){
   Sleep(18);if(!s.running)break;
   HWND wnd=gameWindow();
   if(!wnd||!s.enabled){hide(s);selection.clear();continue;}
   auto start=GetTickCount64();
   if(start<s.leaveUntil){selection.clear();hide(s);continue;}
   if(start<next)continue;
   uint64_t pulse=s.phonePulse.load();
   bool phone=pulse&&start>=pulse&&start-pulse<850;
   Frame f=sample(wnd);
   auto b=findRow(f);
   // A second pass tolerates lower contrast and gaps during motion blur.
   bool soft=false;
   if(!b.w&&selection.shown&&f.w){b=findRow(f,true);soft=b.w!=0;}
   LabelTrace ink(f,b);
   bool same=selection.shown&&trace.matches(ink);
   bool empty=!soft&&ink.blank&&b.w;
   const Car* candidate=nullptr;
   if(b.w){
     try{candidate=readCar(f,b,engine,cat);}catch(const winrt::hresult_error&){}
   }
   auto now=GetTickCount64();
   if(start<s.leaveUntil){selection.clear();hide(s);continue;}
   if(soft&&candidate!=selection.shown)candidate=nullptr;
   selection.observe(now,b,candidate,s.holdMs,phone,same,empty);
   if(candidate&&candidate==selection.shown)trace=ink;
   next=start+((selection.visible(now)||b.w)?115:s.interval);
   if(!selection.visible(now)){hide(s);continue;}
   const Car* car=selection.shown;
   auto it=find_if(cache.begin(),cache.end(),[car](const Cached& item){return item.car==car;});
   shared_ptr<const Pixels> pixels;
   if(it!=cache.end()){
      pixels=it->pixels;
      rotate(it,it+1,cache.end());
   }else{
      auto panel=vehicleCard(*car,images,studio,s.portraits);
      if(!panel){selection.clear();hide(s);continue;}
      pixels=make_shared<Pixels>(rgba(panel));
      if(cache.size()>=12)cache.erase(cache.begin());
      cache.push_back({car,pixels});
   }
   if(!s.enabled||gameWindow()!=wnd){hide(s);selection.clear();continue;}
   lock_guard guard(s.guard);auto& p=s.panel;
   if(start<s.leaveUntil){p.active=false;selection.clear();continue;}
   if(p.pixels!=pixels){p.pixels=std::move(pixels);p.revision++;}
   p.active=true;p.until=selection.deadline;
 }
}

DWORD WINAPI threadMain(void* arg){
 auto& s=*(State*)arg;
 SetThreadDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
 GdiplusStartupInput start;ULONG_PTR token=0;
 if(GdiplusStartup(&token,&start,nullptr)!=Ok)return 1;
 try{
   winrt::init_apartment();
   try{loop(s);}catch(...){s.host.log(VISE_LOG_WARN,"Garage Lens: preview thread stopped, check OCR and images");}
   winrt::uninit_apartment();
 }catch(...){s.host.log(VISE_LOG_WARN,"Garage Lens: WinRT unavailable");}
 GdiplusShutdown(token);return 0;
}
}
VISE_PLUGIN_ENTRY(const vise_host_api_v1* host,vise_plugin_info_v1* info) try{
 vise::Host api(host);if(api.check()!=VISE_OK||instance)return VISE_ERR_ABI_MISMATCH;
 if(vise::fill_info(info,"Garage Lens","0.4.1","Garage Lens contributors")!=VISE_OK)return VISE_ERR_INVALID_ARG;
 auto s=make_unique<State>();s->host=api;
 HMODULE self=nullptr;wchar_t file[2048]{};
 if(!GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS|GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,(LPCWSTR)&threadMain,&self)||!GetModuleFileNameW(self,file,2048))return VISE_ERR_UNAVAILABLE;
 s->folder=fs::path(file).parent_path()/L"GarageLens";
 auto cfg=s->folder/L"GarageLens.ini";
 auto setting=[&](const wchar_t* key,int d,int lo,int hi){return clamp(int(GetPrivateProfileIntW(L"Preview",key,d,cfg.c_str())),lo,hi);};
 s->portraits=setting(L"UsePortraits",1,0,1)!=0;
 s->interval=setting(L"ScanMs",180,100,900);
 s->holdMs=setting(L"HoldMs",1050,550,2400);
 s->xPercent=setting(L"LeftPercent",15,0,95)*.01f;
 s->yPercent=setting(L"TopPercent",34,0,95)*.01f;
 s->widthPercent=setting(L"WidthPercent",21,13,32)*.01f;
 using BridgeFn=int(VISE_CALL*)(void*,uint32_t);
 auto dll=GetModuleHandleW(L"vise_core.dll");
 auto bind=dll?(BridgeFn)GetProcAddress(dll,"vise_core_get_ui_bridge"):nullptr;
 if(!bind||!bind(&s->ui,sizeof(s->ui))||!s->ui.draw_canvas||!s->ui.create_canvas||!s->ui.update_canvas)return VISE_ERR_NOT_SUPPORTED;
 if(api.register_tick(tick,s.get(),&s->tick)!=VISE_OK)return VISE_ERR_UNAVAILABLE;
 if(api.register_hud(hud,s.get(),&s->hud)!=VISE_OK){api.unregister_tick(s->tick);return VISE_ERR_UNAVAILABLE;}
 const char* topics[]={"GarageLens:open","GarageLens:closed","GarageLens:leave"};
 for(int i=0;i<3;i++){
    if(api.subscribe_event(topics[i],phoneEvent,s.get(),&s->phoneEvents[i])!=VISE_OK){
       detachPhone(*s);for(auto& h:s->phoneEvents)h={};break;
    }
 }
 s->worker=CreateThread(nullptr,0,threadMain,s.get(),0,nullptr);
 if(!s->worker){detachPhone(*s);api.unregister_hud(s->hud);api.unregister_tick(s->tick);return VISE_ERR_UNAVAILABLE;}
 instance=s.release();api.log(VISE_LOG_INFO,"Garage Lens 0.4.1 loaded");return VISE_OK;
}catch(...){return VISE_ERR_INTERNAL;}
VISE_PLUGIN_SHUTDOWN(const vise_host_api_v1*){
 auto* s=instance;if(!s)return;
 s->running=false;detachPhone(*s);s->host.unregister_hud(s->hud);s->host.unregister_tick(s->tick);
 WaitForSingleObject(s->worker,INFINITE);CloseHandle(s->worker);
 if(s->canvas&&s->ui.destroy_canvas)s->ui.destroy_canvas(s->ui.ctx,s->canvas);
 delete s;instance=nullptr;
}
