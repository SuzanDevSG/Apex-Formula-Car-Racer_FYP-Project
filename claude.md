# Apex Formula – Car Racer

This file is based on the project brief and proposal materials in the docs folder, especially the Word document and presentation deck for the project.

## Project summary

Apex Formula – Car Racer is a 3D mobile racing game built in Unity 6.3 LTS with a secure backend powered by ASP.NET Core and PostgreSQL. The project combines gameplay development, intelligent NPC behaviour, and full-stack systems design in one FYP solution.

The core innovation is a Hybrid AI system that blends A* pathfinding with a machine learning decision/regression model to create more human-like opponent behaviour and dynamic difficulty adjustment (DDA).

## Source documents

- docs/Apex Formula.docx
- docs/Apex Formula – Car Racer.pptx

## Core idea

- The game is a single-player 3D mobile racing game for Android.
- It contains 6–7 distinct racing levels.
- Enemy cars should behave intelligently rather than using static waypoint logic alone.
- Difficulty should adapt based on player performance, such as lap time, collisions, and racing consistency.
- The app should support an offline-first design where scores are saved locally and uploaded later when connectivity returns.

## Problem addressed

The project responds to weaknesses in many small racing games and AI systems:

- Computer opponents are often predictable or static.
- Difficulty tuning is usually hard-coded and does not react to player skill.
- Small projects often skip proper backend architecture for game data.
- Leaderboards, profiles, and analytics need a secure and reliable persistence layer.

## Objectives

### General objective

Develop a high-performance, fully functional 3D mobile racing game featuring an adaptive AI opponent and a secure, industry-standard backend architecture.

### Specific objectives

- Design and implement the core 3D car physics and multiple racing levels inside Unity.
- Implement a secure ASP.NET Core Web API for authentication, user data, and leaderboard operations.
- Create a PostgreSQL schema for users, lap times, performance records, and AI-related data.
- Build a Hybrid AI model using A* pathfinding plus an ML decision/regression model for NPC behaviour and dynamic difficulty adjustment.
- Add offline-first score syncing so offline play is recorded and later uploaded.

## Scope

### Included

- 3D mobile car racing game
- Android platform target
- Single-player mode
- 7 racing levels
- Offline-first gameplay support
- A* pathfinding for NPC movement
- ML-driven dynamic difficulty adjustment
- Backend APIs for authentication, leaderboard, and persistence
- PostgreSQL database support

### Excluded

- Real-time multiplayer networking
- Complex car customization systems
- Full reinforcement learning implementation (future enhancement)
- Cloud deployment setup beyond the project scope

## Architecture overview

### Game layer

The game is developed in Unity/C# as the front-end experience. This layer is responsible for:

- car movement and physics
- racing level structure
- UI and game session flow
- opponent AI behaviour
- tracking player inputs and race metrics

### AI layer

The AI component is a hybrid design:

- A* is used for primary pathfinding and route planning.
- An ML decision/regression model helps determine NPC behaviour adaptation.
- Difficulty can respond to player performance indicators such as lap timing, collisions, and average pace.

### Backend layer

The ASP.NET Core API handles:

- user authentication
- profile management
- leaderboard and score storage
- game data persistence
- analytics or performance data collection

### Data layer

PostgreSQL stores:

- user profiles
- lap times
- race results
- AI performance metrics
- leaderboard rankings

## Significance of the project

This project is academically relevant because it integrates:

- frontend development in Unity/C#
- backend development in ASP.NET Core/C#
- database design in PostgreSQL
- AI/ML implementation for dynamic difficulty adjustment

It also demonstrates practical industry skills in modern mobile game development, full-stack systems, and professional software design.

## Project structure in this repository

- Apex Formula-Car Racer/
  - Unity project for the 3D racing game and gameplay systems
- Backend/Apex Formula.API/
  - ASP.NET Core API application
- Shared.Dto/
  - shared DTO definitions for backend data contracts
- docs/
  - original proposal and presentation files

## Build and run guidance

### Backend API

From the repository root:

```bash
dotnet build "Backend/Apex Formula.API/Apex Formula.API.sln"
```

Run in development mode:

```bash
dotnet watch run --project "Backend/Apex Formula.API/Apex Formula.API.sln"
```

The API uses PostgreSQL via EF Core and Npgsql, so a valid connection string must be configured in the app settings before running the backend.

### Unity game project

Open the Unity project in the folder:

```text
Apex Formula-Car Racer/
```

Use the Unity editor to work on gameplay, race scenes, AI logic, and car systems.

## Development guidelines for AI-assisted work

- Keep the gameplay logic and backend logic separated cleanly.
- Preserve the project’s single-player, Android-focused design unless the project scope is explicitly expanded.
- Treat the AI behaviour as adaptive and player-aware rather than static or hard-coded.
- When modifying APIs, keep authentication, leaderboard, and data models consistent.
- Respect the offline-first requirement when adding score features.
- Prefer incremental, minimal, well-scoped changes over broad rewrites.
- If adding ML or DDA logic, use player performance metrics as the source of adaptation.
- Avoid introducing multiplayer requirements or large feature creep outside the documented project scope.

## Acceptance criteria

A successful implementation should include:

- a functioning 3D racing game with multiple levels
- intelligent NPC cars with path planning and adaptive behaviour
- a working difficulty system that responds to player performance
- persistent player and score data in PostgreSQL
- an ASP.NET Core API for leaderboard and authentication flows
- an offline-first scoring mechanism that syncs later

## Notes for future work

The proposal explicitly lists reinforcement learning as a future enhancement. This project should remain focused on the current hybrid A* + ML DDA model unless future directions are explicitly approved.

## Bottom line

This repository is a full-stack FYP game project combining Unity gameplay, a secure .NET backend, PostgreSQL persistence, and an adaptive AI-driven racing experience. The work should prioritize gameplay quality, intelligent AI, and reliable backend integration without drifting beyond the approved scope.
