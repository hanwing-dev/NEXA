#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <stdint.h>
#include <stdlib.h>

// No CLR transitions, allocations, UI calls or blocking waits inside either hook.
struct Snapshot { LONG held, distance, x, y, ox, oy, ready, error; LONGLONG started, epoch, invocation, presses, pulses, generation; };
struct TraceEvent { LONGLONG sequence,ticks,generation;LONG kind,held; };
struct Engine {
 TraceEvent trace[4096];volatile LONGLONG traceSequence;LONGLONG renewed;bool testMode;
 HWND owner; HANDLE replayThread,replayReady;DWORD replayTid;volatile LONG replayPending,replayed; HANDLE thread; DWORD tid; HHOOK mouse,keyboard; int trigger,tapDistance,tapMs; bool install;
 volatile LONG held,cancel,escape,interacted,distance,x,y,ox,oy,ready,error,stopping,blocked,allowedContext;
 volatile LONGLONG started,epoch,invocation,presses,pulses,gate,heartbeat,generation;
 HWND foreground; LONGLONG frequency;
};
static Engine* current=0;
static LONGLONG Now(){LARGE_INTEGER value;QueryPerformanceCounter(&value);return value.QuadPart;}
static void TraceAt(Engine* e,int kind,LONGLONG generation){LONGLONG seq=e->traceSequence+1;TraceEvent* item=&e->trace[(seq-1)%4096];InterlockedExchange64(&item->sequence,-seq);item->ticks=Now();item->generation=generation;item->kind=kind;item->held=e->held;InterlockedExchange64(&item->sequence,seq);InterlockedExchange64(&e->traceSequence,seq);}
static void Trace(Engine* e,int kind){TraceAt(e,kind,e->generation);}
static bool Fresh(Engine* e){return Now()-InterlockedCompareExchange64(&e->heartbeat,0,0)<e->frequency*2;}
static bool CanBegin(Engine* e){return e->testMode?!e->blocked:!e->blocked&&Fresh(e)&&GetForegroundWindow()==(HWND)InterlockedCompareExchange64(&e->gate,0,0)&&IsWindow(e->owner);}
static void Emit(Engine* e,UINT message,LONG x=0,LONG y=0){if(!PostMessageW(e->owner,message,(WPARAM)(INT_PTR)x,(LPARAM)(INT_PTR)y))Trace(e,15);}
static void Move(Engine* e,POINT p){e->x=p.x;e->y=p.y;LONG d=max(abs(p.x-e->ox),abs(p.y-e->oy));if(d>e->distance)e->distance=d;}
static void Begin(Engine* e,POINT p){e->cancel=e->interacted=e->distance=0;e->ox=e->x=p.x;e->oy=e->y=p.y;e->foreground=GetForegroundWindow();InterlockedExchange64(&e->started,Now());InterlockedExchange64(&e->invocation,InterlockedCompareExchange64(&e->epoch,0,0));InterlockedExchange(&e->held,1);InterlockedIncrement64(&e->generation);Trace(e,3);Emit(e,0x8070,(LONG)e->generation,0);}
static bool MouseDown(Engine* e,POINT p,bool allowed){InterlockedIncrement64(&e->presses);Trace(e,1);if(e->held){Trace(e,6);e->cancel=1;Emit(e,0x8005);if(!allowed)return true;}if(allowed){Begin(e,p);return true;}Trace(e,4);Trace(e,e->blocked?20:!Fresh(e)?21:GetForegroundWindow()!=(HWND)e->gate?22:23);return false;}
static bool IsTap(bool cancelled,bool interacted,int distance,int limit,LONGLONG elapsed,LONGLONG frequency,int ms){return !cancelled&&!interacted&&distance<=limit&&elapsed>=0&&elapsed<=frequency*ms/1000;}
static void QueueReplay(Engine* e){Trace(e,18);if(InterlockedIncrement(&e->replayPending)<=64){if(!PostThreadMessageW(e->replayTid,WM_APP+9,(WPARAM)e->trigger,(LPARAM)e->generation)){InterlockedDecrement(&e->replayPending);Trace(e,19);Emit(e,0x8051);}}else{InterlockedDecrement(&e->replayPending);Trace(e,19);Emit(e,0x8051);}}
static void End(Engine* e,POINT p,bool replay){Trace(e,2);Move(e,p);InterlockedIncrement64(&e->epoch);bool cancelled=e->cancel||!CanBegin(e)||GetForegroundWindow()!=e->foreground;bool tap=replay&&IsTap(cancelled,e->interacted!=0,e->distance,e->tapDistance,Now()-e->started,e->frequency,e->tapMs);InterlockedExchange(&e->held,0);Trace(e,tap?7:cancelled?5:8);Emit(e,tap||cancelled?0x8005:0x8004,p.x,p.y);
 if(tap)QueueReplay(e);}

