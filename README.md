# Smart Olympics

> **"Why settle for simplicity?"**

A humorous, interactive engineering competition web application where participants solve ridiculously simple problems using unnecessarily complicated engineering architectures.

## Tech Stack

- **Framework:** ASP.NET Core Blazor Web App (**Interactive Server**, .NET 8)
- **Language:** C# 12 & Razor Components
- **Styling:** Tailwind CSS v3.4.17 (`@tailwindcss/forms`, `@tailwindcss/container-queries`)
- **CSS Pipeline:** Local Tailwind CLI (`Styles/tailwind.input.css` → `wwwroot/css/tailwind.output.css`), automatically built via MSBuild before `dotnet build`
- **Visual Theme:** Vintage Olympic palette (`#5C4C51` Plum, `#8DBFB2` Sage, `#F2EBBF` Cream, `#F3B562` Marigold, `#F06060` Coral) with animated vintage SVG cat background doodles, drifting pawprints, and the interactive **Coach Whiskers** corner mascot

## Core Features

1. **Dashboard (`/`)** — Competition introduction, live announcements strip, Olympic telemetry metrics, and featured challenges.
2. **Challenge Arena (`/arena`)** — Filterable, searchable programming & engineering challenges with difficulty tiers, constraints, and overkill multipliers.
3. **Challenge Details (`/arena/{id}`)** — Problem statement, mandatory rules & bans, submission guidelines, and weighted judging criteria.
4. **Submission Portal (`/submit`)** — Validated form with tech stack tags, cloud bill estimator, architectural justification, and live overkill readiness check.
5. **Judging Hall (`/judging`)** — Interactive peer scoring sliders, weighted score calculator, and one-click *"Flag: Too Simple"* banishment to the Hall of Shame.
6. **Leaderboard (`/leaderboard`)** — Gold/Silver/Bronze Olympic podium and full global standings table.
7. **Hall of Shame (`/hall-of-shame`)** — Disqualification archive with Judge Roasts and live *"Press F"* counter.
8. **User Profile (`/profile`)** — Athlete dossier, editable profile details, career metrics, and live submission history.

## Getting Started

```bash
# 1. Install Tailwind CSS dependencies
npm install

# 2. Build the minified stylesheet
npm run build:css

# 3. Run the Blazor application
dotnet run
```

Then open `http://localhost:5205` in your browser.
