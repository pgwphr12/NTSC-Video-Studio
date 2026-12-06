// GPL-3.0-or-later. Read-only check; never runs downloaded files.
using System;
using System.Net;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
namespace NtscStudio {
    sealed class ReleaseInfo { public string tag_name {get;set;} public bool draft {get;set;} public bool prerelease {get;set;} }
    static class UpdateChecker {
        public const string Repository="https://github.com/pgwphr12/NTSC-Video-Studio";
        public const string Current="0.0.6.1";
        public static Version ParseVersion(string tag) {
            var match=Regex.Match(tag??"",@"^[vV]?(\d+\.\d+\.\d+(?:\.\d+)?)$");
            Version result;if(!match.Success||!Version.TryParse(match.Groups[1].Value,out result))return null;
            return new Version(result.Major,result.Minor,result.Build,Math.Max(0,result.Revision));
        }
        public static string ParseLatest(string json) {
            var release=new JavaScriptSerializer {MaxJsonLength=1048576}.Deserialize<ReleaseInfo>(json);
            if(release==null||release.draft||release.prerelease||ParseVersion(release.tag_name)==null)throw new Exception("정식 릴리스 버전 정보를 확인할 수 없습니다.");
            return release.tag_name;
        }
        public static Task<string> Latest() {return Task.Run(()=>{
            ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
            var request=(HttpWebRequest)WebRequest.Create("https://api.github.com/repos/pgwphr12/NTSC-Video-Studio/releases/latest");
            request.UserAgent="NTSC-Video-Studio/"+Current;request.Accept="application/vnd.github+json";request.Timeout=8000;request.ReadWriteTimeout=8000;
            using(var response=request.GetResponse())using(var stream=response.GetResponseStream())using(var memory=new MemoryStream()) {
                var buffer=new byte[4096];int count;
                while((count=stream.Read(buffer,0,buffer.Length))>0){if(memory.Length+count>1048576)throw new Exception("업데이트 응답이 너무 큽니다.");memory.Write(buffer,0,count);}
                return ParseLatest(Encoding.UTF8.GetString(memory.ToArray()));
            }
        });}
    }
}
