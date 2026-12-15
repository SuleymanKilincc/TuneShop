using System.Text;
using System.Text.Json.Nodes;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

namespace TuneShop.Core.Advisor
{
    // Talks to the Google Gemini API over plain HTTPS. The tools and the rules are the same as for
    // Claude; only the shape of the messages differs.
    public class GeminiAdvisor : ToolAdvisor
    {
        public const string DefaultModel = "gemini-3.5-flash-lite";
        private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models/";

        private const int MaxOutputTokens = 2048;

        private readonly HttpClient _http;
        private readonly string _apiKey;
        private readonly string _model;

        // The conversation in Gemini's shape: a list of {role, parts}.
        private readonly JsonArray _contents = new JsonArray();

        public GeminiAdvisor(HttpClient http, string apiKey, string model, Build current, IReadOnlyList<Part> catalog, decimal hourlyRate)
            : base(current, catalog, hourlyRate)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentException("An API key is needed.", nameof(apiKey));

            _http = http;
            _apiKey = apiKey;
            _model = string.IsNullOrWhiteSpace(model) ? DefaultModel : model;
        }

        protected override void ClearConversation() => _contents.Clear();

        // When the last turn is the user's (tool answers after a proposal), the text joins it.
        protected override void AddUserText(string text)
        {
            JsonObject part = new JsonObject { ["text"] = text };
            if (_contents.Count > 0 && _contents[^1] is JsonObject last
                && last["role"]?.GetValue<string>() == "user" && last["parts"] is JsonArray parts)
            {
                parts.Add(part);
                return;
            }

            _contents.Add(new JsonObject { ["role"] = "user", ["parts"] = new JsonArray(part) });
        }

        protected override async Task<ModelTurn> NextTurnAsync(CancellationToken cancel)
        {
            JsonObject response = await SendAsync(cancel);

            JsonObject? content = (response["candidates"] as JsonArray)?.FirstOrDefault()?["content"] as JsonObject;
            JsonArray parts = content?["parts"] as JsonArray ?? new JsonArray();

            // The model's turn is stored exactly as received: newer models attach signatures to their
            // tool requests that must come back with the next message.
            _contents.Add(new JsonObject { ["role"] = "model", ["parts"] = parts.DeepClone() });

            StringBuilder text = new StringBuilder();
            List<ToolCall> calls = new List<ToolCall>();
            foreach (JsonNode? part in parts)
            {
                // Gemini marks its private reasoning with "thought": true; that is not an answer.
                if (part?["thought"]?.GetValue<bool>() == true)
                    continue;

                if (part?["text"] != null)
                {
                    text.AppendLine(part["text"]!.GetValue<string>());
                }
                else if (part?["functionCall"] is JsonObject call)
                {
                    string name = call["name"]!.GetValue<string>();
                    calls.Add(new ToolCall(name, name, call["args"] as JsonObject ?? new JsonObject()));
                }
            }

            if (parts.Count == 0)
                throw Failure("The AI service sent an empty answer. Ask again.");

            return new ModelTurn(text.ToString().Trim(), calls);
        }

        protected override void AddToolResults(IReadOnlyList<(ToolCall Call, string Result)> results)
        {
            JsonArray parts = new JsonArray();
            foreach (var (call, result) in results)
            {
                parts.Add(new JsonObject
                {
                    ["functionResponse"] = new JsonObject
                    {
                        ["name"] = call.Name,
                        ["response"] = JsonNode.Parse(result) as JsonObject ?? new JsonObject { ["result"] = result }
                    }
                });
            }

            _contents.Add(new JsonObject { ["role"] = "user", ["parts"] = parts });
        }

        private async Task<JsonObject> SendAsync(CancellationToken cancel)
        {
            JsonObject body = new JsonObject
            {
                ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = AdvisorPrompt.System }) },
                ["tools"] = new JsonArray(new JsonObject { ["functionDeclarations"] = Declarations() }),
                ["contents"] = _contents.DeepClone(),
                ["generationConfig"] = new JsonObject { ["maxOutputTokens"] = MaxOutputTokens }
            };

            // The key goes in a header, not in the address, so it never shows up in logs of the request line.
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, new Uri($"{BaseUrl}{_model}:generateContent"))
            {
                Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")
            };
            request.Headers.Add("x-goog-api-key", _apiKey);

            HttpResponseMessage response;
            try
            {
                response = await _http.SendAsync(request, cancel);
            }
            catch (HttpRequestException)
            {
                throw Failure("The AI service cannot be reached. Check the internet connection.");
            }
            catch (TaskCanceledException) when (!cancel.IsCancellationRequested)
            {
                throw Failure("The AI service did not answer in time. Try again.");
            }

            using (response)
            {
                string json = await response.Content.ReadAsStringAsync(cancel);
                if (!response.IsSuccessStatusCode)
                {
                    // Gemini answers a wrong key with 400 and a reason code, not with 401.
                    bool badKey = json.Contains("API_KEY_INVALID") || json.Contains("API key not valid");
                    throw Failure(badKey ? DescribeFailure(401) : DescribeFailure((int)response.StatusCode));
                }

                return JsonNode.Parse(json) as JsonObject
                    ?? throw Failure("The AI service sent an answer that could not be read.");
            }
        }

        // The same tools as for Claude; Gemini calls the description of the inputs "parameters".
        private static JsonArray Declarations()
        {
            JsonArray declarations = new JsonArray();
            foreach (JsonNode? tool in AdvisorToolbox.Definitions())
            {
                declarations.Add(new JsonObject
                {
                    ["name"] = tool!["name"]!.GetValue<string>(),
                    ["description"] = tool["description"]!.GetValue<string>(),
                    ["parameters"] = tool["input_schema"]!.DeepClone()
                });
            }
            return declarations;
        }
    }
}
