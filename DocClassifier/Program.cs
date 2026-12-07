using Anthropic;
using Anthropic.Models.Messages;
using System.Text;
using System.Text.Json;

var client = new AnthropicClient();
var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
Console.OutputEncoding = System.Text.Encoding.UTF8;
const string SystemPrompt = """
You classify documents uploaded to a medical training application portal.

Classify the document as exactly one of:
- national_id — a Saudi national ID card, or a Saudi residence permit (Iqama) for non-Saudi residents
- university_certificate — a degree certificate or academic transcript
- other — anything else

Return only raw JSON, no markdown fences, no commentary:
{"classification": "...", "confidence": "high" | "low", "reason": "<one sentence citing what you saw>"}

Set confidence to "low" if the image is blurred, cropped, partially unreadable,
or could plausibly be more than one type. Do not guess.
"other" is the correct answer when nothing matches.
""";

// ---- الـ harness ----
int total = 0, correct = 0, lowConfidence = 0;
var q = Directory.GetDirectories("C:\\Users\\y.ghoniem.v\\Downloads\\test doc");
foreach (var dir in Directory.GetDirectories("C:/Users/y.ghoniem.v/Downloads/test doc"))
{
    var expected = Path.GetFileName(dir);
    foreach (var file in Directory.GetFiles(dir))
    {
        var result = await ClassifyAsync(file);
        var actual = result?.Classification ?? "PARSE_FAILED";
        var ok = actual == expected;

        total++;
        if (ok) correct++;
        if (result?.Confidence == "low") lowConfidence++;

        Console.WriteLine($"{(ok ? "✓" : "✗")} {Path.GetFileName(file),-30} {expected,-25} → {actual,-25} {result?.Confidence}");
        if (!ok) Console.WriteLine($"   reason: {result?.Reason}");
    }
}

Console.WriteLine($"\nAccuracy: {correct}/{total} = {100.0 * correct / total:F1}%");
Console.WriteLine($"Low confidence: {lowConfidence}/{total}");

// ---- تصنيف صورة واحدة ----
async Task<ClassificationResult?> ClassifyAsync(string imagePath)
{
    var bytes = await File.ReadAllBytesAsync(imagePath);
    var b64 = Convert.ToBase64String(bytes);

    var mediaType = Path.GetExtension(imagePath).ToLowerInvariant() switch
    {
        ".png" => MediaType.ImagePng,
        ".jpg" or ".jpeg" => MediaType.ImageJpeg,
        var ext => throw new NotSupportedException($"Unsupported extension: {ext}")
    };

    var response = await client.Messages.Create(new()
    {
        Model = Model.ClaudeSonnet5_5,
        MaxTokens = 1024,
        System = SystemPrompt,
        Messages = [
            new UserMessageParam {
                Content = new List<ContentBlockParam> {
                    new ImageBlockParam(new Base64ImageSource { Data = b64, MediaType = mediaType }),
                    new TextBlockParam("Classify this document.")
                }
            }
        ]
    });

    var sb = new StringBuilder();
    foreach (var block in response.Content)
        if (block.TryPickText(out var tb)) sb.Append(tb.Text);

    var rawText = sb.ToString();

    try
    {
        return JsonSerializer.Deserialize<ClassificationResult>(rawText, opts);
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"   JSON parse failed on {Path.GetFileName(imagePath)}: {ex.Message}");
        Console.WriteLine($"   Raw: {rawText}");
        return null;
    }
}

record ClassificationResult(string Classification, string Confidence, string Reason);