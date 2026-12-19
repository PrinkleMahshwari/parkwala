namespace ParkWala.API.Helpers
{
    public static class EnvLoader
    {
        public static void Load(string fileName = ".env")
        {
            var candidates = new[]
            {
                Path.Combine(Directory.GetCurrentDirectory(), fileName),
                Path.Combine(AppContext.BaseDirectory, fileName)
            };

            var filePath = candidates.FirstOrDefault(File.Exists);
            if (filePath is null) return;

            foreach (var rawLine in File.ReadAllLines(filePath))
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                    continue;

                if (line.StartsWith("export ", StringComparison.Ordinal))
                    line = line["export ".Length..].Trim();

                var sep = line.IndexOf('=');
                if (sep <= 0) continue;

                var key = line[..sep].Trim();
                var value = line[(sep + 1)..].Trim();

                if (value.Length >= 2 &&
                    ((value.StartsWith('"') && value.EndsWith('"')) ||
                     (value.StartsWith('\'') && value.EndsWith('\''))))
                {
                    value = value[1..^1];
                }

                // Do not overwrite OS / hosting panel environment variables
                if (!string.IsNullOrEmpty(key) &&
                    Environment.GetEnvironmentVariable(key) is null)
                {
                    Environment.SetEnvironmentVariable(key, value);
                }
            }
        }
    }
}