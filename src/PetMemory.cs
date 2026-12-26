using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;

// Personal facts persist independently of the short conversation window.
sealed class PetMemory
{
    readonly string path;
    readonly List<string> facts = new List<string>();
    bool failed;
    public PetMemory(string file)
    {
        path = file;
        try
        {
            if (File.Exists(path))
            {
                var bytes =
                    ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);
                facts.AddRange(Encoding.UTF8.GetString(bytes).Split(new[] { '\n' },
                                                                    StringSplitOptions.RemoveEmptyEntries));
            }
        }
        catch
        {
            failed = true;
        }
    }
    void Commit(List<string> next)
    {
        if (failed)
            throw new IOException("记忆文件不可读");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        if (next.Count == 0)
        {
            File.Delete(path);
        }
        else
        {
            var encrypted = ProtectedData.Protect(Encoding.UTF8.GetBytes(string.Join("\n", next)), null,
                                                  DataProtectionScope.CurrentUser);
            var tmp = path + "." + Guid.NewGuid().ToString("N");
            File.WriteAllBytes(tmp, encrypted);
            if (File.Exists(path))
                File.Replace(tmp, path, null);
            else
                File.Move(tmp, path);
        }
        facts.Clear();
        facts.AddRange(next);
    }
    static string Clean(string s)
    {
        return Regex.Replace(s, @"\s+", " ").Trim(' ', '，', ',', '：', ':', '。', '！', '!', '~', '～');
    }
    static bool Sensitive(string text)
    {
        return Regex.IsMatch(text,
                             @"密码|口令|验证码|身份证|令牌|密钥|银行卡|手机号|住址|token|password|api.?key|" +
                             @"sk-|https?://|\d{7}|@",
                             RegexOptions.IgnoreCase);
    }
    static bool Name(string text)
    {
        return Regex.IsMatch(text, @"^(?:以后|今后)?(?:请)?(?:叫我|称呼我|我叫|我的名字是|我的昵称是)");
    }
    void Store(string fact)
    {
        var next = facts.Where(s => s != fact && !(Name(fact) && Name(s))).ToList();
        next.Add(fact);
        if (next.Count > 200)
            next.RemoveAt(0);
        Commit(next);
    }
    public bool Command(string text, out string response, out string remove)
    {
        response = null;
        remove = null;
        string t = Clean(text);
        if (Regex.IsMatch(t, @"^(?:爱莉(?:希雅)?[，, " +
                             @"]*)?(?:你还记得我什么|你记得我什么|你记住了什么|你记得哪些事|查看记忆|" +
                             @"我让你记住了什么)[？?]?$"))
        {
            response = failed ? "暂时无法读取之前的记录。"
                       : facts.Count == 0
                           ? "我还没记下特别的事。"
                           : string.Join("\n", facts.AsEnumerable().Reverse().Take(20).Select(s => "♡  " + s));
            return true;
        }
        var m = Regex.Match(
            t, @"^(?:爱莉(?:希雅)?[，, ]*)?(?:请|帮我|麻烦你)?(?:记住|记一下|记下)(?:这件事|这一点)?[，,:： ]*(.+)$");
        if (m.Success && !Regex.IsMatch(t, "[?？]$"))
        {
            string f = Clean(m.Groups[1].Value);
            if (f.Length == 0 || f.Length > 220)
                response = "换一句短一点的话告诉我吧。";
            else if (Sensitive(f))
                response = "这条可能包含敏感信息，我没有保存。";
            else
            {
                Store(f);
                response = "记好啦，下次聊天我也会记得♪";
            }
            return true;
        }
        var d = Regex.Match(t, @"^(?:爱莉(?:希雅)?[，, ]*)?(?:请|帮我)?(?:忘掉|忘记|别再记着)[，,:： ]*(.+)$");
        if (d.Success && !Regex.IsMatch(t, "[?？]$"))
        {
            string key = Clean(d.Groups[1].Value);
            bool all = Regex.IsMatch(key, "^(全部记忆|所有记忆|所有的记忆|全部的记忆)$");
            if (key.Length == 0)
            {
                response = "想让我忘记哪一件事呢？";
                return true;
            }
            var next =
                facts.Where(f => !all && f.IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0).ToList();
            if (next.Count == facts.Count && !all)
            {
                response = "我没找到对应的记忆，可以换成之前用的关键词。";
                return true;
            }
            Commit(next);
            remove = all ? "" : key;
            response = all ? "已清空长期记忆。" : "好，这件事已经忘掉啦。";
            return true;
        }
        return false;
    }
    public void Learn(string text)
    {
        var t = Clean(text);
        if (t.Length > 70 || t.Length < 3 || Sensitive(t) ||
            Regex.IsMatch(t, "[?？。！!，,；;]|别记|不要记|不想记|暂时|假设|如果|例如"))
            return;
        if (Name(t) || Regex.IsMatch(t, "^我(?:最喜欢|喜欢|不喜欢|偏爱|习惯|更喜欢|最爱).{1,40}$"))
            Store(t);
    }
    static int Rank(string fact, string ask)
    {
        int value = Name(fact) ? 4 : 0;
        for (int i = 0; i < ask.Length - 1; i++)
            if (fact.IndexOf(ask.Substring(i, 2), StringComparison.OrdinalIgnoreCase) >= 0)
                value += 2;
        return value;
    }
    public string[] Recall(string query)
    {
        return facts.AsEnumerable()
            .Reverse()
            .Where(s => Rank(s, query) > 0 ||
                        Regex.IsMatch(query, "记得|代号|偏好|爱好|推荐|关于我|昵称|称呼|名字"))
            .OrderByDescending(s => Rank(s, query))
            .Take(6)
            .ToArray();
    }
}
