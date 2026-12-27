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
 std::wstring log(path);log.resize(log.rfind(L'\\')+1);log+=L"rich.log";
 FILE *out=nullptr;if(_wfreopen_s(&out,log.c_str(),L"w, ccs=UTF-8",stdout))return 1;
 CoInitializeEx(nullptr,COINIT_APARTMENTTHREADED);
 ITfInputProcessorProfileMgr *m=nullptr;
 HRESULT hr=CoCreateInstance(CLSID_TF_InputProcessorProfiles,nullptr,CLSCTX_INPROC_SERVER,IID_PPV_ARGS(&m));if(!m)return 2;
 GUID c,p;CLSIDFromString(L"{A3F4CDED-B1E9-41EE-9CA6-7B4D0DE6CB0A}",&c);CLSIDFromString(L"{3D02CAB6-2B8E-4781-BA20-1C9267529467}",&p);
 WNDCLASS wc={};wc.hInstance=GetModuleHandle(NULL);wc.lpfnWndProc=DefWindowProc;wc.lpszClassName=L"AbaEditTest";wc.hbrBackground=(HBRUSH)(COLOR_WINDOW+1);RegisterClass(&wc);
 w=CreateWindowEx(WS_EX_TOPMOST,L"AbaEditTest",L"龙窝拼音 · 原生 TSF 输入测试",WS_OVERLAPPEDWINDOW|WS_VISIBLE,14,460,603,290,NULL,NULL,GetModuleHandle(NULL),NULL);
 LoadLibrary(L"Msftedit.dll");e=CreateWindowEx(WS_EX_CLIENTEDGE,L"RICHEDIT50W",L"",WS_VISIBLE|WS_CHILD|ES_MULTILINE|ES_WANTRETURN,12,20,550,176,w,0,GetModuleHandle(NULL),NULL);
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


 auto check=[&](const char* prefix,const char* code,const wchar_t* want,int select=VK_SPACE){
  tap(VK_ESCAPE);tap(VK_ESCAPE);SetWindowText(e,L"");tap(VK_HOME);
  for(auto p=prefix;*p;p++){
   if(*p=='_')tap(VK_SPACE);else if(*p=='!')tap(VK_RETURN);else if(*p=='<')tap(VK_LEFT);else tap(*p);
  }
  waitms(80);type(code);waitms(115);tap(select);waitms(125);
  wchar_t b[512]={};GetWindowText(e,b,512);
  wprintf(L"%hs | %hs => %ls [%ls] %ls\n",prefix,code,b,want,wcscmp(b,want)?L"FAIL":L"PASS");fflush(stdout);
 };
 auto toggle=[](){key(VK_CONTROL,false);key(VK_SHIFT,false);key(VK_SHIFT,true);key(VK_CONTROL,true);waitms(60);};
 tap(VK_HOME);type("QINKUAI");tap(VK_SPACE);toggle();type("CODEX");tap(VK_SPACE);toggle();type("DE");tap(VK_SPACE);waitms(120);
 wchar_t english[100]={};GetWindowText(e,english,100);wprintf(L"English => %ls %ls\n",english,wcscmp(english,L"勤快codex 的")?L"FAIL":L"PASS");
 check("CODEX!_","DE",L"codex 的");
 check("QINKUAI_","DE",L"勤快地");
 check("QINKUAI_","DE",L"勤快的",'2');
 check("RENZHEN_","DE",L"认真地");
 check("PAO_","DE",L"跑得");
 check("QINKUAI__","DE",L"勤快 地");
 check("QINKUAI_","DEGONGZUO",L"勤快地工作");
 check("GAOXING_","DE",L"高兴地");
 check("GAOXING_","DEHEN",L"高兴得很");
 check("MANMAN_","DE",L"慢慢地");
 check("CHANGGE_","DE",L"唱歌的");
 check("QINGQING_","DE",L"轻轻地");
 check("ZOU_","DE",L"走得");
 {
  bool found=false;
  for(int k=0;k<15&&!found;k++){
   tap(VK_ESCAPE);tap(VK_ESCAPE);SetWindowText(e,L"");tap(VK_HOME);type("XIE");waitms(100);
   for(int j=0;j<k/5;j++)tap(VK_NEXT);
   tap('1'+k%5);waitms(120);wchar_t chosen[80]={};GetWindowText(e,chosen,80);
   if(!wcscmp(chosen,L"写")){
    type("DE");waitms(110);tap(VK_SPACE);waitms(100);GetWindowText(e,chosen,80);
    wprintf(L"XIE (select 写) | DE => %ls %ls\n",chosen,wcscmp(chosen,L"写得")?L"FAIL":L"PASS");found=true;
   }
  }
  if(!found)wprintf(L"XIE no 写 found FAIL\n");
 }
 check("","XIEDEHAO",L"写得好");
 check("WOMEN_","DE",L"我们的");
 check("","WODEDIANNAO",L"我的电脑");
 check("","RENZHENDETAIDU",L"认真的态度");
 check("","DEDAO",L"得到");
 check("","JUEDE",L"觉得");
 check("WO_","DE",L"我的");
 check("","QINKUAIDE",L"勤快地");
 check("","QINKUAIDEREN",L"勤快的人");
 check("","QINKUAIDEGONGZUO",L"勤快地工作");
 check("QINKUAI_","DEREN",L"勤快的人");
 check("","PAODEKUAI",L"跑得快");
 check("","PAODEREN",L"跑的人");
 check("","DEGUO",L"德国");
 check("","JIDE",L"记得");
 check("","HUODE",L"获得");
 check("","YYDS",L"永远的神");
 check("","MRFZZMD",L"明日方舟终末地");
 check("QINKUAI_<","DE",L"勤的快");
 SetWindowText(e,L"");tap(VK_HOME);type("QINKUAI");tap(VK_SPACE);waitms(90);
 auto next=CreateWindowEx(WS_EX_CLIENTEDGE,L"RICHEDIT50W",L"Codex ",WS_VISIBLE|WS_CHILD|ES_MULTILINE,12,200,550,30,w,0,GetModuleHandle(NULL),NULL);
 SetFocus(next);e=next;waitms(180);SendMessage(e,EM_SETSEL,6,6);type("DE");waitms(120);tap(VK_SPACE);waitms(130);
 wchar_t b[512]={};GetWindowText(e,b,512);wprintf(L"switch => %ls %ls\n",b,wcscmp(b,L"Codex 的")?L"FAIL":L"PASS");
 }catch(const std::exception& ex){wprintf(L"stop %hs\n",ex.what());return 5;}

 DestroyWindow(w);m->Release();CoUninitialize();return 0;
}


