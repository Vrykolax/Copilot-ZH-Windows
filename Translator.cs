using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// Offline dictionary. No external services, model or remote update logic.
internal sealed class Translator {
    readonly Dictionary<string,string> words=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    static readonly Regex spaces=new Regex(@"\s+");
    static readonly Regex filter=new Regex("^No items match [“\"](.{1,65})[”\"]\\.?$");
    static readonly Regex count=new Regex(@"^(\d+)\s+(improvements? available|files? changed|changes?|issues?|commits?|pull requests?|sessions?|results?|days? ago|hours? ago|minutes? ago|seconds? ago|unread notifications?|repositories|tasks?)\.?$",RegexOptions.IgnoreCase);
    static readonly Regex progress=new Regex(@"^(Downloading|Installing|Loading|Processing|Cloning|Indexing|Updating)(?:\s*[:.…]*\s*)(\d{1,3}%|\d+/\d+)$",RegexOptions.IgnoreCase);
    static readonly Regex empty=new Regex(@"^No (open |closed |matching )?(issues|pull requests|projects|repositories|sessions|results|files|changes|branches|automations|skills|plugins)(?: found| yet| available)?\.?$",RegexOptions.IgnoreCase);
    static readonly Regex baseBranch=new Regex(@"^Base branch, ([a-zA-Z0-9_.\-/]{1,55})$");
    static readonly Regex percent=new Regex(@"^(?:Chat messages quota: )?(\d{1,3}%) used(?:, Ctrl \+ Shift \+ U)?$");
    static readonly Regex error=new Regex("^Error: Failed to browse marketplace \"([a-zA-Z0-9_-]{1,45})\"\\..*timed out$");
    static string Clean(string s) {
        return spaces.Replace(s.Trim().Replace('’','\'').Replace("…","...").Replace('\u00a0',' ')," ");
    }
    public int Count { get{return words.Count;} }
    public Translator(){
        foreach(string file in new[]{"community.txt","labels.txt"}){
            using(var input=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(file))){
                string line;
                while((line=input.ReadLine())!=null){
                    int k=line.IndexOf('|');
                    if(k>0 && k<line.Length-1) words[Clean(line.Substring(0,k))]=line.Substring(k+1);
                }
            }
        }
    }
    string Word(string key) {
        string s;return words.TryGetValue(key,out s)?s:null;
    }
    public string Get(string raw){
        if(string.IsNullOrWhiteSpace(raw)||raw.Length>500)return null;
        string n=Clean(raw);
        if(n.StartsWith("Mode: "))return Word(n.Substring(6).Split(',')[0]);
        if(n.StartsWith("Default, model and reasoning"))return "\u9ed8\u8ba4";
        if(n.StartsWith("Environment: "))return Word(n.Substring(13));
        if(n.StartsWith("Workspace: Current checkout"))return "\u5f53\u524d\u76ee\u5f55";
        if(n.StartsWith("Workspace: New worktree"))return "\u65b0\u5de5\u4f5c\u533a";
        if(n.StartsWith("Connect ")&&n.Length<65)return "\u8fde\u63a5";
        if(n.StartsWith("Install: ")&&n.Length<65)return "\u5b89\u88c5";
        if(n.StartsWith("Filter by type: "))return Word(n.Substring(16));
        string exact=Word(n);
        if(exact!=null)return exact;
        Match m=filter.Match(n);
        if(m.Success){
            var title=Word(m.Groups[1].Value);
            return title==null ? null : "没有符合「"+title+"」的项目";
        }
        if(n.StartsWith("Filter: ")){
            string s=Word(n.Substring(8));return s==null?null:"筛选 · "+s;
        }
        if(n.StartsWith("Tool permissions, ")){
            var s=Word(n.Substring(18));return s==null?null:"工具权限 · "+s;
        }
        m=baseBranch.Match(n);if(m.Success)return "基础分支 · "+m.Groups[1].Value;
        m=progress.Match(n);if(m.Success)return (Word(m.Groups[1].Value)??"处理中")+" "+m.Groups[2].Value;
        m=percent.Match(n);if(m.Success)return "已用 "+m.Groups[1].Value;
        m=empty.Match(n);if(m.Success){var k=Word(m.Groups[2].Value);if(k!=null)return "暂无"+(Word(m.Groups[1].Value.Trim())??"")+k;}
        m=error.Match(n);if(m.Success)return "加载插件市场超时 · "+m.Groups[1].Value;
        m=count.Match(n);
        if(m.Success){
            string unit=m.Groups[2].Value.ToLowerInvariant();
            string num=m.Groups[1].Value;
            if(unit.StartsWith("improvement"))return num+" 条改进建议";
            if(unit.StartsWith("file"))return num+" 个文件有变更";
            if(unit.StartsWith("unread"))return num+" 条未读通知";
            if(unit.EndsWith(" ago")){
                var t=unit.Split(' ')[0].TrimEnd('s');
                return num+(t=="day"?" 天":t=="hour"?" 小时":t=="minute"?" 分钟":" 秒")+"前";
            }
            string k=Word(unit)??Word(unit.TrimEnd('s')+"s"); if(k!=null)return k+" · "+num;
        }
        if(n.EndsWith("...")){string k=Word(n.Substring(0,n.Length-3));if(k!=null)return k+"…";}
        return null;
    }
}
