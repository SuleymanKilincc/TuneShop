using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

namespace TuneShop.Core.Advisor
{
    // Talks to the Claude API over plain HTTPS.
    public class ClaudeAdvisor : ToolAdvisor
    {
        public const string DefaultModel = "claude-sonnet-5-5";
        public static readonly Uri Endpoint = new Uri("https://api.anthropic.com/v1/messages");

        private const int MaxTokens = 1500;

        private readonly HttpClient _http;
        private readonly string _apiKey;
        private readonly string _model;

        // Messages sent so far, in the shape the API wants them.
        private readonly JsonArray _messages = new JsonArray();

        public ClaudeAdvisor(HttpClient http, string apiKey, string model, Build current, IReadOnlyList<Part> catalog, decimal hourlyRate)
            : base(current, catalog, hourlyRate)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentException("An API key is needed.", nameof(apiKey));

            _http = http;
            _apiKey = apiKey;
            _model = string.IsNullOrWhiteSpace(model) ? DefaultModel : model;
        }

        protected override void ClearConversation() => _messages.Clear();

        // A new customer message. When the last message already holds tool results (the advisor ended on a
        // proposal), the text joins that message: the API wants the results and the next question together.
        protected override void AddUserText(string text)
        {
            if (_messages.Count > 0 && _messages[^1] is JsonObject last
                && last["role"]?.GetValue<string>() == "user" && last["content"] is JsonArray blocks)
            {
                blocks.Add(new JsonObject { ["type"] = "text", ["text"] = text });
                return;
            }

            _messages.Add(new JsonObject { ["role"] = "user", ["content"] = text });
        }

        protected override async Task<ModelTurn> NextTurnAsync(CancellationToken cancel)
        {
            JsonObject response = await SendAsync(cancel);
            JsonArray content = response["content"] as JsonArray ?? new JsonArray();
            _messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = content.DeepClone() });

            StringBuilder text = new StringBuilder();
            List<ToolCall> calls = new List<ToolCall>();
            foreach (JsonNode? block in content)
            {
                string? type = block?["type"]?.GetValue<string>();
                if (type == "text")
                    text.AppendLine(block!["text"]?.GetValue<string>());
                else if (type == "tool_use")
                    calls.Add(new ToolCall(block!["id"]!.GetValue<string>(), block["name"]!.GetValue<string>(), block["input"] as JsonObject ?? new JsonObject()));
            }

            return new ModelTurn(text.ToString().Trim(), calls);
        }

        protected override void AddToolResults(IReadOnlyList<(ToolCall Call, string Result)> results)
        {
            JsonArray blocks = new JsonArray();
            foreach (var (call, result) in results)
                blocks.Add(new JsonObject { ["type"] = "tool_result", ["tool_use_id"] = call.Id, ["content"] = result });

            _messages.Add(new JsonObject { ["role"] = "user", ["content"] = blocks });
        }

        private async Task<JsonObject> SendAsync(CancellationToken cancel)
        {
            JsonObject body = new JsonObject
            {
                ["model"] = _model,
                ["max_tokens"] = MaxTokens,
                // The prompt is the same for every call, so the service may cache it.
                ["system"] = new JsonArray(new JsonObject
                {
                    ["type"] = "text",
                    ["text"] = AdvisorPrompt.System,
                    ["cache_control"] = new JsonObject { ["type"] = "ephemeral" }
                }),
                ["tools"] = AdvisorToolbox.Definitions(),
                ["messages"] = _messages.DeepClone()
            };

            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
            {
                Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")
            };
            request.Headers.Add("x-api-key", _apiKey);
            request.Headers.Add("anthropic-version", "2023-06-01");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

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
                    throw Failure(DescribeFailure((int)response.StatusCode));

                return JsonNode.Parse(json) as JsonObject
                    ?? throw Failure("The AI service sent an answer that could not be read.");
            }
        }
    }
}