static DWORD WINAPI Replay(void* argument){Engine* e=(Engine*)argument;MSG m;PeekMessageW(&m,0,0,0,PM_NOREMOVE);e->replayTid=GetCurrentThreadId();SetEvent(e->replayReady);while(GetMessageW(&m,0,0,0)>0){if(m.message!=WM_APP+9)continue;InterlockedDecrement(&e->replayPending);if(e->stopping)continue;InterlockedIncrement(&e->replayed);INPUT input[2]={};input[0].type=input[1].type=INPUT_MOUSE;bool middle=m.wParam==3;input[0].mi.dwFlags=middle?MOUSEEVENTF_MIDDLEDOWN:MOUSEEVENTF_XDOWN;input[1].mi.dwFlags=middle?MOUSEEVENTF_MIDDLEUP:MOUSEEVENTF_XUP;input[0].mi.mouseData=input[1].mi.mouseData=middle?0:(DWORD)m.wParam;if(e->install){UINT sent=SendInput(2,input,sizeof(INPUT));if(sent==1)SendInput(1,input+1,sizeof(INPUT));if(sent!=2)Emit(e,0x8051);PostThreadMessageW(e->tid,WM_APP+30,sent,m.lParam);}}return 0;}

static LRESULT CALLBACK Mouse(int n,WPARAM w,LPARAM l){Engine* e=current;if(n<0||!e)return CallNextHookEx(0,n,w,l);if(w==WM_MOUSEMOVE&&!e->held)return CallNextHookEx(0,n,w,l);const MSLLHOOKSTRUCT* m=(const MSLLHOOKSTRUCT*)l;if(m->flags&LLMHF_INJECTED)return CallNextHookEx(0,n,w,l);bool down=false,up=false;if(e->trigger==3){down=w==WM_MBUTTONDOWN;up=w==WM_MBUTTONUP;}else if(e->trigger!=4&&HIWORD(m->mouseData)==e->trigger){down=w==WM_XBUTTONDOWN;up=w==WM_XBUTTONUP;}
 if(!down&&!up&&w!=WM_MOUSEMOVE)InterlockedIncrement64(&e->epoch);
 if(!e->held&&(w==WM_LBUTTONUP||w==WM_RBUTTONUP))Emit(e,0x8006);
 if(down){if(MouseDown(e,m->pt,CanBegin(e)))return 1;}
 else if(up){if(e->held){End(e,m->pt,true);return 1;}Trace(e,12);}
 else if(e->held&&w==WM_MOUSEMOVE)Move(e,m->pt);
 else if(e->held&&w==WM_MOUSEWHEEL){if(e->cancel||!Fresh(e))return CallNextHookEx(0,n,w,l);e->interacted=1;Emit(e,0x8003,(SHORT)HIWORD(m->mouseData));return 1;}
 return CallNextHookEx(0,n,w,l);}
static LRESULT CALLBACK Keyboard(int n,WPARAM w,LPARAM l){Engine* e=current;if(n<0||!e)return CallNextHookEx(0,n,w,l);const KBDLLHOOKSTRUCT* k=(const KBDLLHOOKSTRUCT*)l;if(k->flags&LLKHF_INJECTED)return CallNextHookEx(0,n,w,l);bool down=w==WM_KEYDOWN||w==WM_SYSKEYDOWN;if(!(e->trigger==4&&k->vkCode==VK_F8))InterlockedIncrement64(&e->epoch);
 if(k->vkCode==VK_ESCAPE){if(down&&(e->held||e->escape)){e->escape=e->cancel=1;Emit(e,0x8005);return 1;}if(!down&&e->escape){e->escape=0;return 1;}}
 if(e->trigger==4&&k->vkCode==VK_F8){if(down)Trace(e,1);else if(!e->held)Trace(e,12);POINT p;GetCursorPos(&p);if(down){if(e->held)return 1;InterlockedIncrement64(&e->presses);if(CanBegin(e)){Begin(e,p);return 1;}}else if(e->held){End(e,p,false);return 1;}}
 return CallNextHookEx(0,n,w,l);}
