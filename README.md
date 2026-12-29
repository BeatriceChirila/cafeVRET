# cafeVRET — VR Exposure Therapy Application

A VR Exposure Therapy (VRET) coffee shop simulation built in Unity 6 for social anxiety exposure. Users walk into a café, order a coffee from the barista, pay at the card reader, pick up their cup, and sit down at a table while tracking their pre- and post-session distress levels (SUDS).

Works in VR headsets and on desktop (via XR Device Simulator + keyboard fallbacks).

---

## Team Information
- **Team ID:** `Team 08`
- **Team Members:**
  - `Chirilă Beatrice` (`beatrice.chirila@stud.ubbcluj.ro`)
  - `Cioată Ariana` (`ariana.cioata@stud.ubbcluj.ro`)
  - `[Member 3 Name]` (`[email@stud.ubbcluj.ro]`)
- **Submission Archive Name:** `teamXX--exposure-therapy-application--member-one--member-two--member-three.zip`

---

## Features
- **3 Exposure Levels** — Level 1 (Calm), Level 2 (Moderate), and Level 3 (Busy) with scaling café crowds
- **Full Café Interaction Loop** — Walk up to the counter, order from the barista, tap to pay at the card reader (with audio feedback), pick up the coffee cup, and sit at a designated table
- **Pre- & Post-Session SUDS (1–10)** — Distress rating slider before entering and after sitting down, displaying the Pre -> Post change and logging session scores to the console
- **World-Space XR UI** — 3D subtitle bar and check-in / session-complete panels framed for VR viewing

---

## Screenshots
| Check-In / SUDS Rating |
<img width="1942" height="1121" alt="image" src="https://github.com/user-attachments/assets/8f1f05b8-a28d-4fc8-9d95-1ac7fcd498c2" />

| Ordering & Payment |
<img width="1930" height="1097" alt="image" src="https://github.com/user-attachments/assets/9af76062-4e89-4b15-ae87-c4fd4b9b1786" />
<img width="1947" height="1132" alt="image" src="https://github.com/user-attachments/assets/eabc7062-e374-4f99-a5ad-50f0bbb1ad34" />


<img width="1961" height="1130" alt="image" src="https://github.com/user-attachments/assets/ef85379b-26d5-4198-bdc1-a81b30498dfc" />
<img width="1965" height="1113" alt="image" src="https://github.com/user-attachments/assets/38b08ee7-6d11-43ae-94c6-403a84a6e4ca" />
<img width="1956" height="1125" alt="image" src="https://github.com/user-attachments/assets/adc5e506-9c73-4f9b-967a-c3e5d04f877d" />



| Seated / Session Complete |
<img width="1958" height="1120" alt="image" src="https://github.com/user-attachments/assets/b72ca8fe-6336-4637-a64a-8943709c6d19" />

---

## Hardware Setup & Arduino
- **Hardware Setup Photo:**
- 
- **Arduino Source Code:** Located in [`/Arduino`](./Arduino) *(e.g. biometric/sensor input script — update path once added)*

---

## C# Source Code
All Unity C# scripts are located in [`Assets/Scripts/`](./Assets/Scripts):
- `SessionCompleteUI.cs` — Handles Pre-Session and Post-Session SUDS (1–10) UI, camera framing, subtitle hiding, and level switching
- `ExposureLevelManager.cs` — Manages exposure levels (Levels 1–3) and crowd activation
- `BaristaDialogueManager.cs` — Controls barista ordering flow and world-space subtitles
- `CoffeeCarryAndSit.cs` — Handles coffee cup grab/carry fallback and seating trigger zone

---

## Controls (Desktop / XR Device Simulator)
- **Move / Look:** XR Device Simulator controls
- **Interact / Order:** `Space`
- **Adjust SUDS Slider:** `Left` / `Right` Arrow keys (or drag with mouse)
- **Start Session:** `Enter`
- **Post-Session Shortcuts:** `R` to restart | `1`, `2`, `3` to switch exposure levels

---

## How to Run
1. Clone the repository.
2. Open the `cafeVRET` folder in **Unity 6** (`6000.6.4f1` or compatible).
3. Open the `CoffeeShopInteriorNIGHT` scene.
4. Press **Play** (the XR Device Simulator is already configured in the scene for desktop testing).

---

## Work in Progress
- [ ] Tiered ambient audio for Levels 1–3 (quiet café → busy chatter + espresso steam)
- [ ] Barista voice lines to match `SubtitleText`
- [ ] Clean up missing script components on Point Lights
- [ ] Add Arduino sensor integration & hardware setup photo
- [ ] Final standalone build and submission archive

---

## Tech Stack
- **Engine:** Unity 6 (URP)
- **XR:** XR Interaction Toolkit + XR Device Simulator
- **UI:** TextMeshPro (World Space Canvas)
- **Hardware:** VR Headset + Arduino *(biometric / external input)*
