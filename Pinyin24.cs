using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

sealed class Pinyin24 {
 internal sealed class Pick {
  internal string Word;internal int Take;internal bool Complete=true;
  internal Pick(string w,int n){Word=w;Take=n;}
 }
 readonly byte[] db;
 readonly int[] start;
 internal Pinyin24(string file){
  db=File.ReadAllBytes(file);
  var indexes=new List<int>(910000);
  for(int i=0;i<db.Length;i++)if(i==0||db[i-1]==10)indexes.Add(i);
  start=indexes.ToArray();
  foreach(string line in File.ReadLines(Path.Combine(Path.GetDirectoryName(file),"8105.dict.yaml"))){
   var cols=line.Split('\t');if(cols.Length>=2&&!line.StartsWith("#"))syll25.Add(cols[1]);
  }
  if(start.Length<10000)throw new InvalidDataException();
 }
 int Compare(int row,string s,bool prefix=false){
  int p=start[row];
  for(int i=0;i<s.Length;i++){int diff=db[p+i]-s[i];if(diff!=0)return diff;}
  return prefix||db[p+s.Length]==9?0:1;
 }
 int Lower(string key){
  int lo=0,hi=start.Length;
  while(lo<hi){int mid=(lo+hi)/2;if(Compare(mid,key)<0)lo=mid+1;else hi=mid;}
  return lo;
 }
 int Read(int row,out string word,out string py){
  int p=start[row];while(db[p++]!=9){}
  int begin=p;while(db[p]!=9)p++;word=Encoding.UTF8.GetString(db,begin,p-begin);
  int weight=0;p++;while(db[p]!=9)weight=weight*10+db[p++]-48;
  begin=++p;while(db[p]!=10)p++;py=Encoding.ASCII.GetString(db,begin,p-begin);
  return weight;
 }
 static bool Match(string py,string input){
  if(!input.Contains("'"))return true;
  var parts=input.Split('\'');int i=0;
  foreach(string x in parts){i+=x.Length;if(i<py.Length&&py[i]!=' ')return false;i++;}
  return true;
 }
 // Best weighted segmentation for each suffix, with an explicit cost per word.
 string Sentence(string raw){
  int n=raw.Length;double[] best=new double[n+1];string[] outp=new string[n+1];outp[n]="";
  for(int i=n-1;i>=0;i--){
   if(raw[i]=='\''){outp[i]=outp[i+1];best[i]=best[i+1];continue;}
   best[i]=double.NegativeInfinity;
   for(int j=i+1;j<=Math.Min(i+24,n);j++){
    if(outp[j]==null||raw[j-1]=='\'')continue;
    string sub=raw.Substring(i,j-i),code=sub.Replace("'","");
    int k=Lower(code);
    for(int h=k;h<start.Length&&h<k+24&&Compare(h,code)==0;h++){
     string word,py;int freq=Read(h,out word,out py);
     if(!Match(py,sub))continue;
     double rank=best[j]+Math.Log(1+freq)-(word.Length==1?20.6:17.2);
     if(rank>best[i]){best[i]=rank;outp[i]=word+outp[j];}
     break;
    }
   }
  }
  return outp[0];
 }
 // Enumerate possible syllable boundaries and visit only matching initials buckets.
 // Each syllable may be full, an initial, zh/ch/sh, or an unfinished final.
 sealed class Hit {public string Word,View; public double Score;}
 void Split25(string raw,int pos,string code,List<string> parts,List<Hit> hits,ref int budget){
  if(--budget<0||parts.Count>9)return;
  if(pos==raw.Length){
   if(parts.Count<2)return;
   string key="~"+code;int begin=Lower(key),found=0;
   for(int r=begin;r<start.Length&&Compare(r,key)==0&&found<18;r++){
    string w,py;int weight=Read(r,out w,out py);
    var syllables=py.Split(' ');if(syllables.Length!=parts.Count)continue;
    bool ok=true;double quality=0;
    for(int i=0;i<parts.Count;i++){
     string part=parts[i],syll=syllables[i];
     if(syll==part){quality+=1;continue;}
     if(!syll.StartsWith(part,StringComparison.Ordinal)){ok=false;break;}
     if(part=="zh"||part=="sh"||part=="ch")quality+=.5;
     else if(part.Length>1&&i+1<parts.Count){ok=false;break;}
    }
    if(ok){hits.Add(new Hit{Word=w,View=String.Join("'",parts),Score=Math.Log(1.0+weight)+quality*.85-.12*parts.Count});found++;}
   }
   return;
  }
  if(pos>=raw.Length||raw[pos]=='\''||parts.Count==9)return;
  string next=code+raw[pos],bucket="~"+next;
  int at=Lower(bucket);
  if(at>=start.Length||Compare(at,bucket,true)!=0)return;
  int end=raw.IndexOf('\'',pos);if(end<0)end=raw.Length;
  for(int j=Math.Min(pos+6,end);j>pos;j--){
   string part=raw.Substring(pos,j-pos);
   if(j<raw.Length&&part.Length>1&&part!="zh"&&part!="ch"&&part!="sh"&&!syll25.Contains(part))continue;
   parts.Add(part);
   Split25(raw,j<raw.Length&&raw[j]=='\''?j+1:j,next,parts,hits,ref budget);
   parts.RemoveAt(parts.Count-1);
  }
 }
 readonly HashSet<string> syll25=new HashSet<string>();
 internal string Display="";
 internal List<Pick> Find(string raw){
  Display=raw;
  string key=raw.TrimEnd('\'').Replace("'","");
  var result=new List<Pick>();var seen=new HashSet<string>();
  Action<string,int> add=(w,len)=>{if(!String.IsNullOrEmpty(w)&&seen.Add(w))result.Add(new Pick(w,len));};
  if(key.Length==0)return result;
  Action<string,int,int> exact=(code,n,cap)=>{
   int first=Lower(code);
   for(int r=first;r<start.Length&&r<first+cap&&Compare(r,code)==0;r++){
    string w,py;Read(r,out w,out py);
    if(Match(py,raw.Substring(0,n).TrimEnd('\''))){
     if(result.Count==0&&n==raw.Length)Display=py.Replace(' ','\'')+(raw.EndsWith("'")?"'":"");
     add(w,n);
    }
   }
  };
  exact(key,raw.Length,36);
  if(result.Count==0&&key.Length>5)add(Sentence(raw),raw.Length);
  if(key.Length>=2&&result.Count<12){
   var hits=new List<Hit>();int budget=260;
   Split25(raw.TrimEnd('\''),0,"",new List<string>(),hits,ref budget);
   foreach(var hit in hits.OrderByDescending(h=>h.Score).Take(24)){
    if(result.Count==0)Display=hit.View+(raw.EndsWith("'")?"'":"");
    add(hit.Word,raw.Length);
   }
  }
  if(result.Count==0&&key.Length<=5)add(Sentence(raw),raw.Length);
  if(key.Length>=2&&result.Count<6){
   var more=new List<KeyValuePair<int,string>>();
   for(int r=Lower(key),end=Math.Min(start.Length,r+450);r<end&&Compare(r,key,true)==0;r++){
    string w,py;int freq=Read(r,out w,out py);if(!raw.Contains("'"))more.Add(new KeyValuePair<int,string>(freq,w));
   }
   foreach(var pair in more.OrderByDescending(a=>a.Key).Take(6)){int before=result.Count;add(pair.Value,raw.Length);if(result.Count>before)result[before].Complete=false;}
  }
  for(int i=raw.Length-1;i>0&&result.Count<48;i--){
   string sub=raw.Substring(0,i);if(sub.EndsWith("'"))continue;
   int take=i+(raw[i]=='\''?1:0);
   exact(sub.Replace("'",""),take,12);
  }
  return result;
 }
 static readonly HttpClient client=new HttpClient(new HttpClientHandler{UseCookies=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(4),MaxResponseContentBufferSize=65536};
 // Only the composition is submitted, never the local conversion or surrounding text.
 internal static async Task<string> Online(string code){
  if(!System.Text.RegularExpressions.Regex.IsMatch(code,"^[a-z]{3,80}$"))return "";
  System.Net.ServicePointManager.SecurityProtocol|=System.Net.SecurityProtocolType.Tls12;
  using(var req=new HttpRequestMessage(HttpMethod.Get,"https://olimenew.baidu.com/py?input="+code+"&inputtype=py&resultcoding=utf-8")){
   req.Headers.UserAgent.ParseAdd("AbaNest/2.0 (Desktop pinyin input Windows)");
   using(var res=await client.SendAsync(req).ConfigureAwait(false)){
    res.EnsureSuccessStatusCode();
    var json=Encoding.UTF8.GetString(await res.Content.ReadAsByteArrayAsync().ConfigureAwait(false));
    var data=new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string,object>;
    if(Convert.ToString(data["status"])!="T"||Convert.ToString(data["errno"])!="0")return "";
    var top=((object[])((object[])((object[])data["result"])[0])[0]);
    string text=(string)top[0];
    if(!System.Text.RegularExpressions.Regex.IsMatch(text,@"^[\u3400-\u9fff]{2,40}$")||text.Length>code.Length)return "";
    // Reject a prefix-only conversion. The provider reports expanded syllables, not raw key count.
    var meta=top[2] as Dictionary<string,object>;
    if(meta==null||!meta.ContainsKey("pinyin"))return "";
    string py=(string)meta["pinyin"];
    if(py.Replace("'","").Length<code.Length-1||py.Split('\'').Length!=text.Length)return "";
    return text;
   }
  }
 }
}
