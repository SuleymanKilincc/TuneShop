using System.Text.Json;
using System.Text.Json.Nodes;
using TuneShop.Core.Dyno;
using TuneShop.Core.Enums;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

namespace TuneShop.Core.Advisor
{
    // What the AI is allowed to look at and calculate. It never does the maths itself:
    // it asks the same engine the screens use, so every number it quotes is a real one.
    public class AdvisorToolbox
    {
        public const string ListPartsTool = "list_parts";
        public const string EvaluateBuildTool = "evaluate_build";
        public const string ProposeBuildTool = "propose_build";

        private readonly Vehicle _vehicle;
        private readonly IReadOnlyList<Part> _catalog;
        private readonly decimal _hourlyRate;

        public AdvisorToolbox(Vehicle vehicle, IReadOnlyList<Part> catalog, decimal hourlyRate)
        {
            _vehicle = vehicle;
            _catalog = catalog;
            _hourlyRate = hourlyRate;
        }

        // Runs one of the lookup tools and answers in JSON text. A mistake by the model
        // comes back as {"error": ...} so it can correct itself instead of the program failing.
        public string Run(string tool, JsonObject input)
        {
            try
            {
                return tool switch
                {
                    ListPartsTool => ListParts(input["category"]?.GetValue<string>()),
                    EvaluateBuildTool => Evaluate(ReadIds(input)),
                    _ => Error($"Unknown tool '{tool}'.")
                };
            }
            catch (Exception e) when (e is InvalidOperationException or ArgumentException or FormatException or InvalidCastException)
            {
                return Error(e.Message);
            }
        }

        // The parts a list of ids stands for, put on the stock car. Null with a reason when it cannot be done.
        public Build? TryBuild(IEnumerable<int> partIds, out string? error)
        {
            List<Part> parts = new List<Part>();
            foreach (int id in partIds)
            {
                Part? part = _catalog.FirstOrDefault(p => p.Id == id);
                if (part == null)
                {
                    error = $"Part id {id} is not in the catalog.";
                    return null;
                }
                parts.Add(part);
            }

            Build build = new Build(_vehicle);

            // Some parts need another one on the car first (an intercooler needs a turbo),
            // so the order of the list does not matter: keep adding the ones that are ready until nothing is left or nothing more fits.
            while (parts.Count > 0)
            {
                Part? ready = parts.FirstOrDefault(p => p.RequiredCategory is not PartCategory required || build.GetInstalledPart(required) != null);
                if (ready == null)
                {
                    error = $"{parts[0].Name} needs a {parts[0].RequiredCategory} on the car, and the list has none.";
                    return null;
                }

                try
                {
                    build.AddPart(ready);
                }
                catch (InvalidOperationException e)
                {
                    error = e.Message;
                    return null;
                }
                parts.Remove(ready);
            }

            error = null;
            return build;
        }

        private string ListParts(string? category)
        {
            IEnumerable<Part> parts = _catalog;
            if (!string.IsNullOrWhiteSpace(category))
            {
                if (!Enum.TryParse(category, ignoreCase: true, out PartCategory parsed))
                    return Error($"Unknown category '{category}'. Use one of: {string.Join(", ", Enum.GetNames<PartCategory>())}.");
                parts = parts.Where(p => p.Category == parsed);
            }

            JsonArray list = new JsonArray();
            foreach (Part part in parts.OrderBy(p => p.Category).ThenBy(p => p.Price))
            {
                list.Add(new JsonObject
                {
                    ["id"] = part.Id,
                    ["category"] = part.Category.ToString(),
                    ["name"] = part.Name,
                    ["price"] = part.Price,
                    ["laborHours"] = part.LaborHours,
                    ["weightKg"] = part.Weight,
                    ["details"] = part.Describe()
                });
            }

            return new JsonObject { ["parts"] = list }.ToJsonString();
        }

        private string Evaluate(IReadOnlyList<int> ids)
        {
            Build? build = TryBuild(ids, out string? error);
            if (build == null)
                return Error(error!);

            return Summary(build).ToJsonString();
        }

        // The numbers of a build as the model sees them.
        public JsonObject Summary(Build build)
        {
            BuildSummary now = BuildSummary.From(build);

            JsonArray problems = new JsonArray();
            foreach (string problem in build.GetProblems())
                problems.Add(problem);

            return new JsonObject
            {
                ["horsepower"] = now.Horsepower,
                ["torqueNm"] = now.Torque,
                ["weightKg"] = Math.Round(now.WeightKg, 1),
                ["zeroToHundredSeconds"] = now.ZeroToHundredSeconds is double s ? Math.Round(s, 2) : null,
                ["topSpeedKmh"] = Math.Round(now.TopSpeedKmh),
                ["brakingMeters"] = Math.Round(now.BrakingMeters, 1),
                ["gripG"] = now.Grip,
                ["performanceClass"] = now.Rating.Class.ToString(),
                ["performanceIndex"] = now.Rating.Index,
                ["partsPrice"] = build.GetTotalPrice(),
                ["laborHours"] = build.GetTotalLaborHours(),
                ["laborCost"] = build.GetTotalLaborCost(_hourlyRate),
                ["total"] = build.GetGrandTotal(_hourlyRate),
                ["problems"] = problems
            };
        }

        private static IReadOnlyList<int> ReadIds(JsonObject input)
        {
            JsonArray? ids = input["part_ids"] as JsonArray;
            if (ids == null)
                throw new ArgumentException("part_ids must be an array of part ids.");
            return ids.Select(n => n!.GetValue<int>()).ToList();
        }

        private static string Error(string message) => new JsonObject { ["error"] = message }.ToJsonString();

        // How the model is told about the tools.
        public static JsonArray Definitions() => new JsonArray
        {
            new JsonObject
            {
                ["name"] = ListPartsTool,
                ["description"] = "Lists parts the shop sells, with id, price, labor hours, weight and details. Optionally only one category.",
                ["input_schema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject
                    {
                        ["category"] = new JsonObject
                        {
                            ["type"] = "string",
                            ["description"] = "One of: " + string.Join(", ", Enum.GetNames<PartCategory>()) + ". Leave out for all parts."
                        }
                    }
                }
            },
            new JsonObject
            {
                ["name"] = EvaluateBuildTool,
                ["description"] = "Calculates the car with the given upgrade parts fitted, using the shop's engine: power, torque, weight, 0-100, top speed, braking, grip, class, price and any problems. An empty list gives the factory car.",
                ["input_schema"] = PartIdsSchema()
            },
            new JsonObject
            {
                ["name"] = ProposeBuildTool,
                ["description"] = "Gives the customer your final recommended build. Call it once, after evaluate_build showed the build has no problems and fits the budget. The shop then offers it to the customer with one click.",
                ["input_schema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject
                    {
                        ["part_ids"] = PartIdsSchema()["properties"]!["part_ids"]!.DeepClone(),
                        ["explanation"] = new JsonObject
                        {
                            ["type"] = "string",
                            ["description"] = "Two to five short sentences in Turkish: why these parts, what the customer gets and what it costs."
                        }
                    },
                    ["required"] = new JsonArray("part_ids", "explanation")
                }
            }
        };

        private static JsonObject PartIdsSchema() => new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject
            {
                ["part_ids"] = new JsonObject
                {
                    ["type"] = "array",
                    ["items"] = new JsonObject { ["type"] = "integer" },
                    ["description"] = "Ids of the upgrade parts, from list_parts. At most one part per category."
                }
            },
            ["required"] = new JsonArray("part_ids")
        };
    }
}
