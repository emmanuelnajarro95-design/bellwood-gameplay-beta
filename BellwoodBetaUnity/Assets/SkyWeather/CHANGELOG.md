# Changelog · Sky & Weather

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versions follow [SemVer](https://semver.org/).

## [2.0.1] - 2026-12-02

### Fixed
- Tutorial: "Next" marks a step with nothing to check as done; step texts match the real menus (Sky and Weather), component names (Weather Wind) and tiers; the time-of-day step explains that 12:00 is where the preview starts.
- The Sky & Weather window keeps its title when it is restored from a saved layout.

## [2.0.0] - 2026-12-01

### Changed
- Renamed everything to English (breaking: namespaces, assemblies and menus changed). Added the interactive tutorial.
- Package `com.deritu.cielo-clima` is now `com.deritu.sky-weather`; folder `Assets/CieloClima` is now `Assets/SkyWeather`; assemblies `SkyWeather`, `SkyWeather.Logic`, `SkyWeather.Editor` and `SkyWeather.Tests`; namespace `SkyWeather`.
- Menus moved to **Tools › Sky and Weather**, **GameObject › Sky and Weather** and **Window › Sky and Weather**.
- Shader `CieloClima/Cielo` is now `SkyWeather/Sky`; the global wind shader vector `_VientoClima` is now `_WeatherWind`; the particle material is `Materials/WeatherParticle`.
- Biome strings are now `meadow`, `forest`, `mountains` and `coast` (Spanish biome names are still recognized by `WeatherChain.Normalize`).
- Data saved in scenes and prefabs is kept (serialized fields were renamed with `FormerlySerializedAs`; enum values did not change).

### Added
- Interactive in-editor tutorial (**Tools › Sky and Weather › Interactive Tutorial**) with Beginner, Intermediate and Pro tracks.
- Read-only preview state on `SkyWeatherWindow` (`Hour`, `Weather`, `Intensity`, `Latitude`, `IsPreviewApplied`) and `Preview(...)` to drive it from code.

## [1.0.0] - 2026-11-24

### Added
- Deterministic world clock (configurable day length, short sunrise and sunset, night shorter than the day) and start at a fixed hour.
- Weather engine with per-biome Markov chains (meadow, forest, mountains, coast) that change with the hour; configurable seed, slots and transition; zones, aliases and forced weather.
- `CurrentWeather`: swappable weather source (`IWeatherSource`) for an authoritative server, player zone and manual mode.
- `SkyController`: procedural skybox (gradient, sun, moon, stars, clouds with wind, lightning flash), directional light, Trilight ambient and fog; puts the scene back the way it was when disabled.
- Rain, snow and splashes that follow the camera and stop under a roof; storms with lightning and thunder; global wind vector for shaders.
- Effects budget per tier (PC, PC with headset, standalone headset, mobile) and a shader compatible with single-pass VR.
- Preview window, menu to create the sky and a demo scene with a test panel.
- World Forge water integration sample.
- EditMode tests (the core also runs with `dotnet test`).
