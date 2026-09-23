using System.Security.Cryptography;

namespace LandingBuilder.Core.Services;

public static class Nanoid
{
    private const string Alphabet = "useandom-26T198340PX75pxJACKVERYMINDBUSHWOLF_GQZbfghjklqvwyzrict";

    public static string Generate(int size = 21)
    {
        var bytes = RandomNumberGenerator.GetBytes(size);
        var result = new char[size];
        for (var i = 0; i < size; i++)
        {
            result[i] = Alphabet[bytes[i] % Alphabet.Length];
        }
        return new string(result);
    }
}