static bool Renew(Engine* e){if(!e->install)return true;HMODULE module=0;GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS|GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,(LPCWSTR)&Mouse,&module);HHOOK mouse=SetWindowsHookExW(WH_MOUSE_LL,Mouse,module,0),keyboard=SetWindowsHookExW(WH_KEYBOARD_LL,Keyboard,module,0);if(!mouse||!keyboard){e->error=GetLastError();if(mouse)UnhookWindowsHookEx(mouse);if(keyboard)UnhookWindowsHookEx(keyboard);Trace(e,11);return false;}HHOOK oldMouse=e->mouse,oldKeyboard=e->keyboard;e->mouse=mouse;e->keyboard=keyboard;if(oldMouse)UnhookWindowsHookEx(oldMouse);if(oldKeyboard)UnhookWindowsHookEx(oldKeyboard);e->error=0;e->ready=1;e->renewed=Now();Trace(e,10);return true;}
static DWORD WINAPI Run(void* argument){Engine* e=(Engine*)argument;MSG m;PeekMessageW(&m,0,0,0,PM_NOREMOVE);e->tid=GetCurrentThreadId();current=e;e->replayReady=CreateEventW(0,TRUE,FALSE,0);e->replayThread=CreateThread(0,0,Replay,e,0,0);if(!e->replayReady||!e->replayThread||WaitForSingleObject(e->replayReady,1000)!=WAIT_OBJECT_0){e->error=ERROR_NOT_READY;goto cleanup;}
 if(e->install){HMODULE module=0;GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS|GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,(LPCWSTR)&Run,&module);e->mouse=SetWindowsHookExW(WH_MOUSE_LL,Mouse,module,0);if(!e->mouse)e->error=GetLastError();e->keyboard=SetWindowsHookExW(WH_KEYBOARD_LL,Keyboard,module,0);if(!e->keyboard)e->error=GetLastError();if(!e->mouse||!e->keyboard){Emit(e,0x8050);goto cleanup;}}
 e->renewed=Now();Trace(e,9);e->ready=1;SetThreadPriority(GetCurrentThread(),THREAD_PRIORITY_ABOVE_NORMAL);{
 UINT_PTR timer=SetTimer(0,0,16,0);while(!e->stopping&&GetMessageW(&m,0,0,0)>0){if(m.message==WM_TIMER){InterlockedIncrement64(&e->pulses);if(!e->held&&!e->escape&&e->replayPending==0&&Now()-e->renewed>e->frequency*60){if(!Renew(e))e->renewed=Now()-e->frequency*55;}if(e->held&&(!Fresh(e)||!IsWindow(e->owner))){e->cancel=1;Emit(e,0x8005);} }else if(m.message==WM_APP+30){TraceAt(e,m.wParam==2?16:17,(LONGLONG)m.lParam);}else if(m.message==WM_APP+20&&!e->held&&!e->escape&&e->replayPending==0){if(e->mouse)UnhookWindowsHookEx(e->mouse);if(e->keyboard)UnhookWindowsHookEx(e->keyboard);e->mouse=e->keyboard=0;e->ready=0;Trace(e,14);e->renewed=Now()-e->frequency*61;} }
 if(timer)KillTimer(0,timer);}
cleanup:e->ready=0;if(e->mouse)UnhookWindowsHookEx(e->mouse);if(e->keyboard)UnhookWindowsHookEx(e->keyboard);if(e->replayTid)PostThreadMessageW(e->replayTid,WM_QUIT,0,0);if(e->replayThread)WaitForSingleObject(e->replayThread,2000);current=0;return 0;}
extern "C" __declspec(dllexport) Engine* WINAPI NexaCreate(HWND owner,int trigger,int distance,int ms,int install){if(current)return 0;Engine* e=(Engine*)HeapAlloc(GetProcessHeap(),HEAP_ZERO_MEMORY,sizeof(Engine));if(!e)return 0;e->owner=owner;e->trigger=trigger;e->tapDistance=distance;e->tapMs=ms;e->install=install!=0;e->blocked=1;LARGE_INTEGER f;QueryPerformanceFrequency(&f);e->frequency=f.QuadPart;e->heartbeat=Now();e->thread=CreateThread(0,0,Run,e,0,0);if(!e->thread){HeapFree(GetProcessHeap(),0,e);return 0;}return e;}
extern "C" __declspec(dllexport) void WINAPI NexaGate(Engine* e,HWND foreground,int blocked){if(!e)return;InterlockedExchange64(&e->gate,(LONGLONG)foreground);InterlockedExchange(&e->blocked,blocked);InterlockedExchange64(&e->heartbeat,Now());}
extern "C" __declspec(dllexport) void WINAPI NexaRead(Engine* e,Snapshot* s){if(!e||!s)return;s->held=e->held||e->escape;s->distance=e->distance;s->x=e->x;s->y=e->y;s->ox=e->ox;s->oy=e->oy;s->ready=e->ready;s->error=e->error;s->started=InterlockedCompareExchange64(&e->started,0,0);s->epoch=InterlockedCompareExchange64(&e->epoch,0,0);s->invocation=InterlockedCompareExchange64(&e->invocation,0,0);s->presses=InterlockedCompareExchange64(&e->presses,0,0);s->pulses=InterlockedCompareExchange64(&e->pulses,0,0);s->generation=InterlockedCompareExchange64(&e->generation,0,0);}
extern "C" __declspec(dllexport) void WINAPI NexaCancel(Engine* e){if(e)InterlockedExchange(&e->cancel,1);}
extern "C" __declspec(dllexport) int WINAPI NexaDestroy(Engine* e){if(!e)return 1;e->stopping=1;for(int i=0;i<20&&!e->tid;i++)Sleep(1);if(e->tid)PostThreadMessageW(e->tid,WM_QUIT,0,0);if(WaitForSingleObject(e->thread,2000)!=WAIT_OBJECT_0)return 0;if(e->replayThread&&WaitForSingleObject(e->replayThread,0)!=WAIT_OBJECT_0)return 0;if(e->replayThread)CloseHandle(e->replayThread);if(e->replayReady)CloseHandle(e->replayReady);CloseHandle(e->thread);HeapFree(GetProcessHeap(),0,e);return 1;}
// Pure classification checks. No global input generation or hooks installed.
extern "C" __declspec(dllexport) int WINAPI NexaSelfTest(){int n=0;for(int distance=0;distance<20;distance++)for(int ms=0;ms<500;ms++){bool value=IsTap(false,false,distance,6,ms,1000,180);if(value!=(distance<=6&&ms<=180))return -1;++n;}if(IsTap(true,false,0,6,10,1000,180)||IsTap(false,true,0,6,10,1000,180)||IsTap(false,false,0,6,-1,1000,180))return -2;return n+3;}

