// 除夕桌面 CnyDesk —— 中文还是英文：跟着系统走，系统是中文就中文，其他一律英文。C# 5 语法；不依赖 Windows。
// 春联、福字、灯笼、鞭炮盒子上的字一直是中文，那是味道。
using System;
using System.Globalization;

namespace CnyDesk
{
    public static class Lang
    {
        public static bool Zh = Find();
        // CNY_LANG：Mac 上由外壳告诉我们系统是什么语言；测试时也用它指定（zh / en）
        static bool Find()
        {
            string v = null; try { v = Environment.GetEnvironmentVariable("CNY_LANG"); } catch { }
            if (string.IsNullOrEmpty(v)) v = CultureInfo.CurrentUICulture.Name; return v.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        }
        public static string T(string zh, string en) { return Zh ? zh : en; }
    }
    // 一组随机挑着说的话，中英各一份
    public class Lines
    {
        readonly string[] zh, en; public Lines(string[] zh, string[] en) { this.zh = zh; this.en = en; }
        public int Length { get { return Lang.Zh ? zh.Length : en.Length; } } public string this[int i] { get { return Lang.Zh ? zh[i] : en[i]; } }
    }
}
