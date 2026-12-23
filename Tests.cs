using System;
class Tests {
    static int Main(){
        var tr=new Translator();
        string[,] cases={
            {"New","新建"},{"Issues","问题与任务"},{"Search settings…","搜索设置…"},
            {"Generate a changelog from recent commits grouped by type.","按类型整理最近的提交，生成更新日志"},
            {"No items match \"Authored by me\".","没有符合「我发起的」的项目"},
            {"No items match \"private user text\".",null},
            {"Mode: Interactive, Ctrl + Shift + M","交互"},
            {"Workspace: New worktree, branch: main","新工作区"},
            {"Environment: This computer","这台电脑"},
            {"Base branch, feature/navigation","基础分支 · feature/navigation"},
            {"Filter by type: All types","全部类型"},
            {"3 files changed","3 个文件有变更"},{"23 minutes ago","23 分钟前"},
            {"Downloading 27%","下载中 27%"},{"Chat messages quota: 49% used, Ctrl + Shift + U","已用 49%"},
            {"Update or generate documentation from the source.","根据源码更新或生成项目文档"},
            {"Scan for security vulnerabilities and fix them.","检查并修复安全漏洞"},
            {"1 improvement available","1 条改进建议"},
            {"MyCustomRepo-12",null},{"README.md",null},{"",null},{null,null},
            {"print('hello')",null},{"我的问题",null},{"new string('x', 500)",null}
        };
        int errors=0;
        for(int i=0;i<cases.GetLength(0);i++){
            string got=tr.Get(cases[i,0]);
            if(got!=cases[i,1]){Console.WriteLine("Mismatch {0}: {1} -> {2}",i,cases[i,0],got);errors++;}
        }
        Console.WriteLine("{0} dictionary entries, {1} tests, {2} failed",tr.Count,cases.GetLength(0),errors);
        return errors>0?1:0;
    }
}
