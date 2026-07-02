# Changelog

## 1.2.0
- Added Propaganda Speaker and Lightning Rod support.
- Read-only & save-safe: removed all writes to game data (the transient position-shift), so the mod cannot affect game saves. Fixed a per-frame reflection warning spam.
- Symmetric tile-space placement constraint; recenter the area onto the structure with L1 / backslash / gamepad Y; configurable gamepad buttons (Input.R1Button/L1Button/ResetButton) + keyboard [ ].

## 1.1.0
- Extended the pin mechanic to **Scarecrow** and **Harvest Totem** (both their effect and their range highlight now follow the pinned area, like the sign).
- Gamepad buttons are now **configurable** (`Input.R1Button` / `Input.L1Button`, default 5 / 4) so wireless and non-XInput pads work; keyboard `[` / `]` always work. `Input.DiagnosticInput` logs button indices to discover your controller's L1/R1.
- Removed the on-screen notifications (they could render off-screen).
- Area centre is snapped to grid cells so it never sits on a fractional offset.

## 1.0.0
- Initial release.
- Inside the vanilla "move building" mode, selecting a **farm seed sign**:
  - **R1** pins the sign's 5×5 effect area to the floor; you then move only the sign, constrained to stay inside the area (placement outside is refused). A green diamond shows the pinned area.
  - **L1** returns to normal move (the area follows the sign again).
- The effect area is gameplay-real (drives which seed each plot uses), snapped to grid cells, and persisted per save slot.
- Gamepad (read via Rewired) and keyboard (`[` / `]`) supported. RU/EN notifications.
