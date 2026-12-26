# Stage data

`providence-stages.json` is generated, not hand-edited. Regenerate it from the repository root:

```sh
dotnet run --project src/tools/OsmStageTool
```

The tool downloads major roads for Providence, RI from the Overpass API, routes through each stage's waypoints, and writes the street polylines here.

Map data © OpenStreetMap contributors, ODbL 1.0 (https://www.openstreetmap.org/copyright). See `docs/NOTICES.md`.
