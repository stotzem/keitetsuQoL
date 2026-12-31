# keitetsu's QoL

A RimWorld 1.7 mod that bundles small quality-of-life features from many different mods into one
personal mod. Requires [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077).
Every feature is on by default and can be switched off under
**Options → Mod settings → keitetsu's QoL**; changes take effect immediately.

| Feature | What it does |
|---|---|
| Continue button | adds a button to the main menu that loads the most recent save, including autosaves |

The mod is for personal use and at most unlisted on the Steam Workshop.

## Known limitations

- Don't use a feature here together with the mod it comes from (see Credits), e.g. Continue
  Button: the main menu would show two buttons.

## Adding a feature

1. Add a bool field to `Source/KeitetsuQoLSettings.cs`, including `ExposeData()`.
2. Add the Harmony patches in a class under `Source/Features/`; they check the setting on every call.
3. Add its checkbox in `Source/KeitetsuQoLMod.cs`.
4. Add `KeitetsuQoL_<field>` and `KeitetsuQoL_<field>_Desc` to `Languages/English/` and
   `Languages/German (Deutsch)/`.
5. Add it to the table above and credit the original mod below.

## Building

Requires the [.NET SDK](https://dotnet.microsoft.com/download) (10 or newer). Game references
come from the `Krafs.Rimworld.Ref` NuGet package, so the
project builds without RimWorld installed. The DLL goes to `Assemblies/`.

### Linux

```bash
dotnet build -c Release
MODS=~/.local/share/Steam/steamapps/common/RimWorld/Mods
mkdir -p "$MODS/KeitetsuQoL"
cp -r About Assemblies Languages LICENSE "$MODS/KeitetsuQoL/"
```

### Windows (PowerShell)

```powershell
dotnet build -c Release
$mods = "C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods"
New-Item -ItemType Directory -Force "$mods\KeitetsuQoL" | Out-Null
Copy-Item -Recurse -Force About, Assemblies, Languages, LICENSE "$mods\KeitetsuQoL\"
```

Adjust the Mods path if RimWorld is installed elsewhere.

## Contributing

Bug reports, ideas and pull requests are welcome on
[GitHub](https://github.com/stotzem/KeitetsuQoL), or leave a comment on the Steam Workshop page.
Translations into other languages are welcome too: add `Languages/<Language>/` and open a pull request.

## Credits and license

The continue button is inspired by
[Continue Button](https://steamcommunity.com/sharedfiles/filedetails/?id=3195912079) by phoenix.
The features here are written from scratch.
Licensed under the MIT License, see [LICENSE](LICENSE).
