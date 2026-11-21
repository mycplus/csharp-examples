using System;
using System.Security.Cryptography;
using System.Text;

namespace MyCPlus.Cryptography;

/// <summary>MD5, SHA-1 and SHA-256 of three short messages, with System.Security.Cryptography.</summary>
public static class Program
{
    // The analyzers flag MD5 and SHA-1 (CA5351, CA5350). They are used here because the page is
    // about them, and each call says so with a suppression and a reason.
    private static string Md5Hex(byte[] data) =>
#pragma warning disable CA5351 // Do not use broken cryptographic algorithms: shown on purpose
        Convert.ToHexString(MD5.HashData(data)).ToLowerInvariant();
#pragma warning restore CA5351

    private static string Sha1Hex(byte[] data) =>
#pragma warning disable CA5350 // Do not use weak cryptographic algorithms: shown on purpose
        Convert.ToHexString(SHA1.HashData(data)).ToLowerInvariant();
#pragma warning restore CA5350

    private static string Sha256Hex(byte[] data) =>
        Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

    private static void Show(string text)
    {
        byte[] data = Encoding.UTF8.GetBytes(text);
        Console.Out.Write($"message: \"{text}\" ({data.Length} bytes)\n");
        Console.Out.Write($"  MD5     {Md5Hex(data)}\n");
        Console.Out.Write($"  SHA-1   {Sha1Hex(data)}\n");
        Console.Out.Write($"  SHA-256 {Sha256Hex(data)}\n");
    }

    public static void Main()
    {
        Show("");
        Show("abc");
        Show("The quick brown fox jumps over the lazy dog");
    }
}
