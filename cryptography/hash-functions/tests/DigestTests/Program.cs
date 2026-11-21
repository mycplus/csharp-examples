using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace MyCPlus.Cryptography.Tests;

/// <summary>Checks the .NET hash and HMAC classes against the published and independently
/// generated answers, one-shot, in chunks and split at every offset.</summary>
public static class Program
{
    private static int failures;

    private static void Check(bool ok, string what, string detail)
    {
        if (!ok)
        {
            failures++;
            Console.Out.Write($"FAIL {what}: {detail}\n");
        }
    }

    private static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();

    // The analyzers flag MD5 and SHA-1; the tests cover them on purpose.
#pragma warning disable CA5350, CA5351
    private static HashAlgorithm Create(string name) => name switch
    {
        "md5" => MD5.Create(),
        "sha1" => SHA1.Create(),
        "sha256" => SHA256.Create(),
        _ => throw new ArgumentException(name, nameof(name)),
    };

    private static byte[] Hmac(string name, byte[] key, byte[] data) => name switch
    {
        "md5" => HMACMD5.HashData(key, data),
        "sha1" => HMACSHA1.HashData(key, data),
        "sha256" => HMACSHA256.HashData(key, data),
        _ => throw new ArgumentException(name, nameof(name)),
    };
#pragma warning restore CA5350, CA5351

    private static List<string[]> Rows(string file) =>
        File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "vectors", file), Encoding.UTF8)
            .Where(l => l.Length > 0 && l[0] != '#')
            .Select(l => l.Split('\t'))
            .ToList();

    private static byte[] Pattern(int n)
    {
        byte[] m = new byte[n];
        for (int i = 0; i < n; i++)
            m[i] = (byte)((i * 31 + 7) & 0xFF);
        return m;
    }

    private static int KnownAnswers()
    {
        int count = 0;
        foreach (string[] f in Rows("known_answers.txt"))
        {
            if (f.Length != 4)
                continue;
            byte[] message = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat(f[2], int.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture))));
            using HashAlgorithm h = Create(f[0]);
            Check(Hex(h.ComputeHash(message)) == f[3], f[0], f[2]);
            for (int i = 0; i < message.Length; i += 7)    // 7-byte chunks
                h.TransformBlock(message, i, Math.Min(7, message.Length - i), null, 0);
            h.TransformFinalBlock([], 0, 0);
            Check(Hex(h.Hash!) == f[3], f[0], "7-byte chunks");
            count++;
        }
        return count;
    }

    private static int Lengths()
    {
        string[] names = ["md5", "sha1", "sha256"];
        int count = 0;
        foreach (string[] f in Rows("lengths.txt"))
        {
            int n = int.Parse(f[0], System.Globalization.CultureInfo.InvariantCulture);
            byte[] msg = Pattern(n);
            for (int i = 0; i < 3; i++)
            {
                using HashAlgorithm h = Create(names[i]);
                Check(Hex(h.ComputeHash(msg)) == f[1 + i], names[i], f[0]);
                if (n > 130)
                    continue;
                for (int cut = 0; cut <= n; cut++)         // split at every offset
                {
                    h.TransformBlock(msg, 0, cut, null, 0);
                    h.TransformFinalBlock(msg, cut, n - cut);
                    Check(Hex(h.Hash!) == f[1 + i], names[i], "split");
                    h.Initialize();
                }
            }
            count++;
        }
        return count;
    }

    private static int HmacVectors()
    {
        int count = 0;
        foreach (string[] f in Rows("hmac.txt"))
        {
            byte[] got = Hmac(f[0], Convert.FromHexString(f[1]), Convert.FromHexString(f[2]));
            Check(Hex(got) == f[3], "hmac-" + f[0], f[1]);
            // Compare in constant time, as a real verifier must.
            Check(CryptographicOperations.FixedTimeEquals(got, Convert.FromHexString(f[3])), "hmac-" + f[0], "FixedTimeEquals");
            count++;
        }
        return count;
    }

    public static int Main()
    {
        int ka = KnownAnswers();
        int ln = Lengths();
        int hm = HmacVectors();
        Check(CryptographicOperations.FixedTimeEquals([1, 2], [1, 2]) && !CryptographicOperations.FixedTimeEquals([1, 2], [1, 3]),
              "FixedTimeEquals", "");
        Console.Out.Write($"known answers: {ka}\n");
        Console.Out.Write($"message lengths: {ln} (each also split at every offset up to 130 bytes)\n");
        Console.Out.Write($"HMAC vectors: {hm}\n");
        Console.Out.Write($"failures: {failures}\n");
        return failures == 0 ? 0 : 1;
    }
}
