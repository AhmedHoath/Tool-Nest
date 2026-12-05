using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace Tool_Nest
{
    public static class PasswordGenerator
    {
        private const string Letters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string Digits = "0123456789";
        private const string Symbols = "!@#$%^&*()-_=+[]{}";

        public static string Generate(int length, bool includeSymbols)
        {
            if (length <= 0) return string.Empty;

            string set = Letters + Digits + (includeSymbols ? Symbols : "");
            var sb = new StringBuilder(length);
            for (int i = 0; i < length; i++)
            {
                sb.Append(set[RandomNumberGenerator.GetInt32(set.Length)]);
            }
            return sb.ToString();
        }
    }
}