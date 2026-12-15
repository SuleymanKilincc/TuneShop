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

    // One tool the model asked for, and one turn of the model: some text and/or tool requests.
    public record ToolCall(string Id, string Name, JsonObject Input);
    public record ModelTurn(string Text, IReadOnlyList<ToolCall> Calls);

    // The conversation logic that does not depend on which AI service is used: the model may ask for
    // tools (part list, engine calculation) several times before it answers, each answer is sent back,
    // and a final proposal is checked by the engine. Subclasses only know how to talk to one service.
    public abstract class ToolAdvisor
    {
        private const int MaxRounds = 12;

        private readonly AdvisorToolbox _tools;
        private readonly Vehicle _vehicle;
        private readonly decimal _hourlyRate;
        private readonly Build _current;
        private bool _started;

        protected ToolAdvisor(Build current, IReadOnlyList<Part> catalog, decimal hourlyRate)
        {
            _vehicle = current.Vehicle;
            _hourlyRate = hourlyRate;
            _current = current;
            _tools = new AdvisorToolbox(_vehicle, catalog, hourlyRate);
        }

        // ---------------------------------------------------------------- what a service must provide

        // Adds a customer message to the conversation in the shape the service wants.
        protected abstract void AddUserText(string text);

        // Sends the conversation, stores the model's turn in it and returns what the model said and asked for.
        protected abstract Task<ModelTurn> NextTurnAsync(CancellationToken cancel);

        // Stores the answers to the tools the model asked for.
        protected abstract void AddToolResults(IReadOnlyList<(ToolCall Call, string Result)> results);

        protected abstract void ClearConversation();

        // ---------------------------------------------------------------- the conversation

        public async Task<AdvisorReply> AskAsync(string question, CancellationToken cancel = default)
        {
            if (string.IsNullOrWhiteSpace(question))
                throw new ArgumentException("Ask something first.", nameof(question));

            AddUserText(!_started ? Context() + "\n\nMüşteri: " + question.Trim() : question.Trim());
            _started = true;

            StringBuilder text = new StringBuilder();
            AdvisorProposal? proposal = null;

            for (int round = 0; round < MaxRounds; round++)
            {
                ModelTurn turn = await NextTurnAsync(cancel);
                if (turn.Text.Length > 0)
                    text.AppendLine(turn.Text);

                // No tool was asked for: this is the answer.
                if (turn.Calls.Count == 0)
                    break;

                List<(ToolCall, string)> results = new List<(ToolCall, string)>();
                foreach (ToolCall call in turn.Calls)
                {
                    string answer = call.Name == AdvisorToolbox.ProposeBuildTool
                        ? Propose(call.Input, ref proposal)
                        : _tools.Run(call.Name, call.Input);
                    results.Add((call, answer));
                }
                AddToolResults(results);

                // A valid proposal is the end of the job; its explanation is the reply.
                if (proposal != null)
                {
                    text.AppendLine(proposal.Explanation);
                    break;
                }

                // Running out of rounds: tell the model to settle with the best valid build it has found.
                if (round == MaxRounds - 3)
                    AddUserText("(Sistem notu: Yeterince denedin. Şimdi propose_build ile bütçeye uyan en iyi geçerli kombinasyonu öner.)");

                if (round == MaxRounds - 1)
                    throw new AdvisorException("The advisor could not finish in a reasonable number of steps. Ask again more simply.");
            }

            return new AdvisorReply(text.ToString().Trim(), proposal);
        }

        // Starts a new conversation (for example when another car is chosen).
        public void Reset()
        {
            ClearConversation();
            _started = false;
        }

        // The reason is kept short and never repeats anything from the request.
        protected static string DescribeFailure(int status) => status switch
        {
            401 or 403 => "The AI service rejected the API key.",
            429 => "The AI service is busy or the usage limit is reached. Try again in a minute.",
            >= 500 => "The AI service has a problem right now. Try again later.",
            _ => $"The AI service refused the request (code {status})."
        };

        protected static AdvisorException Failure(string message) => new AdvisorException(message);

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
    }
}
