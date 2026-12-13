#pragma once
// The HUD owns the last confirmed model. A change of screen coordinates can
// help confirm a NEW reading, but is never evidence that the user left a row.
struct Selection {
 const Car *shown=nullptr,*pending=nullptr;
 uint64_t seenAt=0,deadline=0,pendingAt=0;
 float rowY=0,rowH=0;
 int emptyFrames=0;
 bool visible(uint64_t now)const{return shown&&now<deadline;}
 void clear(){*this={};}
 void observe(uint64_t now,const Box& box,const Car* detected,unsigned holdMs=1050,
              bool phone=false,bool sameInk=false,bool empty=false){
    if(!visible(now))clear();
    bool moved=shown&&box.w&&abs(box.y-rowY)>.65f*max(box.h,rowH);
    if(detected){
      emptyFrames=0;
      if(shown&&detected!=shown&&!moved&&(pending!=detected||now>pendingAt+410)){
         pending=detected;pendingAt=now;return;
      }
      pending=nullptr;shown=detected;
      rowY=box.y;rowH=box.h;seenAt=now;
    }else if(shown){
      if(empty&&box.w){
         if(++emptyFrames>=2){clear();return;}
      }else emptyFrames=0;
      if(sameInk&&box.w){seenAt=now;rowY=box.y;rowH=box.h;}
    }
    if(!shown)return;
    // The optional relay confirms that the phone is still present. Renew the
    // lease at each pulse, with a ceiling if the player entered another app.
    deadline=seenAt+holdMs;
    if(phone)deadline=max(deadline,min<uint64_t>(seenAt+6500,now+1450));
    if(!visible(now))clear();
 }
};
