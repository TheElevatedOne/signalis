# Changelog

## 0.1.0

- A **Mods** tab in the game's settings, on the title screen and in the pause menu, built from the game's own rows,
  fonts and sounds.
- Every MelonLoader mod is listed. Its preferences become rows: switches, lists, sliders, steppers, key bindings and
  text; a change is saved at once, and Defaults puts a page back.
- A shortcut key (F2) opens the tab from the title menu, the pause menu and the running game.
- For mod authors: `ModMenu.For(mod)` adds buttons, switches, lists, sliders, key bindings, text and read-only values
  that are not preferences; `ModMenu.Notify` shows a short note in the game's font.
