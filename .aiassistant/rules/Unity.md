---
apply: always
---

This is a Unity project using Zenject for DI over MonoBehaviors whenever possible.
Note that this project uses a patched Unity, so you can freely use the latest C# 14 features.
After working, always validate your code compiles using the dotnet command.
The project uses multiple assemblies, be mindful of that for your usings.
A config registry pattern is available, see the GameConfig assembly.