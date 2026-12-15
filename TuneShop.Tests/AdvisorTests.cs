using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using TuneShop.Core.Advisor;
using TuneShop.Core.Enums;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

namespace TuneShop.Tests
{
    public class AdvisorTests
    {
        private const string Key = "sk-test-secret-key";

        // A shop with a 1.4 bar turbo (which needs cooling), an intercooler and a software map.
        internal static List<Part> Catalog()
        {
            Turbo turbo = TestData.Turbo(boostBar: 1.4);
            turbo.Id = 1;
            Intercooler cooler = TestData.Intercooler();
            cooler.Id = 2;
            EcuSoftware ecu = TestData.Ecu(EcuStage.Stage1);
            ecu.Id = 3;
            return new List<Part> { turbo, cooler, ecu };
        }

        // Answers with prepared responses, one per call, and remembers what it was sent.
        internal sealed class FakeService : HttpMessageHandler
        {
            private readonly Queue<(HttpStatusCode Status, string Body)> _answers = new();
            public List<JsonObject> Requests { get; } = new();
            public List<HttpRequestMessage> Headers { get; } = new();

            public FakeService Say(string body, HttpStatusCode status = HttpStatusCode.OK)
            {
                _answers.Enqueue((status, body));
                return this;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
            {
                Requests.Add((JsonObject)JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancel))!);
                Headers.Add(request);
                var (status, body) = _answers.Dequeue();
                return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            }
        }

        private static ClaudeAdvisor Advisor(FakeService service) =>
            new ClaudeAdvisor(new HttpClient(service), Key, "", new Build(TestData.Car()), Catalog(), 500);

