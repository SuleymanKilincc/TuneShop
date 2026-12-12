# Catalog data

The cars and parts the shop starts with are read from two JSON files, so they can be
replaced without touching the code.

| Folder | What it is | In the repository? |
| --- | --- | --- |
| `Sample/` | Made-up brands and models, no real names or logos | Yes |
| `Local/` | A personal set with real names and pictures | No (ignored by git) |

Each folder holds:

- `vehicles.json` - a list of cars (`model`, `year`, `type`, `horsepower`, `torque`, `weight`, optional `dragCoefficient`, `frontalAreaM2`)
- `parts.json` - a list of parts; `type` says which kind (`Engine`, `Turbo`, `Brake`, ...) and the rest are that kind's fields

Entries already in the database (same model and year, or same part type and name) are skipped,
so loading a folder twice does nothing the second time. A wrong entry stops the whole load
and the message says which entry it was.
