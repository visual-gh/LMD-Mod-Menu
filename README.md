# LMD Mod Menu

Change your mods' settings right inside Lonely Mountains: Downhill.

![The Mods category during a ride: LMD Drone's Flight Mode shows its own rows, then each mod's page in turn](docs/mods.avif)

<table>
<tr>
<td width="50%"><img src="docs/drone.jpg" alt="LMD Drone's settings"></td>
<td width="50%"><img src="docs/freestyler.jpg" alt="LMD Freestyler's settings"></td>
</tr>
</table>

A **Mods** category in the game's Options shows the settings of any MelonLoader mod. Its pages use the game's own rows, so they look, sound and scroll like the rest of Options. No mod needs it: every setting is still in its mod's file.

Mod Menu is one of the LMD mods: [LMD Reloaded](https://github.com/visual-gh/LMD-Reloaded) installs them all and keeps them up to date.

<br>

## Using it

Open Options, from the title screen or the pause menu, and go to **Mods**, the last category. **Mod**, at the top, picks whose settings you see.

| | Xbox controller | Keyboard |
|:---|:---|:---|
| Apply changes | Y | Space |
| The mod's defaults | View | Delete |
| Mod on / off | X | C, or click the switch |

- Changes wait for Apply, as everywhere in Options. Back and Discard undo them.
- Defaults fill in the mod's defaults, its file-only settings too, and also wait for Apply. Other mods and the mod's on/off switch are left alone.
- When a change only takes effect after a restart, the page says so at the bottom.
- Labels stay in English in every language.

<br>

## Its own settings

**Show Log Window** is off: MelonLoader's log window stays hidden. Switched on, it's back at once, or from the next start if the game started without it.

**Show Values** is on: when a mod changes a value during a ride, like LMD Drone's camera tilt, it shows on screen for a moment ("Uptilt 45°"). **Values Position** puts it at the top or the bottom. It hides over menus and in VR.

<br>

## For mod authors

Mod Menu turns each MelonPreferences category into a page. Your mod doesn't need to reference it.

```csharp
enum View { ThirdPerson, FirstPerson }

var category = MelonPreferences.CreateCategory("MyCamera", "LMD My Camera");
category.CreateEntry("Enabled", true);
category.CreateEntry("View", View.ThirdPerson);
category.CreateEntry("ThirdPersonDistance", 5f, "Distance", validator: new ValueRange<float>(2f, 10f));
```

This makes a page called "My Camera" with an on / off switch at the top right, a View row, and a Distance row from 2 to 10 that only shows in third person.

| Entry | Row |
|:---|:---|
| `bool` | On / off |
| An enum | Its values, or their `[Description]` |
| `KeyCode` | Keyboard keys |
| A number with a `ValueRange` | About ten round steps, min to max |
| Hidden, or any other type | None |

- The page name is the category's display name, without "LMD " in front.
- A row's label is the entry's display name, or its identifier split into words.
- A `bool` named `Enabled` becomes the switch. Off, the other rows hide.
- The first enum, other than `KeyCode`, sets the mode. An entry whose identifier starts with one of its values only shows in that mode.
- On Apply, Mod Menu sets the values and saves the file. Use `OnEntryValueChanged` to react.

<details>
<summary>More</summary>

- **"Needs a restart"** in a description: after Apply, the page asks the player to restart the game.
- **"Not a setting"** in a description: Defaults skips the entry. Defaults also resets hidden entries, so add it to version numbers and saved state.
- **`EnabledLocked`**, a hidden `string`: while it has text, the page shows that text under the switch. Use it when your mod can't be turned off yet, and turn `Enabled` back on yourself.
- **Long pages:** 10 rows fit. The first row stays, and the rest scroll under it.
- **Your own steps:** give the validator these members. Mod Menu finds them by name.
  ```csharp
  public object[] Steps { get; }      // the values, in the entry's type
  public string Label(object value);  // the text for each value
  public string Mode { get; }         // optional: the mode it shows in, or "" for every mode
  ```
- **Show Values:** puts a short text on screen, if the player has Show Values on.
  ```csharp
  var menu = MelonBase.RegisteredMelons.FirstOrDefault(m => m.Info.Name == "LMD Mod Menu");
  var show = menu?.GetType().GetMethod("Show", new[] { typeof(string) });
  show?.Invoke(null, new object[] { "Uptilt 45°" });
  ```

</details>

<br>

## Install

**The easy way:** [LMD Reloaded](https://github.com/visual-gh/LMD-Reloaded/releases/latest) sets up MelonLoader and every LMD mod in one go, on Windows, Linux and Steam Deck. Run it again to update.

**By hand,** on Windows:

1. Open the game folder: in Steam, right-click the game → Manage → Browse local files.
2. Download `MelonLoader.x64.zip` (0.7) from [MelonLoader's releases](https://github.com/LavaGang/MelonLoader/releases) and extract it there. Take the zip, not the installer: the installer can pick the wrong build for this game.
3. Download `LMD-Mod-Menu.dll` from this mod's [releases page](https://github.com/visual-gh/LMD-Mod-Menu/releases/latest) and put it in the `Mods` folder there (make the folder if there isn't one yet).
4. Start the game. The first start takes a few minutes while MelonLoader sets itself up.

MelonLoader runs on .NET 6. If the mods don't load, install the [.NET 6 Runtime](https://dotnet.microsoft.com/download/dotnet/6.0) (x64). To remove the mod, delete `Mods\LMD-Mod-Menu.dll`: your settings stay in `UserData`.

<br>

## If something's wrong

- The log is `MelonLoader\Latest.log`, and this mod's lines start with `[LMD_Mod_Menu]`. Attach them to an [issue](https://github.com/visual-gh/LMD-Mod-Menu/issues).
- If the game hangs when you quit, add `--quitfix` to its launch options in Steam.

<br>

## Building

You need the game with MelonLoader (started once) and a .NET SDK 6 or newer. `.\build.ps1` builds the mod and puts `LMD-Mod-Menu.dll` in `dist\`. Add `-Install` to copy it into the game's `Mods` folder too.

<br>

## Credits

- **Megagon Industries** for Lonely Mountains: Downhill.
- **LavaGang** for [MelonLoader](https://github.com/LavaGang/MelonLoader).

<br>

## License

MIT, see [LICENSE](LICENSE). Not affiliated with Megagon Industries.
