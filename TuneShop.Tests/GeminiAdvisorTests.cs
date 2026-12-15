using System.Net;
using System.Text.Json.Nodes;
using TuneShop.Core.Advisor;
using TuneShop.Core.Models;

namespace TuneShop.Tests
{
    public class GeminiAdvisorTests
    {
        private const string Key = "AIza-test-secret-key";

        private static GeminiAdvisor Advisor(AdvisorTests.FakeService service) =>
            new GeminiAdvisor(new HttpClient(service), Key, "", new Build(TestData.Car()), AdvisorTests.Catalog(), 500);

        private static string Reply(params JsonObject[] parts) =>
            new JsonObject
            {
                ["candidates"] = new JsonArray(new JsonObject
                {
                    ["content"] = new JsonObject { ["role"] = "model", ["parts"] = new JsonArray(parts.Select(p => (JsonNode)p).ToArray()) }
                })
            }.ToJsonString();

        private static JsonObject Text(string text) => new JsonObject { ["text"] = text };

        private static JsonObject Call(string name, JsonObject args) =>
            new JsonObject { ["functionCall"] = new JsonObject { ["name"] = name, ["args"] = args } };

        private static JsonObject Ids(params int[] ids) => new JsonObject { ["part_ids"] = new JsonArray(ids.Select(i => (JsonNode)JsonValue.Create(i)).ToArray()) };

        private static JsonObject Propose(string explanation, params int[] ids)
        {
            JsonObject args = Ids(ids);
            args["explanation"] = explanation;
            return args;
        }

        [Fact]
        public async Task Ask_ReturnsPlainText()
        {
            var service = new AdvisorTests.FakeService().Say(Reply(Text("Turbo havayı sıkıştırır.")));

            AdvisorReply reply = await Advisor(service).AskAsync("Turbo ne işe yarar?");

            Assert.Equal("Turbo havayı sıkıştırır.", reply.Text);
            Assert.Null(reply.Proposal);
        }

        [Fact]
        public async Task Ask_RunsToolsAndReturnsTheProposal()
        {
            var service = new AdvisorTests.FakeService()
                .Say(Reply(Call("list_parts", new JsonObject())))
                .Say(Reply(Call("evaluate_build", Ids(1, 2))))
                .Say(Reply(Call("propose_build", Propose("Turbo ve intercooler iyi gider.", 1, 2))));

            AdvisorReply reply = await Advisor(service).AskAsync("Hızlansın, 20 bin lira.");

            Assert.Equal(new[] { 1, 2 }, reply.Proposal!.PartIds);
            Assert.Contains("Turbo ve intercooler", reply.Text);
            Assert.Equal(3, service.Requests.Count);
        }

        [Fact]
        public async Task ToolAnswersGoBackAsFunctionResponses()
        {
            var service = new AdvisorTests.FakeService()
                .Say(Reply(Call("evaluate_build", Ids(1, 2))))
                .Say(Reply(Text("Bitti.")));

            await Advisor(service).AskAsync("Dene.");

            JsonArray contents = (JsonArray)service.Requests[1]["contents"]!;
            // user question, the model's tool request (kept as received), the tool answer.
            Assert.Equal(3, contents.Count);
            Assert.Equal("model", (string?)contents[1]!["role"]);
            JsonObject answer = (JsonObject)contents[2]!["parts"]![0]!["functionResponse"]!;
            Assert.Equal("evaluate_build", (string?)answer["name"]);
            Assert.True((int)answer["response"]!["horsepower"]! > 200);
        }

        [Fact]
        public async Task ModelTurnIsKeptExactlyAsReceived_SoSignaturesSurvive()
        {
            JsonObject call = Call("list_parts", new JsonObject());
            call["thoughtSignature"] = "sig-123";
            var service = new AdvisorTests.FakeService()
                .Say(Reply(call))
                .Say(Reply(Text("Tamam.")));

            await Advisor(service).AskAsync("Listele.");

            JsonNode sent = ((JsonArray)service.Requests[1]["contents"]!)[1]!["parts"]![0]!;
            Assert.Equal("sig-123", (string?)sent["thoughtSignature"]);
        }

