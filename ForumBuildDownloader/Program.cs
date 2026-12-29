using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

internal static class Program
{
    private static readonly Uri Topic = new(
        "https://forums.homecomingservers.com/topic/33789-jjdrakkens-build-post/");

    private static readonly string TopicPath =
        Topic.AbsolutePath.TrimEnd('/');

    private static readonly string Output =
        Path.GetFullPath("JJDrakken-all-attachments");

    private static readonly string ManifestPath =
        Path.Combine(Output, "download-manifest.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private static readonly HttpClient Client = CreateClient();

    // Match anchor/link tags, then extract their href attributes.
    private static readonly Regex LinkTags = new(
        @"<(?:a|link)\b[^>]*>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline,
        TimeSpan.FromSeconds(10));

    private static readonly Regex HrefAttribute = new(
        """\bhref\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s"'=<>`]+))""",
        RegexOptions.IgnoreCase | RegexOptions.Singleline,
        TimeSpan.FromSeconds(10));

    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            AllowAutoRedirect = true
        };

        var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(90)
        };

        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "ForumAttachmentDownloader/1.0");

        client.DefaultRequestHeaders.Referrer = Topic;
        return client;
    }

    public static async Task<int> Main()
    {
        using var cancellation = new CancellationTokenSource();

        Console.CancelKeyPress += (_, args) =>
        {
            args.Cancel = true;
            cancellation.Cancel();
        };

        try
        {
            Directory.CreateDirectory(Output);
            var manifest = await LoadManifestAsync(cancellation.Token);

            var scan = await FindAttachmentsAsync(cancellation.Token);

            Console.WriteLine(
                $"\nScanned {scan.PagesScanned} pages; found " +
                $"{scan.Attachments.Count} unique attachments.\n");

            int saved = 0;
            int skipped = 0;
            var failedAttachments = new List<string>();
            int index = 0;

            foreach (var (id, attachment) in scan.Attachments)
            {
                cancellation.Token.ThrowIfCancellationRequested();
                Console.WriteLine(
                    $"[{++index}/{scan.Attachments.Count}] Attachment {id}");

                if (AlreadyDownloaded(id, manifest))
                {
                    Console.WriteLine($"  Already saved: {manifest[id].Filename}");
                    skipped++;
                    continue;
                }

                try
                {
                    var result = await FetchAsync(
                        attachment.Url, cancellation.Token);

                    string beginning = Encoding.UTF8.GetString(
                        result.Data, 0, Math.Min(result.Data.Length, 1024))
                        .TrimStart('\uFEFF', ' ', '\r', '\n', '\t');

                    if (result.ContentType.Contains(
                            "html", StringComparison.OrdinalIgnoreCase)
                        || beginning.StartsWith(
                            "<!doctype html", StringComparison.OrdinalIgnoreCase)
                        || beginning.StartsWith(
                            "<html", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(
                            "HTML returned instead of an attachment. " +
                            "Sign-in may be required. HTML attachments " +
                            "are also deliberately skipped.");
                    }

                    if (result.Data.Length == 0)
                        throw new InvalidOperationException("Empty response.");

                    if (string.IsNullOrWhiteSpace(result.Filename))
                    {
                        throw new InvalidOperationException(
                            "No attachment filename returned; skipping " +
                            "to avoid saving an error response.");
                    }

                    string filename = SafeFilename(result.Filename, id);
                    string destination = Path.Combine(Output, filename);
                    string temporary = destination + ".part";

                    await File.WriteAllBytesAsync(
                        temporary, result.Data, cancellation.Token);

                    File.Move(temporary, destination, overwrite: true);

                    manifest[id] = new DownloadRecord
                    {
                        Filename = filename,
                        OriginalFilename = result.Filename,
                        Bytes = result.Data.LongLength,
                        Url = attachment.Url.AbsoluteUri,
                        Pages = attachment.Pages.Order().ToList()
                    };

                    await SaveJsonAsync(
                        ManifestPath, manifest, cancellation.Token);

                    saved++;
                    Console.WriteLine($"  Saved: {filename}");
                }
                catch (OperationCanceledException)
                    when (cancellation.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception error)
                {
                    failedAttachments.Add(id);
                    Console.WriteLine($"  FAILED: {error.Message}");
                }
            }

            var report = new
            {
                PagesScanned = scan.PagesScanned,
                UniqueAttachmentLinks = scan.Attachments.Count,
                NewDownloads = saved,
                AlreadyDownloaded = skipped,
                FailedPages = scan.FailedPages.Order().ToArray(),
                FailedAttachmentIds = failedAttachments
            };

            await SaveJsonAsync(
                Path.Combine(Output, "last-run-report.json"),
                report,
                cancellation.Token);

            Console.WriteLine($"\nSaved: {saved}");
            Console.WriteLine($"Already downloaded: {skipped}");
            Console.WriteLine($"Failed pages: {scan.FailedPages.Count}");
            Console.WriteLine($"Failed attachments: {failedAttachments.Count}");
            Console.WriteLine($"Output: {Output}");

            if (scan.FailedPages.Count > 0 || failedAttachments.Count > 0)
            {
                Console.WriteLine(
                    "\nDownload is incomplete. Review last-run-report.json " +
                    "and rerun to retry. Failed pages may prevent discovery " +
                    "of additional pages.");
                return 1;
            }

            if (scan.Attachments.Count == 0)
                Console.WriteLine("\nNo attachments were found.");
            else
                Console.WriteLine("\nFinished downloading discovered attachments.");

            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine(
                "\nStopped. Rerun to resume; completed downloads are skipped.");
            return 130;
        }
        catch (Exception error)
        {
            Console.WriteLine($"\nStopped: {error.Message}");
            return 1;
        }
    }

    private static async Task<ScanResult> FindAttachmentsAsync(
        CancellationToken token)
    {
        var result = new ScanResult();
        var pending = new Queue<int>();
        var scheduled = new HashSet<int> { 1 };
        pending.Enqueue(1);

        while (pending.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            int page = pending.Dequeue();
            Uri url = PageUrl(page);
            Console.WriteLine($"Scanning page {page}...");

            try
            {
                var response = await FetchAsync(url, token);

                if (PageNumber(response.FinalUrl) != page)
                {
                    throw new InvalidOperationException(
                        $"Unexpected redirect to {response.FinalUrl}; " +
                        "sign-in may be required.");
                }

                string html = DecodeHtml(response);
                var discoveredPages = new HashSet<int>();
                var attachments = new Dictionary<string, Uri>();

                foreach (Match tag in LinkTags.Matches(html))
                {
                    Match href = HrefAttribute.Match(tag.Value);
                    if (!href.Success)
                        continue;

                    string value = href.Groups[1].Success
                        ? href.Groups[1].Value
                        : href.Groups[2].Success
                            ? href.Groups[2].Value
                            : href.Groups[3].Value;

                    value = WebUtility.HtmlDecode(value);

                    if (!Uri.TryCreate(response.FinalUrl, value, out Uri? link)
                        || !SameSite(link))
                    {
                        continue;
                    }

                    int? number = PageNumber(link);
                    if (number.HasValue)
                        discoveredPages.Add(number.Value);

                    if (link.AbsolutePath.EndsWith(
                        "/attachment.php", StringComparison.OrdinalIgnoreCase))
                    {
                        string? id = QueryValue(link, "id");

                        if (!string.IsNullOrEmpty(id)
                            && id.All(char.IsAsciiDigit))
                        {
                            attachments.TryAdd(id, link);
                        }
                    }
                }

                if (discoveredPages.Count == 0 && attachments.Count == 0)
                {
                    throw new InvalidOperationException(
                        "No thread pagination or attachment links found. " +
                        "A login/challenge page may have been returned.");
                }

                result.PagesScanned++;

                foreach (var (id, attachmentUrl) in attachments)
                {
                    if (!result.Attachments.TryGetValue(id, out var attachment))
                    {
                        attachment = new Attachment { Url = attachmentUrl };
                        result.Attachments[id] = attachment;
                    }

                    attachment.Pages.Add(page);
                }

                foreach (int discovered in discoveredPages.Order())
                {
                    if (scheduled.Add(discovered))
                        pending.Enqueue(discovered);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception error)
            {
                result.FailedPages.Add(page);
                Console.WriteLine($"  FAILED page {page}: {error.Message}");
            }
        }

        return result;
    }

    private static async Task<FetchResult> FetchAsync(
        Uri url, CancellationToken token)
    {
        const int attempts = 3;

        for (int attempt = 0; attempt < attempts; attempt++)
        {
            await Task.Delay(TimeSpan.FromSeconds(1.5), token);

            try
            {
                using var response = await Client.GetAsync(
                    url, HttpCompletionOption.ResponseHeadersRead, token);

                int status = (int)response.StatusCode;
                bool retryable = status is 429 or 500 or 502 or 503 or 504;

                if (retryable && attempt < attempts - 1)
                {
                    TimeSpan wait = response.Headers.RetryAfter?.Delta
                        ?? (response.Headers.RetryAfter?.Date is DateTimeOffset date
                            ? date - DateTimeOffset.UtcNow
                            : TimeSpan.FromSeconds(5 * Math.Pow(2, attempt)));

                    wait = TimeSpan.FromSeconds(
                        Math.Clamp(wait.TotalSeconds, 1, 300));

                    Console.WriteLine(
                        $"  HTTP {status}; retrying in {wait.TotalSeconds:0}s.");

                    await Task.Delay(wait, token);
                    continue;
                }

                response.EnsureSuccessStatusCode();

                byte[] data = await response.Content.ReadAsByteArrayAsync(token);
                var disposition = response.Content.Headers.ContentDisposition;

                string? filename =
                    disposition?.FileNameStar ?? disposition?.FileName;

                filename = filename?.Trim().Trim('"');

                return new FetchResult
                {
                    Data = data,
                    FinalUrl = response.RequestMessage?.RequestUri ?? url,
                    Filename = filename,
                    ContentType =
                        response.Content.Headers.ContentType?.MediaType ?? "",
                    Charset = response.Content.Headers.ContentType?.CharSet
                };
            }
            catch (HttpRequestException error)
                when (attempt < attempts - 1 && error.StatusCode is null)
            {
                await NetworkRetryAsync(attempt, token);
            }
            catch (OperationCanceledException)
                when (!token.IsCancellationRequested && attempt < attempts - 1)
            {
                await NetworkRetryAsync(attempt, token);
            }
        }

        throw new InvalidOperationException("Request retries exhausted.");
    }

    private static async Task NetworkRetryAsync(
        int attempt, CancellationToken token)
    {
        int seconds = 5 * (1 << attempt);
        Console.WriteLine($"  Network error; retrying in {seconds}s.");
        await Task.Delay(TimeSpan.FromSeconds(seconds), token);
    }

    private static bool SameSite(Uri url) =>
        url.Scheme == Topic.Scheme
        && url.Host.Equals(Topic.Host, StringComparison.OrdinalIgnoreCase)
        && url.Port == Topic.Port;

    private static int? PageNumber(Uri url)
    {
        if (!SameSite(url))
            return null;

        string path = url.AbsolutePath.TrimEnd('/');

        if (path.Equals(TopicPath, StringComparison.OrdinalIgnoreCase))
            return 1;

        string prefix = TopicPath + "/page/";
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return null;

        return int.TryParse(path[prefix.Length..], out int number) && number >= 1
            ? number
            : null;
    }

    private static Uri PageUrl(int number) =>
        number == 1 ? Topic : new Uri(Topic, $"page/{number}/");

    private static string? QueryValue(Uri url, string name)
    {
        foreach (string part in url.Query.TrimStart('?').Split('&'))
        {
            string[] pair = part.Split('=', 2);

            if (WebUtility.UrlDecode(pair[0]).Equals(
                name, StringComparison.OrdinalIgnoreCase))
            {
                return pair.Length == 2
                    ? WebUtility.UrlDecode(pair[1])
                    : "";
            }
        }

        return null;
    }

    private static string DecodeHtml(FetchResult response)
    {
        Encoding encoding = Encoding.UTF8;

        if (!string.IsNullOrWhiteSpace(response.Charset))
        {
            try
            {
                encoding = Encoding.GetEncoding(
                    response.Charset.Trim().Trim('"'));
            }
            catch (ArgumentException)
            {
                // Fall back to UTF-8 for unsupported charset names.
            }
        }

        return encoding.GetString(response.Data);
    }

    private static string SafeFilename(string filename, string id)
    {
        const string forbidden = "<>:\"/\\|?*";

        string cleaned = new(filename.Select(character =>
            char.IsControl(character) || forbidden.Contains(character)
                ? '_'
                : character).ToArray());

        cleaned = cleaned.Trim().TrimEnd('.', ' ');

        if (string.IsNullOrEmpty(cleaned) || cleaned is "." or "..")
            cleaned = $"attachment-{id}.bin";

        string extension = Path.GetExtension(cleaned);
        string stem = cleaned[..(cleaned.Length - extension.Length)];

        if (extension.Length > 20)
            extension = extension[..20];

        if (stem.Length > 140)
            stem = stem[..140];

        // The numeric prefix also prevents reserved Windows device names.
        return $"{id}-{stem}{extension}";
    }

    private static bool AlreadyDownloaded(
        string id, Dictionary<string, DownloadRecord> manifest)
    {
        if (!manifest.TryGetValue(id, out var record)
            || string.IsNullOrWhiteSpace(record.Filename)
            || Path.GetFileName(record.Filename) != record.Filename)
        {
            return false;
        }

        var file = new FileInfo(Path.Combine(Output, record.Filename));

        return file.Exists && file.Length > 0 && file.Length == record.Bytes;
    }

    private static async Task<Dictionary<string, DownloadRecord>>
        LoadManifestAsync(CancellationToken token)
    {
        if (!File.Exists(ManifestPath))
            return new Dictionary<string, DownloadRecord>();

        try
        {
            string json = await File.ReadAllTextAsync(ManifestPath, token);

            return JsonSerializer.Deserialize<
                Dictionary<string, DownloadRecord>>(json)
                ?? throw new JsonException("Manifest is null.");
        }
        catch (JsonException error)
        {
            throw new InvalidOperationException(
                "Cannot read download-manifest.json. " +
                "Rename the manifest before retrying.", error);
        }
    }

    private static async Task SaveJsonAsync<T>(
        string path, T value, CancellationToken token)
    {
        string temporary = path + ".part";
        string json = JsonSerializer.Serialize(value, JsonOptions);

        await File.WriteAllTextAsync(temporary, json, token);
        File.Move(temporary, path, overwrite: true);
    }

    private sealed class Attachment
    {
        public required Uri Url { get; init; }
        public HashSet<int> Pages { get; } = new();
    }

    private sealed class ScanResult
    {
        public int PagesScanned { get; set; }
        public Dictionary<string, Attachment> Attachments { get; } = new();
        public List<int> FailedPages { get; } = new();
    }

    private sealed class FetchResult
    {
        public required byte[] Data { get; init; }
        public required Uri FinalUrl { get; init; }
        public string? Filename { get; init; }
        public string ContentType { get; init; } = "";
        public string? Charset { get; init; }
    }

    public sealed class DownloadRecord
    {
        public string Filename { get; set; } = "";
        public string OriginalFilename { get; set; } = "";
        public long Bytes { get; set; }
        public string Url { get; set; } = "";
        public List<int> Pages { get; set; } = new();
    }
}