extern "C" __declspec(dllexport) int WINAPI NexaBurstCheck(){Engine* e=NexaCreate(0,1,6,180,0);if(!e)return -1;for(int i=0;i<1000&&!e->ready;i++)Sleep(1);if(!e->ready){NexaDestroy(e);return -2;}for(int i=0;i<1000;i++){while(e->replayPending>=32)Sleep(1);QueueReplay(e);}for(int i=0;i<2000&&e->replayed<1000;i++)Sleep(1);int count=e->replayed;if(!NexaDestroy(e))return -3;return count;}

extern "C" __declspec(dllexport) int WINAPI NexaGestureRecoveryCheck(){Engine e={};LARGE_INTEGER f;QueryPerformanceFrequency(&f);e.frequency=f.QuadPart;POINT p={100,100};for(int i=0;i<1000;i++){if(!MouseDown(&e,p,true)||!e.held||e.generation!=i+1)return -1;LONGLONG generation=e.generation;InterlockedIncrement64(&e.presses);if(e.generation!=generation)return -2;if(i%3!=0)e.held=0;}return (int)e.generation;}

extern "C" __declspec(dllexport) int WINAPI NexaDrain(Engine* e,TraceEvent* output,int capacity,LONGLONG* cursor){if(!e||!output||!cursor||capacity<1)return 0;LONGLONG end=InterlockedCompareExchange64(&e->traceSequence,0,0),next=*cursor+1;if(next<end-4095)next=end-4095;int count=0;while(next<=end&&count<capacity){TraceEvent* item=&e->trace[(next-1)%4096];if(InterlockedCompareExchange64(&item->sequence,0,0)!=next)break;TraceEvent copy=*item;MemoryBarrier();if(InterlockedCompareExchange64(&item->sequence,0,0)!=next)break;output[count++]=copy;*cursor=next++;}return count;}
extern "C" __declspec(dllexport) int WINAPI NexaRandomCheck(){Engine* e=NexaCreate(0,1,6,180,0);if(!e)return -1;for(int i=0;i<1000&&!e->ready;i++)Sleep(1);e->testMode=true;POINT p={100,100};unsigned random=1234567;int count=0;for(int i=0;i<5000;i++){random=1664525*random+1013904223;e->blocked=(random%19)==0;bool accepted=MouseDown(e,p,!e->blocked);if(accepted){e->started=Now()-e->frequency*(random%401)/1000;if(random%13==0)e->cancel=1;if(random%17==0){e->interacted=1;Move(e,POINT{150,130});}End(e,p,true);}if(e->held){NexaDestroy(e);return -2;}while(e->replayPending>=32)Sleep(1);if(i%7==0)Sleep(random%3);count++;}if(!NexaDestroy(e))return -3;return count;}

extern "C" __declspec(dllexport) int WINAPI NexaTestHookRemoval(Engine* e){return e&&e->install&&PostThreadMessageW(e->tid,WM_APP+20,0,0);}

