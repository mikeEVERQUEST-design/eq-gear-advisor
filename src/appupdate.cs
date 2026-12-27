using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

// Looks in the shared download folder for a newer version, and replaces this exe with it once the player agrees.
// A download is only installed when its update.sig was made with our private key, whose public half is below.
static class AppUpdate {
    const string FolderPage = "https://drive.google.com/embeddedfolderview?id=1fickIaF0sWs88WqnGkx4jMocAowv-jU7";
    public const string FolderLink = "https://drive.google.com/drive/folders/1fickIaF0sWs88WqnGkx4jMocAowv-jU7";
    const string PublicKey = "<RSAKeyValue><Modulus>rsCu1RNZXSOiGLGH126XOI2dk/izwyaU52sSy8v63IE/UzH7Sxf1WgyPRX91sV/WZDI/BnZgzkDEM1gORNUEJqpd5ejbrat5xRFQIWVAFkmsd4Jye31bdopuIs+QEjAXSEoFf7B9yqBeypZrWZABrL9ng86iq4AVgbEiGM1rocMbq6JK7CYVzdAAVxsaa8+XCr1XKvC6Qha0isAm/mBL9HA/Al1T/8qYPEzOZcfTU1dZOsu1WJnNNzhug91GfVCgmgmdS0hn+uXFkaeOFIUEPee0wdJo9AHrc/mTjC7wAXxpiCAW+TKmejd7nfIuW1lLFGLA0JQk4xpKAuwRHgvdoPv17VlXzL5C4R7nsR3P1M/le+eKtqcuUSO3DUZAH6yXVunQlWmf4NVUGeIl6B020QPs2mMjbc64IR5kz+Ql8zpz1UfvQrkw9R/DsMK/F7yFk2/QqCrPvX61LSbhCS1LgutlGqsCwL8EGXu1c31InxxSN47uhhP/1Tmr5rajL8wZ</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
    const int Largest = 100 * 1024 * 1024;

    public class Release { public Version Version; public string Id; }

    // versions go 1.0, 1.1 ... 1.9, 1.10; the number is set once, in AssemblyVersion
    public static Version Current { get { var v = Assembly.GetExecutingAssembly().GetName().Version; return new Version(v.Major, v.Minor); } }
    public static string Number { get { return Current.ToString(); } }

    static byte[] Get(string url) {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = "EQGearAdvisor"; req.Timeout = 30000; req.ReadWriteTimeout = 30000;
        using (var res = req.GetResponse()) using (var s = res.GetResponseStream()) return ReadAll(s);
    }
    static byte[] ReadAll(Stream s) {
        var all = new MemoryStream(); var buffer = new byte[65536]; int n;
        while ((n = s.Read(buffer, 0, buffer.Length)) > 0) { all.Write(buffer, 0, n); if (all.Length > Largest) throw new InvalidDataException("The download is far too big."); }
        return all.ToArray();
    }

    // the newest version in the folder if it is newer than this one, else null
    public static Release Newer() {
        var page = Encoding.UTF8.GetString(Get(FolderPage));
        Release best = null;
        foreach (var entry in page.Split(new[] { "id=\"entry-" }, StringSplitOptions.None).Skip(1)) {
            var m = Regex.Match(entry, "^([A-Za-z0-9_-]+)\".*?class=\"flip-entry-title\">EQGearAdvisor-([0-9]{1,4}[.][0-9]{1,4})\\.zip<", RegexOptions.Singleline);
            if (!m.Success) continue;
            var v = new Version(m.Groups[2].Value);
            if (v > Current && (best == null || v > best.Version)) best = new Release { Version = v, Id = m.Groups[1].Value };
        }
        return best;
    }

    static readonly string[] Files = { "EQGearAdvisor.exe", "README.txt", "CHANGELOG.txt" };

    // the files of a release, only if they are the ones we signed for that version number
    public static Dictionary<string, byte[]> Open(byte[] zip, Version version) {
        var got = new Dictionary<string, byte[]>(); byte[] signature = null;
        using (var z = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read))
            foreach (var e in z.Entries) {
                var name = e.FullName.Substring(e.FullName.LastIndexOf('/') + 1);
                if (name != "update.sig" && !Files.Contains(name)) continue;
                using (var s = e.Open()) { if (name == "update.sig") signature = ReadAll(s); else got[name] = ReadAll(s); }
            }
        if (signature == null || Files.Any(f => !got.ContainsKey(f))) throw new InvalidDataException("The download is missing files.");
        var signed = new StringBuilder("EQGearAdvisor " + version + "\n");
        using (var sha = SHA256.Create())
            foreach (var f in Files) signed.Append(f + " " + BitConverter.ToString(sha.ComputeHash(got[f])).Replace("-", "").ToLowerInvariant() + "\n");
        using (var rsa = new RSACryptoServiceProvider()) {
            rsa.PersistKeyInCsp = false; rsa.FromXmlString(PublicKey);
            using (var sha = SHA256.Create())
                if (!rsa.VerifyData(Encoding.ASCII.GetBytes(signed.ToString()), sha, signature)) throw new InvalidDataException("The download's signature is wrong, so it was not installed.");
        }
        return got;
    }

    // Windows lets a running program be renamed but not overwritten, so the old one is moved aside first.
    // The name stays the same, so shortcuts keep working.
    public static void Install(Release r, string exe) {
        var files = Open(Get("https://drive.google.com/uc?export=download&id=" + r.Id), r.Version);
        var fresh = exe + ".new"; var old = exe + ".old" + DateTime.Now.Ticks;
        File.WriteAllBytes(fresh, files["EQGearAdvisor.exe"]);
        File.Move(exe, old);
        try { File.Move(fresh, exe); } catch { File.Move(old, exe); throw; }
        foreach (var name in Files.Skip(1)) {
            try { var path = Path.Combine(Path.GetDirectoryName(exe), name); if (File.Exists(path)) File.WriteAllBytes(path, files[name]); } catch { }
        }
    }

    // the copy moved aside last time; it can only be deleted once nothing is running it
    public static void CleanUp(string exe) {
        try { foreach (var f in Directory.GetFiles(Path.GetDirectoryName(exe), Path.GetFileName(exe) + ".old*")) try { File.Delete(f); } catch { } } catch { }
    }
}