        [Fact]
        public async Task ThinkingPartsAreNotShownAsTheAnswer()
        {
            JsonObject thought = Text("içsel düşünce");
            thought["thought"] = true;
            var service = new AdvisorTests.FakeService().Say(Reply(thought, Text("Cevap.")));

            AdvisorReply reply = await Advisor(service).AskAsync("Selam.");

            Assert.Equal("Cevap.", reply.Text);
        }

        [Fact]
        public async Task ProposalWithProblems_IsSentBackAndTheModelCanFixIt()
        {
            var service = new AdvisorTests.FakeService()
                .Say(Reply(Call("propose_build", Propose("Sadece turbo.", 1))))
                .Say(Reply(Call("propose_build", Propose("Turbo ve intercooler.", 1, 2))));

            AdvisorReply reply = await Advisor(service).AskAsync("Güç istiyorum.");

            Assert.Equal(new[] { 1, 2 }, reply.Proposal!.PartIds);
            JsonNode refusal = ((JsonArray)service.Requests[1]["contents"]!)[2]!["parts"]![0]!["functionResponse"]!["response"]!;
            Assert.Contains("intercooler", (string)refusal["error"]!);
        }

        [Fact]
        public async Task FollowUpAfterAProposal_JoinsTheToolAnswerTurn()
        {
            var service = new AdvisorTests.FakeService()
                .Say(Reply(Call("propose_build", Propose("Turbo ve intercooler.", 1, 2))))
                .Say(Reply(Text("Tabii.")));
            GeminiAdvisor advisor = Advisor(service);

            await advisor.AskAsync("Güç istiyorum.");
            await advisor.AskAsync("Bir de yazılım ekle.");

            JsonArray last = (JsonArray)((JsonObject)((JsonArray)service.Requests[1]["contents"]!)[^1]!)["parts"]!;
            Assert.NotNull(last[0]!["functionResponse"]);
            Assert.Equal("Bir de yazılım ekle.", (string?)last[1]!["text"]);
        }

        [Fact]
        public async Task KeyTravelsInTheHeaderOnly()
        {
            var service = new AdvisorTests.FakeService().Say(Reply(Text("Merhaba.")));

            await Advisor(service).AskAsync("Selam.");

            Assert.Equal(Key, service.Headers[0].Headers.GetValues("x-goog-api-key").Single());
            Assert.DoesNotContain(Key, service.Requests[0].ToJsonString());
            Assert.DoesNotContain(Key, service.Headers[0].RequestUri!.ToString());
        }

        [Fact]
        public async Task ToolsAreDeclaredWithTheirParameters()
        {
            var service = new AdvisorTests.FakeService().Say(Reply(Text("Merhaba.")));

            await Advisor(service).AskAsync("Selam.");

            JsonArray declarations = (JsonArray)service.Requests[0]["tools"]![0]!["functionDeclarations"]!;
            Assert.Equal(3, declarations.Count);
            Assert.All(declarations, d => Assert.NotNull(d!["parameters"]));
        }

        [Theory]
        [InlineData(HttpStatusCode.BadRequest, "{\"error\":{\"status\":\"INVALID_ARGUMENT\",\"details\":[{\"reason\":\"API_KEY_INVALID\"}]}}", "API key")]
        [InlineData(HttpStatusCode.Forbidden, "{}", "API key")]
        [InlineData(HttpStatusCode.TooManyRequests, "{}", "busy")]
        [InlineData(HttpStatusCode.ServiceUnavailable, "{}", "problem")]
        public async Task ServiceFailures_BecomeShortMessagesWithoutTheKey(HttpStatusCode status, string body, string expected)
        {
            var service = new AdvisorTests.FakeService().Say(body.Replace("{}", "{\"x\":\"" + Key + "\"}"), status);

            AdvisorException error = await Assert.ThrowsAsync<AdvisorException>(() => Advisor(service).AskAsync("Selam."));

            Assert.Contains(expected, error.Message);
            Assert.DoesNotContain(Key, error.Message);
        }

        [Fact]
        public async Task AnEmptyAnswer_IsReportedInsteadOfCrashing()
        {
            var service = new AdvisorTests.FakeService().Say("{\"candidates\":[]}");

            await Assert.ThrowsAsync<AdvisorException>(() => Advisor(service).AskAsync("Selam."));
        }
    }
}
