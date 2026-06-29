# COTL FarmSignSnap

A [Cult of the Lamb](https://store.steampowered.com/app/1313140/) BepInEx mod that lets you move a **farm seed sign's effect area independently of the sign**, right inside the vanilla "move building" mode. Convenience only — it does not change game balance.

> RU ниже / Russian below.

## What it does

A farm seed sign occupies one cell and projects a 5×5 effect area that decides which seed the surrounding plots use. Normally the sign and its area are one thing. This mod lets you **pin the area in place and move only the sign within it** (or vice versa), so you can tuck the sign into a corner while the area still covers the plots you want.

**Supported structures:** Farm Seed Sign, Scarecrow, Harvest Totem. (More area-structures planned.)

**Controls config** (`BepInEx/config/com.soberfurry.cultofthelamb.farmsignsnap.cfg`): gamepad `R1Button` / `L1Button` (default 5 / 4, correct for wired XInput); set `DiagnosticInput = true` to log your controller's button indices if a wireless/other pad uses different ones. Keyboard `[` / `]` always work.

## How to use

1. Open the build menu → **move buildings** mode → select a farm seed sign. By default this is normal vanilla movement (sign + area together).
2. Press **R1** (gamepad) / **`]`** (keyboard) → **pin the area**. A green diamond marks it. Now only the sign moves, and it can't leave the area — cells outside are refused.
3. Move the sign where you want inside the area and place it.
4. Press **L1** (gamepad) / **`[`** (keyboard) → back to normal movement (the area follows the sign again, keeping the current relative position).

The area is snapped to grid cells, drives the real seed-priority logic, and is saved per save slot.

## Install

1. Install [BepInEx 5.x](https://github.com/BepInEx/BepInEx) for Cult of the Lamb.
2. Drop `SoberFurry.FarmSignSnap.dll` into `BepInEx/plugins/`.

## Build

Requires the .NET SDK and a local copy of the game. Set `COTL_GAMEPATH` (or `GamePath`) to the folder containing `Cult of the Lamb.exe`, then:

```
dotnet build src/SoberFurry.FarmSignSnap/SoberFurry.FarmSignSnap.csproj -c Release -p:ForceNoCotlApi=true
```

Game DLLs are referenced via `HintPath` only and are **never** committed or redistributed.

---

# COTL FarmSignSnap (RU)

Мод для [Cult of the Lamb](https://store.steampowered.com/app/1313140/) (BepInEx): позволяет **двигать область эффекта таблички для семян отдельно от самой таблички** прямо в ванильном режиме перемещения построек. Только удобство — баланс не меняется.

## Что делает

Табличка для семян занимает 1 клетку и задаёт вокруг область 5×5, которая определяет, какие семена сажать на грядках. Обычно табличка и её область — одно целое. Мод позволяет **закрепить область на месте и двигать только табличку внутри неё**, чтобы убрать табличку в угол, а область оставить над нужными грядками.

**Поддерживаемые постройки:** табличка для семян, пугало, тотем урожая. (Остальные постройки с областью — в планах.)

**Настройки управления** (`BepInEx/config/com.soberfurry.cultofthelamb.farmsignsnap.cfg`): кнопки геймпада `R1Button` / `L1Button` (по умолчанию 5 / 4 — верно для проводного XInput). Если беспроводной/другой контроллер использует иные индексы, поставь `DiagnosticInput = true`, чтобы записать их в лог. Клавиши `[` / `]` работают всегда.

## Как пользоваться

1. Меню стройки → режим **перемещения построек** → выбери табличку. По умолчанию это обычное перемещение (табличка + область вместе).
2. **R1** (геймпад) / **`]`** (клавиатура) → **закрепить область** (появится зелёный ромб). Теперь двигается только табличка и не может покинуть область — клетки снаружи не дают поставить.
3. Поставь табличку где хочешь внутри области.
4. **L1** (геймпад) / **`[`** (клавиатура) → обычное перемещение (область снова едет за табличкой, сохраняя текущее расположение).

Область привязана к клеткам сетки, влияет на реальную логику приоритета семян и сохраняется по слотам.

## Лицензия

См. [LICENSE](LICENSE) — использование только в личных целях, без модификации/распространения файлов игры.
