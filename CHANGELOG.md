# Changelog

## 1.0.0
- Initial release.
- Inside the vanilla "move building" mode, selecting a **farm seed sign**:
  - **R1** pins the sign's 5×5 effect area to the floor; you then move only the sign, constrained to stay inside the area (placement outside is refused). A green diamond shows the pinned area.
  - **L1** returns to normal move (the area follows the sign again).
- The effect area is gameplay-real (drives which seed each plot uses), snapped to grid cells, and persisted per save slot.
- Gamepad (read via Rewired) and keyboard (`[` / `]`) supported. RU/EN notifications.
