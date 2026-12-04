using System;
using UnityEngine;

namespace ElephantHunt
{
    public static class WebQueryParameters
    {
        public static bool IsTrue(string parameterName)
        {
            string url = Application.absoluteURL;
            if (string.IsNullOrEmpty(url))
                return false;

            int queryStart = url.IndexOf('?');
            if (queryStart < 0)
                return false;

            int fragmentStart = url.IndexOf('#', queryStart + 1);
            string query = fragmentStart < 0
                ? url.Substring(queryStart + 1)
                : url.Substring(queryStart + 1, fragmentStart - queryStart - 1);

            foreach (string pair in query.Split('&'))
            {
                int separator = pair.IndexOf('=');
                string key = Decode(separator < 0 ? pair : pair.Substring(0, separator));
                if (!string.Equals(key, parameterName, StringComparison.OrdinalIgnoreCase))
                    continue;

                string value = separator < 0 ? string.Empty : Decode(pair.Substring(separator + 1));
                if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static string Decode(string value)
        {
            try
            {
                return Uri.UnescapeDataString(value.Replace('+', ' '));
            }
            catch (UriFormatException)
            {
                return value;
            }
        }
    }
}
