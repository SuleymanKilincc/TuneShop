using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

namespace TuneShop.Core.Advisor
{
    // The final recommendation: the parts to fit and why.
    public record AdvisorProposal(IReadOnlyList<int> PartIds, string Explanation);

    // What the advisor says back: the text for the customer and, when it settled on one, a build.
    public record AdvisorReply(string Text, AdvisorProposal? Proposal);

    // Something went wrong talking to the AI service. The message never contains the API key.
    public class AdvisorException : Exception
    {
        public AdvisorException(string message) : base(message)
        {
        }
    }

    // Talks to the Claude API over plain HTTPS. One instance holds one conversation about one car:
    // the model may ask for tools (part list, engine calculation) several times before it answers,
    // and each answer is sent back until it gives its reply.
    public class ClaudeAdvisor
    {
        public const string DefaultModel = "claude-sonnet-5-5";
        public static readonly Uri Endpoint = new Uri("https://api.anthropic.com/v1/messages");

        private const int MaxRounds = 8;
        private const int MaxTokens = 1500;

        private readonly HttpClient _http;
        private readonly string _apiKey;
        private readonly string _model;
        private readonly AdvisorToolbox _tools;
        private readonly Vehicle _vehicle;
        private readonly decimal _hourlyRate;
        private readonly Build _current;

        // Messages sent so far, in the shape the API wants them.
        private readonly JsonArray _messages = new JsonArray();

        public ClaudeAdvisor(HttpClient http, string apiKey, string model, Build current, IReadOnlyList<Part> catalog, decimal hourlyRate)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentException("An API key is needed.", nameof(apiKey));

            _http = http;
            _apiKey = apiKey;
            _model = string.IsNullOrWhiteSpace(model) ? DefaultModel : model;
            _vehicle = current.Vehicle;
            _hourlyRate = hourlyRate;
            _current = current;
            _tools = new AdvisorToolbox(_vehicle, catalog, hourlyRate);
        }

        public async Task<AdvisorReply> AskAsync(string question, CancellationToken cancel = default)
        {
            if (string.IsNullOrWhiteSpace(question))
                throw new ArgumentException("Ask something first.", nameof(question));

            AddUserText(_messages.Count == 0 ? Context() + "\n\nMüşteri: " + question.Trim() : question.Trim());

            StringBuilder text = new StringBuilder();
            AdvisorProposal? proposal = null;

            for (int round = 0; round < MaxRounds; round++)
            {
                JsonObject response = await SendAsync(cancel);
                JsonArray content = response["content"] as JsonArray ?? new JsonArray();
                _messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = content.DeepClone() });

                JsonArray results = new JsonArray();
                foreach (JsonNode? block in content)
                {
                    string? type = block?["type"]?.GetValue<string>();
                    if (type == "text")
                    {
                        text.AppendLine(block!["text"]?.GetValue<string>());
                    }
                    else if (type == "tool_use")
                    {
                        string name = block!["name"]!.GetValue<string>();
                        JsonObject input = block["input"] as JsonObject ?? new JsonObject();
                        string answer;

                        if (name == AdvisorToolbox.ProposeBuildTool)
                            answer = Propose(input, ref proposal);
                        else
                            answer = _tools.Run(name, input);

                        results.Add(new JsonObject
                        {
                            ["type"] = "tool_result",
                            ["tool_use_id"] = block["id"]!.GetValue<string>(),
                            ["content"] = answer
                        });
                    }
                }

                // No tool was asked for: this is the answer.
                if (results.Count == 0)
                    break;

                _messages.Add(new JsonObject { ["role"] = "user", ["content"] = results });

                // A valid proposal is the end of the job; its explanation is the reply.
                if (proposal != null)
                {
                    text.AppendLine(proposal.Explanation);
                    break;
                }

                if (round == MaxRounds - 1)
                    throw new AdvisorException("The advisor could not finish in a reasonable number of steps. Ask again more simply.");
            }

            return new AdvisorReply(text.ToString().Trim(), proposal);
        }

        // Starts a new conversation (for example when another car is chosen).
        public void Reset() => _messages.Clear();

        // The facts about this car that the customer's first message comes with.
        private string Context()
        {
            JsonObject stock = _tools.Summary(new Build(_vehicle));
            JsonArray fitted = new JsonArray();
            foreach (var part in _current.Upgrades)
                fitted.Add(new JsonObject { ["id"] = part.Id, ["category"] = part.Category.ToString(), ["name"] = part.Name });

            JsonObject context = new JsonObject
            {
                ["car"] = _vehicle.Describe(),
                ["factoryFigures"] = stock,
                ["alreadyFittedUpgrades"] = fitted,
                ["laborRatePerHour"] = _hourlyRate
            };
            return "Araç bilgisi (atölye sistemi verdi): " + context.ToJsonString();
        }

        // Checks the model's final choice with the engine; a bad one goes back as an error so it can fix it.
        private string Propose(JsonObject input, ref AdvisorProposal? proposal)
        {
            JsonArray? ids = input["part_ids"] as JsonArray;
            string explanation = input["explanation"]?.GetValue<string>() ?? "";
            if (ids == null)
                return new JsonObject { ["error"] = "part_ids must be an array of part ids." }.ToJsonString();

            List<int> partIds = ids.Select(n => n!.GetValue<int>()).ToList();
            Build? build = _tools.TryBuild(partIds, out string? error);
            if (build == null)
                return new JsonObject { ["error"] = error }.ToJsonString();

            IReadOnlyList<string> problems = build.GetProblems();
            if (problems.Count > 0)
                return new JsonObject { ["error"] = "This build has problems: " + string.Join(" ", problems) + " Fix them and propose again." }.ToJsonString();

            proposal = new AdvisorProposal(partIds, explanation);
            return new JsonObject { ["ok"] = true }.ToJsonString();
        }

        // A new customer message. When the last message already holds tool results (the advisor ended on a
        // proposal), the text joins that message: the API wants the results and the next question together.
        private void AddUserText(string text)
        {
            if (_messages.Count > 0 && _messages[^1] is JsonObject last
                && last["role"]?.GetValue<string>() == "user" && last["content"] is JsonArray blocks)
            {
                blocks.Add(new JsonObject { ["type"] = "text", ["text"] = text });
                return;
            }

            _messages.Add(new JsonObject { ["role"] = "user", ["content"] = text });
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
                throw new AdvisorException("The AI service cannot be reached. Check the internet connection.");
            }

            using (response)
            {
                string json = await response.Content.ReadAsStringAsync(cancel);
                if (!response.IsSuccessStatusCode)
                    throw new AdvisorException(DescribeFailure((int)response.StatusCode));

                return JsonNode.Parse(json) as JsonObject
                    ?? throw new AdvisorException("The AI service sent an answer that could not be read.");
            }
        }

        // The reason is kept short and never repeats anything from the request.
        private static string DescribeFailure(int status) => status switch
        {
            401 or 403 => "The AI service rejected the API key.",
            429 => "The AI service is busy or the usage limit is reached. Try again in a minute.",
            >= 500 => "The AI service has a problem right now. Try again later.",
            _ => $"The AI service refused the request (code {status})."
        };
    }
}
