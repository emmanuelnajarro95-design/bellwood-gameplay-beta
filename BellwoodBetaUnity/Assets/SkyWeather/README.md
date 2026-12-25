# Sky & Weather

Day-night cycle and dynamic weather for Unity 6 + URP: a stylized skybox with sun, moon, stars and clouds, light and ambient that follow the time of day, fog, rain, snow, storms with lightning and a global wind vector. The weather is deterministic: with the UTC clock, every player sees the same sky without networking.

- **Learn it:** Tools › Sky and Weather › Interactive Tutorial (Beginner, Intermediate and Pro tracks; it also opens once the first time the package loads).
- **Get started:** Tools › Sky and Weather › Create Demo Scene.
- **In your scene:** Tools › Sky and Weather › Create Sky in Scene (or GameObject › Sky and Weather › Sky and Weather).
- **Preview without Play:** Tools › Sky and Weather › Sky Preview (also Window › Sky and Weather).
- **Full guide:** [docs/SKY_WEATHER.md](https://github.com/deritu-kutsut/Herramientas-para-Unity/blob/main/docs/SKY_WEATHER.md).
- **Requirements:** Unity 6000.0+, URP 17.
- **Optional sample:** *World Forge Integration* (Package Manager › Samples) makes raindrops ripple World Forge water. It needs **World Forge 2.0+** (the English release, assembly and namespace `WorldForge`).

## Tutorial

Open **Tools › Sky and Weather › Interactive Tutorial**. Pick a track at the top of the window:

- **Beginner:** create the sky from the menu, open the preview window, change the time of day and the weather, press Play and save the scene.
- **Intermediate:** latitude, the clock and weather slots, blending and transitions, biomes and zones, precipitation and storms, wind, rain ripples, the test panel and the quality tiers.
- **Pro:** the scripting API (`CurrentWeather`, `WeatherEngine`), events, the engine-free `SkyWeather.Logic` assembly, custom weather sources and forced events, the performance budget per platform, the tests and the World Forge sample.

Steps complete on their own when you do them; **Do it for me** runs the tool's own menu or API for you.

MIT license. No textures or models: the sky, the stars and the clouds are computed in the shader.
