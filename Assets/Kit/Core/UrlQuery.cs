namespace Kit
{
    public static class UrlQuery
    {
        /// <summary>The value of <paramref name="name"/> in the address, empty when it has none, null when it is not there.</summary>
        public static string Value(string url, string name)
        {
            var start = url.IndexOf('?');
            if (start < 0) return null;
            foreach (var pair in url.Substring(start + 1).Split('#')[0].Split('&'))
            {
                var parts = pair.Split(new[] { '=' }, 2);
                if (parts[0] == name) return parts.Length == 2 ? parts[1] : "";
            }
            return null;
        }
    }
}