        private static string Text(string text) =>
            new JsonObject { ["stop_reason"] = "end_turn", ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }) }.ToJsonString();

        private static string ToolUse(string id, string name, JsonObject input, string? text = null)
        {
            JsonArray content = new JsonArray();
            if (text != null)
                content.Add(new JsonObject { ["type"] = "text", ["text"] = text });
            content.Add(new JsonObject { ["type"] = "tool_use", ["id"] = id, ["name"] = name, ["input"] = input });
            return new JsonObject { ["stop_reason"] = "tool_use", ["content"] = content }.ToJsonString();
        }

        private static JsonObject Ids(params int[] ids) => new JsonObject { ["part_ids"] = new JsonArray(ids.Select(i => (JsonNode)JsonValue.Create(i)).ToArray()) };

        private static JsonObject Propose(string explanation, params int[] ids)
        {
            JsonObject input = Ids(ids);
            input["explanation"] = explanation;
            return input;
        }

        // ------------------------------------------------------------ the conversation

        [Fact]
        public async Task Ask_ReturnsPlainTextWhenNoToolIsNeeded()
        {
            var service = new FakeService().Say(Text("Turbo havayı sıkıştırır."));

            AdvisorReply reply = await Advisor(service).AskAsync("Turbo ne işe yarar?");

            Assert.Equal("Turbo havayı sıkıştırır.", reply.Text);
            Assert.Null(reply.Proposal);
        }

        [Fact]
        public async Task Ask_RunsToolsAndReturnsTheProposal()
        {
            var service = new FakeService()
                .Say(ToolUse("t1", "list_parts", new JsonObject()))
                .Say(ToolUse("t2", "evaluate_build", Ids(1, 2)))
                .Say(ToolUse("t3", "propose_build", Propose("Turbo ve intercooler iyi gider.", 1, 2)));

            AdvisorReply reply = await Advisor(service).AskAsync("Hızlansın, 20 bin lira.");

            Assert.NotNull(reply.Proposal);
            Assert.Equal(new[] { 1, 2 }, reply.Proposal!.PartIds);
            Assert.Contains("Turbo ve intercooler", reply.Text);
            Assert.Equal(3, service.Requests.Count);
        }

        [Fact]
        public async Task ToolAnswersGoBackToTheModel()
        {
            var service = new FakeService()
                .Say(ToolUse("t1", "evaluate_build", Ids(1, 2)))
                .Say(Text("Bitti."));

            await Advisor(service).AskAsync("Dene.");

            // The second call carries the result of the first tool, with the same id, holding real numbers.
            JsonArray second = (JsonArray)service.Requests[1]["messages"]!;
            JsonObject toolMessage = (JsonObject)second[^1]!;
            JsonObject result = (JsonObject)((JsonArray)toolMessage["content"]!)[0]!;
            Assert.Equal("tool_result", (string?)result["type"]);
            Assert.Equal("t1", (string?)result["tool_use_id"]);
            JsonObject numbers = (JsonObject)JsonNode.Parse((string)result["content"]!)!;
            Assert.True((int)numbers["horsepower"]! > 200);
            Assert.Empty((JsonArray)numbers["problems"]!);
        }

        [Fact]
        public async Task ProposalWithProblems_IsSentBackAndTheModelCanFixIt()
        {
            // 1.4 bar of boost without an intercooler is a problem; the second try adds one.
            var service = new FakeService()
                .Say(ToolUse("t1", "propose_build", Propose("Sadece turbo.", 1)))
                .Say(ToolUse("t2", "propose_build", Propose("Turbo ve intercooler.", 1, 2)));

            AdvisorReply reply = await Advisor(service).AskAsync("Güç istiyorum.");

            Assert.Equal(new[] { 1, 2 }, reply.Proposal!.PartIds);
            JsonObject firstResult = (JsonObject)((JsonArray)((JsonObject)((JsonArray)service.Requests[1]["messages"]!)[^1]!)["content"]!)[0]!;
            Assert.Contains("intercooler", (string)firstResult["content"]!);
        }

        [Fact]
        public async Task ProposalWithAnUnknownPart_IsRefused()
        {
            var service = new FakeService()
                .Say(ToolUse("t1", "propose_build", Propose("Hayali parça.", 99)))
                .Say(Text("Üzgünüm, kataloğa bakıp yeniden öneririm."));

            AdvisorReply reply = await Advisor(service).AskAsync("Bir şey öner.");

            Assert.Null(reply.Proposal);
        }

        [Fact]
        public async Task Ask_StopsWhenTheModelNeverFinishes()
        {
            var service = new FakeService();
            for (int i = 0; i < 12; i++)
                service.Say(ToolUse("t" + i, "list_parts", new JsonObject()));

            await Assert.ThrowsAsync<AdvisorException>(() => Advisor(service).AskAsync("Sonsuz döngü."));
        }

        [Fact]
        public async Task Ask_NudgesTheModelToFinishBeforeGivingUp()
        {
            // The model keeps looking things up for ten rounds, then follows the nudge and proposes.
            var service = new FakeService();
            for (int i = 0; i < 10; i++)
                service.Say(ToolUse("t" + i, "list_parts", new JsonObject()));
            service.Say(ToolUse("p", "propose_build", Propose("Turbo ve intercooler.", 1, 2)));

            AdvisorReply reply = await Advisor(service).AskAsync("Uzun düşünen model.");

            Assert.NotNull(reply.Proposal);
            Assert.Contains("Sistem notu", service.Requests[^1].ToJsonString());
            Assert.DoesNotContain("Sistem notu", service.Requests[0].ToJsonString());
        }

        [Fact]
        public async Task FollowUpAfterAProposal_JoinsTheToolResultMessage()
        {
            var service = new FakeService()
                .Say(ToolUse("t1", "propose_build", Propose("Turbo ve intercooler.", 1, 2)))
                .Say(Text("Tabii, ECU ekleyebiliriz."));
            ClaudeAdvisor advisor = Advisor(service);

            await advisor.AskAsync("Güç istiyorum.");
            await advisor.AskAsync("Bir de yazılım ekle.");

            JsonArray messages = (JsonArray)service.Requests[1]["messages"]!;
            JsonArray last = (JsonArray)((JsonObject)messages[^1]!)["content"]!;
            Assert.Equal("tool_result", (string?)last[0]!["type"]);
            Assert.Equal("text", (string?)last[1]!["type"]);
        }

        // ------------------------------------------------------------ what is sent, and failures

        [Fact]
        public async Task KeyTravelsInTheHeaderOnly()
        {
            var service = new FakeService().Say(Text("Merhaba."));

            await Advisor(service).AskAsync("Selam.");

            Assert.Equal(Key, service.Headers[0].Headers.GetValues("x-api-key").Single());
            Assert.DoesNotContain(Key, service.Requests[0].ToJsonString());
        }

        [Fact]
        public async Task FirstMessageCarriesTheCarFacts()
        {
            var service = new FakeService().Say(Text("Merhaba."));

            await Advisor(service).AskAsync("Selam.");

            string first = (string)((JsonObject)((JsonArray)service.Requests[0]["messages"]!)[0]!)["content"]!;
            Assert.Contains("Test Coupe", first);
            Assert.Contains("factoryFigures", first);
        }

        [Theory]
        [InlineData(HttpStatusCode.Unauthorized, "API key")]
        [InlineData(HttpStatusCode.TooManyRequests, "busy")]
        [InlineData(HttpStatusCode.InternalServerError, "problem")]
        public async Task ServiceFailures_BecomeShortMessagesWithoutTheKey(HttpStatusCode status, string expected)
        {
            var service = new FakeService().Say("{\"error\":\"details with " + Key + "\"}", status);

            AdvisorException error = await Assert.ThrowsAsync<AdvisorException>(() => Advisor(service).AskAsync("Selam."));

            Assert.Contains(expected, error.Message);
            Assert.DoesNotContain(Key, error.Message);
        }

        [Fact]
        public void NoKey_IsRefused()
        {
            Assert.Throws<ArgumentException>(() =>
                new ClaudeAdvisor(new HttpClient(), " ", "", new Build(TestData.Car()), Catalog(), 500));
        }

        // ------------------------------------------------------------ the toolbox

        [Fact]
        public void Toolbox_ListsOnlyTheAskedCategory()
        {
            var toolbox = new AdvisorToolbox(TestData.Car(), Catalog(), 500);

            JsonObject answer = (JsonObject)JsonNode.Parse(toolbox.Run("list_parts", new JsonObject { ["category"] = "turbo" }))!;

            JsonArray parts = (JsonArray)answer["parts"]!;
            Assert.Single(parts);
            Assert.Equal(1, (int)parts[0]!["id"]!);
        }

        [Fact]
        public void Toolbox_EvaluateDoesNotCareAboutTheOrderOfParts()
        {
            var toolbox = new AdvisorToolbox(TestData.Car(), Catalog(), 500);

            // The intercooler needs the turbo, but is listed first.
            string answer = toolbox.Run("evaluate_build", Ids(2, 1));

            Assert.DoesNotContain("error", answer);
        }

        [Fact]
        public void Toolbox_ReportsMistakesInsteadOfThrowing()
        {
            var toolbox = new AdvisorToolbox(TestData.Car(), Catalog(), 500);

            Assert.Contains("not in the catalog", toolbox.Run("evaluate_build", Ids(42)));
            Assert.Contains("needs a", toolbox.Run("evaluate_build", Ids(2)));
            Assert.Contains("Unknown tool", toolbox.Run("fly", new JsonObject()));
            Assert.Contains("Unknown category", toolbox.Run("list_parts", new JsonObject { ["category"] = "wings" }));
        }

        [Fact]
        public void Toolbox_PriceMatchesTheBuild()
        {
            var toolbox = new AdvisorToolbox(TestData.Car(), Catalog(), 500);

            JsonObject answer = (JsonObject)JsonNode.Parse(toolbox.Run("evaluate_build", Ids(1, 2)))!;

            // 2500 + 900 for parts, (12 + 5.5) hours at 500 for labor.
            Assert.Equal(12150m, (decimal)answer["total"]!);
        }
    }
}
