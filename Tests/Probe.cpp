#include <vector>
#include <windows.h>
#include <windows.h>
#include <msctf.h>
#include <stdio.h>
#include <string>
#include <stdexcept>
HWND w,e;
void waitms(int ms){
 auto end=GetTickCount64()+ms;MSG msg;
 do{while(PeekMessage(&msg,NULL,0,0,PM_REMOVE)){TranslateMessage(&msg);DispatchMessage(&msg);}Sleep(4);}while(GetTickCount64()<end);
}
void key(int k,bool up){
 if(w!=GetForegroundWindow()||GetFocus()!=e)throw std::runtime_error("focus lost");
 INPUT input={};input.type=INPUT_KEYBOARD;input.ki.wVk=k;input.ki.wScan=MapVirtualKey(k,MAPVK_VK_TO_VSC);input.ki.dwFlags=up?KEYEVENTF_KEYUP:0;
 SendInput(1,&input,sizeof input);waitms(12);
}
void tap(int k){key(k,false);key(k,true);}
void type(const char*s){while(*s){tap(*s=='\''?VK_OEM_7:*s);s++;}}

struct Trial {std::string code;int selection,pause;bool manual;};
int WINAPI wWinMain(HINSTANCE,HINSTANCE,LPWSTR,int){
 wchar_t path[32768]={};if(!GetModuleFileNameW(NULL,path,32768))return 1;
 std::wstring log(path);log.resize(log.rfind(L'\\')+1);log+=L"probe.log";
 FILE *out=nullptr;if(_wfreopen_s(&out,log.c_str(),L"w, ccs=UTF-8",stdout))return 1;
 CoInitializeEx(nullptr,COINIT_APARTMENTTHREADED);
 ITfInputProcessorProfileMgr *m=nullptr;
 HRESULT hr=CoCreateInstance(CLSID_TF_InputProcessorProfiles,nullptr,CLSCTX_INPROC_SERVER,IID_PPV_ARGS(&m));if(!m)return 2;
 GUID c,p;CLSIDFromString(L"{A3F4CDED-B1E9-41EE-9CA6-7B4D0DE6CB0A}",&c);CLSIDFromString(L"{3D02CAB6-2B8E-4781-BA20-1C9267529467}",&p);
 WNDCLASS wc={};wc.hInstance=GetModuleHandle(NULL);wc.lpfnWndProc=DefWindowProc;wc.lpszClassName=L"AbaEditTest";wc.hbrBackground=(HBRUSH)(COLOR_WINDOW+1);RegisterClass(&wc);
 w=CreateWindowEx(WS_EX_TOPMOST,L"AbaEditTest",L"龙窝拼音 · 原生 TSF 输入测试",WS_OVERLAPPEDWINDOW|WS_VISIBLE,14,460,603,290,NULL,NULL,GetModuleHandle(NULL),NULL);
 e=CreateWindowEx(WS_EX_CLIENTEDGE,L"EDIT",L"",WS_VISIBLE|WS_CHILD|ES_MULTILINE|ES_WANTRETURN,12,20,550,176,w,0,GetModuleHandle(NULL),NULL);
 ShowWindow(w,SW_SHOW);SetForegroundWindow(w);SetActiveWindow(w);SetFocus(e);waitms(1300);
 hr=m->ActivateProfile(TF_PROFILETYPE_INPUTPROCESSOR,0x804,c,p,0,TF_IPPMF_FORPROCESS|TF_IPPMF_DONTCARECURRENTINPUTLANGUAGE);
 waitms(900);
 SetForegroundWindow(w);waitms(1250);SetFocus(e);waitms(150);
 wchar_t cl[100]={};GetClassName(GetForegroundWindow(),cl,99);wprintf(L"foreground=%s\n",cl);
 wprintf(L"own=%d focus=%d\n",w==GetForegroundWindow(),GetFocus()==e);
 TF_INPUTPROCESSORPROFILE a={};m->GetActiveProfile(GUID_TFCAT_TIP_KEYBOARD,&a);wprintf(L"Activate %lx Weasel=%d\n",hr,IsEqualGUID(a.guidProfile,p));
 if(!IsEqualGUID(a.guidProfile,p))return 4;
 try{
 wprintf(L"client=%u\n",GetCurrentProcessId());



 const char* cases[][2]={{"NIHAO",""},{"XIAOLONG",""},{"QINKUAI","DE"},{"PAO","DE"},{"WO","ZAI"},{"MINGTIAN","ZAI"},{"XIAN","ZUO"},{"GONG","ZUO"},{"ZHONGGUO","REN"},{"RENGONG","ZHINENG"},{"YINHANG","ZHANGHAO"},{"GONGZUO","SHI"},{"MOXING","XUNLIAN"},{"KAIFA","HUANJING"},{"","MINGTIANZAILAI"},{"","WOZAIGONGSI"},{"","ZUOYIGEMOXING"},{"","ZUOWEICANKAO"},{"","ZHEJIANSHI"},{"","ZHEYIZHONGFANGSHI"},{"","NAGEDONGXI"},{"","NAGEBIJIAOHAO"},{"","ZHUGEZHANGHAO"},{"","SANWEIMOXING"},{"","ZHEGESHIPINHENMOXING"},{"","WOXIANGWANMINGRIFANGZHOUZHONGMODI"}};
 for(auto& pair:cases){
  tap(VK_ESCAPE);tap(VK_ESCAPE);SetWindowText(e,L"");tap(VK_HOME);
  for(int i=0;i<2;i++){
   if(!*pair[i])continue;
   type(pair[i]);waitms(58);tap(VK_SPACE);waitms(88);
   HWND h=FindWindowEx(NULL,NULL,L"WeaselPanel",NULL);
   while(h){if(IsWindowVisible(h)){RECT r;GetWindowRect(h,&r);wprintf(L"panel(%dx%d) ",r.right-r.left,r.bottom-r.top);}h=FindWindowEx(NULL,h,L"WeaselPanel",NULL);}
  }
  wchar_t text[512]={};GetWindowText(e,text,512);
  wprintf(L"%hs/%hs %ls\n",pair[0],pair[1],text);fflush(stdout);
 }
 }catch(const std::exception& ex){wprintf(L"stop %hs\n",ex.what());return 5;}

 DestroyWindow(w);m->Release();CoUninitialize();return 0;
}


