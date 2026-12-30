# Style

Tireless runs through the night: a night blue, and the blue of an aetheryte as the only light. It started from Kage, the look of Questionable's plugins, and has its own colors and shapes.

What makes it Tireless:

- **The trail.** Work is a way with stops: the steps of a quest (`QstWidgets.Trail`) and the goals of a plan (`QstWidgets.DrawStop`). Behind you is soft accent, the current stop is lit up, ahead is grey.
- **The horizon.** A thin line of light under every title bar (`QstWidgets.Horizon`). It is the only gradient.
- **Soft corners**, the same everywhere: `Theme.Corner`.

## The two themes

The user chooses between **Tireless** (the default) and **Dalamud** (the user's Dalamud colors), with the dots at the top of the settings. Saved choices of the older looks Kage and Punish show Tireless.

**Dalamud is plain ImGui.** It pushes nothing: the user's own colors, spacing and corners, and ImGui's own headers, tick boxes, list rows and buttons. Only a highlighted card keeps its box. The widgets switch by themselves. Code that pushes its own spacing or row heights leaves that out when `Theme.UseDalamudTheme` is on.

Always take colors from `Theme.Colors`, never from a palette directly, or they won't follow the choice.

## The three colors

| Share | Color | Hex | Where |
|---|---|---|---|
| about 60% | Base | `#0D131D` | window, title bar |
| about 30% | Surface | `#18212F` | cards, popups, table headers |
| about 10% or less | Accent | `#5BC4E8` | what is on, selected, or the one main action |

Text, borders, buttons and hovers are mixed from Surface and near-white in `Trio.cs`. Don't add a grey by hand: use `Theme.Colors`, or `Trio.Mix`.
The shares are about visual weight, not measured pixels.

## The main window

1. **Start with the one thing only this plugin does**, and make that the window. Not a grid of cards with an icon, a title and a switch: that is what makes a window look generated.
2. **State before settings.** Show what is going on now, then what can be changed.
3. **Click a thing, get its details below.** One main button there.
4. **`Theme.Warning` and `Theme.Danger`** are only for those two things.

Text follows one rule:

| Text | For |
|---|---|
| Accent | what is on now or selected, with its row and column name |
| White | headings, values and normal buttons |
| Grey | everything else, also other row and column names |

Progress is a thin line under the text of a block, never a fill behind it.

Also shared, so don't write them again:

| Use | For |
|---|---|
| `DrawTitleBarVersion(version)` in a `ThemedWindow` | the version in the title bar |
| `Widgets.LanguageRow` | the language setting, without languages the font can't show |
| `Widgets.Tooltip` | a tooltip on the last item that wraps |
| `Widgets.TextWrapped(text, color)` | wrapped text in a color |

`Widgets.BlockGrid` and `Widgets.Block` make a grid with one row per thing and one column per stage.

An on/off setting is one of two:

| Use | For | Example |
|---|---|---|
| `Widgets.SwitchRow` | something the plugin then does by itself | Farm tomestones when you are short |
| `Widgets.CheckRow` | what is shown, or how something is done | Hide Physeos |

`Widgets.Check` is the same tick box for options next to each other.

## Why these colors

- **The mains are quiet.** Game icons keep their own colors on them.
- **Aetheryte blue is the only light.** It is easy to tell from warning (orange) and danger (red), also for color-blind users.
- **Green is only for running and verified.**

## Rules

1. **The accent means something.** On, selected, progress, or the main button. Not titles, borders, idle icons or decoration.
2. **One `PrimaryButton` per screen.** Everything else is a normal button.
3. **Depth is a lighter shade**, not a shadow. No gradients but the horizon.
4. **A card is for the one thing that is going on, a goal, or a warning.** Settings, lists and numbers get a `Widgets.Section`: a title with a bar in the accent. What is rarely needed goes in a `Widgets.FoldSection`, not under a `CollapsingHeader`. Never a card in a card.
5. **Hierarchy comes from `Text` and `Muted`** first. Explanations are muted, values are not.
6. **Red is only for danger**, and never the only sign: the label says what happens.
7. **One corner** for windows, cards, buttons and fields. Round are only stops, dots, the switch and the pill of a `Widgets.Chip`, which is for a status on its own; in a row of a list the status is plain text.
8. **Spacing in steps of 4**, more between groups than inside them.
9. **One icon set** (FontAwesome), only where it does a job: a menu that folds to icons, a tile, an icon button. Not in front of every row. No emoji.
10. **Write what it does.** "Skip cutscenes", not "Enhance your experience". Sentence case.

## Changing a color

- Hue is the color itself, chroma how strong it is, lightness how bright. Keep both mains almost neutral, so only the accent is colorful.
- Mixing happens in OKLab, where equal steps look equal. Plain RGB mixes turn muddy.
- Check with `Trio.Contrast`: at least 4.5 for text, 3 for icons and controls. `TrioTests` does that for Tireless.
- Hues here are OKLCH hues: red about 25, yellow 85, green 150, blue 250, purple 290.
